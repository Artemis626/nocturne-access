using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Il2Cpp;
using Il2Cppbasic_H;
using Il2Cppfield_H;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using NocturneAccess.Core;
using UnityEngine;

namespace NocturneAccess.Systems.Navigation
{
    /// <summary>One warp of the current area: a door volume that moves the player to a point of the same area.</summary>
    internal sealed class Warp
    {
        public int Index;                 // fldEveHit.gEvnRng index of its volume
        public string Name = "";          // the volume's name, "01d_03"
        public int MoveType;              // door table movetype: 2 fires when walked into
        public string DestName = "";      // the arrival point's name, "01pos_02"
        public WalkGrid.Zone Zone;
        public float FloorY;              // the volume's floor (box bottom; Y points down)
        public bool HasDest;
        public float DestX, DestY, DestZ;
        public string DestFrom = "";      // how the arrival point was found, for the log
        public Warp Partner;              // a ladder's other end, a same-area door's other side (WarpMap.PairUp), or null
        public string FirstName = "";     // 0.0.139: a door with a follow-up warp lands here first ("01pos_23"), then on DestName
        public bool FollowUp => FirstName.Length > 0;
        public bool HasBeside;            // the landing beside its partner door: Dest, or for a follow-up door its first landing
        public float BesideX, BesideY, BesideZ;
        public bool Touch => WarpMap.IsTouchMoveType(MoveType);
        public bool Ladder => MoveType == 5;
        /// <summary>The mod's word for it: "warp" (fires when walked into), "ladder" (movetype 5), else "door" (confirmed).</summary>
        public string Word => Touch ? "warp" : Ladder ? "ladder" : "door";
    }

    /// <summary>
    /// The current area's warps (0.0.52; Artemis626, 4 Oct 2026: the Amala Network's hidden warps made auto-walk loop and left
    /// whole parts of an area out of the Page Up list). Read as data only, offline first:
    /// - which door volumes warp, and where to: the door table (DoorTable.SameAreaWarp: warptype 0 to this field and area,
    ///   arriving at warp_pos); movetype 2 fires as soon as the player walks in (no door model);
    /// - the arrival point: the resource of that name in the loaded area file. fldFileResolver.pF2Head (an
    ///   fldFileInfoHeaderFL2_t) holds pResourceTypeTable[], each fldResourceTypeTable_t a list of fldResHead_t
    ///   (resourceName, sisei.pos), the same records as fldEveHit.gEvnRng; pF1Head (fldFileInfoHeaderFL1_t) is searched too.
    ///   Checked against the 15:56 log (area 3): 01d_03 leads to 01pos_02 and the player landed at 2600 -1260, beside
    ///   01d_02, whose entry leads back to 01pos_03, where the player had stood (3960 -2610).
    /// - each volume's shape: gEvnRngBox's corners (vtx) and facing (boxnml), as PointsOfInterest reads them.
    /// Touch warps are kept out of routes (WalkGrid); RouteTo chains warps when a target is reachable only through them.
    /// </summary>
    internal static class WarpMap
    {
        private const string Tag = "[Nav:Warp]";
        private const float EntryMargin = 60f;    // the walkable ring around a warp's volume it is entered from
        private static readonly Regex DoorName = FieldData.DoorVolume;

        private static int _field = int.MinValue, _area = int.MinValue, _count = -1;
        private static IntPtr _ranges;
        private static List<Warp> _warps = new List<Warp>();
        private static readonly HashSet<string> Logged = new HashSet<string>();

        /// <summary>The current area's warps with a destination in this area, rebuilt when the area or its volumes change.</summary>
        internal static List<Warp> All(int field, int area)
        {
            using var probe = Capture.PerfProbe.Time(Capture.PerfProbe.WarpList);
            Il2CppReferenceArray<fldResHead_t> ranges = fldEveHit.gEvnRng;
            IntPtr ptr = ranges == null ? IntPtr.Zero : ranges.Pointer;
            int n = ranges == null ? 0 : Math.Min(fldEveHit.gEvnRngNum, ranges.Length);
            if (field == _field && area == _area && ptr == _ranges && n == _count)
                return _warps;
            _field = field;
            _area = area;
            _ranges = ptr;
            _count = n;
            _warps = new List<Warp>();
            if (FieldState.WorldMapField(field))
                return _warps;
            try
            {
                Il2CppReferenceArray<putevebox_s> boxes = fldEveHit.gEvnRngBox;
                for (int i = 0; i < n; i++)
                {
                    fldResHead_t h = ranges[i];
                    string name = h?.resourceName ?? "";
                    if (h == null || h.sisei == null || h.resourceType != 10 || !DoorName.IsMatch(name))
                        continue;
                    if (!DoorTable.SameAreaWarp(field, area, name, out int moveType, out string pos, out string first))
                        continue;
                    var w = new Warp { Index = i, Name = name, MoveType = moveType, DestName = pos, FirstName = first };
                    if (w.FollowUp && FindPoint(first, out Vector4 fp, out _))
                    {
                        w.HasBeside = true;
                        w.BesideX = fp.x;
                        w.BesideY = fp.y;
                        w.BesideZ = fp.z;
                    }
                    putevebox_s box = boxes != null && i < boxes.Length ? boxes[i] : null;
                    w.Zone = ZoneOf(box, h.sisei.pos, i, out w.FloorY);
                    if (FindPoint(pos, out Vector4 p, out string from))
                    {
                        w.HasDest = true;
                        w.DestX = p.x;
                        w.DestY = p.y;
                        w.DestZ = p.z;
                        w.DestFrom = from;
                    }
                    _warps.Add(w);
                }
                PairUp();
                string key = $"{field}/{area}/{n}";
                if (_warps.Count > 0 && Logged.Add(key))
                    Log.Detail($"{Tag} Field {field} area {area}: {_warps.Count} warps: " + string.Join("; ", _warps.Select(w =>
                        $"{w.Name} (movetype {w.MoveType}) at {FieldData.F(w.Zone.X)} {FieldData.F(w.Zone.Z)} " +
                        $"{FieldData.F(w.Zone.HalfWidth * 2)} x {FieldData.F(w.Zone.HalfDepth * 2)} -> {w.DestName} " +
                        (w.HasDest ? $"at {FieldData.F(w.DestX)} {FieldData.F(w.DestY)} {FieldData.F(w.DestZ)} ({w.DestFrom})" : "NOT FOUND"))));
            }
            catch (Exception ex)
            {
                Log.Warn($"{Tag} Warps of {field}/{area} could not be read: {ex.Message}");
            }
            return _warps;
        }

