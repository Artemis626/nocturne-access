// The early returns on the constant On are unreachable while it is true; kept so that false switches everything off.
#pragma warning disable CS0162
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using NocturneAccess.Core;

namespace NocturneAccess.Capture
{
    /// <summary>
    /// The timing probe of the release plan's step 2, the performance check (0.0.246; Artemis626, 5 Dec 2026: measure before
    /// changing anything). Log only: it never changes what the mod says, plays, presses or decides; it only reads clocks and
    /// counters around the code that already runs. Switched on by <see cref="On"/> in code, off again once the measuring sessions
    /// are read (like FadeWatch and the other probes kept in Capture/).
    ///
    /// What it measures:
    /// - every system ModMain ticks once per Unity frame (time per call, longest call, managed allocations);
    /// - the field update's prefix (blobber mode, auto-walk), which runs inside the game's own update, and the TMP text hook;
    /// - inner work, counted inside the systems above: walking-map builds, route plans, floods, story crossings, the Pages list,
    ///   the collision copy, log writes;
    /// - calls to every game method the mod hooks (a counting prefix per hooked method, so the Il2Cpp-to-managed crossings
    ///   per frame are known);
    /// - the frame itself: Unity frame interval, frames over 50 ms (hitches) and the mod's share of each, managed allocations
    ///   of all threads, garbage collections, the managed and Il2Cpp heaps;
    /// - the speech thread (time inside the screen reader call, queue depth, wake-up delay) and the earcon thread (time a tone
    ///   waited, PlaySound time).
    ///
    /// Output: one "[Perf]" line every 10 seconds, a "[Perf:Hitch]" line for a slow frame where the mod spent 5 ms or more, and
    /// a "[Perf:Total]" table every 5 minutes and at quit. Everything is counted on the game's main thread only, except the
    /// speech and earcon figures, which have their own lock.
    /// </summary>
    internal static class PerfProbe
    {
        /// <summary>On for the measuring sessions of 0.0.246 and 0.0.247 (6 and 7 Dec 2026); off since 0.0.248, release step 2 done
        /// (no hot spot: docs/HANDOFF.md, 7 Dec 2026). false switches every line of it off (the JIT drops the code).</summary>
        internal const bool On = false;

        private const long WindowMs = 10_000;
        private const long SummaryMs = 300_000;
        private const double HitchMs = 50;
        private const double HitchModMs = 5;
        private const int MaxSlots = 256;

        private static readonly double TickMs = 1000.0 / Stopwatch.Frequency;
        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        private static int _mainThread = -1;

        // ---- Slots ----

        private enum Kind : byte { System, Hook, Work, Counted }

        private static readonly string[] Names = new string[MaxSlots];
        private static readonly Kind[] Kinds = new Kind[MaxSlots];
        private static int _slots;

        // Per window, per session, per frame.
        private static readonly long[] WTicks = new long[MaxSlots], WCalls = new long[MaxSlots], WMax = new long[MaxSlots], WAlloc = new long[MaxSlots];
        private static readonly long[] STicks = new long[MaxSlots], SCalls = new long[MaxSlots], SMax = new long[MaxSlots], SAlloc = new long[MaxSlots];
        private static readonly string[] SMaxWhere = new string[MaxSlots];
        private static readonly long[] FTicks = new long[MaxSlots];

        private static int NewSlot(string name, Kind kind)
        {
            if (_slots >= MaxSlots)
                return MaxSlots - 1;   // the last slot collects any overflow
            Names[_slots] = name;
            Kinds[_slots] = kind;
            return _slots++;
        }

        // Inner work (counted inside the systems and hooks that call it, so never added to the mod's time per frame).
        internal static readonly int GridBuild = NewSlot("walking map build", Kind.Work);
        internal static readonly int RoutePlan = NewSlot("route plan", Kind.Work);
        internal static readonly int StoryCrossings = NewSlot("story crossings", Kind.Work);
        internal static readonly int StoryCrossingsPlanned = NewSlot("story crossings planned (cache miss)", Kind.Counted);
        internal static readonly int Flood = NewSlot("flood (reachability)", Kind.Work);
        internal static readonly int Lattice = NewSlot("square centres (lattice)", Kind.Work);
        internal static readonly int PagesList = NewSlot("Pages list build", Kind.Work);
        internal static readonly int CollisionRefresh = NewSlot("collision copy refresh", Kind.Work);
        internal static readonly int CollisionRebuild = NewSlot("collision copy rebuilt", Kind.Counted);
        internal static readonly int WarpList = NewSlot("warp list", Kind.Work);
        internal static readonly int LogWrite = NewSlot("log writes", Kind.Work);

