using System;
using System.Collections.Generic;
using System.Linq;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2Cppnewbattle_H;
using Il2Cppnewdata_H;
using Il2CppTMPro;
using NocturneAccess.Core;
using NocturneAccess.Speech;

namespace NocturneAccess.Systems.Battle
{
    // BattleReader: the banner (actions, results, targets) and the target under the cursor.
    internal static partial class BattleReader
    {
        // ---- Banner ----

        private static void AfterDispText(string __0, string __1, int __2)
        {
            // 0.0.247 (release step 2, S1): NoteAction reads the game's battle data inside the game's own call; an exception there
            // went to Il2CppInterop's trampoline. Caught here instead: the same work is done, nothing leaves the hook.
            try
            {
                if (__1 != null && Clock.ElapsedMilliseconds - _actionAt < ActionTailMs)
                    return;   // the target's help drawn on past the confirm: not a new banner (0.0.133)
                _bannerRequested = true;
                _bannerIsTarget = __1 != null;
                // An action name: ("Feral Claw", null, 0, ...) or ("Attack", null, 0, ...); results are (null, null, 1, ...).
                _bannerIsAction = __1 == null && __0 != null && __2 == 0;
                if (_bannerIsAction)
                    NoteAction();
                if (__1 != null)
                {
                    // Target help: text1 is the race, text2 the name. Called continuously while the cursor is shown.
                    _targetCallAt = Clock.ElapsedMilliseconds;
                    _targetRace = TextUtil.Clean(__0);
                    _targetName = TextUtil.Clean(__1);
                }
            }
            catch (Exception ex)
            {
                if (++_dispTextErrors <= 3)
                    Log.Error($"[Battle] Banner hook failed: {ex}");
            }
        }

        private static int _dispTextErrors;

        private static void OnBanner(TMP_Text component, string raw)
        {
            string text = TextUtil.Clean(raw);
            if (text.Length == 0)
                return;
            // Identical rewrites are not new banners; a new nbDispText call is.
            if (!_bannerRequested && text == _lastBanner)
                return;
            _bannerRequested = false;
            _lastBanner = text;
            _bannerComponent = component;
            _pendingBanner = text;
            _pendingIsTarget = _bannerIsTarget;
            _pendingIsAction = _bannerIsAction;
            _pendingActor = _actionActor;
            _pendingScope = _bannerIsAction ? _actionScope : "";
            _pendingSince = Clock.ElapsedMilliseconds;
        }

        /// <summary>
        /// An action begins: remember who acts (activeunit) and the HP its skill costs, so the HP drop is called a cost,
        /// not damage. The skill itself is read from the actor's unit work when it lands (nowcommand 1 = skill, nowindex =
        /// skill id, nowtform = target: Analyze gave 1, 71, 4 in the 09:16 dump; nowcommand 0 = attack).
        /// </summary>
        private static void NoteAction()
        {
            nbMainProcessData_t d = nbMainProcess.nbGetMainProcessData();
            _actionActor = ActiveForm(d);
            _actionHpCost = 0;
            // The pick is over. 0.0.128 forgot the target here, but the game draws the target's help a few frames past the confirm,
            // so the target was said again over the action (Artemis626, 29 Oct 2026: "Corpus Sakahagi, HP 1486 of 1600" at 21:26:30.722,
            // again at .873 with "Attack", then the damage). Help drawn just after an action is now ignored (AfterDispText), so the
            // banner counts as gone and the next unit's pick of the same enemy is still said (0.0.133).
            _actionAt = Clock.ElapsedMilliseconds;
            _actionScope = "";
            if (_actionActor < 0)
                return;
            if (_actionActor < FirstEnemy)
                Menus.MenuReader.PartyActed();
            datUnitWork_t w = nbMainProcess.nbGetUnitWorkFromFormindex(_actionActor);
            NoteAilment(w, _actionActor);   // 0.0.176: "No effect on X." for an ailment that does not take
            if (w != null && w.nowcommand == 1)
                _actionHpCost = BattleSkills.HpCost(w.nowindex, w);
            _actionScope = ScopeWords(w, _actionActor);
        }

