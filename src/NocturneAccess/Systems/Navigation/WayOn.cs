using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Il2Cpp;
using Il2Cppfield_H;
using Il2Cppnewdata_H;
using NocturneAccess.Core;
using NocturneAccess.Speech;

namespace NocturneAccess.Systems.Navigation
{
    /// <summary>
    /// Shift+End, the way on (0.0.118; Artemis626, 26 Oct 2026: the Labyrinth of Amala is near unsolvable without a sighted
    /// player's map, so its route comes from walkthroughs, as the Obelisk's puzzles did). Says "Way on." and selects the
    /// area's onward point, then speaks End's line for it (name and directions); Home then walks there. The Pages list stays
    /// as it was: only the point chosen is kept listed (across rooms, like a landmark) until the player leaves the area.
    ///
    /// The data is Data/WayOn.txt (embedded): per field and area, the onward volumes in order of preference, derived from
    /// walkthroughs and matched to the game's own names and door table.
    /// </summary>
    internal static class WayOn
    {
        private const string Tag = "[Nav:WayOn]";
        private const string Words = "Way on.";

        private static Dictionary<(int Field, int Area), List<string>> _table;
        private static int _markField = int.MinValue, _markArea = int.MinValue;
        private static readonly HashSet<string> Marked = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Whether this volume is the way on just chosen here (PointsOfInterest: listed across rooms, like a landmark).</summary>
        internal static bool IsMarked(int field, int area, string name)
            => field == _markField && area == _markArea && Marked.Contains(name);

        // ---- The tone (0.0.122; Artemis626, 27 Oct 2026) ----
        // Once per area with a way on: when the player first has control there after a save is loaded (the title screen and a
        // load forget what was heard: ExploredDoors.ClearAll), and on first entering each such area.
        private static readonly HashSet<(int, int)> Heard = new HashSet<(int, int)>();
        private static int _toneField = int.MinValue, _toneArea = int.MinValue;
        private static bool _tonePending;

        /// <summary>A save loaded or the title screen: every area's tone is played again on reaching it.</summary>
        internal static void ForgetHeard()
        {
            Heard.Clear();
            _toneField = _toneArea = int.MinValue;
        }

        // ---- Choosing again after the way on's own door (0.0.180) ----
        // Artemis626, 21 Nov 2026 (14:16:50): the Fifth Kalpa's area 18 is a chain of same-area doors. Its way-on door 01d_09 put
        // the player beside the exit 01d_10 (first in the area's list), but the selected point stayed 01d_09, now behind them, and End said
        // "Explored door, no unexplored doors behind it. Beyond doors, no known way yet". When the game moves the player through the
        // chosen way-on door inside the area, the way on chooses again, silently, once the player has control: End and Home
        // then go to the next way-on point.
        private const long RechooseDelayMs = 600;
        private static readonly System.Diagnostics.Stopwatch Clock = System.Diagnostics.Stopwatch.StartNew();
        private static long _rechooseAt = -1;

        /// <summary>ExploredDoors: the game moved the player through 'name' without leaving the area.</summary>
        internal static void TakenInArea(int field, int area, string name)
        {
            if (!IsMarked(field, area, name))
                return;
            _rechooseAt = Clock.ElapsedMilliseconds + RechooseDelayMs;
            Log.Detail($"{Tag} Field {field} area {area}: the way-on door {name} taken inside the area; choosing again.");
        }

        /// <summary>The way on is on (0.0.198, Artemis626: some players dislike this kind of guidance; config WayOnEnabled, settings window).</summary>
        internal static bool Enabled => Config.WayOnEnabled?.Value ?? true;

        /// <summary>Turned off: the chosen point is no longer kept in the Pages list, and nothing is chosen again.</summary>
        internal static void Forget()
        {
            _markField = int.MinValue;
            _markArea = int.MinValue;
            _rechooseAt = -1;
            Log.Detail($"{Tag} Turned off: the chosen way on is forgotten.");
        }