        // Top-level work on the main thread outside ModMain's systems.
        internal static readonly int FieldBlobber = NewSlot("field update: blobber", Kind.System);
        internal static readonly int FieldAutoWalk = NewSlot("field update: auto-walk", Kind.System);
        internal static readonly int TextHook = NewSlot("text hook (TMP writes)", Kind.System);

        private static int _updateBase = -1;

        /// <summary>ModMain's systems, in its order: their slots follow one another from the returned index.</summary>
        internal static void RegisterUpdates(IEnumerable<string> names)
        {
            if (!On)
                return;
            foreach (string name in names)
            {
                int slot = NewSlot(name, Kind.System);
                if (_updateBase < 0)
                    _updateBase = slot;
            }
        }

        internal static int UpdateSlot(int index) => _updateBase + index;

        // ---- Timing ----

        /// <summary>A timed section: `using var _ = PerfProbe.Time(slot);` (a struct, nothing allocated).</summary>
        internal readonly struct Scope : IDisposable
        {
            private readonly int _slot;
            private readonly long _t0, _a0;

            internal Scope(int slot)
            {
                _slot = slot;
                _t0 = On ? Stopwatch.GetTimestamp() : 0;
                _a0 = On ? GC.GetAllocatedBytesForCurrentThread() : 0;
            }

            public void Dispose()
            {
                if (On)
                    Add(_slot, Stopwatch.GetTimestamp() - _t0, GC.GetAllocatedBytesForCurrentThread() - _a0);
            }
        }

        internal static Scope Time(int slot) => new Scope(slot);

        /// <summary>For ModMain's loop, which has no using block per system.</summary>
        internal static long Stamp() => On ? Stopwatch.GetTimestamp() : 0;

        internal static long Allocated() => On ? GC.GetAllocatedBytesForCurrentThread() : 0;

        internal static void End(int slot, long t0, long a0)
        {
            if (On)
                Add(slot, Stopwatch.GetTimestamp() - t0, GC.GetAllocatedBytesForCurrentThread() - a0);
        }

        internal static void Count(int slot)
        {
            if (On && OnMain())
            {
                WCalls[slot]++;
                SCalls[slot]++;
            }
        }

        // Nothing is counted before the first frame names the main thread: the speech thread logs at start, and Where() reads the
        // game's data, which only the game's own thread may do.
        private static bool OnMain() => _mainThread >= 0 && Environment.CurrentManagedThreadId == _mainThread;

        private static void Add(int slot, long ticks, long alloc)
        {
            if (!OnMain())
                return;
            WTicks[slot] += ticks;
            WCalls[slot]++;
            WAlloc[slot] += alloc;
            if (ticks > WMax[slot])
                WMax[slot] = ticks;
            STicks[slot] += ticks;
            SCalls[slot]++;
            SAlloc[slot] += alloc;
            FTicks[slot] += ticks;
            if (ticks > SMax[slot])
            {
                SMax[slot] = ticks;
                if (ticks * TickMs >= 1.0)   // where a slow call happened (an Il2Cpp read only then)
                    SMaxWhere[slot] = Where();
            }
        }

        // ---- Hook call counts ----

        private static readonly Dictionary<MethodBase, int> HookSlots = new Dictionary<MethodBase, int>();
        private static readonly HashSet<MethodBase> Counted = new HashSet<MethodBase>();
        private static MethodInfo _countHook;

        /// <summary>
        /// Patcher calls this after hooking a game method: a counting prefix (void, so it never skips the original) is added once
        /// per method. A failure is logged and only costs the count.
        /// </summary>
        internal static void WatchHook(HarmonyLib.Harmony harmony, MethodBase target, string signature)
        {
            if (!On || harmony == null || target == null || !Counted.Add(target))
                return;
            try
            {
                _countHook ??= typeof(PerfProbe).GetMethod(nameof(CountHook), BindingFlags.Static | BindingFlags.NonPublic);
                harmony.Patch(target, prefix: new HarmonyLib.HarmonyMethod(_countHook));
            }
            catch (Exception ex)
            {
                Log.Warn($"[Perf] Call counter not added to {signature}: {ex.Message}");
            }
        }

