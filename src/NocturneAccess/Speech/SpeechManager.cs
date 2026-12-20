using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using NocturneAccess.Core;

namespace NocturneAccess.Speech
{
    /// <summary>
    /// The single entry point for everything the mod says.
    ///
    /// - Every accepted line is mirrored to Latest.log with a [SPEECH] prefix, whatever the backend.
    /// - Dedupe: an identical line repeated within DedupeWindowMs is dropped, unless force is set.
    ///   Hotkeys and cursor movement onto identically named items must pass force.
    /// - Queue (default): the line is spoken after anything already waiting.
    ///   Interrupt: queued lines are dropped and current speech is silenced first.
    /// - Held (SayHeld, 0.0.84): one line no interrupt may cut, from being queued until HoldMs after it reaches the reader;
    ///   an interrupting line meanwhile drops the other queued lines and waits behind it.
    /// - All screen reader calls, including choosing the backend, run on one background thread.
    ///   A slow or frozen screen reader can then never stall the game's frame loop.
    /// </summary>
    internal static class SpeechManager
    {
        private static readonly object Gate = new object();
        private static readonly Queue<string> Pending = new Queue<string>();
        private const int MaxPending = 64;
        private static readonly Stopwatch Clock = Stopwatch.StartNew();

        private static ISpeechBackend _backend;
        private static Thread _worker;
        private static bool _running;
        private static bool _cancelRequested;
        private static bool _rejectionReported;

        private static int _interrupts;

        /// <summary>Lines queued with interrupt since start (0.0.236: the tutorial knows one of them cut its own line).</summary>
        internal static int InterruptCount
        {
            get { lock (Gate) return _interrupts; }
        }

        private static string _lastText;
        private static long _lastTimeMs;

        // The held line (SayHeld): kept from interrupts while queued (_heldUntilMs long.MaxValue) and for its hold once sent.
        private static string _held;
        private static int _holdMs;
        private static long _heldUntilMs;

        internal static void Init()
        {
            lock (Gate)
            {
                if (_running)
                    return;
                _running = true;
            }

            _worker = new Thread(WorkerMain)
            {
                IsBackground = true,
                Name = "NocturneAccess.Speech",
            };
            // Tolk and some readers use COM, which expects a single-threaded apartment.
            _worker.SetApartmentState(ApartmentState.STA);
            _worker.Start();
        }

        // ---- Speak only mod keys (0.0.248, Artemis626, 7 Dec 2026) ----
        // For players with limited hand or arm movement who see the screen: with Config.SpeakModKeysOnly on, the mod speaks only
        // while it handles one of its own keys (Hotkeys.Update, the settings window), the walk such a key started (AutoWalk), the
        // tutorial and the start line. Every other line (dialogue, menus, battles, banners, wall and door cues) is logged as
        // [SPEECH-MUTED] and not spoken. Sounds are not speech and keep their own settings. Counted on the calling thread.
        [ThreadStatic] private static int _modScope;

        internal readonly struct ModVoice : IDisposable
        {
            public void Dispose() => _modScope--;
        }

        /// <summary>Lines said inside this scope are the answer to a mod key: spoken even with "Speak only mod keys" on.</summary>
        internal static ModVoice ModKeyScope()
        {
            _modScope++;
            return default;
        }

        private static bool Muted(string text)
        {
            if (_modScope > 0 || Config.SpeakModKeysOnly == null || !Config.SpeakModKeysOnly.Value)
                return false;
            Log.Info("[SPEECH-MUTED] " + text);
            return true;
        }

        /// <summary>
        /// Queues text for speech. Safe to call from any thread; normally called from the game thread.
        /// </summary>
        /// <param name="interrupt">Drop queued lines and silence current speech first.</param>
        /// <param name="force">Skip the dedupe check (on-demand keys, repeated menu items).</param>
        internal static void Say(string text, bool interrupt = false, bool force = false)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;
            text = text.Trim();
            if (Muted(text))
                return;

            lock (Gate)
            {
                long now = Clock.ElapsedMilliseconds;
                if (!force && text == _lastText && now - _lastTimeMs < Config.DedupeWindowMs.Value)
                {
                    Log.Debug("[SPEECH-DEDUPED] " + text);
                    return;
                }

                _lastText = text;
                _lastTimeMs = now;
                Log.Speech(text);

                if (interrupt && _held != null && now < _heldUntilMs)
                {
                    // The held line is still waiting or being spoken: it stays, and this line follows it.
                    bool queued = Pending.Contains(_held);
                    Pending.Clear();
                    if (queued)
                        Pending.Enqueue(_held);
                    Log.Debug("[SPEECH-HELD] after the held line: " + text);
                }
                else if (interrupt)
                {
                    Pending.Clear();
                    _cancelRequested = true;
                    _interrupts++;
                }
                // A screen reader that stops taking lines must not make the queue grow without end: the oldest go first.
                while (Pending.Count >= MaxPending)
                    Pending.Dequeue();
                Capture.PerfProbe.SpeechQueued(Pending.Count);
                Pending.Enqueue(text);
                Monitor.Pulse(Gate);
            }
        }

        /// <summary>
        /// Queues a line that no interrupt may cut until holdMs after the reader receives it (0.0.84: the plane shift words,
        /// cut 0.7 s after they were said by a Page Up filter key, 15 Oct 2026 21:29:44). Never interrupts anything itself.
        /// </summary>
        /// <summary>Milliseconds since the last line was queued (0.0.234: the tutorial waits for the mod's own line about an action).</summary>
        internal static long MsSinceLastLine
        {
            get { lock (Gate) return Clock.ElapsedMilliseconds - _lastTimeMs; }
        }

