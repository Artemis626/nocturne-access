using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Il2Cpp;
using Il2Cppfield_H;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using NocturneAccess.Core;
using NocturneAccess.Speech;

namespace NocturneAccess.Systems.Navigation
{
    /// <summary>
    /// What a switch of the Assembly of Nihilo or a wall button of Kabukicho Prison changed (1.0.7; a player's request, Artemis626 chose it 30 Dec 2026: the result after
    /// use, not the solution): "Now reachable: ... No longer reachable: ...". Every switch only said "There's a switch"; a sighted
    /// player sees which gates move.
    ///
    /// Field 20 areas 17, 18 and 19 (f020.bf, procedures 018_, 019_, 020_): each switch turns one story flag on or off once its gates
    /// have moved (area 17: 1261, 1262; area 18: 1264 to 1266; area 19: 1268 to 1270, which the demons of 020_01eve_01 to 04 also
    /// set). A flag that changes while the player is in the area is a switch; the points a walk reaches just before (kept while the
    /// player stands near an event volume) are compared with those reached once the player has control again.
    ///
    /// Kabukicho Prison (field 25; Artemis626, 30 Dec 2026: no way on there, only what a sighted player sees): five wall buttons
    /// (f025.bf, 002_01eve_01; 003_01eve_01, 06, 07; 004_01eve_01) say only "Examine", and each opens a shutter once: the held object
    /// moves away and the button's flag is set (area 1: 1421; area 2: 1422 to 1424; area 3: 1425).
    /// </summary>
    internal static class SwitchResult
    {
        private static readonly Dictionary<(int Field, int Area), int[]> Flags = new Dictionary<(int, int), int[]>
        {
            [(20, 17)] = new[] { 1261, 1262 },
            [(20, 18)] = new[] { 1264, 1265, 1266 },
            [(20, 19)] = new[] { 1268, 1269, 1270 },
            [(25, 1)] = new[] { 1421 },
            [(25, 2)] = new[] { 1422, 1423, 1424 },
            [(25, 3)] = new[] { 1425 },
        };
        private const long KeepEveryMs = 700, SettleMs = 300, PendingMs = 180000;
        private const float NearVolume = 600f;
        private const int HoldMs = 4000;

        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        private static int _field = -1, _area = -1, _state = -1;
        private static HashSet<string> _before;      // the volumes reached with the gates of _state
        private static long _keptMs, _changedMs;
        private static bool _pending;

        /// <summary>A save file is loaded or a new game starts: flags read before mean nothing now.</summary>
        internal static void Forget()
        {
            _field = _area = _state = -1;
            _before = null;
            _pending = false;
        }

        internal static void Tick()
        {
            fldGlobalWork_t gb = fldGlobal.fldGb;
            if (gb == null || gb.fieldID >= 100)
                return;   // a battle keeps what is known: a demon may operate the switch and then fight
            if (!Flags.TryGetValue((gb.fieldID, gb.areaID), out int[] flags))
            {
                if (_area >= 0)
                    Forget();
                return;
            }
            int state = 0;
            for (int k = 0; k < flags.Length; k++)
                if (EventBit.evtBitCheck(flags[k]))
                    state |= 1 << k;
            long now = Clock.ElapsedMilliseconds;
            if (gb.fieldID != _field || gb.areaID != _area)
            {
                Forget();
                _field = gb.fieldID;
                _area = gb.areaID;
                _state = state;
                return;
            }
            if (state != _state)
            {
                Log.Detail($"[Nav:Switch] Field {_field} area {_area}: switches {_state} to {state}{(_before == null ? ", nothing kept from before" : "")}.");
                _state = state;
                _pending = _before != null;
                _changedMs = now;
            }
            if (FieldState.ControlMs < SettleMs || !FieldState.IsExploring)
                return;
            if (_pending)
            {
                _pending = false;
                if (now - _changedMs <= PendingMs)
                    Tell(gb);
                return;
            }
            if (now - _keptMs < KeepEveryMs || !NearEvent(gb))
                return;
            _keptMs = now;
            _before = Reached(PointsOfInterest.Build(gb));
        }

        private static void Tell(fldGlobalWork_t gb)
        {
            // The gates' new places are read now, not at the once-a-second check of moved polygons.
            CollisionCache.SwitchesChanged();
            CollisionCache.Refresh(gb.fieldID, gb.areaID, force: true);
            List<Poi> points = PointsOfInterest.Build(gb);
            HashSet<string> after = Reached(points);
            HashSet<string> before = _before;
            _before = after;
            _keptMs = Clock.ElapsedMilliseconds;
            string say(Poi q) => $"{q.Spoken}, {PointsOfInterest.Describe(gb.playerX, gb.playerY, gb.playerZ, q)}";
            List<string> opened = points.Where(q => Counts(q) && after.Contains(q.ResName) && !before.Contains(q.ResName)).Select(say).ToList();
            List<string> closed = points.Where(q => Counts(q) && !q.Redundant && before.Contains(q.ResName) && !after.Contains(q.ResName)).Select(say).ToList();
            var parts = new List<string>();
            if (opened.Count > 0)
                parts.Add("Now reachable: " + string.Join("; ", opened) + ".");
            if (closed.Count > 0)
                parts.Add("No longer reachable: " + string.Join("; ", closed) + ".");
            SpeechManager.SayHeld(parts.Count > 0 ? string.Join(" ", parts) : "Nothing new to reach from here.", HoldMs);
        }

        /// <summary>Points a gate can open or shut off: not the story events (gone once played) nor people and demons.</summary>
        private static bool Counts(Poi q) => !q.Story && q.Kind != PoiKind.Person;

        private static HashSet<string> Reached(List<Poi> points)
            => new HashSet<string>(points.Where(q => Counts(q) && q.Reachable && q.Route == null).Select(q => q.ResName));

        private static bool NearEvent(fldGlobalWork_t gb)
        {
            Il2CppReferenceArray<fldResHead_t> ranges = fldEveHit.gEvnRng;
            int n = ranges == null ? 0 : Math.Min(fldEveHit.gEvnRngNum, ranges.Length);
            for (int i = 0; i < n; i++)
            {
                fldResHead_t h = ranges[i];
                if (h?.sisei == null || h.resourceType != 10 || !FieldData.EventVolume.IsMatch(h.resourceName ?? ""))
                    continue;
                float dx = h.sisei.pos.x - gb.playerX, dz = h.sisei.pos.z - gb.playerZ;
                if (dx * dx + dz * dz <= NearVolume * NearVolume)
                    return true;
            }
            return false;
        }
    }
}