        internal static void Tick()
        {
            fldGlobalWork_t gb = fldGlobal.fldGb;
            if (gb == null || !Enabled)
                return;
            if (_rechooseAt >= 0 && Clock.ElapsedMilliseconds >= _rechooseAt && FieldState.IsExploring && !AutoWalk.Active)
            {
                _rechooseAt = -1;
                if (gb.fieldID == _markField && gb.areaID == _markArea)
                    Choose(gb, speak: false);
            }
            if (gb.fieldID != _toneField || gb.areaID != _toneArea)
            {
                _toneField = gb.fieldID;
                _toneArea = gb.areaID;
                _tonePending = true;
            }
            if (!_tonePending || !FieldState.IsExploring)
                return;
            _tonePending = false;
            Load();
            if (!Known(gb.fieldID, gb.areaID, out _) || !Heard.Add((gb.fieldID, gb.areaID)))
                return;
            Log.Detail($"{Tag} Field {gb.fieldID} area {gb.areaID} has a way on: tone{((Config.WayOnSound?.Value ?? true) ? "" : " (off in the config)")}.");
            if (Config.WayOnSound?.Value ?? true)
                Earcons.WayOn();
        }

        /// <summary>The story events crossed on every walk of a route through door pairs, warps or ladders; a walk with no route counts one.</summary>
        private static int LegCrossings(fldGlobalWork_t gb, Poi q)
        {
            float sx = gb.playerX, sy = gb.playerY, sz = gb.playerZ;
            int total = 0;
            foreach (Warp leg in q.Legs)
            {
                int c = WalkGrid.StoryCrossings(sx, sy, sz, leg.Zone.X, leg.FloorY, leg.Zone.Z);
                total += (c < 0 ? 1 : c) + WarpMap.LandingCost(leg, q);
                if (!leg.HasDest)
                    return total;
                sx = leg.DestX;
                sy = leg.DestY;
                sz = leg.DestZ;
            }
            int last = WalkGrid.StoryCrossings(sx, sy, sz, q.X, q.FloorY, q.Z);
            return total + (last < 0 ? 1 : last);
        }

        /// <summary>q is a warp of this area whose landing is known and walkable from the player crossing no story event (0.0.159: a landing behind a shadow line is not "walkable already").</summary>
        private static bool LandsWithinReach(fldGlobalWork_t gb, Poi q)
        {
            Warp w = WarpMap.At(gb, q.Index);
            if (w == null || !w.HasDest || w.Ladder)
                return false;
            // A landing inside a story volume is never "walkable already": the walk test does not count the volume it ends in, and area
            // 15's 01d_07 (its landing inside the shadow 01eve_04: the alarm on purpose) was left out (14:34:08).
            if (WalkGrid.SoftZoneAt(w.DestX, w.DestZ) >= 0)
                return false;
            // The landing must lie in the player's own part, warps kept out (0.0.225; Artemis626, 3 Dec 2026: the Kagutsuchi Tower warp
            // maze, field 37 area 8, has no walls between its corridors, only warp pads; the walk test went across the pads, so
            // 01d_04, the only way from the landing to 01d_08, was "land where the player can walk already: left out").
            int own = WalkGrid.RegionAt(gb.playerX, gb.playerY, gb.playerZ);
            if (own < 0 || WalkGrid.RegionAt(w.DestX, w.DestY, w.DestZ) != own)
                return false;
            return WalkGrid.StoryCrossings(gb.playerX, gb.playerY, gb.playerZ, w.DestX, w.DestY, w.DestZ) == 0;
        }

        /// <summary>Shift+End.</summary>
        internal static void Speak()
        {
            if (!Enabled)
            {
                SpeechManager.Say($"Way on is off. Turn it on in the mod settings, {Input.Hotkeys.KeyText("mod settings")}, Navigation.", interrupt: true, force: true);
                return;
            }
            fldGlobalWork_t gb = fldGlobal.fldGb;
            if (gb == null || !FieldState.IsExploring)
            {
                SpeechManager.Say($"{Words} Not available here.", interrupt: true);
                return;
            }
            if (FourthKalpaCues.InChallenge(gb.fieldID, gb.areaID))
            {
                // 0.0.168: no way on beyond the Twelve Meters of Eternity, by Artemis626's choice; say why (16 Nov 2026).
                Log.Detail($"{Tag} Field {gb.fieldID} area {gb.areaID}: beyond the Twelve Meters of Eternity, the challenge line.");
                SpeechManager.Say(FourthKalpaCues.ChallengeWords, interrupt: true, force: true);
                return;
            }
            _rechooseAt = -1;
            Choose(gb, speak: true);
        }