        // A ladder's two ends are two movetype 5 volumes at one spot, one per floor (Ginza underpass area 8: 01d_12 at -9300 -200 on
        // the floor y 0, 01d_16 above it on y -800). Climbing one lands LadderLanding in front of the other, along its facing:
        // 01d_12 to -9300 -802 -50 (01d_16 faces +z), 01d_13 down to -3900 -2 2450 (01d_09 at z 2600 faces -z); 21:36 session,
        // 5 Oct 2026. The arrival points (01pos_24, 01pos_05) are not readable in game.
        private const float LadderLanding = 150f, LadderPartnerReach = 250f, LadderFloorGap = 300f;

        // A door of the same area is two volumes too, one each side of its wall, facing away from each other, and going through one
        // lands LadderLanding in front of the other (Ginza area 2, learned 4 Oct 2026: 01d_08 at z -1440 lands at -3700 -1910,
        // 150 beyond 01d_09 at -1760; 01d_09 lands at -3600 -1290, 150 in front of 01d_08). 0.0.59.
        private const float DoorPartnerReach = 600f, SameFloor = 200f;

        /// <summary>
        /// Each ladder's other end and each same-area door's other side (Warp.Partner); a warp whose arrival point was not found
        /// lands in front of its partner. The partner's landing is also where the player stands to use this one (EntryPoint).
        /// </summary>
        private static void PairUp()
        {
            foreach (Warp w in _warps.Where(w => !w.Touch))
            {
                IEnumerable<Warp> candidates = w.Ladder
                    ? _warps.Where(o => o != w && o.Ladder && Math.Abs(o.FloorY - w.FloorY) >= LadderFloorGap
                                        && Math.Abs(o.Zone.X - w.Zone.X) <= LadderPartnerReach && Math.Abs(o.Zone.Z - w.Zone.Z) <= LadderPartnerReach)
                    : _warps.Where(o => o != w && !o.Touch && !o.Ladder && Math.Abs(o.FloorY - w.FloorY) < SameFloor
                                        && (o.Zone.X - w.Zone.X) * (o.Zone.X - w.Zone.X) + (o.Zone.Z - w.Zone.Z) * (o.Zone.Z - w.Zone.Z) <= DoorPartnerReach * DoorPartnerReach
                                        && (o.Zone.NX * w.Zone.NX + o.Zone.NZ * w.Zone.NZ < -0.5f || LandsBeside(o, w)));
                w.Partner = candidates.OrderBy(o => Math.Abs(o.Zone.X - w.Zone.X) + Math.Abs(o.Zone.Z - w.Zone.Z)).FirstOrDefault();
            }
            foreach (Warp w in _warps.Where(w => w.Partner != null && (w.FollowUp ? !w.HasBeside : !w.HasDest)))
            {
                Warp p = w.Partner;
                float x = p.Zone.X + p.Zone.NX * LadderLanding, z = p.Zone.Z + p.Zone.NZ * LadderLanding;
                // The floor there, nearest the partner's volume bottom (0.0.65): the cube hall's door volumes reach 150 under the
                // floor (box bottom y 100, floor -50), and a landing at 100 fell on no walkable node.
                float y = CollisionCache.FloorUnder(x, p.FloorY, z, out float floorY, groundOnly: true, upOnly: true) != null ? floorY : p.FloorY;
                if (w.FollowUp)
                {
                    // Its first landing only: where the follow-up warp then puts the player is learned there (ExploredDoors).
                    w.HasBeside = true;
                    w.BesideX = x;
                    w.BesideY = y;
                    w.BesideZ = z;
                    continue;
                }
                w.HasDest = true;
                w.DestX = x;
                w.DestY = y;
                w.DestZ = z;
                w.DestFrom = $"in front of {p.Name}";
            }
            foreach (Warp w in _warps.Where(w => !w.FollowUp && w.HasDest))
            {
                w.HasBeside = true;
                w.BesideX = w.DestX;
                w.BesideY = w.DestY;
                w.BesideZ = w.DestZ;
            }
        }

        /// <summary>o's landing beside its partner lies within EntryReach of w's volume centre: o leads to w's side of the wall.</summary>
        private static bool LandsBeside(Warp o, Warp w)
        {
            // Called while pairing, before Beside is filled in for plain warps: their Dest is that landing.
            bool has = o.FollowUp ? o.HasBeside : o.HasDest;
            float x = o.FollowUp ? o.BesideX : o.DestX, z = o.FollowUp ? o.BesideZ : o.DestZ;
            return has && (x - w.Zone.X) * (x - w.Zone.X) + (z - w.Zone.Z) * (z - w.Zone.Z) <= EntryReach * EntryReach;
        }

