using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Il2Cpp;
using Il2Cppfield_H;
using MelonLoader.Utils;
using NocturneAccess.Core;
using NocturneAccess.Input;
using NocturneAccess.Speech;
using NocturneAccess.Systems.Dialogue;
using NocturneAccess.Systems.Menus;
using NocturneAccess.Systems.Navigation;
using UnityEngine;
using UnityInput = UnityEngine.Input;

namespace NocturneAccess.Systems
{
    /// <summary>
    /// The tutorial before the Conception (0.0.234; Artemis626, 4 and 5 Dec 2026; docs/TUTORIAL-PLAN.md sections 8 and 9): optional,
    /// brief and interactive. It teaches the mod's keys and how the game works where that matters to a blind player (fixed-camera
    /// rooms, the overhead map), never how Nocturne is played: no place, person or goal is ever named.
    ///
    /// Where: the prologue's fields, read offline: 11 Yoyogi-koen Station (play starts there), 1 the Tokyo map, 14 the Shinjuku
    /// Medical Center before the Conception. The rooftop's event 618 leads to field 15; any later field ends the tutorial for good.
    ///
    /// How: offered once the player has control ("F7 starts it"). Steps follow in order, each waiting for its place (a step for
    /// first person waits for a free-camera room, the hospital's steps for the hospital); a step the player has already done is
    /// done. Lessons that react to the game (a fixed-camera room, the map, the first wall thud, door tone, door gone through) are
    /// said once when they happen. Lines wait for the player's control and for the mod's own line about an action; the tutorial
    /// only listens and speaks, it never blocks a key. F7 repeats a step, F7 twice skips it. Progress per player, not per save:
    /// UserData/NocturneAccess/Tutorial.txt. Every line is mod wording, drafts for Artemis626's approval.
    /// </summary>
    internal static class Tutorial
    {
        private const string Tag = "[Tutorial]";
        private const long SettleMs = 2500;          // after a field or area change, before any line
        private const long QuietAfterDialogueMs = 2500;
        private const long QuietAfterLineMs = 900;   // the mod's own line about an action goes first
        private const long IdleHintMs = 60000;
        private const long DoublePressMs = 700;
        private const long TalkAfterWalkMs = 30000, TalkAfterEnterMs = 4000;

        // 0.0.236 (Artemis626's test of 5 Dec 2026, session 09:49): the offer came during the opening train's announcements, before the
        // player could move, and a step was said over the station staff's dialogue box. The game's movement routine is the sign of
        // control (FieldState.ControlMs): no line before the player has had it this long, the offer a little longer.
        private const long ControlSettleMs = 1500;
        private const long OfferControlMs = 3000;
        // No line while the player presses keys, nor right after an event the tutorial heard: the mod's own line about that action
        // (a turn's "North, open ahead.") is queued in the same frame and would cut the step's line (the V step was never heard).
        private const long KeyQuietMs = 1000;
        private const long EventQuietMs = 900;

        // Cut lines (Artemis626: "any interaction through NVDA cut it, even the Windows volume"). NVDA cancels all speech on a key
        // press, and its speech marks did not report back on this machine (NVDA 2026.3.2, tested 5 Dec 2026), so the cut is
        // inferred: a key going down (read from Windows, volume keys included) or a later interrupting line of the mod, while the
        // line is likely still being spoken (an estimate from its length). A cut line resumes from the sentence it was in, once the
        // player is quiet again, while its step has not moved on; at most twice.
        private const long LineStartMs = 400, MsPerChar = 55, KeyGraceMs = 200;
        private const int MaxResumes = 2;

        private enum State { None, Offered, Running, Done }

        private sealed class Step
        {
            public string Id;
            public Func<string> Line;
            public Func<fldGlobalWork_t, bool> Where;
            public Func<string, bool> Counts;
            public int Need = 1;
            public Func<string> After;          // said once the step is done (the way-on step)
            public Action AfterSound;           // played before After
        }

        private sealed class Pending
        {
            public string Text;
            public Action Sound;
            public long SoundMs = -1;           // when the sound was played; the text waits SoundGapMs after it
        }

        /// <summary>The tutorial's last line, kept to resume it if something cut it.</summary>
        private sealed class Line
        {
            public string[] Parts;
            public long[] Ends;                 // estimated end of each part, from the moment the line was queued
            public long Ms;
            public int Interrupts;              // SpeechManager.InterruptCount right after it was queued
            public int Resumes;
            public int CutPart = -1;
            public Func<bool> StillNeeded;
        }