        /// <summary>Chooses the way on and selects it for Home and End; says it when 'speak' (Shift+End), else only logs.</summary>
        private static void Choose(fldGlobalWork_t gb, bool speak)
        {
            Load();
            if (!Known(gb.fieldID, gb.areaID, out List<string> names))
            {
                Log.Info($"{Tag} No way on known for field {gb.fieldID} area {gb.areaID}.");
                if (speak)
                    SpeechManager.Say($"{Words} None known for this area.", interrupt: true);
                return;
            }

            // Every candidate counts as a landmark while choosing, so one behind doors of this area is found too.
            _markField = gb.fieldID;
            _markArea = gb.areaID;
            Marked.Clear();
            Marked.UnionWith(names);
            List<Poi> pois = PointsOfInterest.Build(gb);
            List<Poi> candidates = names.Select(n => pois.FirstOrDefault(q => q.Names.Contains(n))).Where(q => q != null).ToList();
            // Equal highest stats: the nearer stat route first (Artemis626: the nearest, or any).
            if (Tied.Count > 1)
                candidates = candidates.Where(q => Tied.Overlaps(q.Names)).OrderBy(q => q.Distance)
                                       .Concat(candidates.Where(q => !Tied.Overlaps(q.Names))).ToList();
            // A point walked to crossing no story event first; then through doors here; then walked to through the fewest story
            // events (in the listed order among equals); then beyond doors (0.0.128: Yoyogi Park's pixies warp the player back, and
            // the flood counts a door behind one as walkable). The story event that is itself the target is not counted (the Amala
            // Network 2's soul room names a soul).
            // 0.0.132: a route through door pairs counts the story events on each of its walks too (Yoyogi Park's column maze, area 16,
            // 29 Oct 2026, 15:15: the north door "via 1 door" was chosen, and the walk to the pair ran into a pixie that sends the
            // player back to area 15, four times running).
            // A warp or same-area door whose landing the player can already walk to leads nowhere new: it is the one just taken, or
            // its far side is this room (0.0.153; Artemis626, 5 Nov 2026, 13:47: the White Temple's beam 01d_22, area 22, put the player
            // on 01pos_51, and the way on named the same beam three times, "No path from here", until the player took a door by hand).
            var spent = candidates.Where(q => q.Reachable && LandsWithinReach(gb, q)).ToList();
            if (spent.Count > 0 && spent.Count < candidates.Count)
            {
                Log.Detail($"{Tag} Field {gb.fieldID} area {gb.areaID}: {string.Join(", ", spent.Select(q => q.ResName))} land where the player can walk already: left out.");
                candidates = candidates.Except(spent).ToList();
            }
            var crossings = new Dictionary<Poi, int>();
            var viaCrossings = new Dictionary<Poi, int>();
            foreach (Poi q in candidates.Where(q => q.Reachable && q.ViaWarps == 0 && q.Route == null))
                crossings[q] = WalkGrid.StoryCrossings(gb.playerX, gb.playerY, gb.playerZ, q.X, q.FloorY, q.Z);
            foreach (Poi q in candidates.Where(q => q.Reachable && q.ViaWarps > 0 && q.Route == null && q.Legs != null))
                viaCrossings[q] = LegCrossings(gb, q);
            int fewest = crossings.Values.Concat(viaCrossings.Values).Where(c => c > 0).DefaultIfEmpty(-1).Min();
            // Walked to or through doors here, crossing no story event: the first in the listed order (0.0.153; a walk used to come
            // before any door route, and the Red Temple's west wing, field 34 area 13, chose 01d_05 back to the entrance over its north
            // door 01d_01 "via 1 door", the listed first: a loop through areas 11, 12 and 13, 5 Nov 2026 14:12).
            Poi pick = candidates.FirstOrDefault(q => (crossings.TryGetValue(q, out int c) && c == 0)    // walked to
                                                      || (q.Reachable && !crossings.ContainsKey(q)
                                                          && (!viaCrossings.TryGetValue(q, out int v) || v == 0))) // through doors here
                       ?? candidates.FirstOrDefault(q => (crossings.TryGetValue(q, out int c) || viaCrossings.TryGetValue(q, out c)) && c == fewest) // through story events
                       ?? candidates.FirstOrDefault(q => q.Reachable)                                      // no route planned
                       ?? candidates.FirstOrDefault(q => q.Listed);                                        // beyond doors
            // A puzzle's tile (0.0.210) is the game's own answer: only a point listed before it and walked to crossing no story
            // event (the puzzle's exit door) comes first; the walk tests do not choose among tiles any more.
            if (_puzzleTile != null)
                pick = candidates.FirstOrDefault(q => !q.Names.Contains(_puzzleTile) && crossings.TryGetValue(q, out int c0) && c0 == 0)
                       ?? candidates.FirstOrDefault(q => q.Names.Contains(_puzzleTile)) ?? pick;
            // The time puzzle's next tile, the nearer of two exits, whatever tiles lie on the way: the same choice as the Pages list.
            if (_timeStep)
                pick = candidates.OrderBy(q => q.Distance).FirstOrDefault() ?? pick;
            Log.Detail($"{Tag} Field {gb.fieldID} area {gb.areaID}: " + string.Join(", ", names.Select(n =>
            {
                Poi q = candidates.FirstOrDefault(c => c.Names.Contains(n));
                string state = q == null ? "not here"
                    : crossings.TryGetValue(q, out int c) ? (c == 0 ? "walked to" : c < 0 ? "walked to, no route" : $"walked to through {c} story event{(c == 1 ? "" : "s")}")
                    : viaCrossings.TryGetValue(q, out int v) ? $"via {q.ViaLegs}{(v > 0 ? $" through {v} story event{(v == 1 ? "" : "s")}" : v < 0 ? ", a walk not planned" : "")}"
                    : q.Reachable ? "via " + (q.Route != null ? "other areas" : q.ViaLegs)
                    : q.BehindBlocks ? "behind switching blocks" : q.Listed ? "beyond doors" : "not reachable";
                return $"{n} {state}";
            })) + $"; chosen {pick?.ResName ?? "none"}.");
            Marked.Clear();
            if (pick == null)
            {
                if (speak)
                    SpeechManager.Say($"{Words} Not found from here.", interrupt: true);
                return;
            }
            Marked.UnionWith(pick.Names);
            PointsOfInterest.Select(gb, pick);
            if (!speak)
                return;
            // A stat route says its stat (mod words Artemis626 kept, 2 Nov 2026): "Way on, Strength."
            string word = pick.Names.Select(n => RouteWord.TryGetValue(n, out string w) ? w : null).FirstOrDefault(w => w != null);
            string lead = word != null ? $"Way on, {word}. " : Words + " ";
            if (pick.Names.Any(Alarming.Contains))
                lead += AlarmWords + " ";
            RouteGuide.SpeakWith(lead);
        }

