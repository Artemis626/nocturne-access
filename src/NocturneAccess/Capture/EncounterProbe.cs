using System;
using System.Diagnostics;
using HarmonyLib;
using Il2Cpp;
using Il2Cppdds3GlobalWork_H;
using NocturneAccess.Core;
using NocturneAccess.Systems.Navigation;

namespace NocturneAccess.Capture
{
    /// <summary>
    /// Log-only probe (1.0.3 work, 18 Dec 2026): the panic meter's numbers, before a heartbeat cue is built on them
    /// (`docs/PLAYER-REQUESTS-STUDY.md` section 3). Nothing is spoken and nothing is written to the game.
    ///
    /// Read offline (18 Dec 2026): walking adds to `dds3GlobalWork.DDS3_GBWK.encountkyori`; each fixed stretch raises
    /// `encountcnt` by 2 to 4 (6 to 12 with `stat` bit 0x2); `nbEncount.nbEncountCalc` starts a battle when the count reaches
    /// `nbEncount.nbGetEncountMax(id)`, a random maximum drawn once and kept until `nbResetEncountCount`. The compass's alert
    /// (`fld_Npc.fldEADraw`) shows count x 100 / max as level 0 (up to 33), 1 (up to 66), 2 (above), 4 when max is 0.
    ///
    /// The maximum is taken from the game's own calls (postfix): the mod never calls `nbGetEncountMax`, which may draw a random
    /// number. Lines (Detail level, tag [Encounter]): count changes with max and level, max changes, level changes, area and
    /// battle changes, the reset, encounter rolls that return non-zero, the script's ENCOUNT_ON / ENCOUNT_OFF, and whether the
    /// alert draw runs.
    /// </summary>
    internal static class EncounterProbe
    {
        private const string Tag = "[Encounter]";
        private const long DrawQuietMs = 1000;

        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        private static bool _failed;

        // From the game's calls.
        private static int _max = -1;
        private static int _maxId = -1;
        private static long _lastDrawMs = long.MinValue / 2;
        private static bool _drawRunning;

        // Last logged state.
        private static int _count = -1;
        private static int _loggedMax = -2;
        private static int _level = -1;
        private static int _field = -1, _area = -1;
        private static bool _inBattle;

        internal static void Install()
        {
            Patcher.Postfix("Encounter probe", typeof(nbEncount), nameof(nbEncount.nbGetEncountMax), new[] { typeof(int) },
                AccessTools.Method(typeof(EncounterProbe), nameof(AfterGetMax)));
            Patcher.Postfix("Encounter probe", typeof(nbEncount), nameof(nbEncount.nbResetEncountCount), Type.EmptyTypes,
                AccessTools.Method(typeof(EncounterProbe), nameof(AfterReset)));
            Patcher.Postfix("Encounter probe", typeof(nbEncount), nameof(nbEncount.nbEncountCalc), new[] { typeof(int), typeof(float) },
                AccessTools.Method(typeof(EncounterProbe), nameof(AfterCalc)));
            Patcher.Postfix("Encounter probe", typeof(fld_Npc), nameof(fld_Npc.fldEADraw), Type.EmptyTypes,
                AccessTools.Method(typeof(EncounterProbe), nameof(AfterAlertDraw)));
            Patcher.Postfix("Encounter probe", typeof(fldCommand), nameof(fldCommand.fldCommand_ENCOUNT_ON), Type.EmptyTypes,
                AccessTools.Method(typeof(EncounterProbe), nameof(AfterEncountOn)));
            Patcher.Postfix("Encounter probe", typeof(fldCommand), nameof(fldCommand.fldCommand_ENCOUNT_OFF), Type.EmptyTypes,
                AccessTools.Method(typeof(EncounterProbe), nameof(AfterEncountOff)));
        }

        private static void AfterGetMax(int __0, int __result)
        {
            _maxId = __0;
            _max = __result;
        }

        private static void AfterReset() => Log.Detail($"{Tag} Count reset by the game (nbResetEncountCount); {State()}.");

        private static void AfterCalc(int __0, float __1, int __result)
        {
            if (__result != 0)
                Log.Detail($"{Tag} Encounter roll returned {__result} (pack {__0}, length {__1:0.0}); {State()}.");
        }

        private static void AfterAlertDraw() => _lastDrawMs = Clock.ElapsedMilliseconds;

        private static void AfterEncountOn() => Log.Detail($"{Tag} Script: ENCOUNT_ON; {State()}.");

        private static void AfterEncountOff() => Log.Detail($"{Tag} Script: ENCOUNT_OFF; {State()}.");

        /// <summary>The compass alert's level as `fld_Npc.fldEADraw` computes it: 4 when there is no maximum.</summary>
        private static int LevelOf(int count, int max)
        {
            if (max <= 0)
                return 4;
            int pct = Math.Min(count, max) * 100 / max;
            return pct > 66 ? 2 : pct > 33 ? 1 : 0;
        }

        private static string State()
        {
            var gb = dds3GlobalWork.DDS3_GBWK;
            var f = fldGlobal.fldGb;
            if (gb == null)
                return "no game data";
            int count = gb.encountcnt;
            string where = f == null ? "no field" : $"field {f.fieldID} area {f.areaID}, EncPID {f.EncPID}, NoEncountCnt {f.NoEncountCnt}";
            return $"count {count} of max {_max} (pack {_maxId}), level {LevelOf(count, _max)}, distance {gb.encountkyori:0.0}, "
                + $"stat bit 0x2 {((gb.stat & 2) != 0 ? "on" : "off")}, {where}";
        }

        internal static void Tick()
        {
            if (_failed || !Log.Detailed)
                return;
            try
            {
                if (!WhereAmI.GameLoaded)
                    return;
                var gb = dds3GlobalWork.DDS3_GBWK;
                var f = fldGlobal.fldGb;
                if (gb == null || f == null)
                    return;
                long now = Clock.ElapsedMilliseconds;

                bool battle = f.fieldID >= 200 && f.fieldID < 300;
                if (battle != _inBattle)
                {
                    _inBattle = battle;
                    Log.Detail($"{Tag} {(battle ? "Battle field entered" : "Battle field left")}; {State()}.");
                }
                if (f.fieldID != _field || f.areaID != _area)
                {
                    _field = f.fieldID;
                    _area = f.areaID;
                    Log.Detail($"{Tag} Area: {State()}.");
                }

                bool drawing = now - _lastDrawMs < DrawQuietMs;
                if (drawing != _drawRunning)
                {
                    _drawRunning = drawing;
                    Log.Detail($"{Tag} Compass alert draw (fldEADraw) {(drawing ? "running" : "stopped")}; {State()}.");
                }

                int count = gb.encountcnt;
                int level = LevelOf(count, _max);
                if (count != _count || _max != _loggedMax || level != _level)
                {
                    string why = level != _level ? "level change" : _max != _loggedMax ? "max change" : "count";
                    _count = count;
                    _loggedMax = _max;
                    _level = level;
                    Log.Detail($"{Tag} {why}: {State()}.");
                }
            }
            catch (Exception ex)
            {
                _failed = true;
                Log.Warn($"{Tag} probe stopped: {ex.Message}");
            }
        }
    }
}