        private const float EntryReach = 300f;

        /// <summary>
        /// Where the player stands to use the warp at gEvnRng[index]: its partner's landing (a door in a thick wall has no walkable
        /// cell near its volume: Ginza 01d_08, 6 Oct 2026). False without a partner whose landing is known.
        /// </summary>
        internal static bool EntryPoint(fldGlobalWork_t gb, int index, out float x, out float y, out float z)
        {
            Warp p = At(gb, index)?.Partner;
            x = p?.BesideX ?? 0f;
            y = p?.BesideY ?? 0f;
            z = p?.BesideZ ?? 0f;
            return p != null && p.HasBeside;
        }

        /// <summary>For a ladder end with a known landing: +1 it goes up, -1 down (Y points down), 0 not known.</summary>
        internal static int LadderDirection(fldGlobalWork_t gb, int index)
        {
            Warp w = At(gb, index);
            if (w == null || !w.Ladder || !w.HasDest)
                return 0;
            return w.DestY < w.FloorY - SameFloor ? 1 : w.DestY > w.FloorY + SameFloor ? -1 : 0;
        }

        /// <summary>"1 ladder", "2 ladders and 1 warp": the legs of a route by kind, in the order first met.</summary>
        internal static string Phrase(List<Warp> legs)
        {
            var parts = legs.GroupBy(w => w.Word).Select(g => $"{g.Count()} {g.Key}{(g.Count() == 1 ? "" : "s")}").ToList();
            return parts.Count <= 1 ? string.Concat(parts) : string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[parts.Count - 1];
        }

        /// <summary>The warp whose volume is gEvnRng[index] in the current area (any kind), or null.</summary>
        internal static Warp At(fldGlobalWork_t gb, int index)
            => gb == null ? null : All(gb.fieldID, gb.areaID).FirstOrDefault(w => w.Index == index);

        /// <summary>Forgets the cached warps and points (a destination was learned, or a save file loaded).</summary>
        internal static void Invalidate()
        {
            _count = -1;
            _basicPoints = null;
        }

        /// <summary>The volumes routes keep out of: the warps that fire when walked into, here or into another area (AwayWarps).</summary>
        internal static List<WalkGrid.Zone> Zones(int field, int area)
            => All(field, area).Where(w => w.Touch).Select(w => w.Zone).Concat(AwayWarps(field, area).Values).ToList();

        // Walk-on warps into another area (0.0.88; Artemis626, 16 Oct 2026: the Ikebukuro Tunnel's marked warps; one kept the player from the
        // boss room, as the shortest route crossed it). Door table movetype 3 (WarpAwayMoveType): only in field 26, four of them
        // (areas 3, 4, 5, 6 to 7, 6, 8, 8; area 5's 01eve_13 at -2700 -3600, 600 x 300, dropped the player into area 8 at 21:21:50,
        // 21:37:49 and 21:38:50 while walking to 01d_10). Event-named, no script procedure. Kept out of routes like a touch warp;
        // listed as "Warp".
        internal const int WarpAwayMoveType = 3;

        // 0.0.139: movetype 10 (the Amala Temple's beams of light, field 34) fires when walked into too. fldWap.fldDoor_Find2 sends
        // movetype 10 to the field script's runwarp_label (scriptlabel index 8; jump table at RVA 0x2121B14, case at 0x2121A0C),
        // which warps at once with no prompt (f034.bf, PROC 8: COMM 0x203, 0x60, 0x204, wait 15, 0x202); the confirmed kinds
        // ask first (doorwarp_label, tobiwarp_label: COMM 0x5E with their prompt).
        internal const int BeamMoveType = 10;

        // 1.0.6: the first Amala Network (field 18; since 1.0.8 the second too): its walk-in warps (movetype 2) into another area stand across the corridors like
        // its same-area ones, with no wall behind them (floors read offline, equal to the dumps of areas 0, 2, 6 and 8), so the
        // walking map joined a room through them to the empty floor outside the corridors and on to every other room of the area,
        // and routes ran through a warp into another area. Kept out of routes here; they keep their door names in the list
        // (Poi.WalkIn). Other fields use movetype 2 for walk-in passages too, and play well as they are: left alone.
        // 1.0.8: the second Amala Network (field 28) is built the same way. A player's log of 30 Dec 2026, 12:58:09: in area 1 Home to
        // the far door 01d_10, "113 metres, north", walked back out through 01d_01 behind them. Offline, its areas 0, 1, 2, 3, 6 and 7
        // were joined to the outside floor through these warps; with them kept out every room stands alone.
        private static bool WalkInField(int field) => field == 18 || field == 28;

        /// <summary>gEvnRng[index] is a walk-in warp into another area that routes keep out of though it is listed as a door.</summary>
        internal static bool IsWalkIn(fldGlobalWork_t gb, int index)
            => gb != null && WalkInField(gb.fieldID) && IsAwayWarp(gb, index);

        /// <summary>The walking-map regions a walk-in warp is entered from: the ring round its volume, at any height near its box (stairs).</summary>
        internal static HashSet<int> WalkInRegions(fldGlobalWork_t gb, int index)
            => AwayWarps(gb.fieldID, gb.areaID).TryGetValue(index, out WalkGrid.Zone zone)
                ? WalkGrid.RegionsAround(zone, 0f, EntryMargin, anyHeight: true)
                : new HashSet<int>();