        /// <summary>
        /// 0.0.248 (Artemis626, 7 Dec 2026): a skill that reaches a whole side has no target pick in the game, so nothing said who it
        /// hits. The game's rule, read offline from nbMisc.nbGetTargetTypeRuleArea (called by nbActionProcess.SetTarget before
        /// nbTarSelProcess.nbSetTargetProcess): the skill's targettype gives the pick type (0 one unit, 1 every unit of the area,
        /// 2 both sides), its targetarea the side, bit 0x1 the actor's own side and bit 0x2 the other (nbTarSelProcess.CheckFormCursor).
        /// Said from the player's side: "all friendly units" for the party, "all enemy units" for the enemies (Artemis626's words).
        /// Skills with random targets are left as they were (targetrandom set; logged to check).
        /// </summary>
        private static string ScopeWords(datUnitWork_t w, int actor)
        {
            if (w == null || w.nowcommand != 1)
                return "";
            int id = w.nowindex;
            Il2CppReferenceArray<datNormalSkill_t> tbl = datNormalSkill.tbl;
            if (tbl == null || id < 0 || id >= tbl.Length || tbl[id] == null)
                return "";
            datNormalSkill_t s = tbl[id];
            int type = s.targettype, area = s.targetarea, random = s.targetrandom;
            string words = "";
            if (random == 0)
            {
                if (type == 2 || (type == 1 && (area & 3) == 3))
                    words = "all units";
                else if (type == 1 && (area & 3) != 0)
                {
                    bool ownSide = (area & 1) != 0;
                    bool partyActs = actor < FirstEnemy;
                    words = ownSide == partyActs ? "all friendly units" : "all enemy units";
                }
            }
            if (Log.Detailed)
                Log.Detail($"{Tag} Target scope: skill {id}, actor {actor}, targettype {type}, targetarea {area}, targetrandom {random}" +
                     (words.Length > 0 ? $": \"{words}\"." : ": not a whole side."));
            return words;
        }

        private static string ActorName(int form)
            => Units.TryGetValue(form, out Unit u) ? DisplayName(u) : "";

        private static void SpeakPendingBanner(long now)
        {
            if (_pendingBanner == null)
                return;
            if (_pendingIsTarget && !_started)
            {
                _pendingBanner = null;   // a target before the start is announced, as in Tick
                return;
            }
            if (!UiUtil.IsVisible(_bannerComponent))
            {
                if (now - _pendingSince > BannerWaitMs)
                    _pendingBanner = null;
                return;
            }

            string text = _pendingBanner;
            _pendingBanner = null;
            if (_pendingIsTarget)
            {
                if (_targetFromData)
                    return;   // PollTarget already said this target, with its number and HP
                string hp = TargetHp(text);
                SpeechManager.Say(hp.Length > 0 ? $"{text}, {hp}" : text, interrupt: true, force: true);
            }
            else if (_pendingIsAction)
            {
                // Enemies act without a menu: say who ("Preta 2: Feral Claw"). The party's own choice needs no name.
                string actor = ActorName(_pendingActor);
                // 0.0.248: "Rangda 1: Mazio, all friendly units". Enemies only since 0.0.249: the party hears it at the pick (GroupTarget).
                if (_pendingScope.Length > 0 && _pendingActor >= FirstEnemy)
                    text = $"{text}, {_pendingScope}";
                SpeechManager.Say(_pendingActor >= FirstEnemy && actor.Length > 0 ? $"{actor}: {text}" : text, interrupt: false, force: true);
                BattleLog.Add(actor.Length > 0 ? $"{actor}: {text}" : text);
            }
            else
            {
                SpeechManager.Say(text, interrupt: false, force: true);
                BattleLog.Add(text);
            }
        }