        private const long SoundGapMs = 800;
        private static Line _line;
        private static long _keyMs = long.MinValue / 2, _eventMs = long.MinValue / 2;
        private static readonly bool[] KeyWasDown = new bool[256];

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);
        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        private static readonly List<Step> Steps = new List<Step>();
        private static readonly HashSet<string> Done = new HashSet<string>();
        private static readonly HashSet<string> Said = new HashSet<string>();
        private static readonly Dictionary<string, int> Counts = new Dictionary<string, int>();
        private static readonly Queue<Pending> Queue = new Queue<Pending>();
        private static readonly Queue<string> Events = new Queue<string>();
        private static readonly object Lock = new object();

        private static State _state;
        private static bool _loaded;
        private static int _offersThisSession;
        private static int _field = -1, _area = -1;
        private static long _changedMs;
        private static string _announced = "";
        private static bool _hinted;
        private static long _activityMs;
        private static int _moves = -1;
        private static long _personMs = long.MinValue / 2, _enterMs = long.MinValue / 2;
        private static string _lastPage = "";
        private static long _lastKeyMs = long.MinValue / 2;
        private static bool _closingSaid;

        private static string FilePath => Path.Combine(MelonEnvironment.UserDataDirectory, "NocturneAccess", "Tutorial.txt");

        internal static bool Running => _state == State.Running;

        // ---- The prologue ----

        /// <summary>Fields 11, 1 and 14: before the Conception (event fields 500 and up and battles 200 to 299 are neither).</summary>
        private static bool Prologue(int field) => field == 11 || field == 1 || field == 14;

        /// <summary>A field the player reaches only after the Conception (field 15 first).</summary>
        private static bool AfterConception(int field) => field >= 2 && field < 200 && !Prologue(field);

        // ---- Events from the mod's systems ----

        /// <summary>Hotkeys: an action ran (its binding name).</summary>
        internal static void KeyUsed(string name)
        {
            if (name != "tutorial")
                Event("key:" + name);
        }

        /// <summary>BlobberMode: a turn said the facing.</summary>
        internal static void Turned() => Event("turn");

        /// <summary>AutoWalk.Stop: a walk ended (person: its target was a person, and it arrived or got near).</summary>
        internal static void WalkEnded(bool person, string speech)
        {
            if (person && speech != null && (speech.StartsWith("Arrived", StringComparison.Ordinal) || speech.StartsWith("Near", StringComparison.Ordinal)))
                _personMs = Clock.ElapsedMilliseconds;
            Event("walk");
        }

        /// <summary>CameraCue: the camera the player now has (fixed or free), whether its tone is on or off.</summary>
        internal static void Camera(bool fixedCamera)
        {
            if (fixedCamera)
                Event("camera fixed");
        }

        /// <summary>Earcons: a sound played for something that happened (not a sample).</summary>
        internal static void Heard(string what) => Event("sound:" + what);

        /// <summary>ModSettings: "settings opened", "settings closed".</summary>
        internal static void Event(string e)
        {
            lock (Lock)
                Events.Enqueue(e);
        }

        // ---- Steps (drafts: every line needs Artemis626's approval) ----

        private static string K(string name) => Hotkeys.KeyText(name);

        /// <summary>The closing advice of the tutorial and its summary (1.0.3, Artemis626, 18 Dec 2026): not a lesson on any feature.</summary>
        private static string Tour => $"Not every key and setting is in this tutorial: take a tour of the mod's keys with {K("key help")}, "
            + $"and of its settings with {K("mod settings")}, to find the rest.";

