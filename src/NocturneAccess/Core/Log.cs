using System;
using System.Runtime.CompilerServices;
using MelonLoader;

namespace NocturneAccess.Core
{
    /// <summary>How much the mod writes to the log ([NocturneAccess_Debug] LogDetail, 0.0.250, release step 4).</summary>
    internal enum LogLevel
    {
        /// <summary>Errors and warnings only (and the start line and dumps, Log.Always).</summary>
        Off,
        /// <summary>The default: start, patches summary, errors, warnings, [SPEECH], settings, battles, area changes, explored doors, dumps.</summary>
        Normal,
        /// <summary>Everything: the navigation trace, [Battle:Data], the Pages lists, walking-map lines, text classifications...</summary>
        Detailed,
    }

    /// <summary>
    /// Thin wrapper over the mod's MelonLogger instance so every file logs the same way.
    /// Everything ends up in MelonLoader/Latest.log, which is the ground truth for testing.
    /// 0.0.250: three levels. Info and Speech are written at Normal and Detailed, Detail only at Detailed, Warn and Error always.
    /// Detail($"...") takes an interpolated string handler: below Detailed the string is never built, so its holes are not
    /// evaluated either (keep holes free of side effects: every hole is a read).
    /// </summary>
    internal static class Log
    {
        private static MelonLogger.Instance _logger;

        internal static void Init(MelonLogger.Instance logger) => _logger = logger;

        /// <summary>Set from the config once it is loaded; Normal until then.</summary>
        internal static LogLevel Level { get; set; } = LogLevel.Normal;

        /// <summary>True at Detailed: guard the building of a costly detail line with it.</summary>
        internal static bool Detailed => Level == LogLevel.Detailed;

        /// <summary>Written at every level: the start line and the dumps a player asked for with a key.</summary>
        internal static void Always(string message)
        {
            _logger?.Msg(message);
        }

        // 0.0.246: each write timed by the timing probe (log only), so the cost of the debug lines is known before step 4.
        internal static void Info(string message)
        {
            if (Level == LogLevel.Off)
                return;
            using var probe = Capture.PerfProbe.Time(Capture.PerfProbe.LogWrite);
            _logger?.Msg(message);
        }

        /// <summary>Written only at Detailed.</summary>
        internal static void Detail(string message)
        {
            if (Level != LogLevel.Detailed)
                return;
            using var probe = Capture.PerfProbe.Time(Capture.PerfProbe.LogWrite);
            _logger?.Msg(message);
        }

        /// <summary>Written only at Detailed; an interpolated string is not built below Detailed.</summary>
        internal static void Detail(ref DetailHandler message)
        {
            if (!message.Enabled)
                return;
            using var probe = Capture.PerfProbe.Time(Capture.PerfProbe.LogWrite);
            _logger?.Msg(message.ToStringAndClear());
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

        /// <summary>Mirror of an utterance. Grep Latest.log for [SPEECH] to see what the player heard. Not written at Off.</summary>
        internal static void Speech(string text)
        {
            if (Level == LogLevel.Off)
                return;
            using var probe = Capture.PerfProbe.Time(Capture.PerfProbe.LogWrite);
            _logger?.Msg("[SPEECH] " + text);
        }
    }

    /// <summary>Builds a Log.Detail line only at Detailed; below it, no hole is evaluated and nothing is allocated.</summary>
    [InterpolatedStringHandler]
    internal ref struct DetailHandler
    {
        private DefaultInterpolatedStringHandler _inner;

        internal bool Enabled { get; }

        public DetailHandler(int literalLength, int formattedCount, out bool shouldAppend)
        {
            Enabled = Log.Detailed;
            shouldAppend = Enabled;
            _inner = Enabled ? new DefaultInterpolatedStringHandler(literalLength, formattedCount) : default;
        }

        public void AppendLiteral(string value) => _inner.AppendLiteral(value);

        public void AppendFormatted<T>(T value) => _inner.AppendFormatted(value);

        public void AppendFormatted<T>(T value, string format) => _inner.AppendFormatted(value, format);

        public void AppendFormatted<T>(T value, int alignment) => _inner.AppendFormatted(value, alignment);

        public void AppendFormatted<T>(T value, int alignment, string format) => _inner.AppendFormatted(value, alignment, format);

        public void AppendFormatted(string value) => _inner.AppendFormatted(value);

        public void AppendFormatted(ReadOnlySpan<char> value) => _inner.AppendFormatted(value);

        internal string ToStringAndClear() => _inner.ToStringAndClear();
    }
}
