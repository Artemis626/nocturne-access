# First downloadable release: format and final touches (study, 4 Dec 2026)

**Spoiler warning:** this document names places and events of the game that some players may consider spoilers.

Francesco's request (4 Dec 2026, the day he finished the game with the mod): study the final touches before the first public,
downloadable release, and its format. **Study only: nothing here is built or published.** Every choice marked "Francesco" is his.
Earlier history of the public source: `docs/PUBLIC-RELEASE-PLAN.md` (silent public repository, 26 Nov 2026).

## The release plan (Francesco, 4 Dec 2026)

**The release waits on these five steps, in this order.** Francesco works on them in the following days; each is done when he
says so. The study further down (format, packaging, checks) is the background for the release itself, after the five steps.

### Step 1: the tutorial (first)

**Done (5 Dec 2026, verified by Francesco on 0.0.236 to 0.0.245):** the tutorial in the opening, the summary elsewhere, the sound library, the difficulty screen, the name entry buttons and the opening movie line. Next: step 2.

- The optional, interactive tutorial before the Conception, teaching the mod only: `docs/TUTORIAL-PLAN.md`.
- Francesco's additions (4 Dec 2026, later), studied in its section 8: step 0 (first person, blobber mode, arrows), talking to a
  person, every sound explained with a way-on sample, a sound library in the settings window, short lessons on how the game works
  (fixed cameras, the overhead map, scenes). Waiting for his go-ahead.
- Open there: his choices (key, offer or auto-start, every line's wording, the field 15 closing line), then the build and a
  new-game test run to the rooftop.

### Step 2: a general performance check

- The per-frame cost of every reader and system ticked from `ModMain` (several ticks per game frame: time in milliseconds,
  never in ticks), the walking map's rebuilds (moving collision rebuilds the map every second while a block moves, log of
  4 Dec 15:53), route plans per second (0.0.159 found 375 a second once), the speech and earcon threads, allocations per frame.
- Method to agree with Francesco: a timing probe (log only, switched off after), read on a session in a heavy area (the
  Kagutsuchi Tower, the Labyrinth, the overworld), then fixes, behaviour unchanged. 0.0.113 was the last such pass.
- **Started 5 Dec 2026 (night):** rule: nothing the mod does may change; a fix that could is a proposal. 0.0.246 adds the
  probe (`Capture/PerfProbe.cs`, details in `docs/HANDOFF.md`, last entry). Next: Francesco plays about an hour across the
  heavy places, then the logs are read and only measured hot spots fixed; then the probe goes off (`PerfProbe.On = false`).
- **Stability review done (same night):** no mod error in 20 sessions; four proposals, none changes behaviour outside an
  error: S1 guard two hooks (`BattleReader.AfterDispText`, `ExploredDoors.AfterTitleInit`), S2 write the explored-doors and
  tutorial files through a temporary file, S3 clear the escalator cache per collision version, S4 guard the earcon loop.
  Built in 0.0.247 (6 Dec 2026, Francesco changed his mind: before the probe run; way back: tag `pre-0.0.247`).