        private static void BuildSteps()
        {
            if (Steps.Count > 0)
                return;
            Steps.Add(new Step
            {
                Id = "view",
                Line = () => (FirstPersonView.On ? "" : "Press V for first person. ")
                    + "Nocturne Access plays best in first person, square by square, like a dungeon crawler: this is blobber mode, on by default. "
                    + "Turn with the left and right arrows, or A and D: each turn says the way you face and what is ahead. Turn twice.",
                Where = gb => !FieldState.WorldMap(gb) && gb.cammode == 0,
                Counts = e => e == "turn",
                Need = 2,
            });
            // Artemis626, 5 Dec 2026: a step for V (the mod starts the game in first person wherever the camera is free; V is the way
            // between the two views, and after V to third person the mod leaves the choice to the player).
            Steps.Add(new Step
            {
                Id = "v",
                Line = () => "V switches between first person and the game's third person. First person with blobber mode is the mod's default, "
                    + "and the mode it was tested in. Third person is left available for players who may prefer it, but there the mod's "
                    + "square-by-square moves along the compass directions do not work. Press V twice: once to try third person, once to come back.",
                Where = gb => !FieldState.WorldMap(gb) && gb.cammode == 0,
                Counts = e => e == "view toggled",
                Need = 2,
            });
            Steps.Add(new Step
            {
                Id = "repeat",
                Line = () => $"{K("repeat")} repeats the last thing the mod said. Try it.",
                Where = gb => true,
                Counts = e => e == "key:repeat",
            });
            Steps.Add(new Step
            {
                Id = "where",
                Line = () => $"{K("where am I")} says where you are, which way you face, and the nearest thing around you.",
                Where = gb => true,
                Counts = e => e == "key:where am I",
            });
            Steps.Add(new Step
            {
                Id = "list",
                Line = () => $"{K("next point of interest")} and {K("previous point of interest")} go through the things around you: doors, people, items. This is the Pages list. Try both.",
                Where = gb => true,
                Counts = e => e == "key:next point of interest" || e == "key:previous point of interest",
                Need = 2,
            });
            Steps.Add(new Step
            {
                Id = "guide",
                Line = () => $"{K("directions to point of interest")} names the point you chose, and tells you how to walk there yourself.",
                Where = gb => true,
                Counts = e => e == "key:directions to point of interest",
            });
            Steps.Add(new Step
            {
                Id = "walk",
                Line = () => $"{K("walk to point of interest")} walks there for you. Any movement key stops the walk.",
                Where = gb => true,
                Counts = e => e == "walk",
            });
            Steps.Add(new Step
            {
                Id = "talk",
                Line = () => $"Choose a person in the Pages list, walk there with {K("walk to point of interest")}, then press Enter to talk. The walk stops at the game's prompt and leaves Enter to you.",
                Where = gb => !FieldState.WorldMap(gb),
                Counts = e => e == "talk",
            });
            Steps.Add(new Step
            {
                Id = "filter",
                Line = () => $"{K("next point of interest filter")} and {K("previous point of interest filter")} filter the Pages list: only doors, only people, and so on.",
                Where = gb => true,
                Counts = e => e == "key:next point of interest filter" || e == "key:previous point of interest filter",
            });
            Steps.Add(new Step
            {
                Id = "status",
                Line = () => $"{K("party status")} says your HP and MP, also outside battle.",
                Where = gb => gb.fieldID == 14,
                Counts = e => e == "key:party status",
            });
            Steps.Add(new Step
            {
                Id = "centre",
                Line = () => $"In first person, {K("centre on the square")} puts you back in the middle of your square, and says what is around you.",
                Where = gb => gb.fieldID == 14 && gb.cammode == 0 && FirstPersonView.On,
                Counts = e => e == "key:centre on the square",
            });
            Steps.Add(new Step
            {
                Id = "wayon",
                Line = () => $"{K("way on")} is the way on: in the hardest dungeons it names the way forward. Press {K("way on")} now.",
                Where = gb => gb.fieldID == 14,
                Counts = e => e == "key:way on",
                AfterSound = () => Earcons.Sample(Earcons.WayOn),
                After = () => "That was the way-on sound: it plays when an area has a way on. Here there is none. The way on is optional, "
                    + "and nearly every area that has one comes from about halfway through the game: the first half hardly needs it. "
                    + "If you would rather do without it, switch it off in the settings, Navigation, Way on.",
            });
            Steps.Add(new Step
            {
                Id = "settings",
                Line = () => $"{K("mod settings")} opens the mod's settings. Its Sound library plays every sound the mod makes, with its meaning, "
                    + $"and its Tutorial category switches this tutorial off or restarts it. Open the settings now, then close them with {K("mod settings")}.",
                Where = gb => gb.fieldID == 14,
                Counts = e => e == "settings closed",
            });
            Steps.Add(new Step
            {
                Id = "help",
                Line = () => $"Last one: {K("key help")} says the keys of the screen you are on, in menus and battles too. Try it.",
                Where = gb => gb.fieldID == 14,
                Counts = e => e == "key:key help",
            });
        }

        // ---- Reacting lessons ----

        private static string Reaction(string e, fldGlobalWork_t gb)
        {
            switch (e)
            {
                case "camera fixed":
                    return Once("camera", "This room has a fixed camera: the game holds the view, unlike first and third person. "
                        + $"The keys move by the screen, up is away from the camera, and {K("directions to point of interest")} gives up, down, left and right. "
                        + "A swish and a low note mark the way into such a room, a higher note the way back.");
                case "sound:thud":
                    return Once("thud", "That thud was a wall: you walked into it.");
                case "sound:door tone":
                    return Once("door", "That knock means a door can be gone through from where you stand.");
            }
            return null;
        }

        private static string Once(string id, string text)
        {
            if (!Said.Add(id))
                return null;
            Save();
            return text;
        }

        // ---- Each frame ----

