using System;
using System.Diagnostics;
using System.Text;
using Il2Cpp;
using Il2Cppdds3GlobalWork_H;
using Il2Cppfield_H;
using NocturneAccess.Core;
using NocturneAccess.Systems.Navigation;

namespace NocturneAccess.Capture
{
    /// <summary>
    /// Log-only probe (0.0.219, 1 Dec 2026): why the Cathedral's Minister gave no Lord's Sword with 24 of 25 Magatama.
    ///
    /// Read offline (1 Dec 2026): the Cathedral's entry script (bundle e800, e800.bf, procedure e800_main) plays the Magatama
    /// scene (MSG_001_DH to MSG_007_DH) when flag 163 is off and flag 2144 is on, then sets 163 and 988 (the Lord's Sword).
    /// Flag 2144 is set only by datCalc.datAddHearts: after adding a Magatama not yet owned it calls
    /// cmpInitDH.cmpChkHaveNormalHeartsAll() and, when that returns non-zero, EventBit.evtBitOn(0x860). The body of
    /// cmpChkHaveNormalHeartsAll jumps into the protected section, so its rule is unknown: this probe asks the game itself.
    ///
    /// Logs, whenever the owned count or one of the flags changes (first time after a load included): the owned list
    /// (dds3GlobalWork.DDS3_GBWK.hearts, heartscnt), cmpInitDH.cmpChkHaveHearts for ids 1 to 25, the result of
    /// cmpChkHaveNormalHeartsAll, and flags 2144, 163, 988, 1477, 1478. Nothing is spoken and nothing is written to the game.
    /// </summary>
    internal static class MagatamaProbe
    {
        private const string Tag = "[Magatama]";
        private static readonly int[] Flags = { 2144, 163, 988, 1477, 1478 };
        private const long CheckMs = 2000;

        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        private static long _lastCheck = long.MinValue / 2;
        private static string _lastKey = "";
        private static bool _failed;

        internal static void Tick()
        {
            if (_failed)
                return;
            long now = Clock.ElapsedMilliseconds;
            if (now - _lastCheck < CheckMs)
                return;
            _lastCheck = now;
            try
            {
                if (!WhereAmI.GameLoaded)
                {
                    _lastKey = "";
                    return;
                }
                var gb = dds3GlobalWork.DDS3_GBWK;
                if (gb == null)
                    return;
                var key = new StringBuilder();
                key.Append(gb.heartscnt);
                foreach (int f in Flags)
                    key.Append(EventBit.evtBitCheck(f) ? '1' : '0');
                string k = key.ToString();
                if (k == _lastKey)
                    return;
                _lastKey = k;
                Report(gb);
            }
            catch (Exception ex)
            {
                _failed = true;
                Log.Warn($"{Tag} probe stopped: {ex.Message}");
            }
        }

        private static void Report(dds3GlobalWork_t gb)
        {
            int count = gb.heartscnt;
            var owned = new StringBuilder();
            var list = gb.hearts;
            for (int i = 0; list != null && i < count && i < list.Length; i++)
                owned.Append(i == 0 ? "" : " ").Append(list[i]);
            Log.Info($"{Tag} Owned count {count}: ids {owned}");

            var have = new StringBuilder();
            var missing = new StringBuilder();
            for (int id = 1; id <= 25; id++)
            {
                sbyte h = cmpInitDH.cmpChkHaveHearts((sbyte)id);
                have.Append(id).Append('=').Append(h).Append(' ');
                if (h == 0)
                    missing.Append(id).Append(' ').Append(NameOf(id)).Append("; ");
            }
            Log.Info($"{Tag} cmpChkHaveHearts: {have.ToString().Trim()}");
            Log.Info($"{Tag} Missing by the game's test: {(missing.Length == 0 ? "none" : missing.ToString().Trim())}");

            var flags = new StringBuilder();
            foreach (int f in Flags)
                flags.Append(f).Append('=').Append(EventBit.evtBitCheck(f) ? "on" : "off").Append(' ');
            Log.Info($"{Tag} Flags: {flags.ToString().Trim()} (2144 all Magatama, 163 Minister scene seen, 988 Lord's Sword, 1477 puzzle cleared, 1478 puzzle prize taken)");

            int all = cmpInitDH.cmpChkHaveNormalHeartsAll();
            Log.Info($"{Tag} cmpChkHaveNormalHeartsAll() = {all}");
        }

        private static string NameOf(int id)
        {
            try
            {
                string n = TextUtil.Clean(datHeartsName.Get(id) ?? "");
                return n.Length == 0 ? "?" : n;
            }
            catch
            {
                return "?";
            }
        }
    }
}
