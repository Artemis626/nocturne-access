using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Il2Cpp;
using NocturneAccess.Core;
using NocturneAccess.Speech;
using UnityEngine;

namespace NocturneAccess.Systems.Menus
{
    /// <summary>
    /// The difficulty choice of a new game (0.0.234; Artemis626, 5 Dec 2026: the screen was silent). The game draws the levels
    /// (MERCIFUL, NORMAL, HARD) as images and the cursor as an animated object, so no reader saw it; its description line is text:
    /// Canvas_UI/titleUI(Clone)/titlemode/titlemode_note (Text_modenote01TM..), rewritten for the highlighted level (class index,
    /// 29 Sep 2026). The screen is the game's ModeSelect (its cursor ModeSelect.modeCursurCnt, read offline in mselCheckPadInput).
    ///
    /// Reading: while titlemode/titlemodeselect is shown, the note's text and the cursor are polled; on a change the level is named
    /// by the description the game shows for it, matched to its localization lines (ETC_EN TSELHELP_L0000 the standard level =
    /// NORMAL L0020, L0001 = HARD L0021, L0009 a very forgiving level = MERCIFUL L0019; checked in game data 5 Dec 2026), then the
    /// description is said. On opening the line starts "Choose a difficulty." (Artemis626's words, 5 Dec 2026: the level alone gave
    /// no context; the game's heading CONFIG_L0013 was planned there but never resolved in game).
    /// Cursor and note values are logged, so the first run in game confirms the mapping.
    /// </summary>
    internal static class DifficultyReader
    {
        private const string Tag = "[Difficulty]";
        private const string Select = "Canvas_UI/titleUI(Clone)/titlemode/titlemodeselect";
        private const string Note = "Canvas_UI/titleUI(Clone)/titlemode/titlemode_note";
        private const long PollMs = 100;

        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        private static long _nextPoll;
        private static bool _shown;
        private static bool _headingDue;
        private static string _note = "";
        private static int _cursor = int.MinValue;
        private static bool _failed;
        private static List<(string Help, string Name)> _levels;

        internal static void Tick()
        {
            if (_failed)
                return;
            long now = Clock.ElapsedMilliseconds;
            if (now < _nextPoll)
                return;
            _nextPoll = now + PollMs;
            try
            {
                Poll();
            }
            catch (Exception ex)
            {
                _failed = true;
                Log.Error($"{Tag} Reader stopped: {ex}");
            }
        }

        private static void Poll()
        {
            GameObject select = GameObject.Find(Select);
            if (!UiUtil.IsVisible(select))
            {
                _nextPoll += 150;   // not on screen: a slower poll
                if (_shown)
                    Log.Detail($"{Tag} Closed.");
                _shown = false;
                _note = "";
                _cursor = int.MinValue;
                return;
            }
            string note = NoteText();
            int cursor = ModeSelect.modeCursurCnt;
            if (!_shown)
            {
                // 0.0.237: kept until said. The screen shows before its note is written (Artemis626, 18:32 session: the opening
                // was used up on an empty note and "Choose a difficulty." never came).
                _headingDue = true;
                Tutorial.NewGame();
            }
            _shown = true;
            bool opening = _headingDue;
            if (note.Length == 0 || (note == _note && cursor == _cursor))
                return;
            bool noteChanged = note != _note;
            _note = note;
            _cursor = cursor;
            if (!noteChanged && !opening)
                return;   // the cursor moved but the note is not rewritten yet: wait for it

            string name = NameFor(note);
            Log.Detail($"{Tag} Cursor {cursor}, level \"{name}\", note \"{note}\".");
            string line = (name.Length > 0 ? name + ". " : "") + note;
            if (opening)
                line = "Choose a difficulty. " + line;   // Artemis626, 5 Dec 2026: context before the level, once per opening
            _headingDue = false;
            SpeechManager.Say(line, interrupt: true, force: true);
            RepeatBuffer.Record(line);
        }

        /// <summary>Every text line of the note, in order (the description can take several components).</summary>
        private static string NoteText()
        {
            GameObject note = GameObject.Find(Note);
            if (note == null)
                return "";
            var lines = new List<string>();
            foreach (var t in note.GetComponentsInChildren<Il2CppTMPro.TMP_Text>())
            {
                string s = TextUtil.Clean(t.text);
                if (s.Length > 0 && t.gameObject.activeInHierarchy)
                    lines.Add(s);
            }
            return string.Join(" ", lines).Trim();
        }

        /// <summary>The level whose description starts the note: the game's own names and help lines.</summary>
        private static string NameFor(string note)
        {
            if (_levels == null)
            {
                _levels = new List<(string, string)>();
                foreach (var (help, name) in new[] { ("TSELHELP_L0000", "TSELHELP_L0020"), ("TSELHELP_L0001", "TSELHELP_L0021"), ("TSELHELP_L0009", "TSELHELP_L0019") })
                {
                    string h = TextUtil.Clean(Localized(help)), n = TextUtil.Clean(Localized(name));
                    if (h.Length > 0 && n.Length > 0)
                        _levels.Add((h, n));
                }
                Log.Detail($"{Tag} Levels: {string.Join("; ", _levels.ConvertAll(l => $"{l.Item2} = \"{l.Item1}\""))}.");
            }
            foreach (var (help, name) in _levels)
            {
                // The note shows the first line of the help text, or all of it: compare the shorter start.
                int n = Math.Min(Math.Min(help.Length, note.Length), 24);
                if (n > 8 && string.Compare(help, 0, note, 0, n, StringComparison.OrdinalIgnoreCase) == 0)
                    return name;
            }
            return "";
        }

        private static string Localized(string id)
        {
            try
            {
                return Localize.GetLocalizeText($"<{id}>") ?? "";
            }
            catch (Exception ex)
            {
                Log.Warn($"{Tag} {id} not read: {ex.Message}");
                return "";
            }
        }
    }
}