- **First probe run (6 Dec 2026, 21:39 to 22:34, 54 minutes, 0.0.247):** a New Game+ prologue, story scenes, the
  overworld, a save at a Terminal and the title screen; no battle and no fusion (Francesco continues on 7 Dec). No mod error;
  the save wrote its explored list through the temporary file (no `.tmp` left), the title reset ran. The mod takes 0.039 ms
  a frame on average (0.47 % of frame time), 0.061 ms while exploring; heaps steady (managed 20 to 52 MB, Il2Cpp 48 to
  113 MB, no growth). Of 109 frames over 50 ms, 86 had the mod under 5 ms (the game's own). The 23 others: the walking-map
  build on entering an area (8 to 22 ms, 90 ms for the session's first build, which includes first-call compilation), one
  first Pages list (60 ms), two first text-hook calls at start. No hot spot found so far; battles, fusion and a heavy
  dungeon (field 37's 103 ms build) still to measure.
- **Second run and close (7 Dec 2026, 16 minutes: battles, a fusion, the Compendium, field 37, the Diet Building):** the mod
  0.73 % of frame time, 0.045 ms a frame in battle; only area-entry work over 5 ms (walking map up to 138 ms in the Diet
  Building's Central Tower, the first Pages list of an area 60 to 90 ms), inside the game's own area change. **Step 2 done:
  no measured hot spot, nothing changed.** Proposal left open (Francesco's choice, it changes timing): build the walking map
  over several frames. The probe is off from 0.0.248.

### Step 3: a general copyright check

- `tools/copyright-check.pl` again over every tracked file and the whole history (method in `docs/PUBLIC-RELEASE-PLAN.md`,
  sections 1 and 2: runs of six words or more against the game's text corpus), plus the commit messages.
- The README's sources, the way-on table and the guide links checked; `THIRD_PARTY_NOTICES.md` matched to whatever the
  release bundles (MelonLoader, NVDA controller client: section 2 below).
- **Done 5 Dec 2026 (night), findings in `docs/HANDOFF.md` (last entry):** files, history since 26 Nov and commit messages
  clean of anything but short interface and narration lines; two short dialogue fragments to paraphrase (C1); no personal
  data; all links answer; the way-on table complete. Proposals: C1 paraphrase the fragments (normal commit, no history
  rewrite recommended), C2 credit the Diet Building guides in the Acknowledgements, C3 the notices below. C1 and C2 built in 0.0.247 (6 Dec); C3 with the package.
- **What `THIRD_PARTY_NOTICES.md` must cover for the all-in-one zip (option B), to write with the package:**
  - MelonLoader 0.6.1 (Apache 2.0): ship its `MelonLoader/Documentation` folder unmodified (`LICENSE.md`, `NOTICE.txt`, and
    `README.md` with its credits list); the notices name the version and say the files are unmodified.
  - Inside MelonLoader: Il2CppInterop (LGPL 3.0): its licence text in the zip (the GPL 3.0 text is already `LICENSE`);
    Dobby (`dobby.dll`, Apache 2.0); HarmonyX, MonoMod, Mono.Cecil, Tomlet and the other MIT libraries, and Microsoft's .NET
    libraries in `MelonLoader/net6` (MIT): named, with a pointer to MelonLoader's credits.
  - NVDA controller client (LGPL 2.1), if bundled: its full licence text, "unmodified", the package version and the source link.
  - The mod (GPL 3.0): `LICENSE` and the link to the source at the release tag.
  - **Never package from the game folder:** it holds `MelonLoader/Il2CppAssemblies` (generated from the game's code), logs
    and `UserData`. MelonLoader comes only from its official 0.6.1 zip.

### Step 4: logging and debug tools off by default

- One switch for all debug output, off by default for players, on in Francesco's own config (memory "debug logging at
  release"): the navigation trace (`NavProbe`, config `Diagnostics`, on today), `GameFlagWatch`, the `[Battle:Data]` lines,
  `Probes`, the text probe, the `[Nav:Poi]` / `[Nav:WayOn]` detail lines.
- Debug keys (Ctrl+F3, Ctrl+F6, Ctrl+Shift+F6, Ctrl+F7: dumps and probe) kept but inert unless the switch is on, or kept for
  bug reports: Francesco chooses. Probes already switched off in code (`FadeWatch`, `ChaseProbe`, `PipeProbe`,
  `MagatamaProbe`) removed or left dormant. The log archive keeps 20 sessions (`LogArchive.Keep`): fine for players.
- A fresh-config check: every default as a new player should have it.
- **Study (7 Dec 2026, evening; no code changed). Francesco: testers try the mod in the coming days, so the tools stay
  available; the more advanced logging goes off.** What exists today:
  - Volume: about 1 MB of log an hour (21:39 session: 976 KB in 54 minutes, 5383 lines; 17:26 session: 572 KB in 16
    minutes, nav dumps included). The archive keeps 20 sessions (`LogArchive.Keep`, about 11 MB now). Not a disk problem;
    the aim is readable tester logs and less work per frame.
  - Lines by tag (21:39 session): `[SPEECH]` 1074, `[Perf:Total]` 819 and `[Perf]` 326 (the probe, already off since
    0.0.248), `[Text]` 577 (TmpRouter's first classification of each text component), `[Nav:Walk]` 491, `[Nav:Trace]` 478 and
    `[Nav:Change]` 373 (`NavProbe`, config `Diagnostics`, on by default), `[Dialogue]` 330, `[Nav:Poi]` 179 (the whole
    Pages list on every rebuild), `[Nav:Blob]` 149; in battle `[Battle:Data]` (153 in 16 minutes, every value on change).
  - Switches: `[NocturneAccess_Navigation] Diagnostics` (true; gates only `NavProbe`, restart needed),
    `[NocturneAccess_Debug] VerboseLogging` (false; only 5 `Log.Debug` call sites), `TextProbe` (false; research probe).
    Nothing gates `[Battle:Data]`, `[Text]`, `[Nav:Walk]`, `[Nav:Poi]`, `[Nav:Blob]`, `GameFlagWatch` (`[Nav] The game sets
    the ... flag`) or the per-system detail lines: 353 `Log.Info` call sites in all.
  - Debug keys, all on Ctrl: Ctrl+F3 battle dump, Ctrl+F6 UI dump, Ctrl+Shift+F6 navigation dump, Ctrl+F7 text probe
    toggle. Dumps go to `UserData/NocturneAccess/BattleDumps`, `NavDumps` and the log.
  - Dormant code: `Capture/FadeWatch.cs`, `ChaseProbe.cs`, `PipeProbe.cs`, `MagatamaProbe.cs` (commented out in `ModMain`),
    `PerfProbe.cs` (`On = false`).
  - Saved configs: an existing `NocturneAccess.cfg` keeps `Diagnostics = true`; only a new entry name (as `TraceIntervalMsV2`
    and `TextProbe` did) gives existing players a new default.
- **Proposed design (for the next chat, choices marked for Francesco):** one setting, `[NocturneAccess_Debug] LogDetail`,
  three levels: **Normal** (default for players and testers: start, patches, errors and warnings, `[SPEECH]`, settings
  changes, explored-door facts, battle start and end, area changes, one line per dump), **Detailed** (Francesco's own cfg:
  everything logged today except the probes: `NavProbe`, `[Battle:Data]`, `[Nav:Poi]` lists, `[Nav:Walk]` grids, `[Text]`,
  `[Nav:Blob]`, `GameFlagWatch`, per-system details), **Off** (errors only, no `[SPEECH]`). A `Log.Detail(...)` call
  replaces `Log.Info` at the noisy sites, so the check costs nothing at Normal (and the string is not built). The debug keys
  stay on at every level, so a tester can send a dump on request (Francesco's call). The dormant probes stay as files (or
  are removed: his call). A fresh-config start checks every default.

- **Built (7 Dec 2026, night): 0.0.250, Francesco's choices (all six recommendations taken):**
  - **Setting:** `[NocturneAccess_Debug] LogDetail` = Normal (default), Detailed or Off. Cfg file only, not in the settings window; needs a restart. It is a new entry, so every saved config starts at Normal. Francesco's own cfg was set to Detailed by hand.
  - **Normal keeps:**
    - the start line (with the level);
    - the speech backend, the key bindings, `[Patch] Summary`, `[Scene]`;
    - `[SPEECH]` and `[SPEECH-MUTED]`;
    - `[Settings]`;
    - `[Battle]` UI up, back, gone, "Start:", "Results screen", HP-left toggle;
    - `[Nav:Change] fieldID` and `areaID`;
    - `[Nav:Explored]`, `[Tutorial]`, `[Prize]`, `[Chase]`;
    - `[Nav:WayOn]` "No way on";
    - the "Off in the config" lines;
    - `[LogArchive]` and `[Sound]` drops;
    - the dumps, in full as today;
    - the probes when switched on;
    - every Warn and Error.
  - **Detailed adds** every other line of `Systems/` and `Core/TmpRouter`, the per-hook `[Patch]` lines and the rest of `NavProbe`.
  - **Off:** Warn, Error, the start line and the dumps (`Log.Always`: `DumpWriter`, `UiTreeDumper`, so a dump key works at every level).
  - **Gate:** `Log.Detail(...)` takes an interpolated string handler (`Core/Log.cs`, `DetailHandler`), so below Detailed the string is not built. Every hole was checked to be a read. Costly builders also check `Log.Detailed` first: the Pages list, `[Battle:Data]` (`LogData` returns at once), the switching-blocks line, and the target scope and group target lines.
  - **`Diagnostics` retired:** `NavProbe` runs at every level, as with the old default true, because its trace also refreshes the collision copy; only its lines follow the level. `TraceIntervalMsV2` kept.
  - **Unchanged:** `VerboseLogging` (5 `Log.Debug` sites) and `TextProbe` stay as they were. The debug keys stay active at every level. The dormant probes are kept as files. The archive keeps 20 sessions.
  - **Measured before the change:** 9.8 hours of archived logs, 6469 lines and 1071 KB an hour. Expected at Normal: about 1800 lines and 160 KB an hour, nine tenths of them `[SPEECH]`.

### Step 5: Francesco's rundown of future work

**Done (8 Dec 2026): README section "Planned"**, his list in his order: (1) cutscene descriptions, (2) audio beacon navigation with 3D spatial sound, (3) controller support, feasibility unclear, (4) help beyond blind accessibility (motor impairments, missing limbs; partly done by "Speak only mod keys"). "Not planned", now or ever: the Puzzle Boy minigame and the Third Kalpa chase (much work for a small part of the game; both already handled: the Geis gift, `ChaseOff`). Other screen readers: Prism already chosen and built as the secondary backend (0.0.224, `Backend` in the cfg), not on the list. Left off his list (still recorded in the plans): the self-installing batch file and self-updating, custom waypoints, key help pages for the remaining screens.

Study notes (4 Dec):

- His own list of what must be implemented after the release, so it is public and on record. Items he named: **cutscene
  descriptions** (his own text per cutscene, the mod gives the event ids), **controller support** (mod actions on a held
  button), **audio beacons** as an alternative to auto-walking.
- Already studied and waiting there (`docs/RESIDENT-ACCESS-IDEAS-PLAN.md`): other screen readers step 2 (choose the backend
  in the settings window), the self-installing batch file, self-updating; from `docs/SETTINGS-TUTORIAL-PLAN.md`: the same
  long-term wishes. Others from the notes: an accessible version of the Third Kalpa chase (off by default today), the Manikin
  Kid's puzzle in Asakusa, custom waypoints (`docs/EXPLORED-DOORS-PLAN.md` item 4), key help pages for the remaining screens.
- Where it lives: a section of the README ("Planned") or its own file, his choice; it is his rundown, so the wording is his.

### After the five steps

The release itself: format, packaging and the last checks in the sections below (all-in-one zip recommended, version 1.0.0
proposed, untested features, New Game+ from the New Cycle file, guide chapters, GitHub Releases, website links on his word).

## 1. What a player needs today

- The game (Steam), with the free Chronicle Pack DLC recommended.
- **MelonLoader 0.6.1** (Apache 2.0), installed into the game folder. It needs the **.NET 6 Desktop Runtime (x64)** and, on its
  first start, generates the game's assemblies (the log line `RemoteAPI.DumperVersion` belongs to that step). The first start
  takes much longer and is silent: the mod cannot speak before MelonLoader has finished.
- **The mod: one file**, `Mods/NocturneAccess.dll`. Its data (`WayOn.txt`, `AreaPoints.txt`, `ScriptNames.txt`,
  `TilePuzzles.txt`) is embedded in the DLL, so nothing else has to be copied. It writes `UserData/NocturneAccess.cfg` and
  `UserData/NocturneAccess/` (explored doors, logs, dumps) by itself.
- **`nvdaControllerClient.dll`** (64-bit, NV Access, LGPL 2.1) beside `smt3hd.exe`; or `prism.dll` for other readers.
- The Steam launch option `--melonloader.hideconsole`, or NVDA reads the console.

So the mod itself is already as small as a release can be. The work is in getting MelonLoader and the speech DLL into place
without sighted help.

## 2. Release format: options

### Option A: the mod alone (one small zip)

- Zip: `Mods/NocturneAccess.dll`, `README.txt` (install steps), `LICENSE`, `THIRD_PARTY_NOTICES.md`, the player's guide.
- The player installs MelonLoader 0.6.1 and the NVDA client separately, as the README says now.
- **Pro:** nothing third-party redistributed; tiny; also the right package for updates.
- **Con:** three downloads and a folder layout to get right, by ear. MelonLoader's GUI installer has not been checked with a
  screen reader, and it offers newer versions by default (the mod is built and tested against 0.6.1 only).

### Option B: all-in-one zip (recommended for the first release)

- One zip that is extracted straight into the game folder (`steamapps\common\smt3hd`):
  - MelonLoader 0.6.1 x64, unmodified, exactly as in its official release zip (`version.dll`, the `MelonLoader` folder), with its
    licence and notice files;
  - `Mods\NocturneAccess.dll`;
  - `nvdaControllerClient.dll`, 64-bit, unmodified, from NV Access's controller client package;
  - a `Nocturne Access` folder with the README, the player's guide, `LICENSE`, `THIRD_PARTY_NOTICES.md` and the licence texts of
    the two bundled components.
- Player steps: download, extract into the game folder (overwrite yes), set the launch option, start the game, wait for
  "Nocturne Access loaded" (the first start is slow).
- **Licences allow it:** MelonLoader is Apache 2.0 (redistribution with its licence and notices), the NVDA controller client is
  LGPL 2.1 (an unmodified library may be redistributed with its licence text and a pointer to its source). `THIRD_PARTY_NOTICES.md`
  already says "if a release ever bundles it, its full license text goes here": that becomes true. Prism stays a separate,
  optional download (MPL 2.0 would allow bundling too, but it is untested).
- **Con:** about 10 to 20 MB instead of a few hundred KB; the zip must be rebuilt if MelonLoader is ever changed.
- Many accessibility mods for Unity games ship this way, because it removes the hardest step for a blind player.

### Option C: an installer program

- Not recommended: an installer needs its own accessibility testing, may trip antivirus software, and adds code to maintain. A
  zip extracted into the game folder is what screen-reader users of game mods already know.

### Recommendation

**Option B as the main download, Option A as a second file of the same release** (for players who already have MelonLoader, and
for later updates). Francesco chooses.

## 3. Things to check or decide before packaging

### To verify, offline or on a clean install

- **The console without the launch option:** whether MelonLoader 0.6.1 can hide its console from a file in the game folder (newer
  MelonLoader versions have a loader configuration file; whether 0.6.1 has one must be read from its own files, not assumed). If it
  can, the zip ships that setting and the Steam step disappears.
- **.NET 6:** whether MelonLoader 0.6.1 asks for the runtime, downloads it, or fails silently when it is missing. The README must
  say exactly what the player hears or sees in that case.
- **First start:** whether it needs an internet connection (assembly generation), and how long it takes. The README warns of it.
- **A clean install test:** a second copy of the game folder (or another person's PC) with nothing but the zip, played to the first
  dialogue. Only this proves the package.

### Release hygiene (code)

- **Debug logging behind one switch, off by default** (decided earlier, memory "debug logging at release"): the navigation trace
  (`NavProbe`, `Diagnostics = true` today), `GameFlagWatch`, the `[Battle:Data]` lines and `Probes`. A session log is about 1.7 MB
  today. Ask players for logs with the switch on only when they report a bug. Francesco keeps it on for his own testing.
- **Fresh-config check:** start with no `NocturneAccess.cfg` and confirm every default is the one a new player should have (way on
  on, blobber mode on, chase off, Geis gift on, sounds on, debug off).
- **Version number:** the dev builds count 0.0.x. Proposal: the first release is **1.0.0** (the game is completable), later builds
  1.0.1 and so on. Francesco chooses; `Core/ModMain.cs` and the csproj change together, and the GitHub tag matches (`v1.0.0`).
- **Small fix seen in the last log:** the title screen's exit question is spoken "> End the game?"; the ">" should go, as it
  does for narration since 0.0.137.

### Features still marked untested

To test in a short session before release, or to list as "not yet tested" in the release notes:

- 0.0.213 key remapping in the settings window;
- 0.0.218 the Doors filter with named-room doors;
- 0.0.224 Prism (other screen readers): stays "untested, reports welcome", as the README says;
- 0.0.227's wording ", behind switching blocks";
- 0.0.232 "Say totals with HP and MP" off; 0.0.233 MP in ally target lines and "MP after actions".

### Other game modes and New Game+

- **New Game+ from the New Cycle save:** the playthrough never ran it. In a new cycle the game unlocks first person itself (flags
  2208 / 2225), while the mod answers the view flag (2800) in memory: start the New Cycle file and check V, blobber mode and the
  first area. A short check, since the mod never writes those flags.
- **New Game and Maniax:** the data was compared offline (README "Game modes"); a start of each to the first save would be
  enough to say "tested to the first save" in the README.

### Documents

- **README:** an "Installing" section written for the zip (steps only, in the order they are done), the status line, a link to the
  release; the requirements section kept for Option A.
- **Player's guide (`docs/USER-GUIDE.md`):** chapters 1 to 8, 10 and 11 still say "To write". Chapters 1 (installing), 2 (first
  steps) and 11 (when something goes wrong) are the minimum for a release; the rest can follow in updates. Shipped as a text or
  Markdown file in the zip, and readable on GitHub.
- **Key help:** F1 on every screen (memory "key help"): the screens without a page yet need at least the mod's keys.
- **Release notes:** what the mod does (the README's list), what is changed for accessibility (the README section, verbatim),
  known limits (untested modes and readers), how to report bugs (GitHub issues, with the log from
  `UserData\NocturneAccess\Logs`).
- **Copyright check again** before the release (`tools/copyright-check.pl`, as on 26 Nov 2026), and `THIRD_PARTY_NOTICES.md`
  updated for whatever is bundled.

## 4. Where it is published

- **GitHub Releases** on `Artemis626/nocturne-access`: tag `v1.0.0`, the zip(s) as release assets, the release notes as the
  description. Players get a stable download link, and every later release keeps its own.
- **Website:** the Projects page (19) gets a "Download" link and the technical overview (13) its release line, each only with
  Francesco's go-ahead for that change. His own presentation can come with it or later.
- Announcements (forums, communities) are Francesco's choice and his to post.

## 5. Proposed order (after the five steps above)

1. Francesco's choices: format (B plus A?), version number. The tutorial is in the first release (step 1).
2. Code: debug switch off by default, the ">" fix, fresh-config defaults.
3. Short test session: untested features above, the New Cycle file, a New Game start.
4. Documents: README install section, guide chapters 1, 2 and 11, release notes, copyright check, notices.
5. Package: a script (`tools/package-release.ps1`) that builds Release, copies the DLL and the documents, and zips Option A; for
   Option B it adds the unmodified MelonLoader 0.6.1 and NVDA client files from a local folder Francesco downloads once (the
   script never downloads anything by itself).
6. Clean install test with the zip.
7. Publish on GitHub Releases, then the website links, on his word.

## 6. Open decisions for Francesco

- Format: all-in-one (B), mod only (A), or both.
- Bundle the NVDA controller client, or keep it a separate download.
- Version number of the first release (1.0.0 proposed).
- Which guide chapters must be written before the release.

## 7. Release 1.0.0: packaged (8 Dec 2026, night)

Francesco's choices: option B (full zip, NVDA client and Prism bundled) plus option A (mod-only zip), version 1.0.0. Built locally with `tools/package-release.sh`, not published; details in `docs/HANDOFF.md` (8 Dec, night). Next: his clean-install test on another PC (9 Dec), fixes if any, then publishing on his word: GitHub release `v1.0.0` with both zips and the `.sha256`, the README status line, website pages 19 and 13.

**Released 9 Dec 2026:** clean install on a second, slow PC passed (whole tutorial, no mod error); GitHub release `v1.0.0` with both zips and the `.sha256`; README, technical overview and website updated on Francesco's word.
