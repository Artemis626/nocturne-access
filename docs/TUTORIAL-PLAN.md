# Optional tutorial before the Conception: study (4 Dec 2026)

**Spoiler warning:** this document names places and events of the game's prologue that some players may consider spoilers.

Francesco's request (4 Dec 2026): an optional, brief tutorial at the start of a new game (New Game, Chronicle or Maniax) that
introduces the mod's mechanics. In the game's spirit it teaches **nothing about Nocturne itself** (the game has no tutorial). It is
**interactive**: it reacts to the player's state and actions. It is **limited to before the Conception**.

**Study only: nothing is built.** This replaces the tutorial part of `docs/SETTINGS-TUTORIAL-PLAN.md` (18 Nov 2026), which also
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