        internal static void SayHeld(string text, int holdMs)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;
            text = text.Trim();
            if (Muted(text))
                return;
            lock (Gate)
            {
                _lastText = text;
                _lastTimeMs = Clock.ElapsedMilliseconds;
                Log.Speech(text);
                while (Pending.Count >= MaxPending)
                    Pending.Dequeue();
                Capture.PerfProbe.SpeechQueued(Pending.Count);
                Pending.Enqueue(text);
                _held = text;
                _holdMs = holdMs;
                _heldUntilMs = long.MaxValue;
                Monitor.Pulse(Gate);
            }
        }

        internal static void Shutdown()
        {
            lock (Gate)
            {
                _running = false;
                Monitor.Pulse(Gate);
            }
            _worker?.Join(1000);
        }

        private static void WorkerMain()
        {
            try
            {
                _backend = SelectBackend(Config.SpeechBackend.Value);
            }
            catch (Exception ex)
            {
                Log.Error("Speech backend selection failed, using log only: " + ex);
                _backend = new LogOnlyBackend();
            }

            // Players not on NVDA hear once which voice Prism chose (0.0.224); NVDA users hear nothing new.
            if (_backend is PrismBackend prism)
            {
                try
                {
                    prism.Speak($"Nocturne Access speaking through {prism.Voice}.", false);
                }
                catch (Exception ex)
                {
                    Log.Warn("Prism start line failed: " + ex.Message);
                }
            }

            while (true)
            {
                string text;
                bool cancel;
                lock (Gate)
                {
                    while (_running && !_cancelRequested && Pending.Count == 0)
                        Monitor.Wait(Gate);
                    if (!_running)
                        break;

                    cancel = _cancelRequested;
                    _cancelRequested = false;
                    text = Pending.Count > 0 ? Pending.Dequeue() : null;
                    if (text != null && text == _held && _heldUntilMs == long.MaxValue)
                        _heldUntilMs = Clock.ElapsedMilliseconds + _holdMs;
                }

                try
                {
                    if (text == null)
                    {
                        _backend.Stop();
                        continue;
                    }

                    long picked = Capture.PerfProbe.Stamp();
                    bool accepted = _backend.Speak(text, cancel);
                    Capture.PerfProbe.SpeechSpoken(Capture.PerfProbe.Stamp() - picked, picked);
                    if (Config.BrailleOutput.Value)
                        _backend.Braille(text);
                    ReportAcceptance(accepted);
                }
                catch (Exception ex)
                {
                    Log.Error($"{_backend.Name} speech call failed: {ex.Message}");
                }
            }

            try
            {
                _backend.Shutdown();
            }
            catch (Exception ex)
            {
                Log.Warn($"{_backend.Name} shutdown failed: {ex.Message}");
            }
        }

        /// <summary>Warns once when the reader starts rejecting speech, and once when it recovers.</summary>
        private static void ReportAcceptance(bool accepted)
        {
            if (!accepted && !_rejectionReported)
            {
                _rejectionReported = true;
                Log.Warn($"{_backend.Name} did not accept speech. Is the screen reader running? Lines are still logged.");
            }
            else if (accepted && _rejectionReported)
            {
                _rejectionReported = false;
                Log.Info($"{_backend.Name} is accepting speech again.");
            }
        }

        /// <summary>
        /// auto: NVDA if it is running; else Prism if it finds a screen reader; else NVDA anyway if its DLL
        /// loaded (so starting NVDA after the game still works); else a Prism Windows voice; else Tolk; else log only.
        /// </summary>
        private static ISpeechBackend SelectBackend(string choice)
        {
            string mode = (choice ?? "auto").Trim().ToLowerInvariant();
            ISpeechBackend chosen;

            switch (mode)
            {
                case "log":
                    chosen = new LogOnlyBackend();
                    break;

                case "nvda":
                    chosen = (ISpeechBackend)NvdaBackend.TryCreate() ?? new LogOnlyBackend();
                    break;

                case "tolk":
                    chosen = (ISpeechBackend)TolkBackend.TryCreate() ?? new LogOnlyBackend();
                    break;

                case "prism":
                    chosen = (ISpeechBackend)PrismBackend.TryCreate() ?? new LogOnlyBackend();
                    break;

                default:
                    if (mode != "auto")
                        Log.Warn($"Unknown speech backend '{choice}', using auto.");
                    chosen = SelectAuto();
                    break;
            }

            string running = chosen is LogOnlyBackend ? "" : chosen.IsAvailable ? ", screen reader running" : ", screen reader NOT running yet";
            string dll = chosen is NvdaBackend nvda ? $" via {nvda.DllPath}" : chosen is PrismBackend p ? $" via {p.DllPath}" : "";
            Log.Info($"Speech backend: {chosen.Name}{dll}{running}.");
            return chosen;
        }

        /// <summary>
        /// NVDA direct first: it is the reader the mod is built and tested with. Prism (if prism.dll is there) for
        /// other screen readers; a Prism Windows voice only when no NVDA client is there to wait for (0.0.224).
        /// </summary>
        private static ISpeechBackend SelectAuto()
        {
            NvdaBackend nvda = NvdaBackend.TryCreate();
            if (nvda != null && nvda.IsAvailable)
                return nvda;

            PrismBackend prism = PrismBackend.TryCreate();
            if (prism != null && prism.IsScreenReader)
                return prism;

            if (nvda != null)
            {
                prism?.Shutdown();
                return nvda;
            }

            if (prism != null)
                return prism;

            TolkBackend tolk = TolkBackend.TryCreate();
            if (tolk != null)
            {
                if (tolk.IsAvailable)
                    return tolk;
                tolk.Shutdown();
            }

            if (nvda != null)
                return nvda;

            return new LogOnlyBackend();
        }
    }
}
