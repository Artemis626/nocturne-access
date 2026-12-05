# Optional tutorial before the Conception: study (4 Dec 2026)

**Spoiler warning:** this document names places and events of the game's prologue that some players may consider spoilers.

Francesco's request (4 Dec 2026): an optional, brief tutorial at the start of a new game (New Game, Chronicle or Maniax) that
introduces the mod's mechanics. In the game's spirit it teaches **nothing about Nocturne itself** (the game has no tutorial). It is
**interactive**: it reacts to the player's state and actions. It is **limited to before the Conception**.

**Status (5 Dec 2026): built and verified by Francesco (0.0.234 to 0.0.240, sections 10 to 12): the interactive tutorial in the opening and the spoken summary elsewhere. Sections 1 to 9 are the original study and its decisions.** **Study only: nothing is built.** This replaces the tutorial part of `docs/SETTINGS-TUTORIAL-PLAN.md` (18 Nov 2026), which also
covered the first areas after the Conception and battles; the settings part of that file is done (the Shift+F window). Every
spoken line is the mod's own wording and needs Francesco's approval: the lines below are drafts.

## 1. The prologue, read from the game's data

Read offline on 4 Dec 2026 from the asset bundles (`tools/unity/extract.pl`, `wap.pl`, `flowscript.pl`, `bmd.pl`; extracts in
`research/gamedata/f001`, `f011`, `f014`, git-ignored). The game's suspend names (`SUSPENDNAME_EN`) give each field its name.

| Field | Game name | What it is | Areas |
|---|---|---|---|
| 11 | Yoyogi-koen Station | where play starts after the opening (door table: event 601 places the player in area 2; event 550 in area 1); a station with staff, a vending machine, announcements | 1, 2 |
| 1 | Tokyo | the prologue's overworld map (a field below 10: the mod's overworld rules); places entered show a background scene (door rows to area 2 with `002_bg01` to `05`); townspeople to talk to | 1 to 3 |
| 14 | Shinjuku Medical Center (Main, Walkway, B1, stairways, 2F) | the hospital before the Conception: doors, stairs, fixed-camera rooms (door rows with camera mode 1), Chiaki and Isamu, Hikawa's room; area 15 is the rooftop | 1, 3 to 6, 8, 11, 12, 15 to 17, 19 |
| 15 | Shinjuku Medical Center (with Annex, Courtyard) | **after** the Conception: the first dungeon | - |

- **The Conception's boundary:** the rooftop volume `015_01eve_02` (field 14 area 15) asks a question, then calls event 618 with
  field 15 as the next field (`COMM 0x97` 618 15 1, `CALL_EVENT 618`). So "before the Conception" is exactly **fields 11, 1 and
  14**, and reaching **field 15** ends the tutorial for good. Event fields (550 to 620) in between are cutscenes: the tutorial
  stays silent there.
- **Mode-safe:** Maniax has its own variant of field 1 (`f001m`, story scenes only, as the 2 Nov 2026 comparison found for other
  fields); field ids are the same in every mode, and so is this boundary. New Game, Chronicle and Maniax all start in field 11.
- **No time pressure:** the prologue has no fail state, and (to verify on the test run) no battles. The only first-playthrough
  limit that matters: first person (V) is locked by the game (flags 2208 / 2225); the mod's `UnlockFirstPerson` (on by default)
  already opens it in memory.
- One gate seen in the door table, useful only for timing: Tokyo's hospital door (`01d_04`) needs story flag 1, set by the park
  scene. The tutorial never says so: where to go is the game's business.

## 2. What it teaches, and what it never says

### Teaches (the mod only)

- Hearing: F2 repeat, F1 key help on any screen.
- Where you are: Delete.
- The Pages list: Page Up / Page Down, Shift+Page Up / Down filters.
- Getting there: End (directions), Home (auto-walk), any movement key stops a walk.
- In buildings: explored doors in the list, the wall thud, the door tone, the camera tone, blobber mode and F6 (centre on the
  square), F3 status outside battle.
