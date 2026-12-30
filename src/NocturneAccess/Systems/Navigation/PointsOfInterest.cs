using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2Cppfield_H;
using NocturneAccess.Core;
using NocturneAccess.Speech;
using UnityEngine;

namespace NocturneAccess.Systems.Navigation
{
    internal enum PoiKind { Door, Person, ItemBox, Place, Event }

    /// <summary>The Page Up list's filters (Shift+Page Up / Page Down, Artemis626 4 Oct 2026), in their order; All first.</summary>
    internal enum PoiCategory { All, Doors, Rooms, Exits, Warps, Ladders, Souls, Demons, ItemBoxes, Actions, Events, Unexplored }

    internal sealed class Poi
    {
        public int Index;          // fldEveHit.gEvnRng index: the game's own hit index (gFldEveRngIdx) when in reach
        public PoiKind Kind;
        public string ResName = "";
        public float X, Y, Z;     // Y points down; a door's volume centre is about 100 above its floor
        public float Distance;
        public bool Reachable = true;   // false: no walkable cell within ReachRadius can be reached from the player (another room)
        public string Name = "";        // the game's place name for a door (FldNameData.GetBasyoName), or ""
        public bool Soul;               // a person whose model is "shinentai" (the game's speaker name for them is "Soul")
        public bool Demon;              // a person with no field object: a demon, whose model is not a field object (the game's speaker name is "Demon")
        public float FloorY;            // the floor height to walk to: the player's height inside the volume's height span (gEvnRngBox.vtx), else its bottom; without a box Y + 100 for doors, Y for others; world-map entrances: the ground under the volume (0.0.42)
        public float[] OtherFloors = Array.Empty<float>();   // other floors under the volume within its height span, tried when FloorY is not reachable (0.0.94)
        public float NX, NZ;            // a door's facing (gEvnRngBox.boxnml, pointing out to the side the player stands on), or 0 0
        public bool HasFront => NX * NX + NZ * NZ > 0.25f;
        /// <summary>
        /// A story event that is an upright plane (box sizez 0 with a horizontal facing): the game fires it only when the player
        /// walks through it, so a walk to it goes through to the far side (0.0.209; Artemis626, 27 Nov 2026: the Kagutsuchi Tower's
        /// magic blocks, field 36 area 12, `01eve_03`: the first-person walk ended 64 short of the plane, "Near the story event",
        /// and the way on named the same tile again and again). CX, CZ: the plane's facing.
        /// </summary>
        public bool Crossing;
        public float CX, CZ;

        public bool Explored;           // a generic door (no place name) the player has gone through (ExploredDoors)
        public bool Empty;              // an item box the game has opened (fld_Npc.gfldTakaraWork MotPhase, PointsOfInterest.Opened)
        public bool AwayWarp;           // a walk-on warp into another area (door table movetype 3, the Ikebukuro Tunnel, 0.0.88): "Warp", kept out of routes
        /// <summary>
        /// A walk-on warp into another area named as a door (01d_NN), not an event: a ledge the game expects the player to drop off
        /// into a lower area (the Kagutsuchi Tower, fields 36 and 37: area 20 01d_01 to area 13). Said "Drop to lower floor"
        /// (Artemis626, 3 Dec 2026: "Warp" hid that the game expects a fall). Field 26's event-named walk-on warps stay "Warp".
        /// </summary>
        public bool Drop => AwayWarp && ResName.StartsWith("01d_", StringComparison.Ordinal);
        public bool WalkIn;             // a walk-in warp into another area kept out of routes but listed as a door (the Amala Network, 1.0.6; WarpMap.IsWalkIn)
        public bool World;              // on the world map (FieldState.WorldMap): doors are entrances to places, heights are terrain
        public bool ToWorld;            // a dungeon door that leads to the world map (DoorTable.ToField below 10): "Exit to overworld" (0.0.44), never "explored" (0.0.45)

        public string Mark = "";         // world map: where an entrance lies when several share its name ("10 metres south of Mifunashiro", 0.0.95)
        public string Label => Kind == PoiKind.Door ? (Jump && Prompt.Length > 0 ? Prompt : Drop ? "Drop to lower floor" + Num(NumberGroup.Warp) : Warp || AwayWarp ? "Warp" + Num(NumberGroup.Warp) : Ladder ? LadderLabel + Num(NumberGroup.Ladder) : ToWorld ? "Exit to overworld" + Num(NumberGroup.Exit) : World ? (Name.Length > 0 ? "Entrance to " + Name : "Entrance") + (Mark.Length > 0 ? ", " + Mark : "") : Name.Length > 0 ? Name + " door" : DoorWord + Num(NumberGroup.Door))
            : Kind == PoiKind.Place ? (Detail.Length > 0 ? $"{Name}: {Detail}" : Name)
            : Kind == PoiKind.Event ? (DoorEvent ? "Door" + Num(NumberGroup.Door) + DoorEventWords : Action ? ActionLabel : Slide ? "Slide" : Story ? (Detail.Length > 0 ? "Story event: " + Detail : "Story event") : Name.Length > 0 ? "Event, " + Name : "Event")
            : Kind == PoiKind.Person ? (Soul ? "Soul" : Demon ? "Demon" : "Person") : "Item box" + Num(NumberGroup.ItemBox);

        /// <summary>The point's own number in its area (PointNumbers, 1.0.7), or 0; said after its word, " 3".</summary>
        public int Number;
        public NumberGroup NumberGroup;
        private string Num(NumberGroup g) => Number > 0 && NumberGroup == g ? " " + Number : "";

        /// <summary>
        /// From the volume's own script (FieldScript, 0.0.71): an action waits on the game's prompt ("Examine", "Talk", "Ride";
        /// a door the game jumps down through, "Jump Off"); Detail is the game's first narration line after confirming ("There's
        /// a switch"). A story event runs as soon as it is walked into. Neither: the old "Event" (the script could not tell).
        /// </summary>
        public bool Action, Story, Jump;
        /// <summary>
        /// An event whose game prompt is "Open Door" (prompt 2): listed with the doors, "Door, includes an event, passage"
        /// (Artemis626, 23 Nov 2026, 0.0.189: the Diet Building's Central Tower 2F door to East Wing 2F, 01eve_03, plays the
        /// statue's scene first and only then becomes a door; under Actions it was missed). The kind comes from its door row
        /// whatever the flag (DoorTable.KindOf anyFlag).
        /// </summary>
        public bool DoorEvent;
        internal const string DoorEventWords = ", includes an event";
        internal const int ExaminePrompt = 9;    // "Examine" (the same table)

        /// <summary>A named spot whose script only asks to examine it (Vending Machine): Actions, not Rooms, no landmark (0.0.254).</summary>
        public bool PlaceExamine;

        internal const int OpenDoorPrompt = 2;   // fldPanel.inputpanel_mes0[2], "Open Door" (the script prompt table in every dump)
        public bool Slide;               // a silent story volume that only moves the player to another area (FieldScript.IsSlide, 0.0.184): "Slide"
        public string Prompt = "", Detail = "";
        public string ScriptNote = "";   // the dry run's verdict, for the log

        /// <summary>"Examine: There's a switch", or the prompt alone.</summary>
        private string ActionLabel => Detail.Length > 0 ? $"{Prompt}: {Detail}" : Prompt;

        public string DoorKind = "";    // a generic door: "room", "passage", "exit" or "to exit", from the game's door table (DoorTable), or ""

        /// <summary>
        /// The filter it belongs to: Exits lead off the field (door table "exit", "Exit to overworld"); Rooms are doors to a room
        /// (door table "room") and doors with the game's place name whose kind is not passage or exit (Terminal, Healing Room),
        /// and named event volumes; Doors are the other doors (passages, Amala's doors, world-map entrances); Souls include
        /// other people.
        /// </summary>
        public PoiCategory Category;

        /// <summary>A door volume that moves the player to another spot of this area as soon as it is walked into (WarpMap, 0.0.52): "Warp".</summary>
        public bool Warp;

        /// <summary>Reached only through this many warps, ladders or doors of this area (WarpMap.RouteTo), 0 when it can be walked to.</summary>
        public int ViaWarps;

        /// <summary>Those legs by kind, "1 ladder", "2 warps and 1 ladder" (WarpMap.Phrase, 0.0.55).</summary>
        public string ViaLegs = "";

        /// <summary>Reached only by going out of this area and back in through other areas (AreaRoutes, F7, 0.0.56), or null.</summary>
        public AreaRoute Route;

        /// <summary>", via 1 ladder", ", via 2 other areas", ", beyond doors", or "".</summary>
        public string Via => BehindBlocks ? ", behind switching blocks" : Beyond ? ", no known way there yet" : Route != null ? $", via {Route.Phrase}" : ViaWarps == 0 ? "" : $", via {ViaLegs}";

        /// <summary>A landmark (Terminal, exit, stairs, named door, ladder) of this map with no known way there yet: listed anyway (0.0.59).</summary>
        public bool Beyond;

        /// <summary>Shut off now only by switching blocks: reached once the blocks drop (0.0.227, MarkBehindBlocks); listed.</summary>
        public bool BehindBlocks;

        /// <summary>The far end of a ladder whose near end the player can walk to: left out of the list (0.0.59).</summary>
        public bool Redundant;

        /// <summary>A ladder end (door table movetype 5): "Ladder up" / "Ladder down" (0.0.59).</summary>
        public bool Ladder;
        public int LadderDir;           // +1 up, -1 down, 0 not known

        /// <summary>"Ladder up": the game's place name for it ("Ladder"), or the mod's word, and where it takes the player.</summary>
        private string LadderLabel
        {
            get
            {
                // The game's own prompt for it, "Climb Ladder" or "Descend Ladder" (PANELMES 6 / 7, 0.0.75; Artemis626, 13 Oct
                // 2026: ladders into other areas had lost their way since 0.0.74); else the place name and the mod's up / down.
                string prompt = LadderDir > 0 ? FieldScript.PanelText(ClimbPrompt) : LadderDir < 0 ? FieldScript.PanelText(DescendPrompt) : "";
                if (prompt.Length > 0)
                    return prompt;
                return (Name.Length > 0 ? Name : "Ladder") + (LadderDir > 0 ? " up" : LadderDir < 0 ? " down" : "");
            }
        }

        private const int ClimbPrompt = 6, DescendPrompt = 7;

        /// <summary>
        /// A landmark, listed from anywhere in a dungeon area (Artemis626, 17 Oct 2026, 0.0.90: fourteen unidentifiable doors reachable
        /// from any point made the list confusing): a door or room the game names (Terminal, S-Terminal, Stone Cave, Mysterious
        /// Wall; Name from its place pad) or an exit to the overworld. Its way is said ("via 2 doors"), or "beyond doors" when none
        /// is known. Everything else (plain doors, ladders, item boxes, people, events) is listed only where the player can walk to
        /// it. Replaces 0.0.59's set (named doors, exits, ladders, "exit" doors) and 0.0.55's listing of every point through warps.
        /// </summary>
        /// <summary>The way on Shift+End chose here (WayOn, 0.0.118): listed across rooms like a landmark until the player leaves the area.</summary>
        public bool Guide;

        public bool Landmark => Guide || !Warp && !AwayWarp && !Ladder && !Jump && (Kind == PoiKind.Door && (Name.Length > 0 || ToWorld || DoorKind == "exit" || DoorKind == "to exit") || Kind == PoiKind.Place && Name.Length > 0 && !PlaceExamine);

        /// <summary>The way through door pairs or warps to a point not yet known as a landmark (decided after "to exit", 0.0.91).</summary>
        internal List<Warp> HeldLegs;
        internal List<Warp> Legs;   // the warps, ladders and door pairs taken on the way, when reached through them (0.0.132, WayOn)

        /// <summary>In the list: reachable, or a landmark listed beyond doors.</summary>
        public bool Listed => Reachable || Beyond || BehindBlocks;

        /// <summary>
        /// In the Pages list (0.0.251): reachable, behind switching blocks, or the way on Shift+End chose. A landmark with no known
        /// way there is no longer listed (Artemis626, 7 Dec 2026: Shinjuku Medical Center, field 15 area 4, listed the S-Terminal
        /// and Healing Room doors a floor below, "no known way there yet", crowding the filters). Listed (above) still serves the
        /// way on's own fall-back to a landmark beyond doors.
        /// </summary>
        public bool InPages => Reachable || BehindBlocks || Beyond && Guide;

        /// <summary>The names of other volumes merged into this one (a door listed twice at one spot), for AreaRoutes.</summary>
        public List<string> Aliases = new List<string>();

        /// <summary>Its volume name and those of the volumes merged into it.</summary>
        public IEnumerable<string> Names => new[] { ResName }.Concat(Aliases);

        /// <summary>"explored" or "empty", or "".</summary>
        public string State => Explored ? "explored" : Empty ? "empty" : "";

        /// <summary>
        /// Where a plain door leads (0.0.78; Artemis626, 14 Oct 2026, options 1 and 2): the game's name of the field it leads into
        /// (FldNameData.GetFieldName, known before any visit; DestinationIsField), else the location banner the game showed on
        /// arriving through it (ExploredDoors.DestinationOf), unless that is the banner shown here. "" when not known.
        /// </summary>
        public string Destination = "";
        public bool DestinationIsField;

        /// <summary>The game's narration of the event that greets the player behind the door, with the flags of now (0.0.84;
        /// ExploredDoors.BehindLine): Kabukicho Prison's cells, "No one is here", then "This is the hole that the Manikin jumped
        /// into" once the Digging Manikin has dug it. "" when none is known.</summary>
        public string Behind = "";
        /// <summary>The Kagutsuchi Tower's 167F doors (0.0.196): the Reason whose door it is, "Reason: Shijima" (PointsOfInterest.ReasonDoors).</summary>
        public string Reason = "";