        /// <summary>A door table movetype the game fires on walking in: 2 (the Amala Network's hidden warps) and 10 (beams).</summary>
        internal static bool IsTouchMoveType(int moveType) => moveType == 2 || moveType == BeamMoveType;
        private static int _awayField = int.MinValue, _awayArea = int.MinValue, _awayCount = -1;
        private static IntPtr _awayRanges;
        private static Dictionary<int, WalkGrid.Zone> _away = new Dictionary<int, WalkGrid.Zone>();

        /// <summary>The current area's walk-on warps into another area, by gEvnRng index.</summary>
        internal static Dictionary<int, WalkGrid.Zone> AwayWarps(int field, int area)
        {
            Il2CppReferenceArray<fldResHead_t> ranges = fldEveHit.gEvnRng;
            IntPtr ptr = ranges == null ? IntPtr.Zero : ranges.Pointer;
            int n = ranges == null ? 0 : Math.Min(fldEveHit.gEvnRngNum, ranges.Length);
            if (field == _awayField && area == _awayArea && ptr == _awayRanges && n == _awayCount)
                return _away;
            _awayField = field;
            _awayArea = area;
            _awayRanges = ptr;
            _awayCount = n;
            _away = new Dictionary<int, WalkGrid.Zone>();
            if (FieldState.WorldMapField(field))
                return _away;
            try
            {
                Il2CppReferenceArray<putevebox_s> boxes = fldEveHit.gEvnRngBox;
                var names = new List<string>();
                for (int i = 0; i < n; i++)
                {
                    fldResHead_t h = ranges[i];
                    if (h == null || h.sisei == null || h.resourceType != 10)
                        continue;
                    string name = h.resourceName ?? "";
                    int moveType = DoorTable.MoveTypeOf(field, area, name);
                    bool walkIn = WalkInField(field) && moveType == 2;
                    if (moveType != WarpAwayMoveType && moveType != BeamMoveType && !walkIn)
                        continue;
                    // A beam or walk-in warp into another area only (the same-area ones are touch warps of All).
                    if ((moveType == BeamMoveType || walkIn) && DoorTable.Leads(field, area, name, out int bf, out int ba) && bf == field && ba == area)
                        continue;
                    WalkGrid.Zone zone = ZoneOf(boxes != null && i < boxes.Length ? boxes[i] : null, h.sisei.pos, i, out _);
                    _away[i] = zone;
                    names.Add($"{name} at {FieldData.F(zone.X)} {FieldData.F(zone.Z)}, {FieldData.F(zone.HalfWidth * 2)} x {FieldData.F(zone.HalfDepth * 2)}");
                }
                if (names.Count > 0)
                    Log.Detail($"{Tag} Field {field} area {area}: {names.Count} walk-on warps into other areas kept out of routes: {string.Join("; ", names)}.");
            }
            catch (Exception ex)
            {
                Log.Warn($"{Tag} Walk-on warps of {field}/{area} could not be read: {ex.Message}");
            }
            return _away;
        }

        /// <summary>gEvnRng[index] of the current area is a walk-on warp into another area.</summary>
        internal static bool IsAwayWarp(fldGlobalWork_t gb, int index)
            => gb != null && AwayWarps(gb.fieldID, gb.areaID).ContainsKey(index);

        /// <summary>The touch warp whose volume is gEvnRng[index] in the current area, or null.</summary>
        internal static Warp TouchWarp(fldGlobalWork_t gb, int index)
            => gb == null ? null : All(gb.fieldID, gb.areaID).FirstOrDefault(w => w.Index == index && w.Touch);

        /// <summary>
        /// The warps to take, in order, to reach the target: an empty list when it can be walked to directly, null when not even
        /// through warps. Regions are the walk grid's connected parts with every touch warp kept out; a warp joins the regions
        /// around its volume to the region of its arrival point. Breadth first: the fewest warps.
        /// </summary>
        internal static List<Warp> RouteTo(fldGlobalWork_t gb, Poi target)
        {
            try
            {
                if (gb == null || target == null || !WalkGrid.Ensure(gb.fieldID, gb.areaID, gb.playerX, gb.playerY, gb.playerZ))
                    return null;
                int start = WalkGrid.RegionAt(gb.playerX, gb.playerY, gb.playerZ);
                if (start < 0)
                    return null;
                HashSet<int> goal = TargetRegions(gb, target);
                if (goal.Contains(start))
                    return new List<Warp>();
                Graph g = GraphOf(gb);
                List<Warp> warps = g.Warps;
                if (warps.Count == 0 || goal.Count == 0)
                    return null;
                Dictionary<Warp, HashSet<int>> entries = g.Entries;
                Dictionary<Warp, int> dests = g.Dests;
                var prev = new Dictionary<int, (int from, Warp via)>();
                var queue = new Queue<int>();
                prev[start] = (-1, null);
                queue.Enqueue(start);
                while (queue.Count > 0)
                {
                    int r = queue.Dequeue();
                    foreach (Warp w in warps)
                    {
                        int d = dests[w];
                        if (d < 0 || prev.ContainsKey(d) || !entries[w].Contains(r))
                            continue;
                        prev[d] = (r, w);
                        if (goal.Contains(d))
                        {
                            var legs = new List<Warp>();
                            for (int at = d; prev[at].via != null; at = prev[at].from)
                                legs.Add(prev[at].via);
                            legs.Reverse();
                            if (legs.Count == 1)
                                legs[0] = FewestCrossings(gb, target, warps, entries, dests, start, goal, legs[0]);
                            else if (WalkGrid.HasSoftZones && Crossings(gb, legs, target) > 0)
                                legs = LeastCrossingChain(gb, target, warps, entries, dests, start, goal, legs);
                            return legs;
                        }
                        queue.Enqueue(d);
                    }
                }
                return null;
            }
            catch (Exception ex)
            {
                Log.Warn($"{Tag} Route to {target?.ResName} could not be worked out: {ex.Message}");
                return null;
            }
        }

