using System;
using System.Collections.Generic;
using System.Linq;
using Il2Cpp;
using Il2Cppfield_H;
using NocturneAccess.Core;
using NocturneAccess.Speech;
using UnityEngine;
using static NocturneAccess.Systems.Navigation.Angles;

namespace NocturneAccess.Systems.Navigation
{
    /// <summary>
    /// Spoken directions to the selected point of interest, on demand (End). The route is AutoWalk's (WalkGrid.Plan from
    /// the player's current position, 4 directions in first person, 8 in fixed-camera rooms), planned at each press; the
    /// player walks with the game's own keys and the mod never presses anything.
    /// - First person: relative to the facing: "Ahead, 12 metres, then right." / "Turn left, 5 metres." / "Turn round".
    /// - Third person (fixed camera): the key direction on screen, from the camera yaw as AutoWalk.Press chooses its pads:
    ///   "Up, 5 metres, then left."
    /// - In reach: "In reach." when facing the target, else the turn to face it.
    /// - World map (0.0.41): compass words, which are also the arrow keys there (Up = north): "South-west, 12 metres, then
    ///   south."; short sidesteps between runs of one direction are folded in; "In reach." needs no facing.
    /// 0.0.25 spoke every change while walking; Artemis626 (20:37 session): too much audio clutter, the wall and corridor
    /// cues must come first, so directions are spoken only when End is pressed.
    /// </summary>
    internal static class RouteGuide
    {
        private const float MinRun = 60f;            // shorter first runs (a half-cell jog onto the grid) are not spoken
        private const float FacingTolerance = 50f;
        private static readonly string[] Keys = { "up", "up-right", "right", "down-right", "down", "down-left", "left", "up-left" };
        private const float JogLength = 90f;         // world map: a shorter run between two runs of one direction is folded into them

        /// <summary>End (OnUpdate).</summary>
        internal static void Speak() => SpeakWith("");

        /// <summary>End's line after a lead-in: Shift+End says "Way on. " first (WayOn, 0.0.118), so a mispress is heard at once.</summary>
        internal static void SpeakWith(string lead)
        {
            fldGlobalWork_t gb = fldGlobal.fldGb;
            if (gb == null || !FieldState.IsExploring)
            {
                SpeechManager.Say("Directions are not available here.", interrupt: true);
                return;
            }
            Poi target = PointsOfInterest.Current(gb);
            if (target == null)
            {
                SpeechManager.Say($"Select a point of interest first, with {Input.Hotkeys.KeyText("next point of interest")}.", interrupt: true);
                return;
            }
            string text = Directions(gb, target);
            // The target named first, always (0.0.117; Artemis626, 26 Oct 2026: End confirms the selection, so Insert went):
            // "Door. Ahead, 12 metres." / "Explored door to area 12, passage. Ahead, ..." (before, only points with details).
            text = $"{lead}{TextUtil.Capitalize(target.InSentence)}. {text}";
            Log.Detail($"[Nav:Guide] To {target.Label} {target.ResName} (gEvnRng {target.Index}) from {FieldData.F(gb.playerX)} {FieldData.F(gb.playerZ)}: {text}");
            SpeechManager.Say(text, interrupt: true);
        }