        private static void CountHook(MethodBase __originalMethod)
        {
            // Runs inside the game's own call: nothing may leave it.
            try
            {
                if (!OnMain() || __originalMethod == null)
                    return;
                if (!HookSlots.TryGetValue(__originalMethod, out int slot))
                {
                    slot = NewSlot($"{__originalMethod.DeclaringType?.Name}.{__originalMethod.Name}", Kind.Hook);
                    HookSlots[__originalMethod] = slot;
                }
                WCalls[slot]++;
                SCalls[slot]++;
            }
            catch
            {
                // a lost count only
            }
        }

        // ---- Speech and earcon threads (own lock) ----

        private static readonly object ThreadGate = new object();
        private static long _speechLines, _speechTicks, _speechMax, _speechWakeMax, _speechQueueMax, _speechEnqueued;
        private static long _toneCount, _toneWaitMax, _tonePlayMax, _toneDropped;
        private static long _sSpeechLines, _sSpeechMax, _sSpeechWakeMax, _sSpeechQueueMax, _sToneWaitMax;

        /// <summary>SpeechManager, under its own lock, when a line is queued: the queue depth it found.</summary>
        internal static void SpeechQueued(int depthBefore)
        {
            if (!On)
                return;
            lock (ThreadGate)
            {
                if (depthBefore + 1 > _speechQueueMax)
                    _speechQueueMax = depthBefore + 1;
                if (depthBefore == 0)
                    _speechEnqueued = Stopwatch.GetTimestamp();
            }
        }

        /// <summary>The speech thread, after one screen reader call: its time, and the wake-up delay of a line queued alone.</summary>
        internal static void SpeechSpoken(long callTicks, long pickedAt)
        {
            if (!On)
                return;
            lock (ThreadGate)
            {
                _speechLines++;
                _speechTicks += callTicks;
                if (callTicks > _speechMax)
                    _speechMax = callTicks;
                if (_speechEnqueued != 0)
                {
                    long wake = pickedAt - _speechEnqueued;
                    if (wake > _speechWakeMax)
                        _speechWakeMax = wake;
                    _speechEnqueued = 0;
                }
            }
        }

        /// <summary>The earcon thread: how long a tone waited behind others, how long PlaySound took (the tone's own length).</summary>
        internal static void TonePlayed(double waitedMs, long playTicks, bool dropped)
        {
            if (!On)
                return;
            lock (ThreadGate)
            {
                _toneCount++;
                if (dropped)
                    _toneDropped++;
                long waited = (long)waitedMs;
                if (waited > _toneWaitMax)
                    _toneWaitMax = waited;
                if (playTicks > _tonePlayMax)
                    _tonePlayMax = playTicks;
            }
        }

        // ---- Frames and windows (ModMain.OnUpdate) ----

        private static long _lastFrame, _windowStart, _summaryStart;
        private static long _frames, _frameMax, _hitches, _modMaxFrame, _framesBattle, _framesExploring;
        private static long _allocStart, _allocFrameMax, _allocLast;
        private static int _gc0, _gc1, _gc2;
        private static bool _il2cppHeapFailed;

        /// <summary>
        /// Called first in ModMain.OnUpdate: closes the frame that just ended (from the last call to this one, so the game's field
        /// update and every hook since are in it), and writes the window and summary lines when their time has come.
        /// </summary>
        internal static void FrameStart()
        {
            if (!On)
                return;
            long now = Stopwatch.GetTimestamp();
            if (_mainThread < 0)
            {
                _mainThread = Environment.CurrentManagedThreadId;
                _lastFrame = _windowStart = _summaryStart = now;
                _allocStart = _allocLast = GC.GetTotalAllocatedBytes(false);
                _gc0 = GC.CollectionCount(0);
                _gc1 = GC.CollectionCount(1);
                _gc2 = GC.CollectionCount(2);
                Log.Info("[Perf] Timing probe on (0.0.246, log only): a line every 10 s, totals every 5 min and at quit.");
                return;
            }

            long frame = now - _lastFrame;
            _lastFrame = now;
            _frames++;
            if (frame > _frameMax)
                _frameMax = frame;

            long mod = 0;
            for (int i = 0; i < _slots; i++)
                if (Kinds[i] == Kind.System)
                    mod += FTicks[i];
            if (mod > _modMaxFrame)
                _modMaxFrame = mod;

            long alloc = GC.GetTotalAllocatedBytes(false);
            if (alloc - _allocLast > _allocFrameMax)
                _allocFrameMax = alloc - _allocLast;
            _allocLast = alloc;

            try
            {
                if (Systems.Battle.BattleReader.Active)
                    _framesBattle++;
                else if (Systems.Navigation.FieldState.IsExploring)
                    _framesExploring++;
            }
            catch
            {
                // the mode is only a label
            }

            if (frame * TickMs > HitchMs)
            {
                _hitches++;
                if (mod * TickMs >= HitchModMs)
                    Log.Info($"[Perf:Hitch] Frame of {frame * TickMs:0} ms, the mod {mod * TickMs:0.0} ms of it, {Where()}: {TopOf(FTicks, 4, Kind.System, Kind.Work)}.");
            }
            Array.Clear(FTicks, 0, _slots);

            if ((now - _windowStart) * TickMs >= WindowMs)
                WriteWindow(now);
            if ((now - _summaryStart) * TickMs >= SummaryMs)
            {
                _summaryStart = now;
                WriteTotals("every 5 minutes");
            }
        }

