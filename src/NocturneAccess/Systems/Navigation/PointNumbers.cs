using System;
using System.Collections.Generic;
using System.Linq;
using Il2Cpp;
using Il2Cppbasic_H;
using Il2Cppfield_H;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using NocturneAccess.Core;
using UnityEngine;

namespace NocturneAccess.Systems.Navigation
{
    internal enum NumberGroup { None, Door, Ladder, Warp, Jump, Exit, ItemBox, Action }

    /// <summary>
    /// A number of its own for each door, ladder, warp, exit, item box and action of a dungeon area ("Door 3", "Climb Ladder 2",
    /// "Item box 1"), said with the setting PointNumbers (1.0.7; players' request, Artemis626 30 Dec 2026: a setting, off by default,
    /// gaps accepted). "3 of 7" is a place in the list: it changes with the filter, with nearest first and with what can be
    /// reached; this number does not.
    ///
    /// Numbers are counted per kind over every such volume the area file holds, reachable or not, in the list's map order, so
    /// they are the same on every visit and for every player. Nothing that changes during the game is used for the count: door rows
    /// count whatever their story flag, an event counts when its script holds a prompt at all, an item box when opened too. A
    /// ladder's two ends share one number; two volumes at one spot too. Places with a game name (Terminal, shops) have none, nor
    /// people and demons (they come and go). A kind with a single member gets no number.
    /// </summary>
    internal static class PointNumbers
    {
        private const int LadderMove = 5, JumpMove = 4;
        private static string _key = "";
        private static Dictionary<int, (NumberGroup Group, int Number)> _numbers = new Dictionary<int, (NumberGroup, int)>();

        private static bool On => Config.PointNumbers?.Value ?? false;

        /// <summary>The numbers of the current area by gEvnRng index; empty when the setting is off or on the world map.</summary>
        internal static Dictionary<int, (NumberGroup Group, int Number)> Of(fldGlobalWork_t gb, Func<int, Vector4, bool, string> placeName, Func<string, bool> doorNamed, Func<string, bool> eventNamed)
        {
            if (!On || gb == null || FieldState.WorldMap(gb))
                return Empty;
            Il2CppReferenceArray<fldResHead_t> ranges = fldEveHit.gEvnRng;
            Il2CppReferenceArray<putevebox_s> boxes = fldEveHit.gEvnRngBox;
            int n = ranges == null ? 0 : Math.Min(fldEveHit.gEvnRngNum, ranges.Length);
            bool script = FieldScript.Ensure();
            string key = $"{gb.fieldID}/{gb.areaID}/{n}/{(ranges == null ? 0 : ranges.Pointer.ToInt64())}/{CollisionCache.Polys.Count}/{script}";
            if (key == _key)
                return _numbers;
            _key = key;
            _numbers = Count(gb, ranges, boxes, n, placeName, doorNamed, eventNamed);
            return _numbers;
        }

        private static readonly Dictionary<int, (NumberGroup, int)> Empty = new Dictionary<int, (NumberGroup, int)>();

        private sealed class Member
        {
            public int Index, Partner = -1, Number;
            public NumberGroup Group;
            public string Name = "";
            public Vector4 P;
        }