        /// <summary>An explored door: what the player's own exploration shows behind it, "leads to unexplored doors" or "nothing
        /// new behind it" (AreaRoutes.LeadsOf, 0.0.164); "" when not known.</summary>
        public string Leads = "";

        /// <summary>A door walked into (movetype 2) at the end of a run of steep, shallow steps into another area of this field:
        /// an escalator (Ikebukuro's East Hall, 14 Oct 2026; Artemis626 chose the word). EscalatorDir +1 up, -1 down, 0 not known.</summary>
        public bool Escalator;
        public int EscalatorDir;

        private string DoorWord => Escalator ? (EscalatorDir > 0 ? "Escalator up" : EscalatorDir < 0 ? "Escalator down" : "Escalator") : "Door";

        /// <summary>A door with no place name of its own: "Door", "Escalator up" (not a warp, ladder, jump, exit or world entrance).</summary>
        private bool PlainDoor => Kind == PoiKind.Door && !Jump && !Warp && !AwayWarp && !Ladder && !ToWorld && !World && Name.Length == 0;

        /// <summary>The door table's kind as said: "exit" is left out when the field it leads into is named.</summary>
        private string ShownKind => DestinationIsField && DoorKind == "exit" ? "" : DoorKind;

        /// <summary>"Explored door to East Hall 1F, passage", "Door to Mantra's Headquarters", "Escalator up, passage" (Artemis626,
        /// 14 Oct 2026: "explored" before the door); inside a sentence the mod's words in lower case, the game's names as they are.</summary>
        private string DoorPhrase(bool inSentence)
        {
            string word = DoorWord + Num(NumberGroup.Door);
            string lower = char.ToLowerInvariant(word[0]) + word.Substring(1);
            string head = Explored ? (inSentence ? "explored " : "Explored ") + lower : inSentence ? lower : word;
            string kind = ShownKind;
            return head + (Destination.Length > 0 ? " to " + Destination : "") + (kind.Length > 0 ? ", " + kind : "")
                   + (Reason.Length > 0 ? ", " + Reason : "")
                   + (Explored && Leads.Length > 0 ? ", " + Leads : "")
                   + (Behind.Length > 0 ? ": " + Behind : "");
        }

        /// <summary>Page Up / Page Down: "Explored door, room", "Door, passage", "Explored door to B10", "Item box, empty".</summary>
        public bool NextStep;            // the Obelisk time puzzle's next tile (TimePuzzle, 0.0.98): the only point listed
        public string StepAnswer = "";   // the answer its question needs ("No"), or ""

        /// <summary>"Next step: Time passed quickly", "Next step: Will you go back? Answer No." (Artemis626 chose "Next step", 20 Oct 2026).</summary>
        private string StepPhrase(bool inSentence)
        {
            string what = Detail.Length > 0 ? Detail : "Story event";
            string answer = StepAnswer.Length == 0 ? "" : (what.EndsWith("?") || what.EndsWith(".") ? " " : ". ") + "Answer " + StepAnswer;
            return (inSentence ? "next step: " : "Next step: ") + what + answer;
        }

        public string Spoken => NextStep ? StepPhrase(false)
            : PlainDoor ? DoorPhrase(false)
            : Label + (State.Length > 0 ? ", " + State : "") + (DoorKind.Length > 0 ? ", " + DoorKind : "") + (Reason.Length > 0 ? ", " + Reason : "");

        /// <summary>The label inside a sentence: game names and "Soul" keep their capitals, the mod's own words do not;
        /// "explored door", "empty item box"; a door with a kind as on Page Up: "explored door, room".</summary>
        public string InSentence => NextStep ? StepPhrase(true)
            : DoorEvent ? "door" + Num(NumberGroup.Door) + DoorEventWords + (DoorKind.Length > 0 ? ", " + DoorKind : "")
            : Action ? Spoken   // the game's own words keep their capitals: "Walking to Examine: There's a switch"
            : Kind == PoiKind.Event ? (Slide ? "slide" : Story ? "story event" : Name.Length > 0 ? "event, " + Name : "event")
            : PlainDoor ? DoorPhrase(true)
            : DoorKind.Length > 0 || ToWorld ? Spoken.ToLowerInvariant()
            : Kind == PoiKind.Door && World && Name.Length > 0 ? "entrance to " + Name + (Mark.Length > 0 ? ", " + Mark : "")   // 0.0.187 (Artemis626): "walking to entrance to Asakusa"
            : (State.Length > 0 ? State + " " : "") + (Name.Length > 0 || Soul || Demon ? Label : Label.ToLowerInvariant());

        /// <summary>Something beyond the plain label is known (End says it first).</summary>
        public bool HasDetail => State.Length > 0 || DoorKind.Length > 0 || Destination.Length > 0 || Behind.Length > 0 || Leads.Length > 0;

        /// <summary>Doors only: the in-reach check uses fldEveHit.OldHitDoor, which resets on leaving the volume (gFldEveRngIdx does not).</summary>
        public bool IsDoorLike => Kind == PoiKind.Door || Kind == PoiKind.Place;

        /// <summary>How close a reachable cell must be. A door sits in its wall: usable doors had walkable cells within about
        /// 75 units; Medical Center door 01d_06, whose volume lies behind the wall, had none nearer than 115 and never fired
        /// (0.0.23 test). A person or a box stands in furniture (the Soul's goal cell was 135 away, 0.0.21 test).</summary>
        public float ReachRadius => IsDoorLike ? 95f : 250f;

        /// <summary>A door's volume footprint in X and Z (gEvnRngBox.vtx), when it has a box: the game fires the door when the player
        /// enters it, so a walkable cell inside it (VolumeMargin around) is in reach whatever the distance to the centre.</summary>
        public bool HasBox;
        public float BoxX0, BoxX1, BoxZ0, BoxZ1;
        /// <summary>The volume's own shape, turned by its facing (WarpMap.ZoneOf; 0.0.160): story events are gone round by it, not by
        /// the upright rectangle BoxX0..BoxZ1, which for a turned shadow covers whole rooms.</summary>
        public WalkGrid.Zone Shape;
        /// <summary>An action volume as big as a room (a lift platform: the Obelisk 99F's 01eve_09, 2000 across; 0.0.105): reached,
        /// walked to and arrived at by its box, as a door is.</summary>
        public bool Big;
        internal const float VolumeMargin = 30f;

        /// <summary>
        /// Whether a walk ending at (x, z) reaches the target: within ReachRadius of its centre, or for a door inside its volume
        /// footprint. The Underground Mall stairs (field 17 area 1, 01d_01, 3 Oct 2026) have a 600-wide volume centred on the
        /// stairs' central divider: the nearest walkable cells (65 clear of the divider) lay 105 from the centre and the way
        /// out was "not reachable" (0.0.49). 0.0.140: action volumes too (Jump Off, Examine), fired on confirm anywhere inside them.
        /// </summary>
        internal bool NearVolume(float x, float z)
        {
            if ((IsDoorLike || Big || Action) && HasBox && x >= BoxX0 - VolumeMargin && x <= BoxX1 + VolumeMargin && z >= BoxZ0 - VolumeMargin && z <= BoxZ1 + VolumeMargin)
                return true;
            return (x - X) * (x - X) + (z - Z) * (z - Z) <= ReachRadius * ReachRadius;
        }
    }

    /// <summary>
    /// Points of interest of the current area, from fldEveHit.gEvnRng and its gEvnRngBox:
    /// - doors: type 10 named "NNd_MM", and type-10 event volumes ("NNeve_MM", the elevator) that have a place pad;
    ///   a door is named with the game's own text, FldNameData.GetBasyoName(fieldID, basyo) of the place pad in front of it:
    ///   a small horizontal polygon with Attr 0x1000 and a Basyo number (area 5: Terminal, Healing Room, Elevator), the
    ///   polygon that makes the location banner name the room when the player steps into the door volume;
    /// - people: an NPC index (box npcIdx) whose fld_Npc.fldNpc entry is not Type 999; "Soul" when its object is
    ///   "shinentai(Clone)" (the speaker name the game shows for them), "Demon" when it has no object;
    /// - item boxes: box TakaraIdx 0 or more, or an NPC of Type 999 ("itembox1").
    /// Other story triggers ("NNeve_MM") are invisible and left out. Unnamed things get the mod's own category words. Page Up / Page Down move the selection (nearest first) and speak kind, distance in
    /// metres (game units / 100) and compass direction (north = +Z, the game's compass).
    /// On the world map (0.0.39) the same list is read: doors are entrances named by their place pads ("Yoyogi Park
    /// entrance"), heights are not spoken, and from 0.0.41 only reachable points are listed, as in dungeons.
    /// </summary>
    internal static class PointsOfInterest
    {
        private static readonly Regex DoorName = FieldData.DoorVolume;
        private static readonly Regex EventName = FieldData.EventVolume;
        private const float PadReach = 300f;      // a place pad this close to a door names it
        // An event volume takes a place's name only from a pad it lies on: the place's own triggers sit on it (0 to 32 in all
        // 67 dumps to 11 Oct 2026: the overworld entrance rings, the basement elevator, Ginza), things beside a place lie off
        // it. The Assembly of Nihilo B12 switches (field 20 area 19, 01eve_01, 02, 06, "Examine") lie 180 to 240 from a
        // ladder's pad, took its name and were dropped as copies of the ladder door (11 Oct 2026, 21:28 session); 0.0.68
        // measured from the door instead and would have listed the overworld rings as events.
        private const float EventOnPad = 100f;
        // A door the game jumps down through: door table movetype 4, whose handlers (tobiwarp_label, tobi2warp_label in every
        // field script; fldWap.fldDoor_Find2 case 4) wait on prompt 3, "Jump Off" (ETC_EN PANELMES_L0003).
        private const int JumpMoveType = 4, JumpPrompt = 3, LadderMoveType = 5;

        // Ways a sighted player picks by eye, marked after the game's own prompt (Artemis626's words; the others stay unmarked
        // for exploration). The Obelisk 61F to 70F (field 31 area 5): five cubes in a row at z 1250, 01eve_05 to 01eve_13 west to
        // east; each rides its rail (path_hoji_03 to 07) to an end point on 70F (006_01eve_NN: 01pos_06, 08, 10, 12, 14). Only
        // 01eve_07's, 01pos_08 at -250 3250, lies on the platform of the lift to 77F (01eve_26, 6 metres on; dump 20 Oct
        // 21:04:46), the second cube from the left facing north (Artemis626, 20 Oct 2026, after much trial and error).
        /// <summary>The Labyrinth of Amala: field 40 (the entrance, "Labyrinth of Amala") and its Kalpas from 41 ("First Kalpa",
        /// dumps 22 Oct 2026), taken as 41 to 45.</summary>
        internal static bool Labyrinth(int field) => field >= 40 && field <= 45;
        private const int LabyrinthSwitchPad = 5;   // BASYO41_L0005 to BASYO45_L0005 "Switch"; field 40 has pads 1 to 3 only

        // ---- The Kagutsuchi Tower's 167F doors (0.0.196; Artemis626, 25 Nov 2026) ----
        // Field 32: the hub, area 0, has four doors at the 167F level (y -3600) on the cardinal axes, each paired with door
        // 01d_03 of one route area, which the route's lift (01eve_01 / 02) reaches from 162F; only the door of the player's Reason
        // opens, and the game says so nowhere. Read offline (f032.bf, 001_start): flag 146 puts the arrival at 01pos_31 (north),
        // 147 at 01pos_32 (west), 145 at 01pos_29 (east), none of them at 01pos_33 (south); AppMedia's tower chart: "Yosuga east,
        // Musubi west, Shijima north, other south" (https://appmedia.jp/?p=5582803). The player (no Reason) opened the south one.
        // The game's words for the Reasons (F032INF_L0010 to L0012); "none" is the mod's (Artemis626 kept it, 25 Nov 2026). Door table rows
        // (F032.WAP): area 1 01d_03 to 01pos_04 (0, 6450), area 4 to 01pos_08 (-6450, 0), area 7 to 01pos_11 (0, -6450), area 10
        // to 01pos_15 (6450, 0); back: 01d_04, 01d_08, 01d_11, 01d_15.
        private static readonly Dictionary<(int Field, int Area, string Volume), string> ReasonDoors = new Dictionary<(int, int, string), string>
        {
            [(32, 1, "01d_03")] = "Shijima",
            [(32, 0, "01d_04")] = "Shijima",
            [(32, 4, "01d_03")] = "Musubi",
            [(32, 0, "01d_08")] = "Musubi",
            [(32, 7, "01d_03")] = "none",
            [(32, 0, "01d_11")] = "none",
            [(32, 10, "01d_03")] = "Yosuga",
            [(32, 0, "01d_15")] = "Yosuga",
        };

        private static readonly Dictionary<(int Field, int Area, string Volume), string> WayMarks = new Dictionary<(int, int, string), string>
        {
            [(31, 5, "01eve_07")] = "to elevator for next floor",
        };

        // ---- The Diet Building's statue room (0.0.190; Artemis626, 23 Nov 2026) ----
        // East Wing 1F (field 33 area 23): eight "Examine" statues; the voice asks to find its "true self". Sighted players look
        // for the statue whose floor reflection shows no figure (Samurai Gamers, Game8), which leads to Mot. Read offline
        // (f033.bf): 024_start, while flag 1687 is off, sets 1687, clears 1688 to 1691 and sets one of them at random; the
        // true statue is 01eve_01 with 1688, 01eve_03 with 1689, 01eve_05 with 1690, 01eve_06 with 1691 (it sets 1686 and
        // 2327); 01eve_02, 04, 07, 08 are never true. A wrong pick clears 1687 (a new draw on the next entry) and
        // 024_randcallfield sends the player away. The true one says ", true statue" (mod words, Artemis626 kept them) while 1687 is on
        // and 1686 off.
        private static readonly (string Volume, int Flag)[] TrueStatues = { ("01eve_01", 1688), ("01eve_03", 1689), ("01eve_05", 1690), ("01eve_06", 1691) };
        private const int StatueDrawn = 1687, StatueFound = 1686;
        internal const string TrueStatueWords = "true statue";