        private static string Directions(fldGlobalWork_t gb, Poi target)
        {
            // The world map: directions fixed to the world (Up = north, fldPlayerCalc_Wm2), no facing for its prompts, and the
            // first-person state the mod keeps from dungeons does not apply.
            bool world = FieldState.WorldMap(gb);
            bool firstPerson = !world && gb.cammode == 0 && FirstPersonView.On;
            float x = gb.playerX, z = gb.playerZ, yaw = CameraYaw();
            float flat = (float)Math.Sqrt((target.X - x) * (target.X - x) + (target.Z - z) * (target.Z - z));
            float toTarget = Bearing(x, z, target.X, target.Z);

            // People and boxes: in reach once the game's prompt is up (as AutoWalk, 0.0.44); hit but no prompt: directions.
            bool? prompt = target.IsDoorLike ? null : Menus.AnnouncementReader.InteractionPromptVisible;
            bool inReach = AutoWalk.InReach(target, flat);
            if (prompt.HasValue)
            {
                if (inReach && prompt.Value)
                    return "In reach.";
                inReach = false;
            }
            if (world && inReach)
                return "In reach.";
            if (inReach && AutoWalk.Lateral(target, x, z) <= 45f)
            {
                float face = AutoWalk.FaceBearing(target, x, z);
                if (Math.Abs(Diff(180 - gb.PlayerKakudo, face)) <= FacingTolerance)
                    return "In reach.";
                string turn = firstPerson ? Relative(gb, Square(face)) : Key(face, yaw);
                return $"In reach. {TextUtil.Capitalize(turn)} to face it.";
            }

            if (!WalkGrid.Ensure(gb.fieldID, gb.areaID, gb.playerX, gb.playerY, gb.playerZ))
                return "No path.";
            List<PathRun> runs = AutoWalk.Route(gb, target, firstPerson, out float gx, out float gz, out string aim);
            if (runs == null && target.BehindBlocks)
                return $"Behind switching blocks, no path yet: {PointsOfInterest.Describe(gb.playerX, gb.playerY, gb.playerZ, target)}, in a straight line.";
            if (runs == null && target.Beyond)
                return $"No known way there yet: {PointsOfInterest.Describe(gb.playerX, gb.playerY, gb.playerZ, target)}, in a straight line.";
            if (runs == null && target.Route != null)
            {
                // Through other areas (0.0.56): the way to the first door. "Via 1 other area. First Door, passage: ahead, 12 metres."
                Poi door = PointsOfInterest.Build(gb).FirstOrDefault(q => q.Index == target.Route.FirstIndex && q.Reachable && q.Route == null);
                if (door == null)
                    return "No path from here.";
                return $"Via {target.Route.Phrase}. First {door.Spoken}: {Directions(gb, door)}";
            }
            if (runs == null)
            {
                // Only through warps (0.0.52), ladders or same-area doors (0.0.55): the way to the first one.
                // "Via 2 ladders. First a ladder: ahead, 12 metres."
                List<Warp> warps = WarpMap.RouteTo(gb, target);
                Poi warp = warps == null || warps.Count == 0 ? null : PointsOfInterest.Build(gb).FirstOrDefault(q => q.Index == warps[0].Index && q.Reachable);
                if (warp == null || warp.Index == target.Index)
                    return "No path from here.";
                string toWarp = Directions(gb, warp);
                return $"Via {WarpMap.Phrase(warps)}. First a {warps[0].Word}: {toWarp}";
            }

            // Remaining length of each run from the player; drop tiny leading runs.
            var legs = new List<(float bearing, float length)>();
            for (int i = 0; i < runs.Count; i++)
            {
                PathRun r = runs[i];
                float length = r.Length;
                if (i == 0)
                {
                    double a = r.Dir * Math.PI / 4;
                    float along = (x - r.Ax) * (float)Math.Sin(a) + (z - r.Az) * (float)Math.Cos(a);
                    length = Math.Max(0f, length - along);
                }
                if (legs.Count == 0 && length < MinRun && i + 1 < runs.Count)
                    continue;
                legs.Add((r.Bearing, length));
            }
            if (world)
                FoldJogs(legs);
            if (legs.Count == 0)
                legs.Add((firstPerson ? Square(toTarget) : Mod360((float)Math.Round(toTarget / 45.0) * 45f), flat));   // at the goal cell: straight at it

            (float bearing, float length) first = legs[0];
            string word = world ? CompassWord(first.bearing) : firstPerson ? Relative(gb, first.bearing) : Key(first.bearing, yaw);
            string then = "";
            if (legs.Count > 1)
                then = world ? CompassWord(legs[1].bearing) : firstPerson ? TurnWord(Mod360(legs[1].bearing - first.bearing)) : Key(legs[1].bearing, yaw);
            int metres = Math.Max(1, (int)Math.Round(first.length / 100f));
            return $"{TextUtil.Capitalize(word)}, {metres} {(metres == 1 ? "metre" : "metres")}{(then.Length > 0 ? ", then " + then : "")}.";
        }

        /// <summary>
        /// World map: a run shorter than JogLength between two runs of the same direction is a sidestep of a cell or two (a
        /// slanted lane drawn on the grid); holding the main direction slides along the wall there, so it is folded into them.
        /// </summary>
        private static void FoldJogs(List<(float bearing, float length)> legs)
        {
            for (int i = 1; i + 1 < legs.Count;)
            {
                if (legs[i].length < JogLength && legs[i - 1].bearing == legs[i + 1].bearing)
                {
                    legs[i - 1] = (legs[i - 1].bearing, legs[i - 1].length + legs[i].length + legs[i + 1].length);
                    legs.RemoveRange(i, 2);
                }
                else
                    i++;
            }
        }


        /// <summary>First person: a compass bearing (multiple of 90) relative to the facing: "ahead", "turn right", "turn round", "turn left".</summary>
        private static string Relative(fldGlobalWork_t gb, float bearing)
        {
            float facing = 180f - gb.PlayerKakudoGoal;   // compass bearing = 180 - PlayerKakudo
            int rel = (int)Mod360((float)Math.Round(Mod360(bearing - facing) / 90.0) * 90f);
            return rel == 0 ? "ahead" : rel == 180 ? "turn round" : "turn " + TurnWord(rel);
        }

        private static string TurnWord(float rel)
        {
            int r = (int)Mod360((float)Math.Round(rel / 90.0) * 90f);
            return r == 0 ? "ahead" : r == 90 ? "right" : r == 180 ? "back" : "left";
        }

        /// <summary>Third person: the key direction whose camera-relative bearing is nearest (U = camera yaw, clockwise in 45s).</summary>
        private static string Key(float bearing, float yaw)
            => Keys[(int)Mod360((float)Math.Round(Mod360(bearing - yaw) / 45.0) * 45f) / 45 % 8];

        private static float CameraYaw()
        {
            GameObject cam = fldCamera.fldCameraObj;
            return cam != null ? cam.transform.eulerAngles.y : 0f;
        }
    }
}