        internal static void Tick()
        {
            using var voice = SpeechManager.ModKeyScope();   // 0.0.248: the tutorial teaches the mod; it speaks with "Speak only mod keys" on
            Load();
            BuildSteps();
            fldGlobalWork_t gb = fldGlobal.fldGb;
            long now = Clock.ElapsedMilliseconds;
            List<string> events;
            lock (Lock)
            {
                events = Events.ToList();
                Events.Clear();
            }
            if (TickSummary(now))
                return;
            if (gb == null)
                return;

            int field = gb.fieldID, area = gb.areaID;
            if (field != _field || area != _area)
            {
                bool sameField = field == _field;
                if (_state == State.Running && sameField && (field == 11 || field == 14) && FieldState.IsExploring && _area >= 0)
                    Queue.Enqueue(new Pending { Text = Once("explored", "Doors you have been through are now called explored in the Pages list.") });
                _field = field;
                _area = area;
                _changedMs = now;
            }

            if (AfterConception(field) && FieldState.IsExploring)
            {
                Leave();
                return;
            }
            if (!Prologue(field))
                return;

            if (FieldState.IsExploring && UnityInput.GetKeyDown(KeyCode.Return))
                _enterMs = now;
            string page = DialogueReader.LastUtterance;
            if (page != _lastPage)
            {
                _lastPage = page;
                if (page.Length > 0 && (now - _personMs < TalkAfterWalkMs || now - _enterMs < TalkAfterEnterMs))
                    events.Add("talk");
            }
            int moves = FieldState.MoveCount;
            if (moves != _moves)
            {
                _moves = moves;
                _activityMs = now;
            }

            if (_state != State.Done || _line != null)
                WatchKeys(now);

            if (_state != State.Running)
            {
                Offer(gb, now);
                return;
            }

            foreach (string e in events)
            {
                _activityMs = now;
                _eventMs = now;
                string reaction = Reaction(e, gb);
                if (reaction != null)
                    Queue.Enqueue(new Pending { Text = reaction });
                foreach (Step s in Steps)
                {
                    if (Done.Contains(s.Id) || !s.Counts(e))
                        continue;
                    Counts.TryGetValue(s.Id, out int n);
                    Counts[s.Id] = ++n;
                    if (n >= s.Need)
                        Finish(s, early: s.Id != _announced);
                }
            }
            if (FieldState.WorldMap(gb))
            {
                string map = Once("map", "This is the overworld map, seen from above. The arrow keys move north, south, east and west, "
                    + "and the Pages list holds the entrances.");
                if (map != null)
                    Queue.Enqueue(new Pending { Text = map });
            }

            if (!Ready(now))
                return;
            if (Resume())
                return;
            if (Deliver(now))
                return;

            Step current = Current(gb);
            if (current == null)
            {
                if (Steps.All(s => Done.Contains(s.Id)))
                {
                    _state = State.Done;
                    Save();
                    Log.Info($"{Tag} Every step done.");
                    // 1.0.3 (Artemis626, 18 Dec 2026): a tour of the keys and settings for what the tutorial does not cover.
                    SpeechManager.Say("That's the end of the tutorial. " + Tour + " Enjoy the game.");
                }
                else
                {
                    // 0.0.238 (Artemis626, 5 Dec 2026): after the filters the station's steps are over and the rest wait for a later
                    // place; the tutorial fell silent and left the player guessing what it wanted. Said once per run, naming no place or goal.
                    string pause = Once("pause", "That's all the tutorial has for this place. Play on: the next steps come by themselves "
                        + $"later in the opening. {K("tutorial")} tells you whether one is waiting.");
                    if (pause != null)
                    {
                        Log.Info($"{Tag} Paused: the next steps are in a later place.");
                        SayLine(pause, interrupt: false, () => _state == State.Running);
                    }
                }
                return;
            }
            if (current.Id != _announced)
            {
                _announced = current.Id;
                _hinted = false;
                _activityMs = now;
                Log.Info($"{Tag} Step {current.Id}.");
                SayStep(current, interrupt: false);
                return;
            }
            if (!_hinted && now - _activityMs > IdleHintMs)
            {
                _hinted = true;
                Log.Info($"{Tag} Step {current.Id}: idle, said again.");
                SayStep(current, interrupt: false);
            }
        }

        private static Step Current(fldGlobalWork_t gb)
        {
            foreach (Step s in Steps)
            {
                if (Done.Contains(s.Id))
                    continue;
                if (s.Where(gb))
                    return s;
            }
            return null;
        }

        private static void Finish(Step s, bool early)
        {
            if (!Done.Add(s.Id))
                return;
            Log.Info($"{Tag} Step {s.Id} done{(early ? " (before it was asked)" : "")}.");
            if (s.After != null)
                Queue.Enqueue(new Pending { Text = s.After(), Sound = s.AfterSound });
            Save();
        }