        /// <summary>The story events crossed walking a chain of warps to the target (a walk with no plan counts one).</summary>
        private static int Crossings(fldGlobalWork_t gb, List<Warp> legs, Poi target)
        {
            float x = gb.playerX, y = gb.playerY, z = gb.playerZ;
            int total = 0;
            foreach (Warp w in legs)
            {
                int c = WalkGrid.StoryCrossings(x, y, z, w.Zone.X, w.FloorY, w.Zone.Z);
                total += (c < 0 ? 1 : c) + LandingCost(w, target);
                x = w.DestX; y = w.DestY; z = w.DestZ;
            }
            int last = WalkGrid.StoryCrossings(x, y, z, target.X, target.FloorY, target.Z);
            return total + (last < 0 ? 1 : last);
        }

        /// <summary>
        /// 1 when the warp lands inside a story volume other than the target's own, else 0 (0.0.159; Artemis626, 6 Nov 2026, 14:36: the
        /// chain to area 16's door 01d_20 took 01d_16, whose landing 01pos_16 (4500 2700) lies inside the shadow box 01eve_05: the
        /// alarm on arrival. A walk that starts inside a volume was not counted as crossing it).
        /// </summary>
        internal static int LandingCost(Warp w, Poi target)
        {
            if (w == null || !w.HasDest)
                return 0;
            int zone = WalkGrid.SoftZoneAt(w.DestX, w.DestZ);
            if (zone < 0)
                return 0;
            return target != null && WalkGrid.SoftZoneAt(target.X, target.Z) == zone ? 0 : 1;
        }

        /// <summary>
        /// The chain of warps to the target whose walks cross the fewest story events, then the fewest warps (0.0.157), when the
        /// fewest-warps chain crosses one: a cheapest-first search whose steps cost 1 per warp and 100 per story event crossed.
        /// Artemis626, 6 Nov 2026 (13:59 session): the Red Temple's area 16 (field 34) is a maze of rooms joined by same-area doors
        /// with six shadows (sight lines and boxes) between them; read offline (tools/unity/shadowroute.pl), only one chain from its
        /// middle reset tile to the door into area 15's device room crosses none: 01d_11, 01d_03, 01d_15, 01d_22, 01d_17, then 01d_20.
        /// </summary>
        private static List<Warp> LeastCrossingChain(fldGlobalWork_t gb, Poi target, List<Warp> warps, Dictionary<Warp, HashSet<int>> entries,
            Dictionary<Warp, int> dests, int start, HashSet<int> goal, List<Warp> fewest)
        {
            const int EventCost = 100;
            int Cost(float x, float y, float z, float tx, float ty, float tz)
            {
                int c = WalkGrid.StoryCrossings(x, y, z, tx, ty, tz);
                return c < 0 ? EventCost : c * EventCost;
            }
            // States: the start (null) or the last warp taken; its position is the player's or the warp's landing.
            var dist = new Dictionary<Warp, int>();
            var prev = new Dictionary<Warp, Warp>();
            var settled = new HashSet<Warp>();
            int startDist = 0;
            Warp best = null;
            bool bestIsStart = false;
            int bestTotal = int.MaxValue;
            var open = new List<Warp>();
            // Expand the start.
            void Expand(Warp from, int fromDist)
            {
                float x = from == null ? gb.playerX : from.DestX, y = from == null ? gb.playerY : from.DestY, z = from == null ? gb.playerZ : from.DestZ;
                int region = from == null ? start : dests[from];
                if (goal.Contains(region))
                {
                    int total = fromDist + Cost(x, y, z, target.X, target.FloorY, target.Z);
                    if (total < bestTotal)
                    {
                        bestTotal = total;
                        best = from;
                        bestIsStart = from == null;
                    }
                }
                foreach (Warp v in warps)
                {
                    if (dests[v] < 0 || settled.Contains(v) || !entries[v].Contains(region))
                        continue;
                    int d = fromDist + 1 + Cost(x, y, z, v.Zone.X, v.FloorY, v.Zone.Z) + LandingCost(v, target) * EventCost;
                    if (dist.TryGetValue(v, out int old) && old <= d)
                        continue;
                    dist[v] = d;
                    prev[v] = from;
                    if (!open.Contains(v))
                        open.Add(v);
                }
            }
            Expand(null, startDist);
            int guard = 0;
            while (open.Count > 0 && guard++ < 200)
            {
                Warp w = open.OrderBy(o => dist[o]).First();
                open.Remove(w);
                if (dist[w] >= bestTotal)
                    break;
                settled.Add(w);
                Expand(w, dist[w]);
            }
            if (bestIsStart || best == null)
                return fewest;
            var legs = new List<Warp>();
            for (Warp at = best; at != null; at = prev[at])
                legs.Add(at);
            legs.Reverse();
            int was = Crossings(gb, fewest, target);
            int now = Crossings(gb, legs, target);
            if (now >= was)
                return fewest;
            Log.Detail($"{Tag} Route to {target.ResName}: {string.Join(", ", legs.Select(l => l.Name))} crosses {now} story events (the fewest warps, {string.Join(", ", fewest.Select(l => l.Name))}, crossed {was}).");
            return legs;
        }