        private static readonly Dictionary<int, int> Until = new Dictionary<int, int>();
        private static bool _timeStep;       // the candidates are the Obelisk time puzzle's next step (1.0.8)
        private static string _puzzleTile;   // the tile TilePuzzle chose in Known, or null (0.0.210)

        /// <summary>The way-on candidates of (field, area), unless there are none or the field's "until" flag is set.</summary>
        private static bool Known(int field, int area, out List<string> names)
        {
            names = null;
            if (!_table.TryGetValue((field, area), out names))
                return false;
            if (Until.TryGetValue(field, out int flag) && EventBit.evtBitCheck(flag))
            {
                names = null;
                return false;
            }
            // 0.0.210: "@tiles" is the next tile of a switching-wall puzzle, from the game's wall state (TilePuzzle); points
            // listed after it are the way back, kept only when the state has no row (solved, or a dead end).
            _puzzleTile = null;
            // 1.0.8: while one of the Obelisk's time puzzles runs, the way on is its next tile, as the Pages list already is.
            TimePuzzle.Step? step = TimePuzzle.Next(fldGlobal.fldGb);
            _timeStep = step.HasValue;
            if (_timeStep)
            {
                names = step.Value.Volume.Split('|').ToList();
                return true;
            }
            int at = names.IndexOf(TilePuzzle.Token);
            if (at >= 0)
            {
                string tile = TilePuzzle.Next(fldGlobal.fldGb, out string state);
                Log.Detail($"{Tag} Field {field} area {area} puzzle: {state}.");
                names = tile != null ? names.Take(at).Append(tile).ToList() : names.Where((n, i) => i != at).ToList();
                _puzzleTile = tile;
            }
            // 0.0.140: "01d_11+1700" holds only once story flag 1700 is set, "01d_04-1700" only while it is off (the Black Temple:
            // a Jump Off on 2F breaks the 1F floor, flag 1700, and opens the hole down to B1F).
            Alarming.Clear();
            names = names.Select(Gated).Where(n => n != null).ToList();
            names = ByStat(names);
            return names.Count > 0;
        }