        /// <summary>The player has control, no scene or prompt is due, and the mod's own line about the last action has gone first.</summary>
        private static bool Ready(long now)
            => FieldState.IsExploring && FieldState.ControlMs >= ControlSettleMs && now - _changedMs >= SettleMs
               && now - _keyMs >= KeyQuietMs && now - _eventMs >= EventQuietMs
               && !DialogueReader.PageDue && !DialogueReader.SpokeWithin(QuietAfterDialogueMs) && !AnnouncementReader.AnyDue
               && !ModSettings.IsOpen && !AutoWalk.Active && SpeechManager.MsSinceLastLine >= QuietAfterLineMs;

        /// <summary>A waiting reaction or follow-up: true while one is being given (a sound, then its line).</summary>
        private static bool Deliver(long now)
        {
            while (Queue.Count > 0 && Queue.Peek().Text == null)
                Queue.Dequeue();
            if (Queue.Count == 0)
                return false;
            Pending p = Queue.Peek();
            if (p.Sound != null && p.SoundMs < 0)
            {
                p.SoundMs = now;
                p.Sound();
                return true;
            }
            if (p.SoundMs >= 0 && now - p.SoundMs < SoundGapMs)
                return true;
            Queue.Dequeue();
            Log.Info($"{Tag} Said: {p.Text}");
            SayLine(p.Text, interrupt: false, () => true);
            return true;
        }

        // ---- The spoken summary, outside the opening ----

        /// <summary>The player is in the opening (fields 11, 1, 14): the interactive tutorial's places.</summary>
        internal static bool InOpening
        {
            get
            {
                fldGlobalWork_t gb = fldGlobal.fldGb;
                return gb != null && Prologue(gb.fieldID);
            }
        }

        // 0.0.239 (Artemis626, 5 Dec 2026): outside the opening, restarting gave a tutorial that could never run (its places cannot be
        // reached again but in a new game). There it is a non-interactive summary instead, the steps rewritten as explanations, said
        // section by section. Any key cuts a section (NVDA stops speech on a key): it pauses, and F7 continues from that section.
        private static List<string> SummarySections() => new List<string>
        {
            "Nocturne Access tutorial, summary version. This is the incomplete version: it only explains. The full, interactive tutorial "
                + "runs in the opening of a new game. " + K("tutorial") + " pauses and resumes this summary. The mod's keys are named as "
                + "you have set them; the game's own keys by their defaults.",
            "Nocturne Access plays best in first person, square by square, like a dungeon crawler: this is blobber mode, on by default. "
                + "Turn with the left and right arrows, or A and D: each turn says the way you face and what is ahead. "
                + "V switches between first person and the game's third person; in third person the mod's square-by-square moves "
                + "along the compass directions do not work.",
            $"{K("repeat")} repeats the last thing the mod said. {K("where am I")} says where you are, which way you face, "
                + "and the nearest thing around you.",
            $"{K("next point of interest")} and {K("previous point of interest")} go through the things around you: doors, people, items. "
                + $"This is the Pages list. {K("next point of interest filter")} and {K("previous point of interest filter")} filter it: "
                + "only doors, only people, and so on.",
            $"{K("directions to point of interest")} names the point you chose, and tells you how to walk there yourself. "
                + $"{K("walk to point of interest")} walks there for you; any movement key stops the walk. At a person, the walk stops "
                + "at the game's prompt and leaves Enter to you.",
            $"{K("party status")} says your HP and MP, also outside battle. In first person, {K("centre on the square")} puts you back "
                + "in the middle of your square, and says what is around you.",
            $"{K("way on")} is the way on: in the hardest dungeons it names the way forward, and its sound plays when an area has one. "
                + "It is optional, nearly every area that has one comes from about halfway through the game, and it can be switched "
                + "off in the settings, Navigation, Way on.",
            "Some rooms have a fixed camera: the game holds the view, the keys move by the screen, up is away from the camera, and "
                + $"{K("directions to point of interest")} gives up, down, left and right. A swish and a low note mark the way into such "
                + "a room, a higher note the way back. The overworld map is seen from above: the arrow keys move north, south, east "
                + "and west, and the Pages list holds the entrances.",
            "A thud means you walked into a wall. A knock means a door can be gone through from where you stand. Doors you have "
                + "been through are called explored in the Pages list.",
            $"{K("mod settings")} opens the mod's settings. Its Sound library plays every sound the mod makes, with its meaning. "
                + $"{K("key help")} says the keys of the screen you are on, in menus and battles too. " + Tour + " That's the end of the summary.",
        };