        /// <summary>The heights of the area's event volumes (01eve_NN) standing at p's spot, p's own included (LiftIcons pairs stacked lifts by them).</summary>
        private static List<float> SpotHeights(Il2CppReferenceArray<fldResHead_t> ranges, int n, Vector4 p)
        {
            var ys = new List<float>();
            for (int k = 0; k < n; k++)
            {
                fldResHead_t r = ranges[k];
                if (r?.sisei == null || r.resourceType != 10 || !EventName.IsMatch(r.resourceName ?? ""))
                    continue;
                Vector4 q = r.sisei.pos;
                if (Math.Abs(q.x - p.x) <= 150f && Math.Abs(q.z - p.z) <= 150f)
                    ys.Add(q.y);
            }
            return ys;
        }

        /// <summary>"Examine 2": the game's prompt, then the point's number (none without a prompt).</summary>
        private static string WithNumber(string prompt, string number) => prompt.Length > 0 ? prompt + number : prompt;

        private static string StatueMark(fldGlobalWork_t gb, string name)
        {
            if (gb.fieldID != 33 || gb.areaID != 23)
                return "";
            try
            {
                if (!EventBit.evtBitCheck(StatueDrawn) || EventBit.evtBitCheck(StatueFound))
                    return "";
                foreach (var (volume, flag) in TrueStatues)
                    if (volume == name && EventBit.evtBitCheck(flag))
                        return ", " + TrueStatueWords;
            }
            catch
            {
            }
            return "";
        }

        // The Labyrinth entrance's shafts (field 40 area 0; Artemis626, 2 Nov 2026: five "Hole" points told apart only by sight). Each
        // one's procedure (001_01eve_02 to 06, f040.bf) ends in FLD_CALL_WAPEX 66 to 70, the door rows whose u10 is the Kalpa's field
        // (41 to 45; the 20:59:50 dump's door table): the point says the game's name of that field ("to First Kalpa").
        private static readonly Dictionary<(int Field, int Area, string Volume), int> KalpaShafts = new Dictionary<(int, int, string), int>
        {
            [(40, 0, "01eve_02")] = 41,
            [(40, 0, "01eve_03")] = 42,
            [(40, 0, "01eve_04")] = 43,
            [(40, 0, "01eve_05")] = 44,
            [(40, 0, "01eve_06")] = 45,
            // Each Kalpa's last shaft down (0.0.174; jumped 18 Nov 2026 21:11:06, 22:08:44, 22:36:32 and landed in fields 43, 44, 45).
            [(42, 1, "01eve_02")] = 43,
            [(43, 28, "01eve_01")] = 44,
            [(44, 1, "01eve_02")] = 45,
        };

        /// <summary>Event volumes the last Build left out because their script has nothing to do now (for the log).</summary>
        internal static readonly List<string> Skipped = new List<string>();
        // Larger place polygons are whole rooms, not door pads. Ginza's door pads are 800 x 400 (field 19, 4 Oct 2026: the Terminal,
        // Rag's Jewelry and the Cathedral lost their names and were taken for plain doors, "explored"); Shibuya's were under 700.
        private const float PadMaxSize = 1000f;
        // 0.0.161: or a long thin pad: Mifunashiro's S-Terminal pad (field 35 area 4, basyo 2, polygon #264) is 1100 by 600, and its
        // door 01d_03 was a plain "Door, passage" (Artemis626, 7 Nov 2026). Over all saved dumps this admits only it and field 18
        // area 2's basyo 5 (600 by 1110); every pad admitted before stays.
        private const float PadMaxLong = 1200f, PadMaxArea = 700000f;

        private static int _selected = -1;     // gEvnRng index
        private static int _field = int.MinValue, _area = int.MinValue;

        internal static Poi Selected { get; private set; }