        /// <summary>
        /// Among the warps that each reach the target in one step, the one whose two walks (to it, then from its landing to the
        /// target) cross the fewest story events; the first found when tied (0.0.155). Artemis626, 5 Nov 2026 (20:59 and 21:11
        /// sessions): the Red Temple hall's north strip (field 34 area 12) has five doors into the hall, and the first, 01d_06, was
        /// taken every time: its lane south is cut by a shadow's sight line (01eve_02, a flat plane 1800 long), which sets the
        /// alarm and kills the warp device. Only 01d_09's landing lies on the device's side of every line (dump 21:15:30, flooded
        /// offline with the lines as walls).
        /// </summary>
        private static Warp FewestCrossings(fldGlobalWork_t gb, Poi target, List<Warp> warps, Dictionary<Warp, HashSet<int>> entries,
            Dictionary<Warp, int> dests, int start, HashSet<int> goal, Warp first)
        {
            var options = warps.Where(w => dests[w] >= 0 && goal.Contains(dests[w]) && entries[w].Contains(start)).ToList();
            if (options.Count < 2)
                return first;
            Warp best = first;
            int bestCost = int.MaxValue;
            var notes = new List<string>();
            foreach (Warp w in options)
            {
                int a = WalkGrid.StoryCrossings(gb.playerX, gb.playerY, gb.playerZ, w.Zone.X, w.FloorY, w.Zone.Z);
                int b = WalkGrid.StoryCrossings(w.DestX, w.DestY, w.DestZ, target.X, target.FloorY, target.Z);
                int cost = (a < 0 ? 1 : a) + (b < 0 ? 1 : b) + LandingCost(w, target);
                notes.Add($"{w.Name} {cost}");
                if (cost < bestCost)
                {
                    bestCost = cost;
                    best = w;
                }
            }
            if (best != first)
                Log.Detail($"{Tag} Route to {target.ResName}: {best.Name} crosses the fewest story events ({string.Join(", ", notes)}).");
            return best;
        }

        /// <summary>
        /// The walk grid's regions joined by this area's warps: every warp with a known arrival (touch warps, and from 0.0.55 ladders
        /// and doors the player confirms: the Ginza underpass joins its rooms by ladders inside one area, Artemis626 5 Oct 2026),
        /// the regions each is entered from and the region it lands in. Built once per grid and warp list.
        /// </summary>
        private sealed class Graph
        {
            public List<Warp> Warps = new List<Warp>();
            public Dictionary<Warp, HashSet<int>> Entries = new Dictionary<Warp, HashSet<int>>();
            public Dictionary<Warp, int> Dests = new Dictionary<Warp, int>();
            public int Builds = -1;
            public List<Warp> Source;
        }

        private static Graph _graph = new Graph();

        private static Graph GraphOf(fldGlobalWork_t gb)
        {
            List<Warp> all = All(gb.fieldID, gb.areaID);
            if (_graph.Builds == WalkGrid.Builds && ReferenceEquals(_graph.Source, all))
                return _graph;
            var g = new Graph { Builds = WalkGrid.Builds, Source = all, Warps = all.Where(w => w.HasDest).ToList() };
            foreach (Warp w in g.Warps)
            {
                g.Entries[w] = WalkGrid.RegionsAround(w.Zone, w.FloorY, EntryMargin);
                g.Dests[w] = WalkGrid.RegionAt(w.DestX, w.DestY, w.DestZ);
                // 1.0.6: the Amala Network's Anomaly and boss rooms have no walls (field 18 areas 6 and 8): their landing lies in the
                // empty floor round all the corridors, which touches every walk-in warp from behind, so a route went in there and
                // out to the stairs. A landing out there leads nowhere (offline, all nine areas: only that floor reaches the edge).
                if (WalkInField(gb.fieldID) && WalkGrid.AtMapEdge(g.Dests[w]))
                    g.Dests[w] = -1;
            }
            // Entered from where its partner lands (0.0.59): the ring round a door in a thick wall holds no walkable cell.
            foreach (Warp w in g.Warps)
                if (w.Partner != null && w.Partner.HasDest)
                {
                    int r = WalkGrid.RegionAt(w.Partner.DestX, w.Partner.DestY, w.Partner.DestZ);
                    if (r >= 0)
                        g.Entries[w].Add(r);
                    // A door is not entered from the room it leads into (0.0.115): a pair stands either side of one thin wall
                    // (Second Kalpa area 7, 23 Oct 2026, dump 16:13:06: 01d_07 at z 5200 and 01d_08 at 5000, the wall at 5100),
                    // and the ring round each box reached both rooms, so the next room's door counted as walked to from this one
                    // (RouteTo: no legs) and was listed. Unless both sides are one region.
                    int d = g.Dests[w];
                    if (!w.Touch && !w.Ladder && r >= 0 && d >= 0 && d != r && g.Entries[w].Remove(d))
                        Log.Detail($"{Tag} {w.Name}: not entered from region {d}, the room it leads into (its own room is region {r}).");
                }
            _graph = g;
            return g;
        }

        /// <summary>The regions reachable from the given ones, walking and taking every warp, ladder or door of the area with a known arrival.</summary>
        internal static HashSet<int> Closure(fldGlobalWork_t gb, HashSet<int> from)
        {
            var seen = new HashSet<int>(from);
            Graph g = GraphOf(gb);
            var queue = new Queue<int>(from);
            while (queue.Count > 0)
            {
                int r = queue.Dequeue();
                foreach (Warp w in g.Warps)
                {
                    int d = g.Dests[w];
                    if (d < 0 || seen.Contains(d) || !g.Entries[w].Contains(r))
                        continue;
                    seen.Add(d);
                    queue.Enqueue(d);
                }
            }
            return seen;
        }