        /// <summary>
        /// HP of the unit named in a target banner ("Foul Will o' Wisp" ends with the name), when exactly one
        /// unit has that name; with duplicates the banner alone is spoken until the target index is known.
        /// </summary>
        private static string TargetHp(string banner)
        {
            List<Unit> matches = Units.Values.Where(u => u.Name.Length > 0 && banner.EndsWith(u.Name, StringComparison.Ordinal)).ToList();
            if (matches.Count != 1)
                return "";
            Unit u = matches[0];
            return TargetPoints(u);
        }

        /// <summary>
        /// A target's HP, and for an ally its MP too (0.0.233; Artemis626, 4 Dec 2026: picking Raidou for a Chakra item said his HP
        /// but not his MP; MP-restoring skills alike). Always, no setting: "Raidou, HP 390 of 390, MP 131 of 171".
        /// </summary>
        private static string TargetPoints(Unit u)
            => u.Form < PartySlots
                ? $"{TextUtil.Points("HP", u.Hp, u.MaxHp)}, {TextUtil.Points("MP", u.Mp, u.MaxMp)}"
                : Config.SpeakEnemyHp.Value ? TextUtil.Points("HP", u.Hp, u.MaxHp) : "";   // 0.0.242: enemies only with "Enemy HP" on

        /// <summary>
        /// While the target cursor is shown (nbDispText with a name is being called), reads the target from
        /// nbTarSelProcess.GetTarSelProcessData().nowform and speaks it when it changes: "Foul Will o' Wisp 2,
        /// HP 10 of 10". Identical enemies give identical banners, so the banner alone cannot tell them apart.
        /// Group targets (ctype not 0) are left to the banner.
        /// </summary>
        private static void AfterTarSel() => _tarSelAt = Clock.ElapsedMilliseconds;

        // The cursor's process also runs for an instant as the party's side begins, with no pick on screen: "Art, HP 415 of 429"
        // before every first turn line (27 Oct 2026, 16:00 session: five times, 9 ms after the side changed). Calls that close to
        // the side change are not a pick (0.0.125).
        private const long SideStartTarSelMs = 1000;
        private static long _sideAt = long.MinValue / 2;
        private static bool _lastTargetByBanner;   // the last target said came with the game's help banner
        private static long _actionAt = long.MinValue / 2;   // the last action banner (0.0.133)
        private const long ActionTailMs = 500;              // help drawn this soon after an action belongs to the pick just made

        // 0.0.249 (Artemis626, 7 Dec 2026, 18:27 session): a skill on a whole side has a confirm step in the game, every unit of the
        // side lit with no help banner (18:33:59 to 18:34:10: Javelin Rain picked, 11 s with nothing said); 0.0.248 added the words
        // only to the action line, after the cast. Now said while that pick is up, from the pick's own data (ctype 1 a whole area, 2
        // both sides; carea bit 0x1 the party's forms, 0x2 the enemies', nbTarSelProcess.CheckFormCursor). Held GroupHoldMs first:
        // Attack All and similar flash the same data for about 100 ms with nothing on screen (0.0.149 log). Said once per pick.
        private const long GroupHoldMs = 200;
        private static int _groupKey = -1;
        private static long _groupSince;
        private static bool _groupSaid;

        private static void GroupTarget(int ctype, int carea, int stat, long now)
        {
            int key = ctype * 256 + carea;
            if (key != _groupKey)
            {
                _groupKey = key;
                _groupSince = now;
                _groupSaid = false;
            }
            if (_groupSaid || now - _groupSince < GroupHoldMs)
                return;
            _groupSaid = true;
            string words = ctype == 2 || (carea & 3) == 3 ? "all units"
                : (carea & 1) != 0 ? "all friendly units"
                : (carea & 2) != 0 ? "all enemy units" : "";
            if (Log.Detailed)
                Log.Detail($"{Tag} Group target: ctype {ctype}, carea {carea}, stat {stat}" + (words.Length > 0 ? $": \"{words}\"." : ": no side."));
            if (words.Length > 0)
                SpeechManager.Say(words, interrupt: true, force: true);
        }