        // 0.0.240 (Artemis626, 5 Dec 2026): F7 never starts the summary by accident; it is started from the settings row (which closes
        // the window first), and F7 then pauses and resumes it. Sections are said only in free exploration (the game's movement
        // routine running, no key held, the mod's last line said); a battle, dialogue box, event or scene that cuts a section only
        // holds it: the section is said again once free exploration is back. A key the player presses while exploring pauses it
        // (NVDA stops speech on a key), and F7 resumes.
        private enum SumState { Off, Waiting, Playing, Cut, Paused }

        private const long SummaryKeyQuietMs = 400;
        private const long CutSettleMs = 1000;   // a cut becomes a pause only if the player keeps control this long after it

        private static List<string> _summary;
        private static SumState _sum = SumState.Off;
        private static int _section;
        private static long _cutMs;
        private static bool _cutByGame;

        /// <summary>The settings row: starts the summary from its first section once the player is free to listen.</summary>
        internal static void Summary()
        {
            _summary = SummarySections();
            _section = 0;
            _sum = SumState.Waiting;
            _line = null;
            Log.Info($"{Tag} Summary started from the settings.");
        }

        /// <summary>F7 outside the opening: pauses a playing summary, resumes a paused or held one.</summary>
        private static void SummaryKey()
        {
            switch (_sum)
            {
                case SumState.Playing:
                case SumState.Cut:
                    _sum = SumState.Paused;
                    _line = null;
                    Log.Info($"{Tag} Summary paused by {K("tutorial")} at section {_section + 1}.");
                    SpeechManager.Say("Summary paused.", interrupt: true, force: true);
                    break;
                case SumState.Paused:
                case SumState.Waiting:
                    _sum = SumState.Waiting;
                    Log.Info($"{Tag} Summary resumed at section {_section + 1}.");
                    SpeechManager.Say("Summary resumed.", interrupt: true, force: true);
                    break;
                default:
                    SpeechManager.Say("No tutorial summary is playing. The settings' Tutorial category starts it.", interrupt: true, force: true);
                    break;
            }
        }

        private static bool SummaryReady(long now)
            => FieldState.ControlMs >= ControlSettleMs && now - _keyMs >= SummaryKeyQuietMs && !ModSettings.IsOpen && !AutoWalk.Active
               && !DialogueReader.PageDue && !AnnouncementReader.AnyDue && SpeechManager.MsSinceLastLine >= QuietAfterLineMs;

        /// <summary>Every frame while the summary is on: true while it runs (the opening's tutorial then stays quiet).</summary>
        private static bool TickSummary(long now)
        {
            if (_sum == SumState.Off || _summary == null)
                return false;
            WatchKeys(now);
            switch (_sum)
            {
                case SumState.Waiting:
                    if (SummaryReady(now))
                    {
                        _sum = SumState.Playing;
                        SayLine(_summary[_section], interrupt: false, () => false);
                    }
                    break;
                case SumState.Playing:
                    Line l = _line;
                    if (l == null)
                    {
                        _sum = SumState.Waiting;
                        break;
                    }
                    if (l.CutPart >= 0)
                    {
                        _sum = SumState.Cut;
                        _cutMs = now;
                        _cutByGame = FieldState.ControlMs == 0;
                        break;
                    }
                    if (now - l.Ms >= l.Ends[l.Ends.Length - 1] + 600)
                    {
                        if (++_section >= _summary.Count)
                        {
                            Log.Info($"{Tag} Summary finished.");
                            _sum = SumState.Off;
                            _line = null;
                        }
                        else
                            _sum = SumState.Waiting;
                    }
                    break;
                case SumState.Cut:
                    // The game took control (battle, dialogue, event, scene): hold, the section comes again when exploring.
                    if (_cutByGame || FieldState.ControlMs == 0)
                    {
                        Log.Info($"{Tag} Summary held at section {_section + 1}: the game took control.");
                        _sum = SumState.Waiting;
                        _line = null;
                    }
                    else if (now - _cutMs >= CutSettleMs)
                    {
                        Log.Info($"{Tag} Summary paused by a key at section {_section + 1}.");
                        _sum = SumState.Paused;
                        _line = null;
                    }
                    break;
            }
            return true;
        }

        // ---- Lines that survive a cut ----

        /// <summary>A step's line: resumed after a cut only while that step is still current and nothing counted for it since.</summary>
        private static void SayStep(Step s, bool interrupt)
        {
            Counts.TryGetValue(s.Id, out int at);
            SayLine(s.Line(), interrupt, () =>
            {
                Counts.TryGetValue(s.Id, out int n);
                return _state == State.Running && !Done.Contains(s.Id) && _announced == s.Id && n == at;
            });
        }

