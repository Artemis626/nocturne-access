# Player requests after 1.0.2: study (18 Dec 2026)

**Spoiler warning:** this document names places and events of the game that some players may consider spoilers.

Francesco's request (18 Dec 2026): study four requests from players before building anything. Cutscene narration first, the
most requested. Nothing here is built yet. Every choice marked "Francesco" is his to make.

All findings come from read-only, offline reading of the game's data bundles (`tools/unity/`) and of `GameAssembly.dll`
(`tools/native/`), never the executable. Where the game's code is protected (Denuvo), this says so.

## Summary

1. **Cutscene narration: feasible to detect, the hard part is writing.** The scenes are not in protected code. The game keeps
   the running scene's number, its camera cut and its frame in plain fields. What is missing is the descriptions themselves:
   about 120 scenes, each needing words someone writes.
2. **"Not collected yet" on empty Magatama rows: small and safe.** The game's own name draw tells owned from not owned.
3. **Panic meter heartbeat: feasible, and the meter's logic is intact.** It is a real counter that walking fills; a battle
   starts when it reaches a maximum. The game's draw code already splits it into three levels.
4. **Dungeon navigation: few new mechanisms left.** The audio beacon (already on the Planned list) is the biggest. Smaller
   ones: an "Unexplored" filter, an area summary on demand, and the guide's unwritten Exploring chapter.

## 1. Cutscene narration

### Francesco's decision (18 Dec 2026)

- **Pre-rendered videos only, for now: machine descriptions.** Describing every in-engine scene is unrealistic without sighted
  help. In-engine scenes would need collective help and a careful build: a description could easily cut a line of dialogue
  off, or come at the wrong moment. Most games with accessibility features describe only non-interactive cutscenes.
- **In-engine scenes: not planned for now.** Options B and C below stay on record for a later time with sighted help.
- **How the videos can be done offline:** each `mNNN` bundle keeps its video in a `.resource` node (`m617`: 9.9 MB) that the
  bundle reader can copy out unchanged; `TITLE1.mp4` is a plain file; `ffmpeg` is on this PC. Frames sampled from each
  video, described by Claude, checked by Francesco, then spoken in game by `mviManager.PlayingNo` and `video.time`, in gaps
  of the video's own voices. The frames stay on this PC; only the words are published.

### What the scenes are

Two kinds, both in the ordinary data bundles of `smt3hd_Data/StreamingAssets/PC` (data files, not code):

- **Pre-rendered videos.** 12 bundles `m616` to `m804` (plus `m616m`, a Maniax variant), each one Unity `VideoClip`, 8 to
  112 MB, and the title movie `StreamingAssets/movie/movie_title/TITLE1.mp4` (and `TITLE1M.mp4`). Played by `mviManager`
  (`video` is the `VideoPlayer`, `PlayingNo` the movie number; `OpeningMovie` already detects the title movie).
- **In-engine scenes ("polygon movies").** Bundles `e501` to `e915`: about 106 hold a scene pack (`eNNN.be`, the PS2 scene
  format: units, cameras, cut table, frame table), the event script (`eNNN.bf`), models, animations and the voice clips
  (`AudioClip`s). About 37 more are small, script-only events. Their lines are in `eNNN_en` (for example `e601_en`: the
  "Woman's Voice" lines of the opening).

The low numbers `e001` to `e045` are not scenes: they are each field's localized lines.

### What the mod can read while a scene plays

From the proxy decompile, checked in `GameAssembly.dll`:

- `EventPack.CurrentEvent` and `evtPolygonMovie.CurrentEventNo` (static ints): the running scene's number.
- `pmdProcessWork_t.EventNo`, `CutNo`, `NowFrame`: the scene, its camera cut and its frame. `evtPolygonMovie.GetNowCameraName()`
  names the current camera; `Last_wdata_NowFrame`, `CameraFrameFunc_nowframe` hold the frame.
- `evtPolygonMovie.StartAnimation(pmdProcessWork_t)` is ordinary readable code (a hook point for a scene start).
- For videos: `mviManager.PlayingNo` and `mviManager.video.time`.

**Protected code (your caution was right in part):** `EventPack.evtLoadEventPack` (the scene loader) jumps into Denuvo's
protected section, as `dds3TitleMain.titleMovePlayCheck` did. The plan therefore reads the plain static fields each frame and
hooks nothing protected. Reading data is safe; patching a protected method's entry could upset Denuvo's checks.