        /// <summary>
        /// The current area's points of interest, nearest first, each marked Reachable from the player through the walk
        /// grid (all marked reachable when there is no grid here).
        /// </summary>
        internal static List<Poi> Build(fldGlobalWork_t gb)
        {
            using var probe = Capture.PerfProbe.Time(Capture.PerfProbe.PagesList);
            float px = gb.playerX, py = gb.playerY, pz = gb.playerZ;
            // The world map has its own walking map from 0.0.41 (WalkGrid, world-map walls); 0.0.39 listed everything there.
            bool world = FieldState.WorldMap(gb);
            bool grid = WalkGrid.Ensure(gb.fieldID, gb.areaID, px, gb.playerY, pz);
            var list = new List<Poi>();
            string here = Menus.AnnouncementReader.LocationText;   // a learned destination equal to this banner says nothing new
            Il2CppReferenceArray<fldResHead_t> ranges = fldEveHit.gEvnRng;
            Il2CppReferenceArray<putevebox_s> boxes = fldEveHit.gEvnRngBox;
            Il2CppReferenceArray<fldNpc_tag> npcs = fld_Npc.fldNpc;
            int n = ranges == null ? 0 : Math.Min(fldEveHit.gEvnRngNum, ranges.Length);
            int npcCount = npcs == null ? 0 : Math.Min(fld_Npc.fldNpcNum, npcs.Length);
            List<CollisionPoly> pads = PlacePads();
            Skipped.Clear();
            // Each door's, ladder's, box's and action's own number (1.0.7, setting PointNumbers); empty when off.
            Dictionary<int, (NumberGroup Group, int Number)> numbers = PointNumbers.Of(gb,
                (_, at, isEvent) =>
                {
                    string place = PlaceName(gb.fieldID, pads, at.x, at.y, at.z, isEvent ? EventOnPad : PadReach, out int pad);
                    return isEvent && Labyrinth(gb.fieldID) && pad == LabyrinthSwitchPad ? "" : place;   // the Labyrinth's switches are actions
                },
                DoorName.IsMatch, EventName.IsMatch);
            for (int i = 0; i < n; i++)
            {
                fldResHead_t h = ranges[i];
                if (h == null || h.sisei == null)
                    continue;
                string name = h.resourceName ?? "";
                putevebox_s box = boxes != null && i < boxes.Length ? boxes[i] : null;
                PoiKind? kind = null;
                Vector4 p = h.sisei.pos;
                int basyo = -1;
                string placeName = h.resourceType == 10 ? PlaceName(gb.fieldID, pads, p.x, p.y, p.z, EventName.IsMatch(name) ? EventOnPad : PadReach, out basyo) : "";
                // The Labyrinth's switches (0.0.149; Artemis626, 3 Nov 2026: the Third Kalpa's area 6 listed them as rooms) stand on
                // the game's "Switch" pad (place name 5 in every Kalpa, BASYO41_L0005 to BASYO45_L0005): they are actions, as the
                // switches of area 5 with no pad are, so the pad's name is not taken.
                if (Labyrinth(gb.fieldID) && EventName.IsMatch(name) && basyo == LabyrinthSwitchPad)
                    placeName = "";
                bool soul = false;
                bool demon = false;
                int takara = box != null && box.TakaraIdx >= 0 ? box.TakaraIdx : -1;
                if (h.resourceType == 10 && DoorName.IsMatch(name))
                    kind = PoiKind.Door;
                else if (h.resourceType == 10 && EventName.IsMatch(name) && placeName.Length > 0)
                    kind = PoiKind.Place;   // the basement elevator; dropped below when a real door already has the name
                else if (h.resourceType == 10 && EventName.IsMatch(name) && !(world && (RoomSized(box) || box != null && box.sizez == 0f)))
                    kind = PoiKind.Event;   // a story volume: Loki and his room's door in Nyx's Lounge (01eve_01 "Talk", 01eve_03 "Open Door"), 0.0.53
                // The overworld's flat event planes are crossed, not gone to (field 3's 01eve_07 to 14 set the encounter table,
                // fldCommand_FLD_SET_ENCOUNT): every one in the dumps was left out before 0.0.100 (as "room-sized", by the padded
                // corners) and stays out.
                else if (box != null && box.TakaraIdx >= 0)
                    kind = PoiKind.ItemBox;
                else if (box != null && box.npcIdx >= 0 && box.npcIdx < npcCount && npcs[box.npcIdx] != null)
                {
                    fldNpc_tag npc = npcs[box.npcIdx];
                    GameObject obj = npc.fldObj;
                    if (!Shown(npc))
                        continue;   // a hidden NPC the story has not placed yet (basement npc_hoji_01, 0.0.24 test)
                    if (NpcSwitchedOff(gb, npc))
                    {
                        Skipped.Add($"{name} gone: the game's NPC switch for held object {npc.hojiID} is off");
                        continue;
                    }
                    kind = npc.Type == 999 ? PoiKind.ItemBox : PoiKind.Person;
                    soul = obj != null && (obj.name ?? "").StartsWith("shinentai", StringComparison.Ordinal);
                    demon = obj == null;
                    if (npc.Type == 999)
                        takara = npc.ItemBoxIdx;
                }
                // 0.0.191: a door-named volume the door table has no row for, whose area file names a script procedure, is an event:
                // the Diet Building's conference room (field 33 area 28) starts the boss fight from 01d_03, a strip 500 wide across
                // the room, running 029_01eve_01 (flag 1681; Data/ScriptNames.txt); 0.0.174 dropped it as a dead door.
                if (kind == PoiKind.Door && !world && DoorTable.HasNoRows(gb.fieldID, gb.areaID, name) && FieldScript.HasProcedure(gb.areaID, name))
                    kind = PoiKind.Event;
                if (kind == null)
                {
                    if (h.resourceType == 10 && EventName.IsMatch(name))
                        Skipped.Add(RoomSized(box) ? $"{name} room-sized, an area trigger on the overworld" : $"{name} a flat plane on the overworld");   // said since 0.0.100: the 52F tiles went silently
                    continue;
                }
                // A room-sized event volume is an area trigger unless its script is an action (0.0.105, below): the Obelisk 99F's
                // lift 01eve_09 ("Ride", to the next floor) is a platform 2000 across and was left out as a trigger; in every dump
                // it is the only room-sized volume whose script is an action (one other is a story trigger).
                // 0.0.160: in dungeons by the volume's turned shape: a long strip or a plane is no room (the Red Temple's shadows: area
                // 12's sight line 01eve_09, a plane 2400 long at yaw 166, and area 16's 01eve_06, a box 1800 by 300 at yaw -78, were
                // left out as area triggers by their upright rectangles, so routes never went round them).
                bool roomSized = kind == PoiKind.Event && (world ? RoomSized(box) : RoomSizedTurned(box, p, i));
                // What the volume's own script does now (FieldScript, 0.0.71; Artemis626, 12 Oct 2026: "Event" was too vague,
                // switches and jump-offs are actions): an action is spoken with the game's prompt and narration, a story event
                // as such, and one with nothing to do now (played already, or off in the game's on/off table) is left out.
                ScriptVerdict script = null;
                // The Labyrinth of Amala's holes (0.0.109) are places named by their pad ("Hole"); their script says whether the
                // way is open: "The hole is blocked" (the dry run, 22 Oct 2026, 13:56:50) until the story flag of that Kalpa.
                string placeDetail = "";
                if (kind == PoiKind.Place && !world && Labyrinth(gb.fieldID) && EventName.IsMatch(name))
                {
                    ScriptVerdict v = FieldScript.Classify(gb.areaID, name);
                    if (v.Outcome == ScriptOutcome.Action)
                        placeDetail = v.Detail;
                    if (KalpaShafts.TryGetValue((gb.fieldID, gb.areaID, name), out int kalpa))
                    {
                        string to = WhereAmI.FieldName(kalpa);
                        if (to.Length > 0)
                            placeDetail += (placeDetail.Length > 0 ? ", " : "") + "to " + to;
                    }
                }
                // A named spot whose script only asks to examine it (0.0.254; Artemis626, 8 Dec 2026: Shinjuku Medical Center's Vending
                // Machine, place pad BASYO15_L0017 on event volume 02eve_08, "Examine: The vending machine isn't working", was listed
                // under Rooms): an action, not a room, and no landmark.
                bool placeExamine = false;
                if (kind == PoiKind.Place && !world && !Labyrinth(gb.fieldID) && EventName.IsMatch(name))
                {
                    ScriptVerdict v = FieldScript.Classify(gb.areaID, name);
                    placeExamine = v.Outcome == ScriptOutcome.Action && v.Prompt == Poi.ExaminePrompt;
                }
                if (kind == PoiKind.Event && !world)
                {
                    if (!FieldScript.VolumeOn(gb.fieldID, gb.areaID, name))
                    {
                        Skipped.Add($"{name} off in the game's on/off table");
                        continue;
                    }
                    script = FieldScript.Classify(gb.areaID, name);
                    if (roomSized && script.Outcome != ScriptOutcome.Action)
                    {
                        Skipped.Add($"{name} room-sized, an area trigger ({script})");
                        continue;
                    }
                    // No procedure for it in the field's script: the game has nothing to run there (0.0.78; Artemis626, 14 Oct 2026:
                    // Talk prompts in the Mantra Headquarters prison that did nothing). 01eve_04 of field 24 areas 13 and 14 was kept
                    // as "Event, Talk" from a prompt learned while a prisoner stood beside it; the only such volumes in 92 dumps.
                    // Unless the game's door table lists it: then it is a door with an event's name (0.0.87; Artemis626, 16 Oct 2026:
                    // the Ikebukuro Tunnel's stairs were missing). Field 26 area 0's 01eve_01 (movetype 2, walked into, to area 1,
                    // the "Platform"), area 1's 01eve_01 / 02 / 03 (to areas 0, 18, 19). The prison phantoms are not in the table.
                    if (script.Outcome == ScriptOutcome.Missing && script.Reason == "no such procedure"
                        && DoorTable.MoveTypeOf(gb.fieldID, gb.areaID, name) >= 0)
                    {
                        kind = PoiKind.Door;
                        script = null;
                    }
                    else if (script.Outcome == ScriptOutcome.Missing && script.Reason == "no such procedure")
                    {
                        Skipped.Add($"{name} {script}");
                        continue;
                    }
                    // 0.0.163: the 0.0.71 safety net (a volume whose prompt was once seen stayed listed though the dry run found
                    // nothing to do) is gone. Across the 20 archived sessions it held one volume only: Nyx's Lounge's 01eve_01
                    // (field 19 area 6), Loki's "Talk" from before he left, a phantom event (Artemis626, 11 Nov 2026).
                    // 0.0.185: an event volume whose scene is played and whose door-table row a story flag has switched on is a
                    // door now (the Diet Building's 01eve_02 after the statue scene, flag 1672: Artemis626, 22 Nov 2026, the door
                    // vanished with the event).
                    if (script != null && script.Outcome == ScriptOutcome.Inactive && DoorTable.GatedRowOn(gb.fieldID, gb.areaID, name))
                    {
                        kind = PoiKind.Door;
                        script = null;
                    }
                    if (script != null && script.Outcome == ScriptOutcome.Inactive)
                    {
                        Skipped.Add($"{name} {script}");
                        continue;
                    }
                }
                // A door volume the door table has no row for, in any flag state: the game does nothing there (0.0.174; Fourth
                // Kalpa B2's 01d_06, listed as "Door" in the middle of a corridor, 18 Nov 2026).
                if ((kind == PoiKind.Door || kind == PoiKind.Place) && !world && FieldData.DoorVolume.IsMatch(name)
                    && DoorTable.HasNoRows(gb.fieldID, gb.areaID, name))
                {
                    Skipped.Add($"{name} has no row in the door table");
                    continue;
                }
                // A door the game jumps down through (door table movetype 4: Assembly of Nihilo B12's 01d_03, 01d_05, 01d_06 land
                // on B13; the game's prompt "Jump Off", 11 Oct 2026, 21:55:14): an action, not a room (Artemis626, 12 Oct 2026).
                bool jump = kind == PoiKind.Door && !world && DoorTable.MoveTypeOf(gb.fieldID, gb.areaID, name) == JumpMoveType;
                bool walkIn = kind == PoiKind.Door && !world && WarpMap.IsWalkIn(gb, i);
                bool awayWarp = kind == PoiKind.Door && !world && !walkIn && WarpMap.IsAwayWarp(gb, i);
                bool generic = kind == PoiKind.Door && placeName.Length == 0 && !world;   // world map entrances lead to places, not rooms
                int toField = kind == PoiKind.Door && !world ? DoorTable.ToField(gb.fieldID, gb.areaID, name) : -1;
                bool toWorld = toField > 0 && FieldState.WorldMapField(toField);

                VolumeSpan(box, gb.playerY, out float floorY, out float nx, out float nz, out float[] otherFloors);
                bool doorLike = kind == PoiKind.Door || kind == PoiKind.Place;
                bool hasBox = Footprint(box, out float bx0, out float bx1, out float bz0, out float bz1);
                // The world map: the ground under the volume, never the player's height. Shibuya's volume 01d_03 is 400 tall, so
                // from the low south (Soul 01npc_02, y about -1420) the player's height lay in its span and became the floor
                // to reach, 400 below the entrance: "not reachable" (3 Oct 14:10). Offline (tools/worldgrid.pl FLOOR=under,
                // Shinjuku dumps): the ground under each entrance's centre is within 8 of the walking map's nearest cell.
                if (world && doorLike && CollisionCache.FloorUnder(p.x, p.y, p.z, out float ground, groundOnly: true) != null)
                    floorY = ground;
                else if (world && doorLike && !float.IsNaN(floorY))
                    floorY = BoxBottom(box);
                // Where a plain door leads, and whether it is an escalator (0.0.78).
                string destination = "", behind = "";
                bool destinationIsField = false, escalator = false;
                int escalatorDir = 0;
                if (generic && !toWorld && !jump && !awayWarp)
                {
                    if (toField >= 0 && toField != gb.fieldID)
                        destinationIsField = (destination = WhereAmI.FieldName(toField)).Length > 0;
                    if (destination.Length == 0)
                    {
                        string learned = ExploredDoors.DestinationOf(gb.fieldID, gb.areaID, name);
                        if (!learned.Equals(here, StringComparison.OrdinalIgnoreCase))
                            destination = learned;
                    }
                    // The Labyrinth of Amala (0.0.109, Artemis626 chose it, 22 Oct 2026): its areas have no names and its doors all
                    // said "Door"; the game's door table says which area each leads to before any visit: the area's name where the
                    // game has one, else "area N" (the game's area number). 0.0.149: the area's name is the banner learned through
                    // any door into it; the game's own area-name table is a list of floors there, not indexed by area
                    // (FldNameData.GetAreaName(43, 7) gives AREA43_L0007 "Burial Chamber" for a corridor whose banner is "B3":
                    // Artemis626, 3 Nov 2026).
                    // 0.0.172 (Artemis626, 17 Nov 2026: early areas' landmarks are not named): elsewhere too for a door already
                    // gone through, since doors walked before 0.0.78 (14 Oct 2026) never learned a destination (Shibuya's Club
                    // Inferno door, 17/6/01d_02, first learned on 17 Nov at 16:37:19).
                    if (destination.Length == 0 && (Labyrinth(gb.fieldID) || ExploredDoors.IsExplored(gb.fieldID, gb.areaID, name))
                        && DoorTable.Leads(gb.fieldID, gb.areaID, name, out int lf, out int la)
                        && lf == gb.fieldID && la >= 0 && la != gb.areaID)
                    {
                        // 0.0.164 (Artemis626's A1, 12 Nov 2026): no "area N" any more: the game's area numbers are loading chunks
                        // (the Fourth Kalpa's Hell's Maze is one grid split into areas 19 to 22). An area whose banner is not
                        // known yet (never entered: the 11 Nov 2026 "area 22" and "area 19") says only "Door"; the banner is learned
                        // on the first arrival and then names every door into that area.
                        destination = ExploredDoors.BannerOfArea(lf, la);
                        if (!Labyrinth(gb.fieldID) && destination.Equals(here, StringComparison.OrdinalIgnoreCase))
                            destination = "";   // the floor's own name says nothing outside the Labyrinth
                    }
                    escalator = EscalatorAt(gb, name, p.x, p.z, float.IsNaN(floorY) ? p.y + 100f : floorY, out escalatorDir);
                    behind = ExploredDoors.BehindLine(gb.fieldID, gb.areaID, name);
                }
                numbers.TryGetValue(i, out (NumberGroup Group, int Number) number);
                string promptNumber(NumberGroup g) => number.Number > 0 && number.Group == g ? " " + number.Number : "";
                list.Add(new Poi
                {
                    Index = i,
                    Number = number.Number,
                    NumberGroup = number.Group,
                    Kind = kind.Value,
                    ResName = name,
                    Guide = !world && WayOn.IsMarked(gb.fieldID, gb.areaID, name),
                    Name = kind == PoiKind.Door || kind == PoiKind.Place ? placeName : kind == PoiKind.Event ? ExploredDoors.PromptOf(gb.fieldID, gb.areaID, name) : "",
                    Soul = soul,
                    Demon = demon,
                    PlaceExamine = placeExamine,
                    X = p.x,
                    Y = p.y,
                    Z = p.z,
                    FloorY = float.IsNaN(floorY) ? (doorLike ? p.y + 100f : p.y) : floorY,
                    OtherFloors = world ? Array.Empty<float>() : otherFloors,
                    NX = doorLike ? nx : 0f,
                    NZ = doorLike ? nz : 0f,
                    Crossing = !world && !doorLike && script?.Outcome == ScriptOutcome.Story && box != null && box.sizez == 0f && nx * nx + nz * nz > 0.25f,
                    CX = nx,
                    CZ = nz,
                    Distance = (float)Math.Sqrt((p.x - px) * (p.x - px) + (p.z - pz) * (p.z - pz)),
                    Explored = generic && !toWorld && ExploredDoors.IsExplored(gb.fieldID, gb.areaID, name),   // an exit to the overworld is used again and again: never "explored" (Artemis626, 0.0.45)
                    Warp = kind == PoiKind.Door && !world && WarpMap.TouchWarp(gb, i) != null,
                    AwayWarp = awayWarp,
                    WalkIn = walkIn,
                    Empty = kind == PoiKind.ItemBox && Opened(takara),
                    World = world,
                    ToWorld = toWorld,
                    HasBox = hasBox,
                    Big = roomSized,
                    BoxX0 = bx0,
                    BoxX1 = bx1,
                    BoxZ0 = bz0,
                    BoxZ1 = bz1,
                    Shape = WarpMap.ZoneOf(box, p, i, out _),
                    DoorKind = generic && !toWorld && !jump && !awayWarp ? DoorTable.KindOf(gb.fieldID, gb.areaID, name) : "",
                    Destination = destination,
                    DestinationIsField = destinationIsField,
                    Behind = behind,
                    Reason = ReasonDoors.TryGetValue((gb.fieldID, gb.areaID, name), out string reason) ? "Reason: " + reason : "",
                    Escalator = escalator,
                    EscalatorDir = escalatorDir,
                    Jump = jump,
                    Action = script?.Outcome == ScriptOutcome.Action || jump,
                    Story = script?.Outcome == ScriptOutcome.Story,
                    Prompt = (jump ? WithNumber(FieldScript.PanelText(JumpPrompt), promptNumber(NumberGroup.Jump)) : script?.Outcome == ScriptOutcome.Action ? WithNumber(script.PromptText, promptNumber(NumberGroup.Action)) : "")
                             + (WayMarks.TryGetValue((gb.fieldID, gb.areaID, name), out string way) ? " " + way : "") + StatueMark(gb, name)   // "Ride to elevator for next floor"
                             + (script?.Outcome == ScriptOutcome.Action && script.Prompt == LiftIcons.RidePrompt ? LiftIcons.Mark(gb, name, p, SpotHeights(ranges, n, p)) : ""),   // "Ride, lift goes up" (0.0.206)
                    Detail = script?.Outcome == ScriptOutcome.Action ? script.Detail
                             : script?.Outcome == ScriptOutcome.Story ? FieldScript.FirstNarration(gb.areaID, name) : placeDetail,   // 0.0.97: the tile's narration ("Time passed quickly")
                    ScriptNote = script?.ToString() ?? "",
                });
                Poi added = list[list.Count - 1];
                if (added.Kind == PoiKind.Event && added.Story && added.Detail.Length == 0 && FieldScript.IsSlide(gb.areaID, name))
                    added.Slide = true;
                if (added.Kind == PoiKind.Event && script?.Outcome == ScriptOutcome.Action && script.Prompt == Poi.OpenDoorPrompt && !world
                    && !DoorTable.HasNoRows(gb.fieldID, gb.areaID, name))   // the tunnel's "It won't open from this side" backs have no row: stay actions
                {
                    added.DoorEvent = true;
                    added.DoorKind = DoorTable.KindOf(gb.fieldID, gb.areaID, name, anyFlag: true);
                }
            }

            // Event volumes next to doors carry the door's place name ("Room A203"): keep one only when no real door has
            // that name nearby. Doors listed twice at one spot (two volumes) are merged.
            var kept = new List<Poi>();
            foreach (Poi q in list)
            {
                if (q.Kind == PoiKind.Place && list.Any(d => d.Kind == PoiKind.Door && d.Name == q.Name && Near(d, q, 800f)))
                    continue;
                if (q.Kind == PoiKind.Event && list.Any(d => d.Kind == PoiKind.Door && Near(d, q, 100f)))
                    continue;   // a story volume on a door: the door is listed
                Poi same = kept.FirstOrDefault(d => d.Kind == q.Kind && Near(d, q, 20f) && Math.Abs(d.Y - q.Y) < 50f);
                if (same != null)
                {
                    same.Aliases.Add(q.ResName);
                    same.Explored |= q.Explored;   // either volume of a door listed twice may be the one gone through
                    same.Empty |= q.Empty;
                    same.ToWorld |= q.ToWorld;
                    if (same.DoorKind.Length == 0)
                        same.DoorKind = q.DoorKind;
                    if (same.Destination.Length == 0)
                    {
                        same.Destination = q.Destination;
                        same.DestinationIsField = q.DestinationIsField;
                    }
                    if (!same.Escalator && q.Escalator)
                    {
                        same.Escalator = true;
                        same.EscalatorDir = q.EscalatorDir;
                    }
                    if (same.ToWorld)
                    {
                        same.DoorKind = "";   // "Exit to overworld" already says it
                        same.Explored = false;
                    }
                    continue;
                }
                // A warp's own volume and margin are kept out of the grid: WarpMap.RouteTo below decides for it.
                if (grid && q.WalkIn)
                    q.Reachable = WarpMap.WalkInRegions(gb, q.Index).Contains(WalkGrid.RegionAt(px, py, pz));
                else if (grid && q.AwayWarp)
                    // Its volume and AvoidMargin round it are kept out of the grid (0.0.88): the ring just outside counts.
                    q.Reachable = q.HasBox && WalkGrid.ReachableInRect(px, py, pz, q.BoxX0 - AwayWarpRing, q.BoxZ0 - AwayWarpRing,
                                                                       q.BoxX1 + AwayWarpRing, q.BoxZ1 + AwayWarpRing, q.FloorY);
                else if (grid)
                {
                    // A door-like volume: a reachable cell inside its footprint (plus margin) at its floor decides first. When none
                    // is, another floor inside the volume's height span may be the one walked on to it, and becomes the target
                    // (0.0.94): the Assembly of Nihilo lays one floor sheet at y 0 under whole areas, and doors at the top of ramps
                    // were "beyond doors" (area 24, the Terminal door) or listed but "No path." (area 13, door 01d_03, 16:41:46:
                    // the nearest cell at y 0 was 175 short, beside the ramp). Only then the radius test round the point.
                    bool inRect(float y) => WalkGrid.ReachableInRect(px, py, pz, q.BoxX0 - Poi.VolumeMargin, q.BoxZ0 - Poi.VolumeMargin,
                                                                    q.BoxX1 + Poi.VolumeMargin, q.BoxZ1 + Poi.VolumeMargin, y);
                    // 0.0.140: an action volume too (Jump Off, Examine): the Black Temple 2F Jump Off 01eve_01 (field 34 area 6) is centred
                    // 1000 2400 beyond a tall wall at x 1200; only its box reaches the ledge (cells from x 1275), 275 from its centre.
                    bool boxed = (q.IsDoorLike || q.Big || q.Action) && q.HasBox;
                    q.Reachable = boxed && inRect(q.FloorY);
                    if (!q.Reachable && boxed && !q.Warp)
                        foreach (float alt in q.OtherFloors)
                            if (inRect(alt))
                            {
                                Log.Detail($"[Nav:Poi] {q.ResName}: reachable on its floor at y {alt:0} (not at y {q.FloorY:0}).");
                                q.FloorY = alt;
                                q.Reachable = true;
                                break;
                            }
                    if (!q.Reachable)
                        q.Reachable = !q.Warp && WalkGrid.ReachableNear(px, py, pz, q.X, q.FloorY, q.Z, q.ReachRadius);
                }
                kept.Add(q);
            }
            if (grid && !world)
                FarSidesOfPairs(gb, kept, px, py, pz);
            if (!world)
                MarkLadders(gb, kept);
            // Beyond warps (0.0.52): a point no walk reaches may be reached by taking warps (Artemis626, 4 Oct 2026: parts of the Amala
            // Network were missing from the list until the player stood in them). From 0.0.55 ladders and same-area doors too (the Ginza
            // underpass, 5 Oct 2026: its rooms in one area are joined by ladders, and everything past one was left out).
            if (grid && !world && WarpMap.All(gb.fieldID, gb.areaID).Any(w => w.HasDest))
                foreach (Poi q in kept.Where(q => !q.Reachable))
                {
                    List<Warp> legs = WarpMap.RouteTo(gb, q);
                    if (legs != null && legs.Count > 0 && !q.Landmark)
                        q.HeldLegs = legs;   // a "to exit" door is known only below
                    else if (legs != null)   // through door pairs or warps: landmarks only (0.0.90)
                    {
                        q.Reachable = true;
                        q.ViaWarps = legs.Count;   // 0: walked to (a warp next to the player's part of the area)
                        q.ViaLegs = WarpMap.Phrase(legs);
                        q.Legs = legs;
                    }
                }
            // Beyond other areas (0.0.56, F7): a part of this area joined to the player's only through other areas, by doors the
            // player has gone through (Ginza underpass area 4, 5 Oct 2026). Also learns this area's door links for later routes.
            if (grid && !world)
                AreaRoutes.Mark(gb, kept);
            // Dungeons only: on the world map unreachable entrances stay left out (Artemis626, 16 Oct 2026: listing them would fill
            // every overworld zone with places out of reach; 0.0.85 tried it and was reverted in 0.0.86).
            if (!world)
                MarkLaddersAndExits(gb, kept);
            // Exits and doors to exits are landmarks too (Artemis626, 17 Oct 2026, 0.0.91): "to exit" is known only now.
            foreach (Poi q in kept.Where(q => !world && !q.Reachable && !q.Redundant && q.Landmark))
            {
                if (q.HeldLegs != null)
                {
                    q.Reachable = true;
                    q.ViaWarps = q.HeldLegs.Count;
                    q.ViaLegs = WarpMap.Phrase(q.HeldLegs);
                    q.Legs = q.HeldLegs;
                }
                else
                    q.Beyond = true;
            }
            if (world)
                MarkSharedEntrances(gb, list);
            if (grid && !world && WalkGrid.BlockedBySwitch > 0)
                MarkBehindBlocks(kept, px, py, pz);
            if (grid && !world)
            {
                ListResetWarps(gb, kept);
                // The story events still listed (not played yet) are gone round by routes where another way exists (0.0.120).
                // 0.0.130: not those whose every path only puts the player just past them (Yoyogi Park's unguarded catwalks).
                // 0.0.160: by each volume's turned shape (Artemis626, 6 Nov 2026, 14:51: Home from area 16's door 01d_22 to 01d_17
                // walked west then south through the shadow box 01eve_05, 1400 by 400 at yaw 56; its upright rectangle held 01d_17
                // itself, so the walk counted the box as the target's own and crossed it freely. Offline, dump 14:54:13 with the
                // six shadows turned: 01pos_22 and 01d_17 share the room's south-east part).
                WalkGrid.SetSoftZones(kept.Where(q => q.Kind == PoiKind.Event && q.Story && q.HasBox && !PassThrough(gb, q)).Select(q =>
                {
                    WalkGrid.Zone zone = q.Shape;
                    zone.Id = q.Index;
                    return zone;
                }).ToList());
            }
            else
                WalkGrid.SetSoftZones(new List<WalkGrid.Zone>());
            foreach (Poi q in kept)
                q.Category = CategoryOf(q, gb);
            return kept.OrderBy(q => q.Distance).ToList();
        }

