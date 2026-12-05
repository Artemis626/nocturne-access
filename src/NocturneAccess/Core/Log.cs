using MelonLoader;

namespace NocturneAccess.Core
{
    /// <summary>
    /// Thin wrapper over the mod's MelonLogger instance so every file logs the same way.
    /// Everything ends up in MelonLoader/Latest.log, which is the ground truth for testing.
    /// </summary>
    internal static class Log
    {
        private static MelonLogger.Instance _logger;

        internal static void Init(MelonLogger.Instance logger) => _logger = logger;

        // 0.0.246: each write timed by the timing probe (log only), so the cost of the debug lines is known before step 4.
        internal static void Info(string message)
        {
            using var probe = Capture.PerfProbe.Time(Capture.PerfProbe.LogWrite);
            _logger?.Msg(message);
        }

        internal static void Warn(string message)
        {
            using var probe = Capture.PerfProbe.Time(Capture.PerfProbe.LogWrite);
            _logger?.Warning(message);
        }

        internal static void Error(string message)
        {
            using var probe = Capture.PerfProbe.Time(Capture.PerfProbe.LogWrite);
            _logger?.Error(message);
        }

        /// <summary>Only written when VerboseLogging is on in NocturneAccess.cfg.</summary>
        internal static void Debug(string message)
        {
            if (Config.VerboseLoggingEnabled)
                _logger?.Msg("[DEBUG] " + message);
        }

        /// <summary>Mirror of an utterance. Grep Latest.log for [SPEECH] to see what the player heard.</summary>
        internal static void Speech(string text)
        {
            using var probe = Capture.PerfProbe.Time(Capture.PerfProbe.LogWrite);
            _logger?.Msg("[SPEECH] " + text);
        }
    }
}