        private static Dictionary<int, (NumberGroup, int)> Count(fldGlobalWork_t gb, Il2CppReferenceArray<fldResHead_t> ranges,
            Il2CppReferenceArray<putevebox_s> boxes, int n, Func<int, Vector4, bool, string> placeName, Func<string, bool> doorNamed, Func<string, bool> eventNamed)
        {
            var result = new Dictionary<int, (NumberGroup, int)>();
            try
            {
                Il2CppReferenceArray<fldNpc_tag> npcs = fld_Npc.fldNpc;
                int npcCount = npcs == null ? 0 : Math.Min(fld_Npc.fldNpcNum, npcs.Length);
                var all = new List<Member>();
                for (int i = 0; i < n; i++)
                {
                    fldResHead_t h = ranges[i];
                    if (h?.sisei == null)
                        continue;
                    var m = new Member { Index = i, Name = h.resourceName ?? "", P = h.sisei.pos };
                    putevebox_s box = boxes != null && i < boxes.Length ? boxes[i] : null;
                    m.Group = GroupOf(gb, i, (int)h.resourceType, m, box, npcs, npcCount, placeName, doorNamed, eventNamed);
                    if (m.Group == NumberGroup.Ladder)
                        m.Partner = WarpMap.At(gb, i)?.Partner?.Index ?? -1;
                    if (m.Group != NumberGroup.None)
                        all.Add(m);
                }
                foreach (IGrouping<NumberGroup, Member> g in all.GroupBy(m => m.Group))
                {
                    int next = 0;
                    var done = new List<Member>();
                    foreach (Member m in g.OrderByDescending(m => (int)Math.Floor(m.P.z / PointsOfInterest.MapBand)).ThenBy(m => m.P.x).ThenBy(m => m.Index))
                    {
                        // The same spot (as the list merges two volumes of one door), or a ladder's other end.
                        Member same = done.FirstOrDefault(o => o.Index == m.Partner || o.Partner == m.Index
                            || (o.P.x - m.P.x) * (o.P.x - m.P.x) + (o.P.z - m.P.z) * (o.P.z - m.P.z) <= 400f && Math.Abs(o.P.y - m.P.y) < 50f);
                        m.Number = same != null ? same.Number : ++next;
                        done.Add(m);
                    }
                    if (next > 1)
                        foreach (Member m in done)
                            result[m.Index] = (g.Key, m.Number);
                }
                if (Log.Detailed)
                    Log.Detail($"[Nav:Numbers] Field {gb.fieldID} area {gb.areaID}: " + string.Join(", ", all.Where(m => result.ContainsKey(m.Index)).OrderBy(m => m.Group).ThenBy(m => m.Number).Select(m => $"{m.Group} {m.Number} {m.Name}")) + ".");
            }
            catch (Exception ex)
            {
                Log.Warn($"[Nav:Numbers] Numbers of {gb.fieldID}/{gb.areaID} could not be counted: {ex.Message}");
                result.Clear();
            }
            return result;
        }

        private static NumberGroup GroupOf(fldGlobalWork_t gb, int i, int type, Member m, putevebox_s box, Il2CppReferenceArray<fldNpc_tag> npcs, int npcCount,
            Func<int, Vector4, bool, string> placeName, Func<string, bool> doorNamed, Func<string, bool> eventNamed)
        {
            bool door = type == 10 && doorNamed(m.Name), ev = type == 10 && eventNamed(m.Name);
            if (!door && !ev)
            {
                if (box == null)
                    return NumberGroup.None;
                bool npcBox = box.npcIdx >= 0 && box.npcIdx < npcCount && npcs[box.npcIdx] != null && npcs[box.npcIdx].Type == 999;
                return box.TakaraIdx >= 0 || npcBox ? NumberGroup.ItemBox : NumberGroup.None;
            }
            bool rows = DoorTable.AnyRow(gb.fieldID, gb.areaID, m.Name, out int move, out int toField, out int toArea);
            if (rows && move == LadderMove)
                return NumberGroup.Ladder;
            if (rows && move == JumpMove)
                return NumberGroup.Jump;
            // As the list calls them warps: walked into and landing in this area, a beam, or a walk-on warp (WarpMap), from the
            // table alone, so a story flag never moves a door from one kind to the other.
            bool here = toField == gb.fieldID && toArea == gb.areaID;
            if (rows && (move == WarpMap.BeamMoveType || move == WarpMap.WarpAwayMoveType || door && here && WarpMap.IsTouchMoveType(move)))
                return NumberGroup.Warp;
            if (rows && toField > 0 && FieldState.WorldMapField(toField))
                return NumberGroup.Exit;
            if (rows)
                return placeName(i, m.P, ev).Length > 0 ? NumberGroup.None : NumberGroup.Door;
            return FieldScript.HoldsPrompt(gb.areaID, m.Name) && placeName(i, m.P, ev).Length == 0 ? NumberGroup.Action : NumberGroup.None;
        }
    }
}