        private static void SayLine(string text, bool interrupt, Func<bool> stillNeeded, int resumes = 0)
        {
            string[] parts = System.Text.RegularExpressions.Regex.Split(text.Trim(), @"(?<=[.!?:])\s+");
            var ends = new long[parts.Length];
            long t = LineStartMs;
            for (int i = 0; i < parts.Length; i++)
            {
                t += parts[i].Length * MsPerChar;
                ends[i] = t;
            }
            SpeechManager.Say(text, interrupt, force: true);
            _line = new Line
            {
                Parts = parts,
                Ends = ends,
                Ms = Clock.ElapsedMilliseconds,
                Interrupts = SpeechManager.InterruptCount,
                Resumes = resumes,
                StillNeeded = stillNeeded,
            };
        }

        /// <summary>
        /// Every frame: any key held (the tutorial waits for quiet) and keys going down while the last line is likely still spoken
        /// (a cut). Windows' own key state, so keys the game never sees count too (volume, other windows). Modifiers alone, and
        /// NVDA's own modifier keys (Insert, Caps Lock), cancel no speech and are left out.
        /// </summary>
        private static void WatchKeys(long now)
        {
            bool pressed = false, held = false;
            for (int vk = 0x08; vk <= 0xFE; vk++)
            {
                if ((vk >= 0x10 && vk <= 0x12) || vk == 0x14 || vk == 0x2D || (vk >= 0x5B && vk <= 0x5C) || (vk >= 0xA0 && vk <= 0xA5))
                    continue;
                bool down = (GetAsyncKeyState(vk) & 0x8000) != 0;
                if (down)
                {
                    held = true;
                    if (!KeyWasDown[vk])
                        pressed = true;
                }
                KeyWasDown[vk] = down;
            }
            if (held)
                _keyMs = now;

            Line l = _line;
            if (l == null || l.CutPart >= 0)
                return;
            long t = now - l.Ms;
            if (t >= l.Ends[l.Ends.Length - 1])
                return;   // likely spoken in full
            string by = pressed && t >= KeyGraceMs ? "a key" : SpeechManager.InterruptCount != l.Interrupts ? "another line" : null;
            if (by == null)
                return;
            int part = 0;
            while (part < l.Ends.Length - 1 && t >= l.Ends[part])
                part++;
            l.CutPart = part;
            Log.Info($"{Tag} Line cut by {by} {t} ms in, at part {part + 1} of {l.Parts.Length}.");
        }

        /// <summary>A cut line, said again from the part it was in once the player is quiet; true when it was.</summary>
        private static bool Resume()
        {
            Line l = _line;
            if (l == null || l.CutPart < 0)
                return false;
            if (l.Resumes >= MaxResumes || !l.StillNeeded())
            {
                _line = null;
                return false;
            }
            string rest = string.Join(" ", l.Parts.Skip(l.CutPart));
            Log.Info($"{Tag} Resumed from part {l.CutPart + 1} (resume {l.Resumes + 1}).");
            SayLine(rest, interrupt: false, l.StillNeeded, l.Resumes + 1);
            return true;
        }

        // ---- Offer, start, end ----

        private static void Offer(fldGlobalWork_t gb, long now)
        {
            if (_state == State.Done || !(Config.TutorialOffer?.Value ?? true) || _offersThisSession >= 2)
                return;
            // Once per place: at the first free moment in the session, then once more on reaching another field.
            if (_offersThisSession == 1 && _field == _offerField)
                return;
            if (!Ready(now) || now - _changedMs < SettleMs + 1000 || FieldState.ControlMs < OfferControlMs)
                return;
            _offersThisSession++;
            _offerField = _field;
            if (_state == State.None)
            {
                _state = State.Offered;
                Save();
            }
            Log.Info($"{Tag} Offered in field {gb.fieldID} area {gb.areaID}.");
            SayLine($"Nocturne Access tutorial: it teaches the mod's keys, not the game. Press {K("tutorial")} to start it, or just play on to skip it.",
                interrupt: false, () => _state == State.Offered);
        }

        private static int _offerField = -1;

        private static void Start()
        {
            _state = State.Running;
            _announced = "";
            Save();
            Log.Info($"{Tag} Started.");
            SpeechManager.Say($"Tutorial started. {K("tutorial")} repeats a step; pressed twice, it skips the step. "
                + "The mod's keys are named as you have set them; the game's own keys by their defaults.", interrupt: true, force: true);
        }