        /// <summary>The regions a walk to the target can end in: around a warp's volume, or near the target.</summary>
        internal static HashSet<int> TargetRegions(fldGlobalWork_t gb, Poi target)
        {
            // Any warp, ladder or same-area door: the ring around its volume and the spot its partner lands on (Ginza area 2, 6 Oct
            // 2026: door 01d_08 into the room with the overworld stairs sits in a thick wall, no walkable cell within 120 of its
            // centre nor in the ring, so it and the exit beyond were "not reachable"; 0.0.58 ring, 0.0.59 partner landing).
            Warp w = target.IsDoorLike ? At(gb, target.Index) : null;
            if (w != null)
            {
                Graph g = GraphOf(gb);
                return g.Entries.TryGetValue(w, out HashSet<int> entries)
                    ? new HashSet<int>(entries)
                    : WalkGrid.RegionsAround(w.Zone, w.FloorY, EntryMargin);
            }
            if (target.WalkIn)
                return WalkInRegions(gb, target.Index);
            float radius = target.IsDoorLike ? Math.Max(target.ReachRadius, 120f) : target.ReachRadius;
            return WalkGrid.RegionsNear(target.X, target.FloorY, target.Z, radius);
        }

        /// <summary>A volume's shape in X and Z from its box corners and facing; without a box, 100 around its centre.</summary>
        internal static WalkGrid.Zone ZoneOf(putevebox_s box, Vector4 centre, int id, out float floorY)
        {
            var zone = new WalkGrid.Zone { Id = id, X = centre.x, Z = centre.z, NX = 0f, NZ = 1f, HalfDepth = 100f, HalfWidth = 100f };
            floorY = centre.y + 100f;
            Il2CppStructArray<Vector4> vtx = box?.vtx;
            int corners = FieldData.BoxCorners(box);   // a flat box: 4, the rest are zeros (0.0.100)
            if (corners == 0)
                return zone;
            float sx = 0f, sz = 0f, bottom = float.MinValue;
            for (int k = 0; k < corners; k++)
            {
                sx += vtx[k].x;
                sz += vtx[k].z;
                bottom = Math.Max(bottom, vtx[k].y);
            }
            zone.X = sx / corners;
            zone.Z = sz / corners;
            floorY = bottom;
            // A box can reach below the floor it stands on (0.0.223; Artemis626, 2 Dec 2026: the Kagutsuchi Tower warp maze, field 37
            // area 8: pads 01d_04 and 01d_05 span y -250 to 250 round a floor at 0, Y pointing down; their bottom, 250, sought the ring
            // 250 under the floor, found none, and the way on said "beyond doors" from the landing 01d_04 is walked to from). The
            // lowest floor inside the box's height span is the one it is entered on; none: the bottom as before.
            float top = float.MaxValue;
            for (int k = 0; k < corners; k++)
                top = Math.Min(top, vtx[k].y);
            float inside = float.MinValue;
            foreach (float fy in CollisionCache.FloorsUnder(zone.X, zone.Z, groundOnly: true))
                if (fy >= top && fy <= bottom && fy > inside)
                    inside = fy;
            if (inside > float.MinValue && inside < bottom)
                floorY = inside;
            FieldData.BoxFacing(box, out float nx, out float nz);
            if (nx != 0f || nz != 0f)
            {
                zone.NX = nx;
                zone.NZ = nz;
            }
            float hd = 0f, hw = 0f;
            for (int k = 0; k < corners; k++)
            {
                float dx = vtx[k].x - zone.X, dz = vtx[k].z - zone.Z;
                hd = Math.Max(hd, Math.Abs(dx * zone.NX + dz * zone.NZ));
                hw = Math.Max(hw, Math.Abs(dz * zone.NX - dx * zone.NZ));
            }
            if (hd + hw > 1f)
            {
                zone.HalfDepth = hd;
                zone.HalfWidth = hw;
            }
            return zone;
        }

