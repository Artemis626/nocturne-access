using System;
using System.Diagnostics;
using Il2Cpp;
using Il2Cppfield_H;
using NocturneAccess.Core;
using NocturneAccess.Speech;

namespace NocturneAccess.Systems.Navigation
{
    /// <summary>
    /// Descriptive cues for the Labyrinth of Amala's Fourth Kalpa (field 44; 0.0.168, Artemis626, 16 Nov 2026: no way on there, a
    /// few spoken descriptions instead). All read offline from the field's bundle (`research/gamedata/f044`) and the play-test logs:
    ///
    /// - Cursed floors: the damage reaction (fldPlayer.fldPlayerAct 52) came only in areas 2 and 4 (11 Nov 21:29, 13 Nov 21:42
    ///   to 21:50, 44 steps); their floors carry no damage attribute (dump 13 Nov 21:46:36: Attr 0x0, 0x800, 0x1000 only), so the
    ///   curse is the area's. Once the Wicked King falls (flag 276) the doors lead to areas 3 and 5 instead, the same rooms
    ///   uncursed ("The curse has been lifted.", F044INF_L0078), so the area rule follows the game by itself.
    /// - The Twelve Meters of Eternity: the corridor in B1 (area 10), procedure 011_01eve_01, reads the moon
    ///   (evtCommand_GET_MOON, script command 0x25) and calls door row 64 at phase 0 (area 23, 01pos_04: the Wicked King's side),
    ///   61 at odd phases (area 11, Hell's Vault), 63 at phases 2 and 6 (area 20, Hell's Maze), else 62 (area 14, the beams).
    ///   Areas 11 to 26 have no auto-map record: the game hides the map there from everyone. Artemis626 chose areas 11 to 26 for
    ///   the challenge line, on arrival and on Shift+End (WayOn.Speak).
    /// - The secret: arriving in area 23 straight from area 10 is the new-moon walk through the corridor. A sighted player sees
    ///   the different place; a Soul in area 3 hints at it (F044INF_L0136), nothing else does.
    /// Battles (fields 200 to 299) are not area changes here. Each line waits until the player has control and is held against
    /// interrupts, as the plane shift line is.
    /// </summary>
    internal static class FourthKalpaCues
    {
        private const int Field = 44;
        private const int CorridorArea = 10, SecretArea = 23;
        private const int ChallengeFirst = 11, ChallengeLast = 26;
        private const int DamageFloorAct = 52;
        private const long PendingMs = 15000;
        private const int HoldMs = 4000;

        internal const string CursedWords = "Cursed floors ahead: damage on every step to the whole party.";
        internal const string ClearWords = "This area no longer features cursed floors.";
        internal const string SecretWords = "Secret area reached via warp.";
        internal const string ChallengeWords = "Twelve Meters of Eternity: a navigation challenge to solve on your own. No map is available, even for sighted players.";

        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        private static int _field = int.MinValue, _area = int.MinValue;
        private static string _pending;
        private static bool _secret;
        private static long _pendingMs;
        private static int _damageLoggedArea = int.MinValue;

        // 0.0.169: area 24 too (Hell's Hall on the Wicked King's side; 16 damage steps in the 16 Nov 20:56 session); the twins
        // after flag 276 are 3, 5 and 25 (door rows 212 to 215, 222).
        // 0.0.173: the Second Kalpa (field 42) has the same design: before flag 276 area 14 01d_01 leads to area 13 and area 16's
        // ladder 01d_02 to area 25 (door rows 132, 144), after it to their twins 24 and 26 (rows 131, 143; F042.WAP); 13 and 24 share
        // one area file (f042_014.f2 = f042_025.f2), as the Fourth Kalpa's cursed area 2 and its twin 3 share a layout. The Soul by
        // area 14's door says "It's cursed, y'know." (F042INF_L0055) or "The curse has been undone." (L0056). Not seen in game yet:
        // The player crossed after Beelzebub (18 Nov 2026), so only the uncursed twins.
        // 0.0.202: the Kagutsuchi Tower's upper floors (field 36; Artemis626, 26 Nov 2026: "cursed tiles", the line as in the Fourth
        // Kalpa on first entering the area; the game's own damage sound marks each tile). Unlike the Kalpas, patches of tiles with
        // Attr 0x4000 (dump 26 Nov 18:55:00, area 0); read offline from the area files (research/gamedata/f036, tools/unity/f2dump.pl):
        // areas 0 (20 polygons), 1 (10), 2 (9), 3 (11), 4 (4) and 6 (7); none in the other areas, nor in field 32.
        private const int UpperTower = 36;
        private static bool TowerCursed(int field, int area) =>
            field == UpperTower && (area <= 4 || area == 6) && area >= 0;

        private static bool Cursed(int field, int area) =>
            (field == Field && (area == 2 || area == 4 || area == 24)) || (field == SecondKalpa && (area == 13 || area == 25))
            || TowerCursed(field, area);

        private const int SecondKalpa = 42;
        private const int EfreetArea = 16;   // B3, Efreet (the Star Key chain): beyond the cursed areas 13 and 25
        internal const string FreeWords = "This area is free from the curse.";   // Artemis626's words, 18 Nov 2026