        /// <summary>
        /// Artemis626, 6 Oct 2026 (after Matador):
        /// - ladders are their own kind, said "Ladder up" or "Ladder down" from where their landing lies; the far end of a ladder
        ///   the player can walk to is left out ("Ladder door, here, downstairs, via 1 ladder" was the top of the ladder in front);
        /// - Terminal doors, stairs and other exits, and every named door, are always listed while on this map, even when no way
        ///   there is known yet (Ginza's stairs to the overworld and the underpass Terminal were missing): ", beyond doors";
        /// - a door into a room whose only way on is an exit says so: "Door, to exit".
        /// </summary>
        /// <summary>
        /// A same-area door pair stands on both sides of one thin wall: Second Kalpa area 7 (field 42, 23 Oct 2026, 15:36) has
        /// 01d_13 at x 3800 and 01d_14 at 4000, 200 wide each, the wall at 3900, and its footprint test (box plus VolumeMargin)
        /// passed for both from one side, so the doors of the next rooms were listed as walkable (Artemis626: about 7 doors in a
        /// room with 3). The game's own landing decides (0.0.114): going through the partner puts the player in front of this door,
        /// in its room; when no walk from here reaches that landing, this door is the far side, and the warp routes below decide
        /// for it as for any point in another room (plain doors left out, landmarks "via 1 door").
        /// </summary>
        // ---- Story events that only let the player through (0.0.130) ----
        // Yoyogi Park's High Pixie square (field 16 area 11; Artemis626, 28 Oct 2026, 21:51 session): every catwalk is a story
        // volume, but which ones send the player off follows the formation flag 1123. A guarded catwalk puts the player at the
        // square's entrance (01pos_11) or in another area (CALL_FIELD2 to the Terminal room, area 12, or the ring, area 13); an
        // unguarded one turns the formation and puts the player just past itself (01pos_41 to 01pos_52, about 200 away). Counting
        // both as obstacles, the way on always found the south door cheaper than the west door and looped through the ring
        // (21:53:38, 21:55:11, 21:56:32). A story event whose every placement is in this area within PassReach of its volume, with at
        // least one placement, is no obstacle; one that places no one (the Amala Network 2's barrier souls) stays one.
        private const float PassReach = 600f;
        private static readonly Dictionary<string, (long At, bool Pass)> PassCache = new Dictionary<string, (long, bool)>();
        private static readonly System.Diagnostics.Stopwatch PassClock = System.Diagnostics.Stopwatch.StartNew();