        /// <summary>A field after the Conception: the tutorial is over for good, finished or not.</summary>
        private static void Leave()
        {
            // Only a tutorial in progress ends here: a player who never started it (or loads a later save first) is offered it again
            // in the next new game; "Offer the tutorial" off stops that.
            if (_state != State.Running)
                return;
            bool wasRunning = true;
            _state = State.Done;
            Save();
            Log.Info($"{Tag} Ended: the Conception is past ({(wasRunning ? "steps left: " + string.Join(", ", Steps.Where(s => !Done.Contains(s.Id)).Select(s => s.Id)) : "never started")}).");
            if (wasRunning && !_closingSaid)
            {
                _closingSaid = true;
                SpeechManager.Say($"The tutorial has ended. {K("key help")} says the keys of any screen.");
            }
        }

        /// <summary>F7: start when offered, repeat the step, or skip it on a second press.</summary>
        internal static void Key()
        {
            Load();
            BuildSteps();
            fldGlobalWork_t gb = fldGlobal.fldGb;
            long now = Clock.ElapsedMilliseconds;
            bool prologue = gb != null && Prologue(gb.fieldID);
            if (!prologue)
            {
                SummaryKey();   // 0.0.240: outside the opening F7 only pauses and resumes a summary started from the settings
                return;
            }
            if (_state == State.Done)
            {
                SpeechManager.Say("The tutorial is finished. The settings' Tutorial category can restart it.", interrupt: true, force: true);
                return;
            }
            if (_state != State.Running)
            {
                Start();
                return;
            }
            Step current = Current(gb);
            bool twice = now - _lastKeyMs < DoublePressMs;
            _lastKeyMs = now;
            if (current == null)
            {
                SpeechManager.Say("The next step comes in a later place.", interrupt: true, force: true);
                return;
            }
            if (twice && current.Id == _announced)
            {
                _lastKeyMs = long.MinValue / 2;
                Log.Info($"{Tag} Step {current.Id} skipped.");
                Done.Add(current.Id);
                _line = null;
                Save();
                SpeechManager.Say("Step skipped.", interrupt: true, force: true);
                return;
            }
            _announced = current.Id;
            _hinted = false;
            SayStep(current, interrupt: true);
        }

        /// <summary>The settings window: switched off (ends it now) or restarted (offered again in the prologue).</summary>
        internal static void Restart()
        {
            Load();
            _state = State.None;
            Done.Clear();
            Said.Clear();
            Counts.Clear();
            Queue.Clear();
            _announced = "";
            _line = null;
            _offersThisSession = 0;
            _offerField = -1;
            _closingSaid = false;
            Save();
            Log.Info($"{Tag} Restarted.");
        }

        /// <summary>
        /// The difficulty screen opened: a new game starts (0.0.237). A tutorial left unfinished or never started in an earlier game
        /// starts over, so it is offered again (Artemis626's 18:29 session: the file said "Running, 9 steps done" from the morning's
        /// run, the steps left were the hospital's, and the station never offered or said anything). A finished tutorial, or one
        /// switched off in the settings, stays so.
        /// </summary>
        internal static void NewGame()
        {
            Load();
            if (_state == State.Done || _state == State.None)
                return;
            Log.Info($"{Tag} New game: progress ({_state}, {Done.Count} steps done) cleared.");
            Restart();
        }

        internal static void OfferChanged(bool on)
        {
            if (on || _state != State.Running)
                return;
            _state = State.Done;
            Save();
            Log.Info($"{Tag} Switched off in the settings.");
        }

        // ---- Progress file ----

        private static void Load()
        {
            if (_loaded)
                return;
            _loaded = true;
            try
            {
                if (!File.Exists(FilePath))
                    return;
                foreach (string raw in File.ReadAllLines(FilePath))
                {
                    string line = raw.Trim();
                    if (line.StartsWith("state ", StringComparison.Ordinal) && Enum.TryParse(line.Substring(6), out State s))
                        _state = s;
                    else if (line.StartsWith("done ", StringComparison.Ordinal))
                        Done.Add(line.Substring(5));
                    else if (line.StartsWith("said ", StringComparison.Ordinal))
                        Said.Add(line.Substring(5));
                }
                Log.Info($"{Tag} Progress: {_state}, {Done.Count} steps done.");
            }
            catch (Exception ex)
            {
                Log.Warn($"{Tag} Progress not read: {ex.Message}");
            }
        }

        private static void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                var lines = new List<string> { "# Nocturne Access tutorial progress (the settings' Tutorial category restarts it).", "state " + _state };
                lines.AddRange(Done.Select(d => "done " + d));
                lines.AddRange(Said.Select(d => "said " + d));
                // 0.0.247 (release step 2, S2): through a temporary file, so a crash during the write keeps the old progress whole.
                File.WriteAllLines(FilePath + ".tmp", lines);
                File.Move(FilePath + ".tmp", FilePath, overwrite: true);
            }
            catch (Exception ex)
            {
                Log.Warn($"{Tag} Progress not written: {ex.Message}");
            }
        }
    }
}