- The settings window (Shift+F), where the tutorial itself can be switched off or restarted.
- One line about Shift+End (the way on exists for the hardest dungeons, and is off-limits elsewhere): Francesco decides whether to
  mention it at all, since nothing before the Conception has way-on data.

### Never says

- Where to go, whom to talk to, what a place is for, how menus, battles, demons or fusion work.
- Anything over a dialogue page, a prompt, a cutscene or the location banner (`SpeechOrder`: lesson lines wait as other first
  lines do; nothing is spoken while the game is not in the exploring state).

## 3. How it is offered (optional)

- **Offer, not force:** at the first moment of free control in field 11 (exploring state settled, no dialogue due) the mod says
  once: draft "Nocturne Access tutorial: it teaches the mod's keys, not the game. Press F7 to start, or play on to skip it." Nothing
  else happens unless F7 is pressed; the offer is repeated once on entering field 1 if it was ignored, then never.
- **Key:** F7 is free (`docs/KEYS.md`). Proposal: while the tutorial runs, F7 repeats the current step; pressing it twice quickly
  skips the step. After the tutorial F7 is free again. A single key, as Francesco prefers; he chooses.
- **Setting:** a "Tutorial" row in the settings window (Shift+F, category Speech or a new one): "Offer the tutorial" on or off,
  and "Restart tutorial" (Enter twice, as "Reset all keys"). A player who has finished it once is never offered it again, also
  not in New Game+ (the New Cycle file starts again in field 11).
- **Progress per player, not per save:** `UserData/NocturneAccess/Tutorial.txt` holds the steps done. A suspend loaded in the
  hospital continues where the player was; a new game after finishing is quiet.

## 4. Interactive design

### Steps react to what the player does

- **A step is a line, a done-check and a hint.** The done-check listens to what the mod already knows: the key action run, the
  walk's outcome, a door crossed, a wall bump, the camera change, the list's filter, the field and area.