### How narration would work

- A file `Data/Cutscenes.txt` (or one per language later): lines keyed by scene number and cut, or by scene and frame, each with
  a description. Example shape: `e601 cut 3: <description>`.
- While a scene plays, the mod says the description when its cut starts. It never speaks over a voiced line: it waits for
  a gap, as the tutorial lines do (`SpeechOrder`). F2 repeats the last one.
- A setting in the window (Speech: "Cutscene descriptions", on by default once there is text).
- The descriptions are the mod's own words, so each one needs your consent. They are written from the scene itself, never
  copied from a wiki, walkthrough or video channel (copyright).

### Who writes the descriptions (your call)

About 120 scenes, most with several cuts. Three ways:

- **A. You write them**, as planned on 3 Dec (`docs/RESIDENT-ACCESS-IDEAS-PLAN.md` section 6). The mod gives you each scene's
  number and its lines in order. Slow, and you have low vision.
- **B. Claude drafts from screenshots, you approve.** A log-only capture step: during a scene the mod saves one screenshot at
  each cut change (`ScreenCapture.CaptureScreenshot`) into `UserData/NocturneAccess/Cutscenes/`, named by scene and cut, with
  the lines spoken around it in a text file. Claude reads the pictures (Claude can view images) and drafts short descriptions;
  you read, change and approve them. The screenshots stay on your PC and are never published, only the words are. Likely the
  most practical way. Cost: you play each scene once with capture on (a New Game+ run passes most of them).
- **C. Open contributions.** The file format is public, so sighted players can send descriptions; you approve each. Works
  best on top of A or B.

My recommendation: **B, scene by scene in story order**, starting with the opening (`e601`) and the Conception, released in
batches (prologue first) so players get them early.

### First step (if you go ahead)

A log-only probe (Detail level), nothing spoken: on each scene start, cut change and end, log the scene number, cut, frame,
camera name and the dialogue lines around it; for videos, the movie number and time. One play through the prologue confirms
the fields fill in as read. Then the capture step for B.

## 2. "Not collected yet" on empty Magatama rows

### What the game does

- The Magatama screen (`DHeartsUI`, drawn by `cmpDrawDH`) shows one name panel for the Magatama under the cursor.
- `cmpDrawDH.cmpDrawHeartsName(X, Y, Z, Rate, HeartsID)` (RVA 0x2520AB0, readable code) gets the cursor's Magatama id. It
  checks ownership (`rstCalcCore.cmbChkGetHearts`, protected, so not read) and, when it is not owned, draws no name: the
  panel goes blank. `DHeartsUI.DHUnkown` is the object the screen shows for an unknown one.
- Today the mod says nothing there: blank writes never reach the readers, so the cursor on an empty row is silent (or keeps
  the last name, to check).

### The change

- A postfix on `cmpDrawHeartsName` gives the cursor's id. Ownership comes from the save data the Magatama probe already reads
  (`dds3GlobalWork.DDS3_GBWK.hearts`), so no protected code is hooked.
- On a row not owned, say **"Not collected yet."**, your words, with no name (as you asked).
- Optional, your call: its place, such as "Not collected yet, 7 of 25", so the player can count what is missing.