        private static void WriteWindow(long now)
        {
            double seconds = (now - _windowStart) * TickMs / 1000.0;
            long allocNow = GC.GetTotalAllocatedBytes(false);
            int gc0 = GC.CollectionCount(0), gc1 = GC.CollectionCount(1), gc2 = GC.CollectionCount(2);
            long frames = Math.Max(1, _frames);

            long mod = 0;
            for (int i = 0; i < _slots; i++)
                if (Kinds[i] == Kind.System)
                    mod += WTicks[i];

            var b = new StringBuilder(1200);
            b.Append($"[Perf] {seconds:0.0} s, {Where()}, frames {_frames} ({_framesExploring} exploring, {_framesBattle} battle): ");
            b.Append($"frame {seconds * 1000 / frames:0.0} ms avg, {_frameMax * TickMs:0} max, {_hitches} over {HitchMs:0}; ");
            b.Append($"mod {mod * TickMs / frames:0.000} ms a frame ({100.0 * mod / Math.Max(1, now - _windowStart):0.0} %), {_modMaxFrame * TickMs:0.0} max; ");
            b.Append($"managed alloc {(allocNow - _allocStart) / 1024.0 / frames:0.0} KB a frame, {_allocFrameMax / 1024.0:0} max, GC {gc0 - _gc0}/{gc1 - _gc1}/{gc2 - _gc2}, ");
            b.Append($"heap {GC.GetTotalMemory(false) / 1048576.0:0} MB{Il2CppHeap()}. ");
            b.Append($"Systems: {TopOf(WTicks, 6, Kind.System)}. ");
            b.Append($"Work: {WorkOf(WTicks, WCalls, WMax)}. ");
            b.Append($"Hooks a frame: {HooksOf(WCalls, frames, 6)}. ");
            lock (ThreadGate)
            {
                b.Append($"Speech {_speechLines} lines, call {_speechTicks * TickMs:0} ms in all, {_speechMax * TickMs:0.0} max, wake-up {_speechWakeMax * TickMs:0.0} max, queue {_speechQueueMax} max; ");
                b.Append($"tones {_toneCount}, waited {_toneWaitMax} ms max, {_toneDropped} dropped.");
                _sSpeechLines += _speechLines;
                _sSpeechMax = Math.Max(_sSpeechMax, _speechMax);
                _sSpeechWakeMax = Math.Max(_sSpeechWakeMax, _speechWakeMax);
                _sSpeechQueueMax = Math.Max(_sSpeechQueueMax, _speechQueueMax);
                _sToneWaitMax = Math.Max(_sToneWaitMax, _toneWaitMax);
                _speechLines = _speechTicks = _speechMax = _speechWakeMax = _speechQueueMax = 0;
                _toneCount = _toneWaitMax = _tonePlayMax = _toneDropped = 0;
            }
            Log.Info(b.ToString());

            Array.Clear(WTicks, 0, _slots);
            Array.Clear(WCalls, 0, _slots);
            Array.Clear(WMax, 0, _slots);
            Array.Clear(WAlloc, 0, _slots);
            _windowStart = now;
            _frames = _frameMax = _hitches = _modMaxFrame = _framesBattle = _framesExploring = _allocFrameMax = 0;
            _allocStart = allocNow;
            _gc0 = gc0;
            _gc1 = gc1;
            _gc2 = gc2;
        }