        // ---- Stat routes (0.0.141; Artemis626, 2 Nov 2026) ----
        // The Third Kalpa's three wings lead to the same ladder down, each behind doors that test one stat ("Voice of the Door":
        // prm_PLAYER_GET_PARAM, passed when the stat is at least the number). "01eve_01@S15" is a Strength route needing 15
        // (S Strength, M Magic, L Luck: the game's param ids 0, 2, 5). The route of the player's highest stat is kept; first among
        // the routes the player can pass, else among all. Equal highest stats keep both, the nearer chosen (Speak).
        private static readonly (char Tag, int Id, string Word)[] Stats = { ('S', 0, "Strength"), ('M', 2, "Magic"), ('L', 5, "Luck") };
        private static readonly HashSet<string> Tied = new HashSet<string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> RouteWord = new Dictionary<string, string>(StringComparer.Ordinal);

        // ---- Demon test doors (0.0.175; Artemis626, 20 Nov 2026: the Fifth Kalpa's way on) ----
        // The Fifth Kalpa's "Voice of the Door" asks the player to choose a demon (fldCommand_FLD_ANAHORI_INIT / GET, script
        // commands 0x161 / 0x162) and passes when prm_NAKAMA_GET_PARAM (0x171, datCalc.datGetNakamaParam(did, id)) of that demon
        // is at least the number: "01eve_03@dM25" is a door needing a demon with Magic 25 (ids as the Third Kalpa's: S 0, M 2,
        // V 3, A 4, L 5). The door stays in the list either way (on the Fifth Kalpa's main route both are compulsory); the line
        // names the stat and the owned demon with the most of it that passes, or says none does yet.
        private static readonly (char Tag, int Id, string Word)[] DemonStats =
            { ('S', 0, "Strength"), ('M', 2, "Magic"), ('V', 3, "Vitality"), ('A', 4, "Agility"), ('L', 5, "Luck") };
        internal const string NoDemonWords = "no demon of yours passes yet";
        internal const string MitamaWords = "Mitama bonuses not counted";

        private static List<string> ByDemon(List<string> names)
        {
            var result = new List<string>();
            foreach (string n in names)
            {
                int at = n.IndexOf("@d", StringComparison.Ordinal);
                if (at < 0 || at + 3 > n.Length || !int.TryParse(n.Substring(at + 3), out int need))
                {
                    result.Add(n);
                    continue;
                }
                var s = DemonStats.FirstOrDefault(x => x.Tag == n[at + 2]);
                string v = n.Substring(0, at);
                result.Add(v);
                if (s.Word == null)
                    continue;
                (string Name, int Have) best = BestDemon(s.Id);
                bool passes = best.Name != null && best.Have >= need;
                // The numbers too (Artemis626, 20 Nov 2026): "Way on, Magic, no demon of yours passes yet: best Beidou Xingjun,
                // 24 of 25." / "Way on, Agility, Raidou, 25 of 20."
                // When none passes, the door ignores Mitama fusion bonuses, which the Stats screen adds in silently (Artemis626,
                // 20 Nov 2026, Artemis626's choice: Clotho said Magic 26 and failed at 22; 0.0.179).
                RouteWord[v] = passes ? $"{s.Word}, {best.Name}, {best.Have} of {need}"
                    : best.Name != null ? $"{s.Word}, {NoDemonWords}: best {best.Name}, {best.Have} of {need}, {MitamaWords}"
                    : $"{s.Word}, {NoDemonWords}";
                Log.Detail($"{Tag} Demon door {v}: {s.Word} {need}; best owned {best.Name ?? "none"} with {best.Have}{(passes ? "" : ", not passed")}.");
            }
            return result;
        }