        private static void PollTarget(long now)
        {
            // The help banner, or the cursor's process on the party's turn when the game draws no banner (0.0.119: a dead ally).
            bool pick = _sideKnown && !_sideEnemy && Math.Abs(_tarSelAt - _sideAt) >= SideStartTarSelMs;
            long seen = Math.Max(_targetCallAt, pick ? _tarSelAt : long.MinValue / 2);
            // The cursor's process runs on through the party's side, so its window alone never closes between two units' picks: a
            // target said with its banner is forgotten once the banner goes, or the next unit's pick of the same enemy was silent,
            // its banner held back as "already said" (Artemis626, 28 Oct 2026, 21:04:49: Setanta after Okuninushi, both on Troll 1;
            // 0.0.128).
            if (_lastTargetByBanner && now - _targetCallAt > TargetWindowMs)
            {
                _lastTargetForm = int.MinValue;
                _targetFromData = false;
                _lastTargetByBanner = false;
            }
            if (now - seen > TargetWindowMs)
            {
                _lastTargetForm = int.MinValue;
                _targetFromData = false;
                _groupKey = -1;
                return;
            }

            // The game's target data is gone while a battle closes (0.0.123: since 0.0.119 the cursor's window outlived it, and the
            // call threw a NullReferenceException that skipped the rest of the battle update, five times a session).
            nbTarSelProcessData_t t;
            int form;
            try
            {
                t = nbTarSelProcess.GetTarSelProcessData();
                // ctype not 0: every target at once. The game shows no pick for it: its data turns on (stat 1) for about 100 ms
                // before the action (logged 0.0.149, 3 and 4 Nov 2026: Attack All, Mazan); the skill help already says "all foes".
                if (t == null || t.ctype != 0)
                {
                    _targetFromData = false;
                    if (t != null && pick)
                        GroupTarget(t.ctype, t.carea, t.stat, now);   // 0.0.249: the whole-side confirm
                    return;
                }
                _groupKey = -1;
                form = t.nowform;
            }
            catch (Exception)
            {
                _targetFromData = false;
                _tarSelAt = long.MinValue / 2;
                return;
            }
            if (form == _lastTargetForm)
                return;
            _lastTargetForm = form;

            if (!Units.TryGetValue(form, out Unit u))
                ReadUnits(speakChanges: false);
            if (!Units.TryGetValue(form, out u))
            {
                Log.Detail($"{Tag} Target formindex {form}: no unit known, using the banner.");
                _targetFromData = false;
                return;
            }

            // Without a help banner only a dead ally is a pick (the game draws no banner for it, 0.0.119). The cursor's process also
            // runs as each party turn opens and through auto battle, on living units: "Art, HP 435 of 435" and, after a summon,
            // "Succubus, HP 306 of 306" cut the turn line and the enemy list (Artemis626, 28 Oct 2026: 18 times in one session; 0.0.126).
            // A dead enemy is no pick either: the process runs on it as the last enemy falls ("Naga 2, HP 0 of 264" before the
            // results, 28 Oct 2026, 16:28:45 and 16:00:43; 0.0.127).
            if (now - _targetCallAt > TargetWindowMs && (u.Hp > 0 || form >= FirstEnemy))
            {
                _targetFromData = false;
                _lastTargetForm = int.MinValue;   // not said, so not remembered: the next pick of this unit is new (0.0.128)
                return;
            }
            _targetFromData = true;
            _lastTargetByBanner = now - _targetCallAt <= TargetWindowMs;
            string race = _targetName == u.Name && _targetRace.Length > 0 ? _targetRace + " " : "";
            Log.Detail($"{Tag} Target formindex {form} ({u.Name}){(now - _targetCallAt > TargetWindowMs ? ", no help banner: from the cursor's process" : "")}.");
            string points = TargetPoints(u);
            SpeechManager.Say($"{race}{DisplayName(u)}{(points.Length > 0 ? ", " + points : "")}{StatusOf(u)}", interrupt: true, force: true);
        }
    }
}