        /// <summary>The session so far, every slot that ran, by total time (hooks by calls).</summary>
        internal static void WriteTotals(string when)
        {
            if (!On || _mainThread < 0)
                return;
            try
            {
                double minutes = Clock.ElapsedMilliseconds / 60000.0;
                Log.Info($"[Perf:Total] Session so far ({when}, {minutes:0.0} min): speech {_sSpeechLines} lines, call {_sSpeechMax * TickMs:0.0} ms max, wake-up {_sSpeechWakeMax * TickMs:0.0} ms max, queue {_sSpeechQueueMax} max; tones waited {_sToneWaitMax} ms max.");
                foreach (int i in Enumerable.Range(0, _slots).Where(i => SCalls[i] > 0 && Kinds[i] != Kind.Hook).OrderByDescending(i => STicks[i]))
                {
                    string where = SMaxWhere[i] == null ? "" : $" ({SMaxWhere[i]})";
                    string time = Kinds[i] == Kind.Counted ? "" :
                        $", {STicks[i] * TickMs:0} ms in all, {STicks[i] * TickMs * 1000 / SCalls[i]:0.0} us a call, {SMax[i] * TickMs:0.0} ms max{where}, {SAlloc[i] / 1048576.0:0.0} MB allocated";
                    Log.Info($"[Perf:Total]   {Names[i]}: {SCalls[i]} calls{time}.");
                }
                foreach (int i in Enumerable.Range(0, _slots).Where(i => SCalls[i] > 0 && Kinds[i] == Kind.Hook).OrderByDescending(i => SCalls[i]))
                    Log.Info($"[Perf:Total]   hook {Names[i]}: {SCalls[i]} calls, {SCalls[i] / Math.Max(1.0, minutes * 60):0} a second.");
            }
            catch (Exception ex)
            {
                Log.Warn($"[Perf] Totals not written: {ex.Message}");
            }
        }

        // ---- Text helpers (window lines only) ----

        private static string TopOf(long[] ticks, int count, params Kind[] kinds)
        {
            var parts = Enumerable.Range(0, _slots).Where(i => ticks[i] > 0 && Array.IndexOf(kinds, Kinds[i]) >= 0)
                .OrderByDescending(i => ticks[i]).Take(count)
                .Select(i => ReferenceEquals(ticks, WTicks)
                    ? $"{Names[i]} {ticks[i] * TickMs:0.0} ms ({WCalls[i]} calls, {WMax[i] * TickMs:0.00} max, {WAlloc[i] / 1024.0:0} KB)"
                    : $"{Names[i]} {ticks[i] * TickMs:0.0} ms");
            string s = string.Join(", ", parts);
            return s.Length == 0 ? "none" : s;
        }

        private static string WorkOf(long[] ticks, long[] calls, long[] max)
        {
            var parts = Enumerable.Range(0, _slots).Where(i => calls[i] > 0 && (Kinds[i] == Kind.Work || Kinds[i] == Kind.Counted))
                .OrderByDescending(i => ticks[i])
                .Select(i => Kinds[i] == Kind.Counted ? $"{Names[i]} {calls[i]}x"
                    : $"{Names[i]} {calls[i]}x {ticks[i] * TickMs:0.0} ms, {max[i] * TickMs:0.0} max");
            string s = string.Join(", ", parts);
            return s.Length == 0 ? "none" : s;
        }

        private static string HooksOf(long[] calls, long frames, int count)
        {
            var parts = Enumerable.Range(0, _slots).Where(i => calls[i] > 0 && Kinds[i] == Kind.Hook)
                .OrderByDescending(i => calls[i]).Take(count)
                .Select(i => $"{Names[i]} {(double)calls[i] / frames:0.#}");
            string s = string.Join(", ", parts);
            return s.Length == 0 ? "none" : s;
        }

        private static string Il2CppHeap()
        {
            if (_il2cppHeapFailed)
                return "";
            try
            {
                return $", Il2Cpp heap {Il2CppSystem.GC.GetTotalMemory(false) / 1048576.0:0} MB";
            }
            catch (Exception ex)
            {
                _il2cppHeapFailed = true;
                Log.Info($"[Perf] Il2Cpp heap size not readable: {ex.Message}");
                return "";
            }
        }

        /// <summary>Field and area, or the battle: read from the game only for log lines.</summary>
        private static string Where()
        {
            try
            {
                if (Systems.Battle.BattleReader.Active)
                    return "battle";
                Il2Cppfield_H.fldGlobalWork_t gb = Il2Cpp.fldGlobal.fldGb;
                string mode = Systems.Navigation.FieldState.IsExploring ? "exploring" : "not exploring";
                return gb == null ? mode : $"field {gb.fieldID} area {gb.areaID} ({mode})";
            }
            catch
            {
                return "unknown";
            }
        }
    }
}