**Test:** an early save (after Marogareh only, for example your new-game save or the tester's): move over the empty rows.
Small enough for the next point release.

## 3. Panic meter heartbeat

### What the meter really measures (read offline)

- **The counter:** `dds3GlobalWork.DDS3_GBWK.encountcnt` (ushort) and `encountkyori` (float, distance walked since the last
  step). `nbEncount.nbEncountCalc(id, length)` adds the distance walked; each time a fixed stretch is covered, the counter
  rises by 2 to 4 (6 to 12 when bit 0x2 of `DDS3_GBWK.stat` is on, probably an encounter-raising effect). Capped at 65000.
- **The battle:** when the counter reaches the maximum, `nbEncountCalc` rolls which enemy group appears. So an encounter is
  not a fresh dice roll each step: it comes when the counter fills.
- **The maximum:** `nbEncount.nbGetEncountMax(id)` draws a random maximum once and keeps it (in a static of a class with no
  name in the decompile) until it is reset after a battle (`nbResetEncountCount`). It returns 0 where the area has no
  encounters.
- **The meter:** `fld_Npc.fldEADraw()` (the "encounter alert" draw for the compass, `fcompassUI.alertAni`) computes
  `counter × 100 / maximum` and picks a level: 0 up to 33 %, 1 up to 66 %, 2 above; a fourth state when the maximum is 0 (no
  encounters here).

So the logic behind the meter is intact. Whatever is wrong in the remaster is in what it shows, not in the numbers. The
encounters themselves use the same counter, so a cue built on it is exact.

### How the mod would read it

- Read `encountcnt` each tick (plain data).
- Take the maximum from the game's own calls: a postfix on `nbGetEncountMax` records what it returns. The mod must never call
  it itself: when no maximum is kept yet, the call draws a random number, which would change the game's random sequence.
- Same three levels as the game, so the cue matches what a sighted player sees.
- Silent where there are no encounters (maximum 0), in menus, battles and scenes. Encounter-free stretches set by scripts
  (`fldCommand_ENCOUNT_OFF`) need a check in the probe.

### The sound (your call)

- **A. Heartbeat:** a soft, low double beat that plays while walking. Slow at level 1, faster at level 2, silent at level 0.
- **B. Level changes only:** one soft cue when the level rises, nothing else. Quieter.
- **C. On demand:** Delete (where am I) adds "Encounters: low / medium / high".

My recommendation: **A plus C**, a setting in the Sounds category, off by default for the first build.

### Sound output

The game uses Unity's own audio (no CRI middleware in the folder; `UnityEngine.AudioModule` is there). The mod's earcons today
go through `winmm` `PlaySound`, which plays one sound at a time: a steady heartbeat would cut the wall bump or the way-on tone
and be cut by them. So the heartbeat would play through a Unity `AudioSource` with a clip made in memory, which mixes with
everything. That output is also what the audio beacon needs (stereo and 3D panning), so it is groundwork for both.

### First step

A log-only probe: counter, maximum and level as you walk, the battle start, and the reset. One dungeon walk confirms the
reading before any sound is built.

**Probe verified 18 Dec 2026** (three battles in Shibuya, NG+), then removed; **1.0.3 built** the same day: `EncounterMeter` (setting off by default), with the Magatama line (always on), the Unexplored filter (setting off) and a setting to silence the opening movie line. The area summary waits.

**Built 18 Dec 2026 (1.0.3 work, untested):** `Capture/EncounterProbe.cs`, lines tagged `[Encounter]` at the Detailed log
level. Francesco chose to build the probe first, so the heartbeat, the Magatama line and the navigation items can go out in
one release.

## 4. Dungeon navigation

You are right that Nocturne's dungeons are confusing by design, and the way on already covers the worst ones. What is left:

1. **Audio beacon** (already Planned, number 2 in the README): a sound placed on the next corner of the route to the selected
   point, walked to by ear. The biggest remaining help, and the Unity audio output above prepares it.
2. **"Unexplored" filter** in the Pages list: only doors not yet gone through, so "where haven't I been?" is one filter away.
   The mod already knows explored doors per save file. Small.
3. **Area summary on demand:** for example on Delete, "4 of 7 doors explored, 1 exit, Terminal here". Uses data the mod has.
   Small.
4. **The guide's Exploring chapter** (`docs/USER-GUIDE.md` chapter 4, planned but not written): many reports of confusion
   may be about the tools rather than the dungeon. The README and the tutorial teach the keys; the chapter would teach a
   method: filter Doors, take unexplored ones, use Shift+End where there is a way on.
5. **Ask the players for specifics:** which dungeon, which room, what they tried. A named place leads to a fix; "confusing"
   in general does not.

Left out: a spoken floor map from the auto-map (heavy, hard to follow by ear) and custom waypoints (recorded in
`docs/EXPLORED-DOORS-PLAN.md`, still possible later).

My recommendation: 2 and 3 with the Magatama change in a small release; the Exploring chapter; then the beacon after the
heartbeat's audio output exists.

## Suggested order

Francesco, 18 Dec 2026: one unified release (1.0.3).

1. Panic meter probe (built 18 Dec), then the heartbeat with the Unity audio output.
2. In the same release: Magatama "Not collected yet", the Unexplored filter, the area summary.
3. Cutscenes: machine descriptions of the pre-rendered videos only (decision in section 1).
4. Audio beacon, on the same audio output.