        /// <summary>
        /// The demon the door would accept with the most of a stat. Only the units the game's own pick offers count
        /// (fldMain.fldAnahoriSelectInit, read offline 20 Nov 2026: unitwork 0 to 15 whose flag has 0x1 and none of 0x4, 0x10,
        /// 0x800, with HP above 0): Raidou was named for the Agility door and is not in the game's list (Artemis626, 20 Nov 2026,
        /// 0.0.178). datGetNakamaParam reads the base stat only, without the Mitama bonus the Stats screen adds: Clotho shown
        /// with Magic 26 and Matador with Agility 22 after Mitama fusions both failed (21:54, 21:59), as the game reads them.
        /// </summary>
        private static (string Name, int Have) BestDemon(int statId)
        {
            (string, int) best = (null, -1);
            try
            {
                var units = dds3GlobalWork.DDS3_GBWK?.unitwork;
                if (units == null)
                    return best;
                for (int k = 1; k < units.Length && k < 16; k++)
                {
                    datUnitWork_t w = units[k];
                    if (w == null || w.maxhp == 0 || (w.flag & 0x1) == 0 || (w.flag & 0x814) != 0 || w.hp == 0)
                        continue;
                    int have = datCalc.datGetNakamaParam(w.id, statId);
                    if (have <= best.Item2)
                        continue;
                    string name = TextUtil.Clean(datDevilName.Get(w.id) ?? "");
                    if (name.Length > 0)
                        best = (name, have);
                }
            }
            catch (Exception ex)
            {
                Log.Warn($"{Tag} Demon stats: {ex.Message}");
            }
            return best;
        }

        private static List<string> ByStat(List<string> names)
        {
            Tied.Clear();
            RouteWord.Clear();
            names = ByDemon(names);
            var routes = new List<(string Name, int Id, string Word, int Need, int Have)>();
            foreach (string n in names)
            {
                int at = n.IndexOf('@');
                if (at < 0 || at + 2 > n.Length || !int.TryParse(n.Substring(at + 2), out int need))
                    continue;
                var s = Stats.FirstOrDefault(x => x.Tag == n[at + 1]);
                if (s.Word == null)
                    continue;
                routes.Add((n, s.Id, s.Word, need, datCalc.datGetPlayerParam(s.Id)));
            }
            if (routes.Count == 0)
                return names;
            var pool = routes.Where(r => r.Have >= r.Need).ToList();
            if (pool.Count == 0)
                pool = routes;
            int best = pool.Max(r => r.Have);
            var kept = pool.Where(r => r.Have == best).ToList();
            Log.Detail($"{Tag} Stats: " + string.Join(", ", Stats.Select(s => $"{s.Word} {datCalc.datGetPlayerParam(s.Id)}"))
                     + "; routes " + string.Join(", ", routes.Select(r => $"{r.Name} ({r.Word} {r.Need}{(r.Have >= r.Need ? "" : ", not passed")})"))
                     + $"; kept " + string.Join(" and ", kept.Select(r => r.Word).Distinct()) + ".");
            var keep = new List<string>();
            foreach (var r in kept)
            {
                string v = r.Name.Substring(0, r.Name.IndexOf('@'));
                keep.Add(v);
                RouteWord[v] = r.Word;
            }
            // Two routes of one stat keep the listed order (the West wing's Strength 25 door before the Strength 20 one).
            if (kept.Select(r => r.Word).Distinct().Count() > 1)
                Tied.UnionWith(keep);
            // Untagged names stay after the stat route, as fallbacks.
            return keep.Concat(names.Where(n => n.IndexOf('@') < 0)).Distinct().ToList();
        }