        private const int KingFlag = 276;   // the door rows' gate to the uncursed twins: set with the Wicked King's defeat
        private const string LiftedId = "<F044INF_L0078>";   // "The curse has been lifted." (the area 8 Soul's line)
        internal const string ExitWords = "Twelve Meters of Eternity behind you: back in B1, beside the ladder down to B2.";
        private static int _kingFlag = -1;   // unknown until read in the field
        private static bool _exit;

        /// <summary>Areas 11 to 26 of the Fourth Kalpa, beyond the Twelve Meters of Eternity.</summary>
        internal static bool InChallenge(int field, int area) => field == Field && area >= ChallengeFirst && area <= ChallengeLast;

        internal static void Tick()
        {
            fldGlobalWork_t gb = fldGlobal.fldGb;
            if (gb == null)
                return;
            int field = gb.fieldID, area = gb.areaID;
            if (field < 0 || field >= 200)
                return;   // not a place (0.0.169): battles 2xx, story scenes 7xx (749: the Wicked King), facilities 8xx, the falling minigame 999
            long now = Clock.ElapsedMilliseconds;
            if (field == Field && FieldState.IsExploring)
                WatchKing(now);

            if (field != _field || area != _area)
            {
                OnChange(_field, _area, field, area, now);
                _field = field;
                _area = area;
            }

            if (_pending != null)
            {
                if (now - _pendingMs > PendingMs)
                {
                    Log.Detail($"[Nav:Kalpa4] The player did not take control in time: \"{_pending}\" not said.");
                    _pending = null;
                    _secret = false;
                }
                else if (FieldState.IsExploring)
                {
                    if (_secret && Config.SecretSound.Value)
                        Earcons.Secret();
                    else if (_exit && Config.SecretSound.Value)
                        Earcons.SectionExit();
                    _exit = false;
                    Log.Detail($"[Nav:Kalpa4] Said in area {area}, {now - _pendingMs} ms after the change.");
                    SpeechManager.SayHeld(_pending, HoldMs);
                    _pending = null;
                    _secret = false;
                }
            }

            if ((field == Field || field == SecondKalpa || field == UpperTower) && !Cursed(field, area) && area != _damageLoggedArea && FieldState.IsExploring
                && fldPlayer.fldPlayerAct == DamageFloorAct)
            {
                _damageLoggedArea = area;
                Log.Detail($"[Nav:Kalpa4] A damage-floor reaction in field {field} area {area}, not listed as cursed: add it if it repeats.");
            }
        }

        private static void OnChange(int oldField, int oldArea, int field, int area, long now)
        {
            string line = null;
            bool secret = false;
            bool wasCursed = Cursed(oldField, oldArea), isCursed = Cursed(field, area);
            // In the tower the cursed areas adjoin one another, so the line comes on entering each of them (Artemis626: "when first
            // entering the area"), not only on leaving a clear one.
            if (isCursed && (!wasCursed || (TowerCursed(field, area) && (oldField != field || oldArea != area))))
                line = CursedWords;
            else if (wasCursed && !isCursed)
                line = ClearWords;
            // Efreet's room, by any way in (Artemis626, 18 Nov 2026: a label instead of a way on); it replaces the clear line.
            if (field == SecondKalpa && area == EfreetArea && oldArea != area)
                line = FreeWords;

            if (InChallenge(field, area) && !InChallenge(oldField, oldArea))
            {
                if (oldField == Field && oldArea == CorridorArea && area == SecretArea)
                {
                    secret = true;
                    line = Join(line, SecretWords);
                }
                line = Join(line, ChallengeWords);
            }

            bool exit = false;
            if (field == Field && area == CorridorArea && InChallenge(oldField, oldArea))
            {
                // Every section's end warp lands in area 10 at 01pos_06, by the ladder down to B2 (area 11 01d_04, area 14
                // 01d_02, area 21 01d_16, area 23 01d_04; 16 Nov 22:16:54: Hell's Hall to B1, then the ladder 5 s later).
                exit = true;
                line = Join(line, ExitWords);
            }

            if (line == null)
                return;
            _exit = exit;
            Log.Detail($"[Nav:Kalpa4] Field {oldField} area {oldArea} to field {field} area {area}: \"{line}\" once the player has control.");
            _pending = line;
            _secret = secret;
            _pendingMs = now;
        }

        /// <summary>
        /// The Wicked King's defeat (0.0.169): flag 276 going on while in the field says the game's own "The curse has been lifted."
        /// once the player has control. Read without a word the first time (a save loaded after the fight).
        /// </summary>
        private static void WatchKing(long now)
        {
            int on;
            try
            {
                on = EventBit.evtBitCheck(KingFlag) ? 1 : 0;
            }
            catch
            {
                return;
            }
            if (_kingFlag == 0 && on == 1)
            {
                string text = "";
                try
                {
                    text = TextUtil.Clean(Localize.GetLocalizeText(LiftedId) ?? "").TrimStart('>', ' ').Trim();
                }
                catch (Exception ex)
                {
                    Log.Warn($"[Nav:Kalpa4] {LiftedId}: {ex.Message}");
                }
                Log.Detail($"[Nav:Kalpa4] Flag {KingFlag} on: the curse lifted; {LiftedId} reads \"{text}\".");
                if (text.Length > 0 && !text.StartsWith("<"))
                {
                    _pending = Join(_pending, text);
                    _pendingMs = now;
                }
            }
            _kingFlag = on;
        }

        private static string Join(string a, string b) => a == null ? b : a + " " + b;
    }
}