- **Done early counts:** a step whose action the player has already used (pressed Home before the Home step) is marked done and
  skipped, with no line or a short "You already know Home." (Francesco's choice).
- **Reacting, not only waiting:** some steps fire on an event instead of asking: the first door crossed ("Doors you have been
  through are now listed as explored."), the first wall thud, the first camera tone, the first walk stopped by a key. These are
  said once, when they happen, after the mod's own line for the event.
- **Context decides the order, not a fixed script:** the steps are grouped by place type, so a player who leaves the station at
  once is taught the station's steps on the Tokyo map or in the hospital. Indoors-only steps (doors, blobber mode) wait for the
  hospital.
- **Status-aware hints:** if a step is pending, the player is exploring and has neither moved nor pressed a mod key for about 60
  seconds, the step's line is said once more; never more than once per step. A walk that ends "No path" or "Blocked" gets the
  hint for End instead of a repeat of Home.
- **Never blocks input:** the tutorial only listens and speaks (binding rule: cues never block). Every key keeps working; a key
  pressed out of order is simply used.

### Draft steps (Francesco approves or rewrites each line)

Station (field 11), after the offer is taken:

1. "F2 repeats the last thing said. Try it." Done: repeat used.
2. "Delete tells you where you are and which way you face." Done: where-am-I used.
3. "Page Down and Page Up go through the things around you." Done: two list moves.
4. "End tells you how to walk to the selected one yourself." Done: directions used.
5. "Home walks there for you. Any movement key stops the walk." Done: a walk arrived or was stopped.

Tokyo map (field 1):

6. "Shift+Page Down and Shift+Page Up filter the list, for example only entrances." Done: filter changed.
7. (Reaction) after the first walk across the map: "On the map, Home follows the streets." (optional, Francesco)

Hospital (field 14):

8. (Reaction) first door crossed: "Doors you have been through are listed as explored."
9. (Reaction) first wall thud, first door tone, first camera tone: one short line each, naming the sound.
10. "Blobber mode moves square by square; F6 centres you on your square. It is switched in the settings." Done: F6 used, or
    skipped.
11. "F3 says your HP and MP, also outside battle." Done: F3 used.
12. "Shift+F opens the mod's settings. The tutorial can be switched off or restarted there." Done: settings window opened and
    closed.
13. "F1 lists the keys of any screen, in menus and battles too. That's the end of the tutorial." Done: F1 used, or ends there.

Brief by design: 13 steps, each one or two sentences; a player who knows the keys finishes it in a few minutes, or skips it with
one key.

### Endings

- **All steps done:** the last line, then quiet.
- **Field 15 reached with steps left:** the tutorial ends silently and is marked done. Proposal: one line at the first free
  control in field 15, "The tutorial has ended. F1 lists the keys of any screen." (Francesco: keep or drop).
- **Switched off in the settings:** ends at once, marked done.

## 5. Code needed

- **A small event layer** (`Systems/Tutorial/TutorialEvents.cs`): the systems already central to each action publish one call
  each: `Hotkeys` (action run, by name), `AutoWalk` (walk started, arrived, stopped, no path), `PointsOfInterest` (list moved,
  filter changed), `ExploredDoors` (door crossed), `WallBump`, `Earcons` (door tone, camera tone), `ModSettings` (opened, closed),
  `FieldState` (field, area, exploring). Today each system keeps its state to itself; the layer is static and does nothing when
  the tutorial is off.
- **`Systems/Tutorial/Tutorial.cs`:** the step list (data in the code or an embedded `Tutorial.txt`, like `WayOn.txt`), the
  offer, progress file, F7 handling, idle timer, speech through `SpeechManager` queued after the mod's own line for the action
  (never interrupting it), and `SpeechOrder` for dialogue.
- **Settings:** two rows in `ModSettings`, one config entry (`TutorialOffer`), the progress file.
- **Key help:** F1 during the tutorial adds "F7: tutorial step".
- Estimated size: a few hundred lines; the risk is in timing (lines after the action's own speech, never over a scene), not in
  logic.

## 6. Testing

- A new game to the rooftop is about half an hour; suspend data in the station, on the Tokyo map and in the hospital lets each
  part be replayed (keep them in `save-backups/`, `tools/backup-saves.sh`).
- Checks: the offer comes after the opening's dialogue, never over it; each step's done-check; a step done early is skipped; the
  idle hint fires once; the tutorial ends on field 15; a second new game is quiet; "Restart tutorial" works; Maniax and New Game
  give the same offer.
- To verify on that run: no battles in the prologue; when the first free control comes in field 11 (after event 601's scene).

## 7. Open decisions for Francesco

- The key: F7 (repeat, double press to skip), or another.
- Offer once (F7 to start) or start by itself with a skip key.
- The wording of every line; whether "done early" is silent or says so.
- Whether to mention Shift+End, blobber mode and first person (V) at all.
- The closing line in field 15 for an unfinished tutorial.
- The tutorial goes into the first release: it is step 1 of the release plan (Francesco, 4 Dec 2026).

## 8. Francesco's additions (4 Dec 2026, later): findings and proposed strategies

Francesco read the 13 draft steps and approved them as a base, with five additions. **Study only: nothing built; he gives the
go-ahead once the plan feels in order.** Facts below were checked in the mod's code and the prologue's data on 4 Dec 2026;
"to verify" marks what only the test run can settle.

### 8.1 The very first step: first person, blobber mode, and the compass

**His request:** a very brief explanation, at the start, that the mod plays in the game's first-person, blobber style, and the
player uses the arrow keys to hear the cardinal directions. This becomes step 0, before F2.

**What the code does today:**

- The game starts in **third person**. V (the game's Toggle POV) switches to first person; on a first playthrough the game locks
  it, and the mod opens it in memory only (`FirstPersonView`, `UnlockFirstPerson` on by default) and says "First person" /
  "Third person".
- **Blobber mode** (on by default) acts only in first person: steps snapped to squares, and after every turn the facing and what
  is ahead, for example "North, wall ahead." (`BlobberMode`, `GridSense.FacingName`). In third person and fixed-camera rooms it
  says nothing.
- A / D turn 90 degrees in first person. **The arrow keys** move the player too (log of 1 Oct 2026: Francesco walked with W or
  the arrows), so Left / Right should turn like A / D. **To verify:** that the arrows turn in first person exactly as A / D, and
  that V works in the station (field 11).

**Strategy:**

- Step 0, line (draft): "Nocturne Access plays best in first person, square by square, like a dungeon crawler. Press V for first
  person, then turn with the left and right arrows: each turn says the direction you face and what is ahead."
- Done-check: first person on, then two turns that each produced a facing line (the facing spoken twice, two different
  directions). Reacting: if the player is already in first person, the V part is skipped; if V is pressed but no turn follows in
  about 20 seconds, the turning half is said again once.
- If the station refuses first person (to verify), step 0 waits for the first area that allows it, and the station starts with F2.
- **Wording to agree:** "blobber" is jargon; Francesco chooses whether the line says it.

### 8.2 Using a Pages list point: talking to someone

**His request:** interacting with a point in the Pages list, such as the station's ticket seller, as a goal of its own.

**Findings:** the station's script has staff lines (`EKIIN_01`, `EKIIN_02` with a yes / no) and a vending machine (`JIHAN`).
People are listed as "Person" in the Pages list; Home walks until the game's own "Talk" prompt is up, and never presses confirm
(`AutoWalk`, `docs/KEYS.md`). **To verify:** which station people the list shows, and where.

**Strategy:**

- A step after Home: "Choose a person with Page Up and Page Down, walk there with Home, then press Enter to talk." Done-check: a
  dialogue page opens (`DialogueReader`) within a few seconds of a walk that arrived at a Person point.
- The tutorial names no person and no place: the player picks one, so nothing points to the story. Pressing the game's confirm key
  is the one game key it names. That doesn't teach the game: the mod's walk stops at the prompt and leaves confirm to the player,
  and the step says so.
- The lesson waits until the conversation ends and the player is exploring again, then goes on.
- Hint after a walk "Near the person" with no talk: "The game's prompt is up: Enter talks." (once).

### 8.3 The hospital: the mod's sounds, each with its moment, and one way-on sample

**His request:** in the Shinjuku Medical Center, a very brief, single way-on sample, and the mod's other sounds; each explains
itself, even if the player meets it much later.

**The mod's sounds today (`Speech/Earcons.cs`):** wall thud; door tone (knock); camera tones, into a fixed view and back to the
free camera; way-on tone; secret tone; section exit tone; alarm on and alarm off; chase pulse. (The damage floor tone of 0.0.201
was removed in 0.0.202.) Each is played through one queue, and the switches in the settings window are checked by the callers,
not by `Earcons` itself, so the tutorial and a sound library (8.4) can play any sound whatever its switch.

**Strategy, in two parts:**

- **Live sounds, explained when they happen** (already steps 8 and 9): the thud, the door tone and the camera tones come up
  naturally in the hospital (it has fixed-camera rooms: door rows with camera mode 1). The first time each one plays, the tutorial
  says what it means, right after the sound.
- **Samples for the sounds of later places, in one short lesson** at a quiet moment in the hospital (exploring, no dialogue, after
  the live sounds or after a time): each sample played, then one line, for example the way-on tone, then "This means the area has
  a way on: Shift+End names it. It is only used in the hardest dungeons." The same for the secret tone, the section exit tone, the
  alarm on and off tones, and the chase pulse. F7 replays the last sample; a double press skips the lesson.
- **The way-on sample, two options:**
  - **A (recommended): the tone and one key press.** The tone plays with its line; the player presses Shift+End and hears the
    mod's real answer in the hospital ("None known for this area."), which shows the key works and is not for ordinary places.
    Nothing points the way.
  - **B: a real way on, once.** A tutorial-only way-on entry for one hospital room, naming a nearby door. It shows the full
    behaviour (tone on entering, "Way on." and the directions), but any target it names hints at a route, against the "never says
    where to go" rule, unless it points somewhere meaningless. Not recommended.
- The lesson also says where all of them can be heard again: the sound library (8.4).

### 8.4 A sound library in the settings window

**His request:** a menu in the settings where each of the mod's sounds is listed by meaning, and Enter plays it ("Way on
available", "Fixed camera section in", "out", and so on).

**Fits the existing window:** `ModSettings` is a list of categories, each a list of rows; W / S move, Enter acts. A new category
"Sound library" (name to choose) with one row per sound; Enter, Space, A or D play it (no value to change); F2 repeats the row.

**Draft rows (labels are mod wording, his to choose):** Wall bump. Door ahead. Fixed camera section in. Free camera, back out.
Way on available. Secret area reached. Challenge section left. Alarm on. Alarm off. Chase: pursuer near.

**Details:**

- Each row plays even when that sound is switched off in Sounds, so a player can hear it before choosing.
- Rows speak first, then play on Enter only, so moving through the list stays quiet.
- Small (one category, about ten rows, no saved value); it can be built before the tutorial and tested alone; the tutorial's
  sound lesson (8.3) ends by pointing to it.
- Keep the library current: every new sound gets a row (rule for later work).

### 8.5 How the game works, where it matters for a blind player

**His request:** a couple of aspects of the game that are essential for accessibility, not for gameplay: how the game works, not
how it is played. His examples: the game takes control of the camera (fixed-camera areas); the overworld switches to an overhead
camera. He may add more.

**Candidates found in the prologue's data and the mod's notes, each a one-line lesson triggered when it first happens:**

- **Fixed-camera rooms** (he named it; the hospital has them, door rows with camera mode 1): the game picks the camera, the keys
  move by the screen (up is away from the camera), first person is not available there, and End says "up", "left" instead of
  compass words. Trigger: the first camera change to a fixed view (`CameraCue`), after its tone.
- **The overworld's overhead map** (he named it; Tokyo, field 1): a map seen from above, the arrow keys move north, south, east and
  west, places are entered at their entrances with the game's "Enter" prompt, the Pages list holds entrances. Trigger: first
  arrival in field 1.
- **Places entered from the map show a scene, not a room** (field 1 door rows to area 2 with `002_bg01` to `05`): in the
  prologue some places are only a background with text, then the map comes back. Trigger: the first such scene ending. To verify
  how it sounds in game.
- **The game takes control in story scenes:** walking into some spots starts a scene; movement stops until it ends ("Story event"
  in the Pages list marks them). Trigger: the first story event after the offer.
- **Location banners:** the place name shown on arriving in an area, which the mod speaks; Delete repeats it. Possibly merged with
  step 2.
- **Lifts with a floor choice** (the hospital's elevator: `elvstart` procedure in field 14): the game asks for a floor as a menu.
  To verify in the test run.
- **First person locked by the game on a first playthrough, opened by the mod** (part of step 0).

Each stays one sentence, said once, never over a scene. Francesco chooses which to keep and adds his own; any that belongs to
battles or menus after the Conception is out of scope.

### 8.6 The steps, revised (draft order)

1. **Step 0:** first person and blobber mode, turns with the arrows (8.1).
2. Station: F2, Delete, Page Up / Down, End, Home (steps 1 to 5), then **talk to a person** (8.2).
3. Tokyo map: **the overhead map** lesson (8.5) on arrival, then the filters (step 6); a place scene, if one comes (8.5).
4. Hospital: live sounds and their lines (steps 8, 9), **fixed-camera rooms** (8.5) at the first camera change, explored doors,
   F6, F3, Shift+F (steps 10 to 12), **the sound lesson with the way-on sample** (8.3), story scenes and lifts when they first
   happen (8.5), F1 and the end (step 13).

About 20 short moments in all, most reacting to what happens, still skippable with one key.

### 8.7 New open decisions for Francesco

- Step 0's wording; whether it says "blobber".
- The way-on sample: A (tone and a Shift+End press) or B (a real one-off way on).
- The sound library's category name and row labels; whether to build it first, apart from the tutorial.
- Which "how the game works" lessons to keep, and the others he has in mind.

## 9. Francesco's decisions (5 Dec 2026): build now

- **Way on:** tested in the hospital with no real target: the player is asked to press Shift+End and hears "None known for this
  area." The tutorial says it is an optional feature with its own sound when an area has one, that it can be switched off
  completely in the settings (Navigation, "Way on"), and that nearly all way-on areas come from about halfway through the game:
  the first half hardly needs it. (Option A of 8.3, with these points.)
- **Fixed-camera rooms:** introduced once, the first time the player enters such a room in the prologue: rooms where the game
  holds the camera, different from both first and third person. Never said again.
- **Sounds:** only the sounds the player meets now are explained (wall thud, door tone, camera tones, the way-on tone). Rare
  ones (secret area and the like) are not: they would raise expectations for things that hardly happen. The tutorial points to
  the settings window's **sound library** for every sound and its meaning.
- **Build the tutorial now;** Francesco tests it on a regular Chronicle new game. The first sections of the game may need fixes.
- **The difficulty selection screen is silent:** drawn only as graphics, one of very few such live screens. Find a way to read it.
- Save files backed up before the work: `save-backups/2026-12-05_09-25_before-tutorial`.

## 10. Built: 0.0.234 (5 Dec 2026, untested)

- `Systems/Tutorial.cs`: offer, 13 steps in order (each waiting for its place), done-early, reactions (fixed-camera room once,
  overhead map once, first wall thud, first door tone, first door gone through), idle hint after 60 s, F7 (start, repeat,
  twice to skip), progress in `UserData/NocturneAccess/Tutorial.txt`; ends on reaching a field after the Conception (only when it
  was running: a player who never started it is offered it again in the next new game).
- Way-on step as decided: Shift+End pressed in the hospital ("None known for this area."), then the way-on sound as a sample and
  the line: optional, nearly every way-on area from about halfway, switch it off in Navigation, Way on.
- Rare sounds are not explained; the settings step points to the Sound library.
- Hooks: `Hotkeys` (every action), `BlobberMode.AnnounceTurn`, `AutoWalk.Stop`, `CameraCue`, `ModSettings` open and close,
  `Earcons.Play` (not for samples: `Earcons.Sample`).
- Settings window: categories "Sound library" (ten sounds, Enter plays) and "Tutorial" (Offer the tutorial, Restart tutorial);
  Keys gets "Tutorial" (F7). Config `[NocturneAccess_Tutorial] Offer`, `[NocturneAccess_Keys] Tutorial`.
- Every line is a draft for Francesco's wording; the test run decides the timing.
- 0.0.235: a step for V after the turns (Francesco): the game already starts in first person where the camera is free; the step asks for V twice (third person, then back). 14 steps in all.
- 0.0.235 V step wording (Francesco, 5 Dec): first person + blobber mode is the default and tested mode; third person left for players who may prefer it; no square-by-square compass moves there.

## 11. First test and fixes: 0.0.236 (5 Dec 2026, untested)

Francesco played half the tutorial on 0.0.235 (`docs/HANDOFF.md`, 09:49 session). Fixed:

- **When it speaks:** only after the game has given the player control for 1.5 s (the offer 3 s): `FieldState.ControlMs`, the movement routine running. Scenes, the train announcements, phone messages and dialogue boxes no longer let a line through. Also 1 s after any key held and 0.9 s after an event the tutorial heard, so the mod's own answer (a turn's facing) goes first.
- **Cut lines:** NVDA stops all speech on a key press (volume keys too) and gives no feedback the mod can use (speech marks tested, none reported). A cut is inferred from a key going down or another interrupting line while the line is likely still spoken; the line resumes from that sentence when the player is quiet, while its step has not moved on, at most twice.
- Outside the tutorial: the difficulty screen opens with "Choose a difficulty." and the name entry's four image buttons are spoken.

## 12. Outside the opening: the summary (0.0.239, Francesco, 5 Dec 2026)

Restart stays as it is in the opening. Anywhere else (Francesco's option 2 of two; option 1 was no restart at all) the tutorial is a spoken, non-interactive summary: the steps rewritten as explanations in ten sections, opened by a line saying it is the incomplete version and that the full one needs the opening of a new game. F7 or the settings row ("Tutorial summary") plays it; any key pauses it, F7 continues.

0.0.240: the summary starts only from the settings row (which closes the window); F7 pauses and resumes it; it is said only in free exploration, and a battle, dialogue or scene holds the cut section until exploring resumes. Both modes say that mod keys follow the player's remapping and game keys are named by their defaults.