        /// <summary>The volume name of a candidate whose flag condition holds now, else null.</summary>
        // 0.0.158: "!01d_07-1703": taking this point sets off the Red Temple's alarm on purpose (its landing lies inside a shadow);
        // the way on says so first (Artemis626, 6 Nov 2026, asked for the warning; the words are the mod's).
        private static readonly HashSet<string> Alarming = new HashSet<string>(StringComparer.Ordinal);
        private const string AlarmWords = "Sets off the alarm on purpose.";

        private static string Gated(string token)
        {
            bool alarming = token.StartsWith("!", StringComparison.Ordinal);
            if (alarming)
                token = token.Substring(1);
            string name = GatedPlain(token);
            if (alarming && name != null)
                Alarming.Add(name);
            return name;
        }

        // 0.0.165: several conditions, all to hold: "01d_16+2003-2004" (the Third Kalpa's second traversal, after flag 2003 and
        // before the Fourth Kalpa's switch sets 2004; Artemis626, 13 Nov 2026).
        // 0.0.197: '>' and '<' test a moving block of this area instead of a story flag: "01eve_06>1>7" holds once the held
        // objects 1 and 7 are at their path end (fldGlobal.fldGbChkGimic(field, area + 1, hojiID) not 0: the game's own gimmick
        // flag, set by OBJ_PATH_MOVE when a ride ends), "01eve_07<7" while 7 is not. The Kagutsuchi Tower's 186F to 188F lifts
        // (field 32 area 16) must be ridden in the guide's order, and each lift is reachable in states that lead nowhere.
        private static readonly char[] Signs = { '+', '-', '>', '<' };

        private static string GatedPlain(string token)
        {
            int at = token.IndexOfAny(Signs);
            if (at < 0)
                return token;
            string name = token.Substring(0, at);
            for (int i = at; i < token.Length;)
            {
                char sign = token[i];
                int j = token.IndexOfAny(Signs, i + 1);
                if (j < 0)
                    j = token.Length;
                if (!int.TryParse(token.Substring(i + 1, j - i - 1), out int id))
                    return token;   // not a condition: a plain name, as before
                bool on = sign == '+' || sign == '-' ? EventBit.evtBitCheck(id) : AtPathEnd(id);
                if ((sign == '+' || sign == '>') != on)
                    return null;
                i = j;
            }
            return name;
        }

        /// <summary>Whether held object (gimmick) 'hoji' of the player's area stands at its path end.</summary>
        private static bool AtPathEnd(int hoji)
        {
            fldGlobalWork_t gb = fldGlobal.fldGb;
            return gb != null && fldGlobal.fldGbChkGimic(gb.fieldID, gb.areaID + 1, hoji) != 0;
        }

        private static void Load()
        {
            if (_table != null)
                return;
            _table = new Dictionary<(int, int), List<string>>();
            try
            {
                using Stream s = typeof(WayOn).Assembly.GetManifestResourceStream("WayOn.txt");
                if (s == null)
                {
                    Log.Warn($"{Tag} The way-on data (WayOn.txt) is not in the mod.");
                    return;
                }
                using var reader = new StreamReader(s);
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    int hash = line.IndexOf('#');
                    string[] parts = (hash >= 0 ? line.Substring(0, hash) : line).Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    // "16 until 74": the field's way on holds only while story flag 74 is off (0.0.133: Yoyogi Park's pixies leave
                    // with Sakahagi's defeat, and Artemis626 wants no way on there afterwards).
                    if (parts.Length == 3 && parts[1] == "until" && int.TryParse(parts[0], out int uf) && int.TryParse(parts[2], out int flag))
                    {
                        Until[uf] = flag;
                        continue;
                    }
                    if (parts.Length < 3 || !int.TryParse(parts[0], out int field) || !int.TryParse(parts[1], out int area))
                        continue;
                    _table[(field, area)] = parts.Skip(2).ToList();
                }
                Log.Detail($"{Tag} Way-on data: {_table.Count} areas in {_table.Keys.Select(k => k.Field).Distinct().Count()} fields.");
            }
            catch (Exception ex)
            {
                Log.Warn($"{Tag} The way-on data could not be read: {ex.Message}");
            }
        }
    }
}
