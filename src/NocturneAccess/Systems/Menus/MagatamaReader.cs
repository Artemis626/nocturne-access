using System;
using System.Diagnostics;
using HarmonyLib;
using Il2Cpp;
using NocturneAccess.Core;
using NocturneAccess.Speech;

namespace NocturneAccess.Systems.Menus
{
    /// <summary>
    /// "Not collected yet." on a Magatama row the player does not have (1.0.3; players' request, Artemis626 18 Dec 2026: always
    /// on, no setting, and without the Magatama's name).
    ///
    /// Read offline (18 Dec 2026): the Magatama screen shows one name, the Magatama under the cursor, drawn by
    /// `cmpDrawDH.cmpDrawHeartsName(X, Y, Z, Rate, HeartsID)` (readable code). For a Magatama not owned it draws no name, so the
    /// screen's name text is never written and the menu reader (MenuReader spec "Magatama") said nothing there. A postfix
    /// records the id drawn; ownership is the game's own test `cmpInitDH.cmpChkHaveHearts` (readable code; the probe of 1 Dec
    /// 2026 found it right for all 25). Owned rows stay with MenuReader, which says the name and its notes.
    /// </summary>
    internal static class MagatamaReader
    {
        private const string Tag = "[Magatama]";
        internal const string Line = "Not collected yet.";
        private const long OpenMs = 300;   // the name is drawn every frame while the screen is up
        private const int Count = 25;     // the game's Magatama, one per place on the screen

        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        private static long _drawMs = long.MinValue / 2;
        private static int _drawnId = -1;
        private static int _id = -1;
        private static int _frame = -1, _frameId = -1;
        private static bool _severalLogged;
        private static int _errors;

        internal static void Install()
        {
            Patcher.Postfix("Magatama", typeof(cmpDrawDH), nameof(cmpDrawDH.cmpDrawHeartsName),
                new[] { typeof(int), typeof(int), typeof(uint), typeof(int), typeof(sbyte) },
                AccessTools.Method(typeof(MagatamaReader), nameof(AfterDrawName)));
        }

        private static void AfterDrawName(sbyte __4)
        {
            if (__4 <= 0)
                return;
            int frame = UnityEngine.Time.frameCount;
            if (frame == _frame && __4 != _frameId && !_severalLogged)
            {
                // Expected once per frame, for the cursor's Magatama only: log if the game draws more than one.
                _severalLogged = true;
                Log.Detail($"{Tag} Two names drawn in one frame: ids {_frameId} and {__4}; the last is taken.");
            }
            _frame = frame;
            _frameId = __4;
            _drawnId = __4;
            _drawMs = Clock.ElapsedMilliseconds;
        }

        /// <summary>
        /// The cursor's place on the screen, "7 of 25" (1.0.3, Artemis626 18 Dec 2026: collected or not, it helps to move through the
        /// list). `cmpDrawDH.GBWK.SelectPos` (0-based), which `cmpDrawDH.cmpDrawHeartsRoot` passes to
        /// `cmpInitDH.cmpGetHeartsFromPos` to get the Magatama it names (read offline, 18 Dec 2026). Null when unknown.
        /// </summary>
        internal static (int, int)? Position()
        {
            try
            {
                var w = cmpDrawDH.GBWK;
                if (w == null)
                    return null;
                int pos = w.SelectPos;
                return pos >= 0 && pos < Count ? (pos + 1, Count) : ((int, int)?)null;
            }
            catch
            {
                return null;
            }
        }

        internal static void Tick()
        {
            try
            {
                if (Clock.ElapsedMilliseconds - _drawMs > OpenMs)
                {
                    _id = -1;   // the screen closed: the next opening starts fresh
                    return;
                }
                int id = _drawnId;
                if (id == _id)
                    return;
                _id = id;
                bool owned = cmpInitDH.cmpChkHaveHearts((sbyte)id) != 0;
                Log.Detail($"{Tag} Cursor on Magatama {id} (place {Position()?.Item1.ToString() ?? "?"}), {(owned ? "owned" : "not collected")}.");
                if (owned)
                    return;
                MenuReader.ForgetCurrent("Magatama");   // the Magatama said before this row is said again when the cursor returns
                var place = Position();
                string text = place.HasValue ? $"Not collected yet, {place.Value.Item1} of {place.Value.Item2}." : Line;
                SpeechManager.Say(text, interrupt: true);
                RepeatBuffer.Record(text);
            }
            catch (Exception ex)
            {
                if (++_errors <= 3)
                    Log.Error($"{Tag} {ex.Message}");
            }
        }
    }
}