        /// <summary>The X and Z of the loaded area's point named name ("01pos_11"), for the scripts' placements (0.0.130).</summary>
        internal static bool PointXZ(string name, out float x, out float z)
        {
            x = z = 0;
            try
            {
                if (!FindPoint(name, out Vector4 pos, out _))
                    return false;
                x = pos.x;
                z = pos.z;
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>The position of the area file's resource named name (an arrival point, "01pos_02").</summary>
        private static bool FindPoint(string name, out Vector4 pos, out string from)
        {
            pos = default;
            // Where the player really landed comes first (0.0.65): the cube hall of the Assembly of Nihilo (field 20 area 17, dump
            // 9 Oct 21:27:11) has 01pos_02 in the game's objects at y 100, 150 under the floor (y -50); the player landed at -52.
            // The landing fell on no walkable node, so the door pair 01d_02 / 01d_03 gave no route and the south part was missing.
            from = "learned";
            if (ExploredDoors.LearnedArrival(_field, _area, name, out pos))
                return true;
            from = "area file";
            var found = new List<(uint type, Vector4 p)>();
            foreach (var (_, tables) in TypeTables())
            {
                for (int t = 0; tables != null && t < tables.Length; t++)
                {
                    fldResourceTypeTable_t table = tables[t];
                    Il2CppReferenceArray<fldResHead_t> data = table?.pResourceDataTable;
                    int count = data == null ? 0 : Math.Min((int)table.nResourceDataTable, data.Length);
                    for (int k = 0; k < count; k++)
                    {
                        fldResHead_t h = data[k];
                        if (h?.sisei != null && h.resourceName == name)
                            found.Add((table.type, h.sisei.pos));
                    }
                }
            }
            from = "game objects";
            if (found.Count == 0 && FindBasic(name, out pos))
                return true;
            // Last, the area file read offline (0.0.153: the Amala Temple has no arrival point in game).
            from = "area file, offline";
            if (found.Count == 0 && AreaPoints.Find(_field, _area, name, out pos))
                return true;
            if (found.Count == 0)
                return false;
            from = "area file";
            if (found.Count > 1 && Logged.Add("dup:" + name))
                Log.Detail($"{Tag} {found.Count} resources named {name}: " + string.Join("; ", found.Select(f => $"type {f.type} at {FieldData.F(f.p.x)} {FieldData.F(f.p.z)}")) + "; the first is used.");
            pos = found[0].p;
            return true;
        }

        /// <summary>
        /// The game registers each named point of a field as a "basic" (dds3PointBasic.dds3AddPointBasic(serialID, point, name)),
        /// linked to the others (dds3Basic_t next, prev, worknext, workprev, workpointer) under the world
        /// (dds3WorldBasic.dds3TheWorld, the active scene dds3GetActiveScene). 0.0.53: the area file's resource tables were not
        /// reachable in game (Ginza, 21:49 dump: no table at all), so the basics are searched, reading their links and names
        /// only, up to MaxBasics; the position is the basic's poseset.pos. Logged once per area for checking.
        /// </summary>
        private static Dictionary<string, Vector4> _basicPoints;
        private static string _basicKey = "";

        private static bool FindBasic(string name, out Vector4 pos)
        {
            pos = default;
            string areaKey = $"{_field}/{_area}";
            if (_basicPoints == null || _basicKey != areaKey)
            {
                _basicKey = areaKey;
                _basicPoints = ReadBasics(out int searched, out int named, out List<string> sample);
                Log.Detail($"{Tag} Field {_field} area {_area}: {searched} of the game's objects searched, {named} named, {_basicPoints.Count} points; names with \"pos\": {string.Join(", ", sample)}.");
            }
            return _basicPoints.TryGetValue(name, out pos);
        }

        private static Dictionary<string, Vector4> ReadBasics(out int searched, out int named, out List<string> sample)
        {
            const int MaxBasics = 20000;
            var points = new Dictionary<string, Vector4>();
            var seen = new HashSet<IntPtr>();
            var queue = new Queue<dds3Basic_t>();
            named = 0;
            sample = new List<string>();
            try
            {
                Enqueue(queue, seen, dds3WorldBasic.dds3TheWorld);
                Enqueue(queue, seen, dds3WorldBasic.dds3GetActiveScene());
                Enqueue(queue, seen, dds3WorldBasic.dds3GetControlScene());
                while (queue.Count > 0 && seen.Count < MaxBasics)
                {
                    dds3Basic_t b = queue.Dequeue();
                    string n = b.name ?? "";
                    if (n.Length > 0)
                    {
                        named++;
                        if (n.Contains("pos") && b.poseset != null && !points.ContainsKey(n))
                        {
                            points[n] = b.poseset.pos;
                            if (sample.Count < 30)
                                sample.Add($"{n} {FieldData.F(b.poseset.pos.x)} {FieldData.F(b.poseset.pos.z)}");
                        }
                    }
                    Enqueue(queue, seen, b.next);
                    Enqueue(queue, seen, b.prev);
                    Enqueue(queue, seen, b.worknext);
                    Enqueue(queue, seen, b.workprev);
                    Enqueue(queue, seen, b.workpointer);
                }
            }
            catch (Exception ex)
            {
                Log.Warn($"{Tag} The game's objects could not be searched: {ex.Message}");
            }
            searched = seen.Count;
            return points;
        }

        private static void Enqueue(Queue<dds3Basic_t> queue, HashSet<IntPtr> seen, dds3Basic_t b)
        {
            if (b != null && b.Pointer != IntPtr.Zero && seen.Add(b.Pointer))
                queue.Enqueue(b);
        }

        private static IEnumerable<(string label, Il2CppReferenceArray<fldResourceTypeTable_t> tables)> TypeTables()
        {
            Il2CppReferenceArray<fldResourceTypeTable_t> f2 = null, f1 = null;
            try
            {
                f2 = fldFileResolver.pF2Head?.TryCast<fldFileInfoHeaderFL2_t>()?.pResourceTypeTable;
            }
            catch
            {
            }
            try
            {
                f1 = fldFileResolver.pF1Head?.TryCast<fldFileInfoHeaderFL1_t>()?.pResourceTypeTable;
            }
            catch
            {
            }
            if (f2 != null)
                yield return ("pF2Head", f2);
            if (f1 != null)
                yield return ("pF1Head", f1);
        }

        /// <summary>For the navigation dump: the area file's resource tables (type, count, the first names).</summary>
        internal static IEnumerable<string> DescribeTables()
        {
            foreach ((string label, Il2CppReferenceArray<fldResourceTypeTable_t> tables) in TypeTables())
            {
                for (int t = 0; tables != null && t < tables.Length; t++)
                {
                    fldResourceTypeTable_t table = tables[t];
                    Il2CppReferenceArray<fldResHead_t> data = table?.pResourceDataTable;
                    int count = data == null ? 0 : Math.Min((int)table.nResourceDataTable, data.Length);
                    var names = new List<string>();
                    for (int k = 0; k < count && names.Count < 40; k++)
                        if (data[k] != null)
                            names.Add($"{data[k].resourceName} {FieldData.F(data[k].sisei?.pos.x ?? 0)} {FieldData.F(data[k].sisei?.pos.z ?? 0)}");
                    yield return $"  {label} table {t}: type {table?.type}, {count} resources: {string.Join("; ", names)}";
                }
            }
        }
    }
}