        private static bool PassThrough(fldGlobalWork_t gb, Poi q)
        {
            string key = $"{gb.fieldID}/{gb.areaID}/{q.ResName}";
            long now = PassClock.ElapsedMilliseconds;
            if (PassCache.TryGetValue(key, out var hit) && now - hit.At < 500)
                return hit.Pass;
            List<List<(int AreaPlus1, string Point)>> paths = FieldScript.Placements(gb.areaID, q.ResName);
            bool pass = false;
            string why = "no script";
            if (paths != null)
            {
                float cx = (q.BoxX0 + q.BoxX1) / 2f, cz = (q.BoxZ0 + q.BoxZ1) / 2f;
                var placed = paths.SelectMany(p => p).ToList();
                pass = placed.Count > 0;
                why = placed.Count == 0 ? "places no one" : "";
                var distinct = placed.Distinct().ToList();
                bool allHere = distinct.All(t => t.AreaPlus1 == 0 || t.AreaPlus1 == gb.areaID + 1);
                bool unknownSpot = false;
                foreach ((int areaPlus1, string point) in distinct)
                {
                    bool here = areaPlus1 == 0 || areaPlus1 == gb.areaID + 1;
                    float x = 0, z = 0;
                    bool found = here && WarpMap.PointXZ(point, out x, out z);
                    float d = found ? (float)Math.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)) : float.MaxValue;
                    why += $"{(why.Length > 0 ? ", " : "")}{point}{(here ? (found ? $" {d:0} away" : " (not found)") : $" in area {areaPlus1 - 1}")}";
                    if (!here || (found && d > PassReach))
                        pass = false;
                    unknownSpot |= here && !found;
                }
                // Yoyogi Park's area file keeps no point table at run time (dump 22:10:44: none; every point "not found", 22:07:52):
                // there a passage is told by its two landings, one on each side (01pos_51 / 01pos_52, chosen by the side walked in
                // from), and a send-off by its one (the entrance 01pos_11, or the loop room's 01pos_04 in area 6; f016.bf offline).
                if (pass && unknownSpot && !(allHere && distinct.Count >= 2))
                    pass = false;
            }
            if (!PassCache.TryGetValue(key, out var old) || old.Pass != pass)
                Log.Detail($"[Nav:Poi] Story event {q.ResName} in field {gb.fieldID} area {gb.areaID}: {(pass ? "lets the player through, not avoided" : "avoided")} ({why}).");
            PassCache[key] = (now, pass);
            return pass;
        }

        private static void FarSidesOfPairs(fldGlobalWork_t gb, List<Poi> kept, float px, float py, float pz)
        {
            foreach (Poi q in kept.Where(q => q.Kind == PoiKind.Door && q.Reachable && !q.Warp))
            {
                Warp w = WarpMap.At(gb, q.Index);
                Warp partner = w?.Partner;
                if (w == null || w.Touch || w.Ladder || partner == null || !partner.HasBeside)
                    continue;
                if (WalkGrid.ReachableNear(px, py, pz, partner.BesideX, partner.BesideY, partner.BesideZ, PairLandingReach))
                    continue;
                q.Reachable = false;
                Log.Detail($"[Nav:Poi] {q.ResName}: the far side of a door pair (its room, by {partner.Name}'s landing at " +
                         $"{FieldData.F(partner.BesideX)} {FieldData.F(partner.BesideZ)}, is not walkable from here).");
            }
        }

        /// <summary>
        /// Points no walk reaches now that a walk would reach with every switching block open (0.0.227, WalkGrid state 3): listed
        /// "behind switching blocks" instead of left out or "no known way there yet". Artemis626, 3 Dec 2026: on the Kagutsuchi
        /// Tower's 444F (field 37 area 19) each tile drops the next block, and the list held only the first tile, as if the road
        /// did not exist until the game drew it. The same tests as the reach above, on the "blocks open" flood.
        /// </summary>
        private static void MarkBehindBlocks(List<Poi> kept, float px, float py, float pz)
        {
            int n = 0;
            foreach (Poi q in kept.Where(q => !q.Reachable && !q.Redundant))
            {
                bool open;
                if (q.AwayWarp)
                    open = q.HasBox && WalkGrid.ReachableInRectBlocksOpen(px, py, pz, q.BoxX0 - AwayWarpRing, q.BoxZ0 - AwayWarpRing,
                                                                          q.BoxX1 + AwayWarpRing, q.BoxZ1 + AwayWarpRing, q.FloorY);
                else
                {
                    bool boxed = (q.IsDoorLike || q.Big || q.Action) && q.HasBox;
                    open = boxed && WalkGrid.ReachableInRectBlocksOpen(px, py, pz, q.BoxX0 - Poi.VolumeMargin, q.BoxZ0 - Poi.VolumeMargin,
                                                                       q.BoxX1 + Poi.VolumeMargin, q.BoxZ1 + Poi.VolumeMargin, q.FloorY);
                    if (!open && !q.Warp)
                        open = WalkGrid.ReachableNearBlocksOpen(px, py, pz, q.X, q.FloorY, q.Z, q.ReachRadius);
                }
                if (!open)
                    continue;
                q.BehindBlocks = true;
                q.Beyond = false;
                n++;
            }
            if (n > 0 && Log.Detailed)
                Log.Detail($"[Nav:Poi] {n} points behind switching blocks: " +
                         string.Join(", ", kept.Where(q => q.BehindBlocks).Select(q => q.ResName)) + ".");
        }

        private const float PairLandingReach = 75f;
        private const float TwinReach = 500f;   // 0.0.192: a same-named landmark this near and walked to stands for one beyond doors

        /// <summary>
        /// Nothing listed: the warps that fire when walked into and that the player can walk up to are listed (0.0.120). The
        /// Amala Network 2's soul room (27 Oct 2026, 13:39:22 "All, 0") was sealed by its souls' barriers, and its only way out,
        /// the side warps back to the start, were never listed: a touch warp is marked walked to only by the warp routes, which
        /// run only where some warp's arrival is known, and these two have none ("01pos_01 not found").
        /// </summary>
        private static void ListResetWarps(fldGlobalWork_t gb, List<Poi> kept)
        {
            if (kept.Any(q => q.Reachable))   // 0.0.121: reachable, not listed (a landmark "beyond doors" is listed)
                return;
            int start = WalkGrid.RegionAt(gb.playerX, gb.playerY, gb.playerZ);
            if (start < 0)
                return;
            foreach (Poi q in kept.Where(q => q.Warp))
            {
                if (!WarpMap.TargetRegions(gb, q).Contains(start))
                    continue;
                q.Reachable = true;
                Log.Detail($"[Nav:Poi] {q.ResName}: nothing else can be reached, the warp walked up to is listed.");
            }
        }   // the landing lies 150 in front of the door, past the 46 clearance

        /// <summary>Ladders: their own kind, up or down (0.0.59); marked before the landmark rule, which leaves ladders out (0.0.90).</summary>
        private static void MarkLadders(fldGlobalWork_t gb, List<Poi> kept)
        {
            foreach (Poi q in kept.Where(q => q.Kind == PoiKind.Door))
            {
                // A ladder into another area is not in WarpMap (same-area moves only): the door table's movetype says ladder
                // (0.0.74; the cube hall's 01d_04, 12 Oct 2026, 21:28: listed as "Door, passage", left out while not reachable,
                // so the player did not find it straight ahead). Its far end is in the other area: no up or down.
                Warp w = WarpMap.At(gb, q.Index);
                bool ladder = w != null ? w.Ladder : DoorTable.MoveTypeOf(gb.fieldID, gb.areaID, q.ResName) == LadderMoveType;
                if (!ladder)
                    continue;
                q.Ladder = true;
                int way = DoorTable.LadderWay(gb.fieldID, gb.areaID, q.ResName);   // the game's own (union03), any destination
                q.LadderDir = way != 0 ? way : WarpMap.LadderDirection(gb, q.Index);
                q.DoorKind = "";
                q.Explored = false;
            }
        }

        private static void MarkLaddersAndExits(fldGlobalWork_t gb, List<Poi> kept)
        {
            // The far side of a same-area door is the same door (0.0.62): Ginza area 1, 8 Oct 2026, 21:04:00, through 01d_04 into the
            // exit corridor, the Doors list held 01d_05 (2 metres, the door just come through) and 01d_04 "via 1 door" (its other
            // side, in the hall). Left out like a ladder's far end while its own side is walked to.
            foreach (Poi q in kept.Where(q => q.Kind == PoiKind.Door && q.Reachable && q.ViaWarps > 0
                                              && WarpMap.At(gb, q.Index) is Warp w && !w.Touch && w.Partner != null))
            {
                Warp partner = WarpMap.At(gb, q.Index)?.Partner;
                if (partner != null && kept.Any(o => o.Index == partner.Index && o.Reachable && o.ViaWarps == 0 && o.Route == null))
                {
                    q.Reachable = false;
                    q.Redundant = true;
                }
            }
            // 0.0.192: a named landmark beyond doors whose twin of the same name stands within TwinReach and is walked to is the
            // same place seen from the other side: the Assembly of Nihilo's Marunouchi Entrance (field 20 area 24) has the Terminal
            // room's two doors 200 apart, 01d_03 (in, walkable) and 01d_04 (its inner side); map order put 01d_04 first, so Page Up
            // said "Terminal door, beyond doors" and Home "No known way there yet" (Artemis626, 24 Nov 2026, 22:25).
            foreach (Poi q in kept.Where(q => !q.Reachable && !q.Redundant && q.Landmark && q.Name.Length > 0))
            {
                if (kept.Any(o => o != q && o.Reachable && o.Kind == q.Kind && o.Name == q.Name
                                  && (o.X - q.X) * (o.X - q.X) + (o.Z - q.Z) * (o.Z - q.Z) <= TwinReach * TwinReach))
                {
                    q.Redundant = true;
                    Log.Detail($"[Nav:Poi] {q.ResName} ({q.Name}) left out: its twin of the same name is walked to nearby.");
                }
            }
            foreach (Poi q in kept.Where(q => !q.Reachable && !q.Redundant && q.Landmark))
                q.Beyond = true;

            // Same-area doors that land in a room holding an exit the player cannot otherwise walk to (Ginza area 2, 01d_08).
            List<Poi> exits = kept.Where(q => (q.ToWorld || q.DoorKind == "exit") && (q.ViaWarps > 0 || q.Beyond)).ToList();
            if (exits.Count == 0)
                return;
            foreach (Poi q in kept.Where(q => q.Kind == PoiKind.Door && !q.Warp && !q.Ladder && !q.ToWorld && q.DoorKind != "exit"))
            {
                Warp w = WarpMap.At(gb, q.Index);
                if (w == null || !w.HasDest)
                    continue;
                int landing = WalkGrid.RegionAt(w.DestX, w.DestY, w.DestZ);
                if (landing >= 0 && exits.Any(e => WarpMap.TargetRegions(gb, e).Contains(landing)))
                {
                    q.DoorKind = "to exit";
                    q.Explored = false;
                }
            }
        }

        private static PoiCategory CategoryOf(Poi q, fldGlobalWork_t gb)
        {
            switch (q.Kind)
            {
                case PoiKind.ItemBox:
                    return PoiCategory.ItemBoxes;
                case PoiKind.Person:
                    return q.Demon ? PoiCategory.Demons : PoiCategory.Souls;
                case PoiKind.Place:
                    return q.PlaceExamine ? PoiCategory.Actions : GameExitName(q.Name) ? PoiCategory.Exits : PoiCategory.Rooms;
                case PoiKind.Event:
                    return q.DoorEvent ? PoiCategory.Doors : q.Action ? PoiCategory.Actions : PoiCategory.Events;
            }
            if (q.Jump && q.Prompt.Length > 0)
                return PoiCategory.Actions;
            if (q.Warp || q.AwayWarp)
                return PoiCategory.Warps;
            if (q.Ladder)
                return PoiCategory.Ladders;
            if (q.ToWorld)
                return PoiCategory.Exits;
            if (q.World)
                return PoiCategory.Doors;
            string kind = q.Name.Length == 0 ? q.DoorKind : DoorTable.KindOf(gb.fieldID, gb.areaID, q.ResName);
            if (kind == "exit" || GameExitName(q.Name))
                return PoiCategory.Exits;
            if (kind == "room" || (q.Name.Length > 0 && kind != "passage"))
                return PoiCategory.Rooms;
            return PoiCategory.Doors;
        }

        /// <summary>
        /// The game names this spot an exit on its place pad: "Exit" (BASYO11_L0009 and in most fields), "Ginza Exit", "Underpass:
        /// Waseda Exit" (0.0.254; Artemis626, 8 Dec 2026: Shinjuku Medical Center area 1's "Exit door" 01d_04, the way out after
        /// Forneus, leads to the lobby, area 19, so the door table calls it a passage, and it was listed under Rooms).
        /// </summary>
        private static bool GameExitName(string name) =>
            name.Length > 0 && (name.Equals("Exit", StringComparison.OrdinalIgnoreCase) || name.EndsWith(" Exit", StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// Whether a point shows under a filter: its own category only, every point under All. 0.0.218 also listed named-room doors
        /// under Doors; Artemis626, 7 Dec 2026 (0.0.251): Doors and Rooms stay apart, only All holds both.
        /// </summary>
        internal static bool InFilter(Poi q, PoiCategory f) => f == PoiCategory.All || (f == PoiCategory.Unexplored ? IsUnexplored(q) : q.Category == f);

        /// <summary>
        /// The Unexplored filter (1.0.3; players' request, Artemis626 18 Dec 2026: a setting, off by default): the doors, rooms and
        /// ladders of this area not yet gone through in this save file (ExploredDoors), so "where haven't I been?" is one filter
        /// away. Not on the world map, whose entrances are used again and again. A point can be under its own filter and this one.
        /// </summary>
        private static bool IsUnexplored(Poi q)
        {
            if (q.World || (q.Category != PoiCategory.Doors && q.Category != PoiCategory.Rooms && q.Category != PoiCategory.Ladders))
                return false;
            // Landmarks with a game name (Terminal, shops, the Cathedral, the Fountain, named rooms) are left out: Artemis626,
            // 18 Dec 2026, after the first test (Shibuya's Fountain and Cathedral were in it); doors to other areas stay.
            if (q.Landmark && q.Name.Length > 0)
                return false;
            fldGlobalWork_t gb = fldGlobal.fldGb;
            return gb != null && !q.Names.Any(n => ExploredDoors.IsExplored(gb.fieldID, gb.areaID, n));   // either volume of a door listed twice
        }

        /// <summary>Whether Shift+Page Up / Down offers the Unexplored filter here: its setting is on, and not on the world map.</summary>
        private static bool UnexploredOffered(fldGlobalWork_t gb) => (Config.UnexploredFilter?.Value ?? false) && !FieldState.WorldMap(gb);

        private static readonly string[] CategoryNames = { "All", "Doors", "Rooms", "Exits", "Warps", "Ladders", "Souls", "Demons", "Item boxes", "Actions", "Events", "Unexplored" };

        /// <summary>The filter's name; on the world map the Doors filter is "Entrances" (Artemis626, 23 Nov 2026, 0.0.187).</summary>
        private static string FilterName(fldGlobalWork_t gb, PoiCategory c) => c == PoiCategory.Doors && FieldState.WorldMap(gb) ? "Entrances" : CategoryNames[(int)c];

        /// <summary>
        /// Whether an NPC is in the world: its object (fldNpc_tag.fldObj) is active. The basement keeps npc_hoji_01 (hojiID
        /// 1, a Soul model) with its object inactive: the game never fires its hit, its collision box (Attr 0x80) does not stop
        /// the player, and walking to it ended in a spin (0.0.24 test).
        /// An NPC with no object at all is shown: the talking demons of the annex (14:07 and 14:30 sessions, 2 Oct 2026:
        /// "01npc_01" in area 12, "01npc_02" in area 13, "02npc_01"; tType 1, tCamera 2, fldObj null) were left out as hidden,
        /// while the game spoke them as "Demon".
        /// </summary>
        /// <summary>
        /// A held-object NPC (hojiID above 0) the game has switched off: fldGlobal.fldGbChkNpc(field, area + 1, hojiID) not 0,
        /// as for its collision (CollisionCache). The Mantra Headquarters prison (field 24 area 14, dump 14 Oct 2026, 15:47:32):
        /// the area's start procedure removes the freed prisoners npc_hoji_01 to 03 (no model, collision size 0, "NPCs off [1 2
        /// 3]"), but their NPC records stay and were listed as "Demon"; walks to them ended "Near the Demon." (0.0.78). In 92
        /// dumps no NPC with its object shown is switched off.
        /// </summary>
        private static bool NpcSwitchedOff(fldGlobalWork_t gb, fldNpc_tag npc)
        {
            try
            {
                return npc.hojiID > 0 && fldGlobal.fldGbChkNpc(gb.fieldID, gb.areaID + 1, npc.hojiID) != 0;
            }
            catch
            {
                return false;
            }
        }

        internal static bool Shown(fldNpc_tag npc)
        {
            if (npc == null)
                return false;
            GameObject obj = npc.fldObj;
            return obj == null || obj.activeInHierarchy;
        }

        /// <summary>
        /// From a volume's box corners (gEvnRngBox.vtx; all zero for people): the player's height when it lies in the box's height span, else the box bottom (NaN without a box), and its horizontal facing (boxnml; basement doors point out to the corridor).
        /// The annex gate's Pixie volume 01eve_01 has its centre at y 200, below the floor (doors: -100), and was left out as
        /// unreachable while the game fired its "Talk" from the floor at y 0 (21:31 session).
        /// </summary>
        private static void VolumeSpan(putevebox_s box, float playerY, out float floorY, out float nx, out float nz, out float[] otherFloors)
        {
            floorY = float.NaN;
            otherFloors = Array.Empty<float>();
            FieldData.BoxFacing(box, out nx, out nz);
            if (box == null)
                return;
            Il2CppStructArray<Vector4> vtx = box.vtx;
            int corners = FieldData.BoxCorners(box);
            if (corners == 0)
                return;
            float lo = float.MaxValue, hi = float.MinValue, spread = 0f, cx = 0f, cz = 0f;
            for (int k = 0; k < corners; k++)
            {
                Vector4 v = vtx[k];
                lo = Math.Min(lo, v.y);
                hi = Math.Max(hi, v.y);
                spread += Math.Abs(v.x) + Math.Abs(v.z);
                cx += v.x / corners;
                cz += v.z / corners;
            }
            if (spread < 1f)
                return;   // no box (size 0 0 0)
            // Y points down: hi is the bottom of the box. Where the volume has a floor at the player's own height, the game's hit
            // can fire where the player stands: that height. Otherwise the volume's own floor, the one nearest the middle of its
            // span; else the bottom (the stairwell's 1F door seen from 2F must stay downstairs). 0.0.74: the player's height
            // counted whenever it lay within 50 of the span, from anywhere: in the Nihilo corridor (field 20 area 29, 12 Oct
            // 21:12:00) the player at y -2, 33 metres away, made the White Treasure Room door's floor -2, nearer the base floor
            // (y 50) under the raised corridor than the corridor itself (y -150): "no known way there yet".
            bool InSpan(float y) => y >= lo - 50f && y <= hi + 50f;
            if (InSpan(playerY) && CollisionCache.FloorUnder(cx, playerY, cz, out float atPlayer, groundOnly: true, upOnly: true) != null
                && Math.Abs(atPlayer - playerY) <= PlayerOnFloor)
                floorY = playerY;
            else if (CollisionCache.FloorUnder(cx, (lo + hi) / 2f, cz, out float own, groundOnly: true, upOnly: true) != null && InSpan(own))
                floorY = own;
            else
                floorY = hi;
            // 0.0.94: every other floor under the volume within its span, tried when the chosen one is not reachable. The
            // Assembly of Nihilo's Marunouchi Entrance (field 20 area 24, dump 19 Oct 17:03:49) lies on one floor sheet at y 0
            // under the whole area (#0); its Terminal door 01d_03 stands at the top of a ramp (#2, about 30 up). From the
            // ring at y 0 the sheet under the door was chosen, whose cells beside the ramp are walled in: "beyond doors".
            float chosen = floorY;
            otherFloors = CollisionCache.FloorsUnder(cx, cz, groundOnly: true, upOnly: true)
                .Where(y => InSpan(y) && Math.Abs(y - chosen) > 20f).Distinct().ToArray();
        }

        /// <summary>
        /// Asakusa's overworld (field 5) has fifteen entrances the game names alike ("Asakusa entrance"), in separate pieces of a
        /// spiral round Mifunashiro (Artemis626, 19 Oct 2026: the game's own design). Each gets its direction and distance from
        /// the Mifunashiro entrance (Artemis626 chose this, 19 Oct): "Asakusa entrance, 10 metres south of Mifunashiro". Where
        /// two would say the same (01d_03 and 01d_04, both 10 metres south), they take the 16-point direction
        /// ("south-south-west"). The anchor is the entrance whose door leads to Mifunashiro's field; its name is the game's.
        /// </summary>
        private static void MarkSharedEntrances(fldGlobalWork_t gb, List<Poi> all)
        {
            Poi anchor = all.FirstOrDefault(q => q.Kind == PoiKind.Door && q.Name.Length > 0
                                                 && DoorTable.ToField(gb.fieldID, gb.areaID, q.ResName) == MifunashiroField);
            if (anchor == null)
                return;
            List<Poi> shared = all.Where(q => q.Kind == PoiKind.Door && q != anchor && q.Name.Length > 0)
                .GroupBy(q => q.Name).Where(g => g.Count() > 2).SelectMany(g => g).ToList();
            string Words(Poi q, bool fine)
            {
                float bearing = Angles.Bearing(anchor.X, anchor.Z, q.X, q.Z);
                string dir = fine ? Fine16[(int)Math.Round(Angles.Mod360(bearing) / 22.5) % 16] : Angles.CompassWord(bearing);
                double metres = Math.Round(Math.Sqrt((q.X - anchor.X) * (q.X - anchor.X) + (q.Z - anchor.Z) * (q.Z - anchor.Z)) / 100.0);
                return $"{metres} {(metres == 1 ? "metre" : "metres")} {dir} of {anchor.Name}";
            }
            foreach (Poi q in shared)
                q.Mark = Words(q, false);
            foreach (var same in shared.GroupBy(q => q.Name + "|" + q.Mark).Where(g => g.Count() > 1))
                foreach (Poi q in same)
                    q.Mark = Words(q, true);
        }

        private const int MifunashiroField = 35;   // door table: Asakusa overworld 01d_19 leads to field 35 (dump 19 Oct 2026, 16:10:50)
        private static readonly string[] Fine16 = { "north", "north-north-east", "north-east", "east-north-east", "east", "east-south-east",
            "south-east", "south-south-east", "south", "south-south-west", "south-west", "west-south-west", "west", "west-north-west",
            "north-west", "north-north-west" };

        private const float PlayerOnFloor = 10f;   // the player stands about 2 above the floor (y -2 on the floor at 0)
        private const float AwayWarpRing = 90f;    // WalkGrid.AvoidMargin 45 plus a cell and a half: the walkable ring round a kept-out warp

        /// <summary>A story volume as big as a room (more than 1500 across): a trigger for walking into an area, not a thing to go to.</summary>
        private static bool RoomSized(putevebox_s box)
            => Footprint(box, out float x0, out float x1, out float z0, out float z1) && (x1 - x0 > 1500f || z1 - z0 > 1500f);

        /// <summary>
        /// A story volume as big as a room by its turned shape (dungeons, 0.0.160): more than 1500 along one side and more than 400
        /// along the other. A strip or a plane is crossed, not a room entered.
        /// </summary>
        private static bool RoomSizedTurned(putevebox_s box, Vector4 centre, int index)
        {
            if (FieldData.BoxCorners(box) == 0)
                return false;
            WalkGrid.Zone zone = WarpMap.ZoneOf(box, centre, index, out _);
            float a = zone.HalfWidth * 2f, b = zone.HalfDepth * 2f;
            return Math.Max(a, b) > 1500f && Math.Min(a, b) > 400f;
        }

        /// <summary>A volume's box footprint in X and Z (gEvnRngBox.vtx); false without a box (all zero for people).</summary>
        private static bool Footprint(putevebox_s box, out float x0, out float x1, out float z0, out float z1)
        {
            x0 = z0 = float.MaxValue;
            x1 = z1 = float.MinValue;
            Il2CppStructArray<Vector4> vtx = box?.vtx;
            int corners = FieldData.BoxCorners(box);
            if (corners == 0)
                return false;
            for (int k = 0; k < corners; k++)
            {
                x0 = Math.Min(x0, vtx[k].x); x1 = Math.Max(x1, vtx[k].x);
                z0 = Math.Min(z0, vtx[k].z); z1 = Math.Max(z1, vtx[k].z);
            }
            return x1 - x0 + z1 - z0 > 1f;
        }

        /// <summary>The bottom of a volume's box (the largest vtx y; Y points down). VolumeSpan has checked the box is real.</summary>
        private static float BoxBottom(putevebox_s box)
        {
            float hi = float.MinValue;
            Il2CppStructArray<Vector4> vtx = box.vtx;
            for (int k = 0; k < FieldData.BoxCorners(box); k++)
                hi = Math.Max(hi, vtx[k].y);
            return hi;
        }

        /// <summary>
        /// Whether the game has opened item box takaraIdx (gEvnRngBox.TakaraIdx, fldNpc_tag.ItemBoxIdx: the same number in every
        /// dump): its fld_Npc.gfldTakaraWork entry has left phase 0. Read offline (2 Oct 2026): fld_Npc.fldItemBoxAdd sets
        /// MotPhase 3 when the game's fldGbChkTakaraOpen says the box was opened, else 0; fldItemBoxCalcTask moves an opening box
        /// through phases 1, 2 and 3. Seen in game: Annex 1F boxes 8 and 9 went from MotPhase 0 (15:05 dump) to 3 (15:06 dump)
        /// after being opened. fldGbChkTakaraOpen itself runs in protected code and is not called.
        /// </summary>
        private static bool Opened(int takaraIdx)
        {
            if (takaraIdx < 0)
                return false;
            Il2CppReferenceArray<fldTakaraWork_tag> work = fld_Npc.gfldTakaraWork;
            int n = work == null ? 0 : Math.Min(fld_Npc.gfldTakaraNum, work.Length);
            for (int i = 0; i < n; i++)
            {
                fldTakaraWork_tag w = work[i];
                if (w != null && w.TakaraIdx == takaraIdx)
                    return w.MotPhase != 0 || w.MotPhaseNext != 0;
            }
            return false;
        }

        /// <summary>
        /// An escalator (0.0.78): a door volume walked into (door table movetype 2) that leads to another area of this field, with
        /// a run of at least EscalatorSteps floor polygons within EscalatorReach of it that are shallow (20 to 50 deep, 80 or more
        /// wide) and steep (median rise over median depth 0.5 or more). Ikebukuro's East Hall escalators (dumps 14 Oct 2026,
        /// 16:34:13 and 16:33:50): steps 36 to 39 deep rising 25 to 28 (0.7), 155 or 670 wide, beside 01d_08 / 01d_09 (B1) and
        /// 01d_02 / 01d_03 (1F). Shibuya's walk-in stairs (field 17, dump 3 Oct 20:49:51) are 54.5 deep rising 18 (0.33), the
        /// Amala Network's walk-in doors have no steps: neither is one. dir: +1 the steps rise from the door (up), -1 they fall.
        /// </summary>
        private static bool EscalatorAt(fldGlobalWork_t gb, string name, float x, float z, float floorY, out int dir)
        {
            dir = 0;
            // 0.0.247 (release step 2, S3): the key holds the collision version, which only grows, so an entry of an older version is
            // never asked again; they piled up all session. Emptied when the version changes: the same answers, the same log lines.
            if (_escalatorVersion != CollisionCache.Version)
            {
                EscalatorCache.Clear();
                _escalatorVersion = CollisionCache.Version;
            }
            string key = $"{gb.fieldID}/{gb.areaID}/{name}/{CollisionCache.Version}";
            if (EscalatorCache.TryGetValue(key, out int cached))
            {
                dir = cached;
                return cached != int.MinValue;
            }
            bool found = false;
            try
            {
                if (DoorTable.MoveTypeOf(gb.fieldID, gb.areaID, name) == WalkInMoveType
                    && DoorTable.Leads(gb.fieldID, gb.areaID, name, out int toField, out int toArea)
                    && toField == gb.fieldID && toArea != gb.areaID)
                {
                    var heights = new List<float>();
                    var depths = new List<float>();
                    var near = new List<(float D, float Y)>();   // every step's distance from the door, for the direction
                    foreach (CollisionPoly c in CollisionCache.Polys)
                    {
                        if (!c.IsFloorLike || !c.IsGroundAttr || c.Points.Length < 3)
                            continue;
                        float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue, y = 0f;
                        foreach (Vector4 v in c.Points)
                        {
                            x0 = Math.Min(x0, v.x); x1 = Math.Max(x1, v.x);
                            z0 = Math.Min(z0, v.z); z1 = Math.Max(z1, v.z);
                            y += v.y;
                        }
                        float depth = Math.Min(x1 - x0, z1 - z0), width = Math.Max(x1 - x0, z1 - z0);
                        float cx = (x0 + x1) / 2 - x, cz = (z0 + z1) / 2 - z;
                        if (depth < 20f || depth > 50f || width < 80f || cx * cx + cz * cz > EscalatorReach * EscalatorReach)
                            continue;
                        y /= c.Points.Length;
                        near.Add((cx * cx + cz * cz, y));
                        if (heights.Any(h => Math.Abs(h - y) < 3f))
                            continue;   // one height per step (two escalators side by side)
                        heights.Add(y);
                        depths.Add(depth);
                    }
                    if (heights.Count >= EscalatorSteps)
                    {
                        heights.Sort();
                        var rises = new List<float>();
                        for (int k = 1; k < heights.Count; k++)
                            rises.Add(heights[k] - heights[k - 1]);
                        rises.Sort();
                        depths.Sort();
                        float rise = rises[rises.Count / 2], depth = depths[depths.Count / 2];
                        found = rise >= 15f && rise <= 45f && rise / depth >= 0.5f;
                        if (found)
                        {
                            float mean = heights.Average();   // Y points down: steps above the door's floor go up
                            dir = mean < floorY - 20f ? 1 : mean > floorY + 20f ? -1 : 0;
                            if (dir == 0)
                            {
                                // Stairs up and down within reach of the door cancel out (West Hall B1, field 23 area 5, 14 Oct 2026, 20:06:38:
                                // 32 steps, no direction): the steps nearest the door are its own escalator's (0.0.79).
                                float nearMean = near.OrderBy(t => t.D).Take(EscalatorSteps).Average(t => t.Y);
                                dir = nearMean < floorY - 20f ? 1 : nearMean > floorY + 20f ? -1 : 0;
                            }
                        }
                        Log.Detail($"[Nav:Poi] {gb.fieldID}/{gb.areaID}/{name}: walk-in door to area {toArea}, {heights.Count} steps, rise {FieldData.F(rise)}, depth {FieldData.F(depth)}: " +
                                 (found ? $"an escalator {(dir > 0 ? "up" : dir < 0 ? "down" : "")}" : "not an escalator") + ".");
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warn($"[Nav:Poi] Escalator test of {name}: {ex.Message}");
            }
            EscalatorCache[key] = found ? dir : int.MinValue;
            return found;
        }

        private const int WalkInMoveType = 2, EscalatorSteps = 6;
        private const float EscalatorReach = 700f;
        private static readonly Dictionary<string, int> EscalatorCache = new Dictionary<string, int>();
        private static int _escalatorVersion = int.MinValue;

        private static bool Near(Poi a, Poi b, float d) => (a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z) <= d * d;

        /// <summary>Place pads of the loaded area: small horizontal polygons with Attr 0x1000 and a Basyo number.</summary>
        private static List<CollisionPoly> PlacePads()
        {
            var pads = new List<CollisionPoly>();
            foreach (CollisionPoly c in CollisionCache.Polys)
            {
                if ((c.Attr & 0x1000) == 0 || c.Basyo == 0 || c.Points.Length < 3 || Math.Abs(c.Normal.y) < 0.5f)
                    continue;
                Bounds(c, out float x0, out float z0, out float x1, out float z1);
                float w = x1 - x0, h = z1 - z0;
                if (w <= PadMaxSize && h <= PadMaxSize || Math.Max(w, h) <= PadMaxLong && w * h <= PadMaxArea)
                    pads.Add(c);
            }
            return pads;
        }

        /// <summary>The game's name of the nearest place pad within reach of (x, z) (PadReach for doors, EventOnPad for events) on the door's floor (a door volume
        /// centre is about 100 above its floor; the stairwell has doors above each other), or "".</summary>
        private static string PlaceName(int field, List<CollisionPoly> pads, float x, float y, float z, float reach, out int basyo)
        {
            basyo = -1;
            CollisionPoly best = null;
            float bestD = reach;
            foreach (CollisionPoly c in pads)
            {
                // Within 150 of the span from the volume's centre to 100 under it (0.0.76): most door centres sit 100 above their
                // floor, some on it. Nihilo B14's elevator door 01d_06 (centre y 0 on the floor, its "Elevator" pad at y -60) was
                // 160 off the old single height and stayed a plain "Door" (13 Oct 2026, dump 16:19:45).
                float py = c.Points[0].y, off = py < y ? y - py : py > y + 100f ? py - (y + 100f) : 0f;
                if (off > 150f)
                    continue;
                Bounds(c, out float x0, out float z0, out float x1, out float z1);
                float dx = Math.Max(0, Math.Max(x0 - x, x - x1)), dz = Math.Max(0, Math.Max(z0 - z, z - z1));
                float d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d <= bestD)
                {
                    bestD = d;
                    best = c;
                }
            }
            if (best == null)
                return "";
            basyo = best.Basyo;
            try
            {
                FldNameData names = fldGlobal.fldNameData;
                string s = names == null ? null : names.GetBasyoName(field, best.Basyo);
                return TextUtil.Clean(s ?? "").Trim();
            }
            catch (Exception ex)
            {
                Log.Warn($"[Nav:Poi] Place name {best.Basyo} could not be read: {ex.Message}");
                return "";
            }
        }

        private static void Bounds(CollisionPoly c, out float x0, out float z0, out float x1, out float z1)
        {
            x0 = z0 = float.MaxValue;
            x1 = z1 = float.MinValue;
            foreach (Vector4 v in c.Points)
            {
                x0 = Math.Min(x0, v.x); x1 = Math.Max(x1, v.x);
                z0 = Math.Min(z0, v.z); z1 = Math.Max(z1, v.z);
            }
        }

        /// <summary>
        /// The list Page Up / Page Down go through: the reachable points of the current filter. In map order (0.0.51, config
        /// PoiMapOrder) it is fixed for the area: north to south in bands of MapBand units, west to east in a band, so a point
        /// keeps its number while the player walks (Artemis626, 4 Oct 2026: nearest first renumbered everything after each
        /// corridor, "2 of 7" became "5 of 7", which prevents a mental map). Points reachable from one place and not from
        /// another still come and go (another room, another block).
        /// </summary>
        private static List<Poi> Listed(fldGlobalWork_t gb, bool log)
        {
            List<Poi> all = Build(gb);
            if (log && Log.Detailed)   // 0.0.250: the whole list is built only at LogDetail = Detailed
                Log.Detail($"[Nav:Poi] {all.Count} in field {gb.fieldID} area {gb.areaID}: " +
                         string.Join("; ", all.Select(q => $"{q.Index} {q.Spoken} [{q.Category}] {q.ResName} at {FieldData.F(q.X)} {FieldData.F(q.Z)} d {FieldData.F(q.Distance)}" +
                                                            $"{(q.ScriptNote.Length > 0 ? ", script " + q.ScriptNote : "")}{(q.InPages ? q.Via : q.Beyond ? " (no known way, left out)" : " (not reachable, left out)")}")) +
                         (Skipped.Count > 0 ? "; left out by their scripts: " + string.Join("; ", Skipped) : ""));
            // The Obelisk's time puzzle (0.0.98, Artemis626): while a sphere's effect is on, only the next tile, whatever the filter.
            TimePuzzle.Step? step = TimePuzzle.Next(gb);
            string[] options = step.HasValue ? step.Value.Volume.Split('|') : Array.Empty<string>();
            Poi next = all.Where(q => options.Contains(q.ResName)).OrderBy(q => q.Distance).FirstOrDefault();   // "a|b": the nearer exit
            if (next != null)
            {
                next.NextStep = true;
                next.StepAnswer = step.Value.Answer;
                if (log)
                    Log.Detail($"[Nav:Puzzle] Pages list: only the next step, {next.ResName}{(next.StepAnswer.Length > 0 ? ", answer " + next.StepAnswer : "")}.");
                return new List<Poi> { next };
            }
            if (step.HasValue && log)
                Log.Detail($"[Nav:Puzzle] The next step, {step.Value.Volume}, is not among this area's points: the full list stays.");
            if (_filter == PoiCategory.Unexplored && !UnexploredOffered(gb))
                _filter = PoiCategory.All;   // the setting was switched off meanwhile
            IEnumerable<Poi> list = all.Where(q => q.InPages && InFilter(q, _filter));
            if (Config.PoiMapOrder?.Value ?? true)
                list = list.OrderByDescending(q => (int)Math.Floor(q.Z / MapBand)).ThenBy(q => q.X).ThenBy(q => q.Index);
            return list.ToList();
        }

        internal const float MapBand = 300f;
        private static PoiCategory _filter = PoiCategory.All;

        /// <summary>
        /// A new area clears the selection and puts the filter back to All, returning true when a filter was on (Artemis626, 5 Oct
        /// 2026: the Ginza stairs to the overworld and Harumi's ladder seemed missing; they were listed, under Exits and Rooms,
        /// while the Doors filter chosen in an earlier area was still on).
        /// </summary>
        private static bool NewArea(fldGlobalWork_t gb)
        {
            if (gb.fieldID == _field && gb.areaID == _area)
                return false;
            _field = gb.fieldID;
            _area = gb.areaID;
            _selected = -1;
            Selected = null;
            bool wasFiltered = _filter != PoiCategory.All;
            _filter = PoiCategory.All;
            return wasFiltered;
        }

        /// <summary>Page Up (+1) / Page Down (-1).</summary>
        internal static void Cycle(int step)
        {
            fldGlobalWork_t gb = fldGlobal.fldGb;
            if (gb == null || !FieldState.IsExploring)
            {
                SpeechManager.Say("No points of interest here.", interrupt: true);
                return;
            }
            string reset = NewArea(gb) ? "All. " : "";

            List<Poi> list = Listed(gb, log: true);
            if (list.Count == 0)
            {
                Selected = null;
                _selected = -1;
                SpeechManager.Say(_filter == PoiCategory.All ? "No points of interest here." : $"No {FilterName(gb, _filter).ToLowerInvariant()} here.", interrupt: true);
                return;
            }

            int at = list.FindIndex(q => q.Index == _selected);
            at = at < 0 ? (step > 0 ? 0 : list.Count - 1) : ((at + step) % list.Count + list.Count) % list.Count;
            Poi poi = list[at];
            _selected = poi.Index;
            Selected = poi;
            SpeechManager.Say($"{reset}{poi.Spoken}, {Describe(gb.playerX, gb.playerY, gb.playerZ, poi)}{poi.Via}. {at + 1} of {list.Count}.", interrupt: true);
        }

        /// <summary>
        /// Shift+Page Up (+1) / Shift+Page Down (-1): the next filter that has points here ("Rooms, 3."); All is always offered.
        /// The selection stays when it belongs to the new filter, else Page Up starts from the first.
        /// </summary>
        internal static void CycleFilter(int step)
        {
            fldGlobalWork_t gb = fldGlobal.fldGb;
            if (gb == null || !FieldState.IsExploring)
            {
                SpeechManager.Say("No points of interest here.", interrupt: true);
                return;
            }
            NewArea(gb);
            List<Poi> reachable = Build(gb).Where(q => q.InPages).ToList();
            int count = CategoryNames.Length;
            PoiCategory next = _filter;
            for (int k = 1; k <= count; k++)
            {
                var c = (PoiCategory)((((int)_filter + step * k) % count + count) % count);
                if (c == PoiCategory.Unexplored && !UnexploredOffered(gb))
                    continue;
                if (c == PoiCategory.All || reachable.Any(q => InFilter(q, c)))
                {
                    next = c;
                    break;
                }
            }
            _filter = next;
            int n = next == PoiCategory.All ? reachable.Count : reachable.Count(q => InFilter(q, next));
            if (Selected != null && next != PoiCategory.All && !InFilter(Selected, next))
            {
                Selected = null;
                _selected = -1;
            }
            Log.Detail($"[Nav:Poi] Filter {next}: {n} of {reachable.Count}.");
            SpeechManager.Say($"{FilterName(gb, next)}, {n}.", interrupt: true);
        }

        /// <summary>
        /// F8, the area summary (1.0.3; players' report that dungeons are confusing, Artemis626 18 Dec 2026: a key, no setting).
        /// Counts what the Pages list holds here, whatever the filter: doors (with rooms and ladders) and how many of them you have
        /// gone through in this save file (as the Unexplored filter counts them), exits, item boxes and how many are opened, and a
        /// Terminal. On the world map, the entrances. "4 of 7 doors explored. 1 exit. 3 item boxes, 1 opened. Terminal here."
        /// </summary>
        internal static void SpeakAreaSummary()
        {
            fldGlobalWork_t gb = fldGlobal.fldGb;
            if (gb == null || !FieldState.IsExploring)
            {
                SpeechManager.Say("No area summary here.", interrupt: true);
                return;
            }
            List<Poi> listed = Build(gb).Where(q => q.InPages).ToList();
            var parts = new List<string>();
            if (FieldState.WorldMap(gb))
            {
                int entrances = listed.Count(q => q.Category == PoiCategory.Doors);
                parts.Add(entrances == 1 ? "1 entrance" : $"{entrances} entrances");
            }
            else
            {
                List<Poi> doors = listed.Where(q => !q.World && (q.Category == PoiCategory.Doors || q.Category == PoiCategory.Rooms
                                                                 || q.Category == PoiCategory.Ladders)).ToList();
                if (doors.Count > 0)
                {
                    int explored = doors.Count(q => !IsUnexplored(q));
                    parts.Add($"{explored} of {doors.Count} {(doors.Count == 1 ? "door" : "doors")} explored");
                }
                int exits = listed.Count(q => q.Category == PoiCategory.Exits);
                if (exits > 0)
                    parts.Add(exits == 1 ? "1 exit" : $"{exits} exits");
                List<Poi> boxes = listed.Where(q => q.Category == PoiCategory.ItemBoxes).ToList();
                if (boxes.Count > 0)
                    parts.Add($"{boxes.Count} {(boxes.Count == 1 ? "item box" : "item boxes")}, {boxes.Count(q => q.Empty)} opened");
                // The area's facilities by their game names (Artemis626, 18 Dec 2026): Terminal, shops, the Cathedral, the Fountain.
                List<string> here = listed.Where(q => q.Landmark && IsFacility(q.Name)).Select(q => q.Name).Distinct().ToList();
                if (here.Count > 0)
                    parts.Add("Here: " + string.Join(", ", here));
            }
            string text = parts.Count == 0 ? "Nothing listed in this area." : string.Join(". ", parts) + ".";
            Log.Detail($"[Nav:Poi] Area summary, field {gb.fieldID} area {gb.areaID}: {text}");
            SpeechManager.Say(text, interrupt: true, force: true);
        }

        private static readonly string[] FacilityWords = { "Terminal", "Shop", "Jewelry", "Cathedral", "Fountain" };

        /// <summary>A place name of a facility the area summary names: Terminal, shops (Junk Shop, Rag's Jewelry), Cathedral, Fountain.</summary>
        private static bool IsFacility(string name) => name.Length > 0 && FacilityWords.Any(w => name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0);

        /// <summary>Selects a point (AutoWalk, the next door of a route through other areas), so End and Home use it.</summary>
        internal static void Select(fldGlobalWork_t gb, Poi poi)
        {
            NewArea(gb);
            _selected = poi.Index;
            Selected = poi;
        }

        /// <summary>The selected point of interest, re-read from the game's list (null if none or the area changed).</summary>
        internal static Poi Current(fldGlobalWork_t gb)
        {
            if (gb == null || gb.fieldID != _field || gb.areaID != _area || _selected < 0)
                return null;
            Poi poi = Build(gb).FirstOrDefault(q => q.Index == _selected && q.Listed);
            // The puzzle's next step keeps its mark here too (0.0.104): Home says "Walking to next step: ...", as Page Up does.
            TimePuzzle.Step? step = TimePuzzle.Next(gb);
            if (poi != null && step.HasValue && poi.Names.Any(n => step.Value.Volume.Split('|').Contains(n)))
            {
                poi.NextStep = true;
                poi.StepAnswer = step.Value.Answer;
            }
            return poi;
        }

        /// <summary>"5 metres, south-east", plus ", upstairs" or ", downstairs" when the point is on another floor (not on
        /// the world map, where heights are the terrain's slopes).</summary>
        internal static string Describe(float px, float py, float pz, Poi p)
        {
            float dx = p.X - px, dz = p.Z - pz;
            double metres = Math.Sqrt(dx * dx + dz * dz) / 100.0;
            string text = metres < 1 ? "here" : $"{Math.Round(metres)} {(Math.Round(metres) == 1 ? "metre" : "metres")}";
            if (metres >= 1)
            {
                double bearing = (Math.Atan2(dx, dz) * 180.0 / Math.PI + 360) % 360;   // 0 = +Z = north, 90 = +X = east
                text += $", {Angles.CompassWord((float)bearing)}";
            }
            if (p.World)
                return text;
            // Y points down; a door's volume centre is about 100 above its floor, a person's or box's position on it.
            float above = py - p.FloorY;
            if (above > 150f)
                text += ", upstairs";
            else if (above < -150f)
                text += ", downstairs";
            return text;
        }
    }
}
