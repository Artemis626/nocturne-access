# Nocturne Access

A screen reader accessibility mod for Shin Megami Tensei III Nocturne HD Remaster (Steam). It speaks the game through NVDA so that blind and low-vision players can play it.

## Status

Playable from start to finish. It speaks the game's own text through NVDA: nothing is guessed or made up.

**The whole game has been completed with the mod.** On 4 December 2026 the full playthrough, in Chronicle mode and in long sessions with eyes completely closed, ended with the final bosses beaten and the game's New Cycle save for New Game+. It covered the main story from the opening to the ending, the optional Labyrinth of Amala in full, and side content along the way. Every new area brought something the mod had not met before, and each was fixed as it came up.

**The latest version is 1.0.4 (20 December 2026; first release 1.0.0, 9 December 2026):** download it from the releases page, https://github.com/Artemis626/nocturne-access/releases/latest , and follow "Installing" below. It was tested on a clean install on a second, low-performance computer before release. The source code is public.

Bugs, questions and suggestions are welcome as GitHub issues: https://github.com/Artemis626/nocturne-access/issues

### What you can do in game right now

- **Story and menus:** dialogue with speaker names, choices, prompts, every menu, saving and loading, config, the difficulty choice, name entry with its cursor buttons, and a line on the opening movie that says how to reach the title menu.
- **Battles:** whose turn it is, Press Turns, enemy actions, damage and healing, weaknesses and critical hits, statuses as they start and end, Analyze results, skill costs, summoning with each demon's level, HP and MP, and battle results including bosses. Status keys read your party and the enemies at any time, and a battle log repeats what just happened.
- **Shops and services:** the Junk Shop with prices and owned counts, the Fountain of Life with fees, the Terminal and Amala Link travel, Rag's Jewelry trades. At the Cathedral of Shadows: both fusion tables with results and the Demon Compendium.
- **Exploration:** a list of nearby points of interest (doors, exits, ladders, people, demons, item boxes, events); auto-walk to any of them, or spoken directions to walk there yourself; first-person blobber mode that keeps the game's own controls and announces walls and openings; "Where am I"; a memory of the doors you've been through, and of opened boxes; the way on (Shift+End) in the hardest dungeons; step-by-step help for the Obelisk's time puzzles; an autopilot for the Labyrinth's falling minigame. This works in dungeons, fixed-camera rooms and on the overworld map.
- **Magatama:** every Magatama can be collected with the mod; on the Magatama screen each row says its place ("Marogareh, 1 of 25"), and a row you have not collected yet says "Not collected yet, 7 of 25." (without its name); one of them is given by the mod in place of an inaccessible minigame (see "Content changed or skipped for accessibility" below).
- **Tutorial:** an optional, interactive tutorial in the opening of a new game teaches the mod's keys; elsewhere a spoken summary of it can be played from the settings (see "Tutorial" below).

### Voice acting

The mod speaks every line of dialogue, voiced or not. It does not stop speaking when a line is voiced, and as far as we can tell it can't be made to. The game fully voices only some scenes and characters, voices other lines only in part (a few words, a greeting), and leaves the rest silent. Even when a voice clip is playing, nothing in the game tells a fully voiced line from a partly voiced one. Automatic muting would therefore cut text the voice never says.

Two ways to handle it:

- **Interrupt your screen reader** when a line is voiced: a quick key press stops the speech (with NVDA, for example, Caps Lock or Control). The developer played the whole game this way.
- **Turn the voices off:** Config, AUDIO tab, VOICE VOLUME at its lowest. The original PlayStation 2 release had no voice acting at all, so this is still the game as it was first designed.

### Languages other than English

The mod is in English only, and it has been tested only with the game set to English. The game itself ships eight text languages (English, French, German, Italian, Spanish, Japanese, Korean and Chinese; Steam's language setting for the game chooses one), and players have asked for the mod in theirs. The developer would like that too. The mod is not translated because it would not be done well, and a careless translation would make the mod worse than English is.

Why it is harder than translating a list of lines:

- **Much of what you hear is built by the mod**, not read from the game: navigation lines ("Explored door to East Hall 1F, passage", "via 3 doors"), battle lines, settings, key help, the tutorial. That is about a thousand phrases, many of them put together from pieces at the moment they are spoken. English allows this; languages with gender, plural forms and a different word order do not. Each of those lines would have to be rebuilt as a whole sentence before it could be translated, and that touches almost every part of the mod.
- **Some features read the game's own English text.** For example, status names such as Sleep or Panic come from the game's help line "Cures Bind/Sleep/Panic", because the game shows statuses only as icons. In other languages that line has another shape, and every such spot needs its own rule for each language.
- **A wrong word is worse than an English one.** The mod should use the game's own vocabulary: the same names for statuses, menus and places that the game uses in that language. A line that doesn't match the game can be misleading or make no sense, and you can't check it by looking at the screen.
- **Each language needs its own playthrough to test.** The game ties saves to their text language (a save made in one language won't load in another), so checking a translation means playing it, in that language, by someone who speaks it. The developer can't do that for languages they don't speak, and untested changes this wide could bring bugs into features that work today.

**Help is welcome.** If you play with a screen reader in another language and would like to help, open an issue on GitHub: to report how the mod behaves with the game in your language, to offer to test, or to discuss translating it. Pull requests are welcome too, if they keep the game's own wording for that language and leave English unchanged.

### Design principles

- **The game stays as vanilla as possible.** The mod makes up for what a blind player cannot see. It does not make up for what every player finds hard: an obscure quest or an unintuitive chain of events is the same puzzle with or without the mod, so the mod leaves it to the player. Example: the Labyrinth's Star Key, found only through a chain of conversations across several places.
- **The way on (Shift+End) is a last resort.** It is used only in dungeons where getting through feels impossible without the game's map, never to point the way through the story.
- **Where the game hides the map from everyone, so does the mod.** It makes moving without the map completely reliable instead. The Labyrinth's Fourth Kalpa gives no map to any player; with the mod it was crossed blind, challenging but doable, with no way on.
- **Changes are a last resort too, and always disclosed.** Sound cues come first, then help that does the task for you, and skipping a part only when nothing else works. Every change is listed below with its switch, and bosses are never skipped.

### Game modes

**Recommended: play in Chronicle mode.** The Chronicle Pack is free DLC on Steam (it must be downloaded separately from the game). It is the mode the mod is played and tested in, so it is the one with full compatibility.

The mod is meant to work the same in every mode the game offers: **New Game** (the 2003 game, without the extra content), **Chronicle** (the free Chronicle Pack DLC, with Raidou, the Labyrinth of Amala and more) and **Maniax** (paid DLC, with Dante instead of Raidou). It is played and tested in Chronicle mode. The game's data was compared offline: Maniax uses the same maps, doors and puzzles as Chronicle (only story scenes differ), so the Labyrinth's way on and the changes below apply to both, and where the mod names Raidou it says Dante in Maniax. New Game has no Labyrinth, so none of that comes up there.

### Content changed or skipped for accessibility

**Spoiler warning:** some of the points below name places, characters and puzzles that some players may consider spoilers.

A few short parts of the game depend on reacting to what is on screen faster than speech or sound can tell you. Rather than hold back the whole mod for them, the mod changes them, and says so here. Each change to how the game plays can be switched off to play the game's original version: in `UserData/NocturneAccess.cfg` (with the game closed), or with a key in game where noted. The last two items only add words to the Pages list and change nothing in the game.

- **The Labyrinth of Amala, Third Kalpa: Raidou's chase (Dante's in Maniax mode).** A stealth section in real time: the pursuer runs faster than a player can react by ear, even with the mod's warning sounds. With `ChaseOff = true` (the default) he stands still and never catches you, and on first reaching the chase after loading a save the mod says so ("Chase disabled: set ChaseOff to false ...");  the rest of the section, its doors and the story go on as normal. **The boss fight against him at the end is never skipped.** The chase is built around seeing him coming, and no sound cue can make up for that, so it stays off by default. With `ChaseOff = false` you get the game's chase, with a low pulse that quickens as he closes in (`ChaseSound`).
- **The Labyrinth of Amala's falling minigame.** The mod steers the fall for you (a direction key takes over at once; the "Falling minigame autopilot" setting switches it off), and the party takes no damage from objects hit (`PipeNoDamage = true`, the default; macca lost to hits is unchanged).
- **Asakusa: the Puzzle Boy minigame (the Manikin child), a visual block puzzle the mod cannot read.** Its prize, the Geis Magatama, is needed for later challenges. Once you beat Metatron in the Labyrinth of Amala, the mod gives you Geis the way the Puzzle Boy does, and marks his prize as taken (`GeisGift = true`, the default; it says "Metatron defeated: the Puzzle Boy's prize is yours. Obtained the Geis Magatama."). With `GeisGift = false` the prize stays with the minigame.
- **Diet Building, East Wing 1F: the statue room.** Sighted players find the one statue whose floor reflection shows no figure. The game draws that statue at random (again after each wrong pick); the mod reads the game's choice and the Pages list says "Examine, true statue" for it. The other statues and the fight behind the true one are unchanged.
- **Tower of Kagutsuchi, 167F: the four Reason doors.** Four doors on the floor's cardinal axes, each reached by its own route's lift, and only the one of the player's Reason opens (Shijima north, Musubi west, Yosuga east, no Reason south: the game's script, and [AppMedia's tower chart](https://appmedia.jp/?p=5582803)). The game says this nowhere, so the Pages list adds the Reason to each of them ("Door, passage, Reason: Shijima") without saying which is yours. The doors themselves are unchanged.

Keys: `docs/KEYS.md`. Player's guide: `docs/USER-GUIDE.md`. Roadmap: "Planned" below.

## Installing

Each release has two zips:

- **`NocturneAccess-<version>-full.zip`:** everything in one download. It holds MelonLoader 0.6.1, the mod, NVDA's controller client and Prism (for other screen readers), all unmodified, and their licences. Use this one the first time.
- **`NocturneAccess-<version>-mod-only.zip`:** only the mod, for updates or if you already have MelonLoader 0.6.1 and the speech files.

### With the full zip

1. **Before you start:**
   - Install the game from Steam. The free Chronicle Pack DLC is recommended (see "Game modes").
   - Install the **.NET 6 Desktop Runtime, x64**, from Microsoft: https://dotnet.microsoft.com/download/dotnet/6.0 (under ".NET Desktop Runtime", the Windows x64 installer). MelonLoader needs it.
2. **Unblock the zip.** Windows marks downloaded files, and this can stop MelonLoader loading them. Right-click the zip, choose Properties, tick "Unblock" if it is there, then OK.
3. **Open the game folder:** in Steam, right-click the game in your library, then Manage, then Browse local files. It is usually `steamapps\common\smt3hd`.
4. **Extract the zip into that folder**, so that `version.dll` sits beside `smt3hd.exe`. Answer yes if Windows asks to replace files.
5. **Hide the MelonLoader console:** in Steam, open the game's Properties, and under Launch Options type `--melonloader.hideconsole`. Otherwise NVDA can read the console's text.
6. **Start the game.** The first start is much slower than usual and silent: MelonLoader prepares the game's files, and it needs an internet connection to download its tools. Then you hear "Nocturne Access loaded". Later starts are quick.
7. **Start a new game:** the tutorial is offered in the opening.

The mod writes its settings to `UserData\NocturneAccess.cfg` and its own files to `UserData\NocturneAccess` in the game folder.

### With the mod-only zip

You need the game, the .NET 6 Desktop Runtime (x64), MelonLoader 0.6.1 from its official releases only (https://github.com/LavaGang/MelonLoader/releases/tag/v0.6.1; the mod is built and tested against this version), and the speech file below. Extract the zip into the game folder: it puts `NocturneAccess.dll` in `Mods`, and the documents in a `Nocturne Access` folder. To update, extract the new mod-only zip over the old one; your settings and explored doors are kept.

### Removing the mod

Delete `version.dll` from the game folder: the game then starts without MelonLoader and without the mod. To remove everything, also delete the `MelonLoader`, `Mods`, `Plugins`, `UserLibs`, `UserData` and `Nocturne Access` folders, `dobby.dll`, `nvdaControllerClient.dll` and `prism.dll` (only if no other mod uses them).

## Requirements

- Shin Megami Tensei III Nocturne HD Remaster, Steam version.
- .NET 6 Desktop Runtime (x64).
- MelonLoader 0.6.1 (in the full zip).
- NVDA with its 64-bit controller client (in the full zip), or another screen reader through Prism (in the full zip, untested).

### Screen reader support

The mod is aimed primarily at **NVDA**, and it has been fully tested with NVDA only. It speaks by calling NV Access's 64-bit controller client, `nvdaControllerClient.dll`, directly, which is lean, fast and reliable.

The full zip includes the controller client. With the mod-only zip, get it yourself: many players of accessibility mods already have a copy from another mod (use the 64-bit copy). Otherwise download it once from NV Access's own website, which works well with a screen reader:

1. Open NV Access's official release page: https://download.nvaccess.org/releases/stable/
2. Download the file whose name ends in `_controllerClient.zip`, for example `nvda_2025.3_controllerClient.zip`.
3. In the zip, open the `x64` folder and copy `nvdaControllerClient.dll`. Use the 64-bit copy, not the 32-bit one in `x86`.
4. Paste it into the game folder, beside `smt3hd.exe` (for example `steamapps\common\smt3hd`). The mod also looks in the game's `UserLibs` folder.

#### Other screen readers and Windows voices (optional, untested)

Other screen readers (JAWS, Narrator, ZDSR and others) can work through **Prism**, a free speech library by Ethin Probst (MPL-2.0 licence). This support is new and **has not been tested** with any reader other than NVDA: reports are welcome as GitHub issues. When no screen reader is running, Prism speaks with a Windows voice instead.

The full zip includes `prism.dll`. With the mod-only zip, get it yourself:

1. Open Prism's release page: https://github.com/ethindp/prism/releases
2. Download `prism-windows-x64.zip` from the latest release.
3. In the zip, open `dynamic`, then `release`, then `bin`, and copy `prism.dll` (only that file).
4. Paste it into the game folder, beside `smt3hd.exe`, or into the game's `UserLibs` folder.

Prism needs Windows 10 or later. When the mod speaks through Prism, its first line says which voice it chose, for example "Nocturne Access speaking through JAWS." NVDA, when it is running and its controller client is there, always comes first; Prism is used only when NVDA is not. To force one, set `Backend` under `[NocturneAccess_Speech]` in `UserData\NocturneAccess.cfg` to `nvda`, `prism`, `tolk` or `log` (default `auto`).

The mod works alongside other MelonLoader mods for this game, such as Nocturne Graphics Configurator.

**Screen reader users: hide the MelonLoader console.** In Steam, open the game's Properties, and under Launch Options enter `--melonloader.hideconsole`. Otherwise NVDA can end up reading the console's log text, especially when playing with a controller (which keeps working when the game window is not focused). Logs are still written to `MelonLoader/Latest.log`.

## Keys

Press **F1** on any screen to hear its keys: the game's own (from its button guide) and the mod's. The mod's keys are grouped: F1 key help and F2 repeat; F3 party status (in battle and outside), F4 enemies, F5 battle log; F6 centre on the square; Page Up, Page Down, Home, End, Shift+End and Delete for moving around; Shift+F the settings; F7 the tutorial (in the opening of a new game; elsewhere it pauses and resumes the tutorial summary). F8 sums up the area you are in (how many of its doors you have gone through, its exits, its item boxes and how many are opened, and its Terminal, shops, Cathedral of Shadows and Fountain of Life by name). The full list is in `docs/KEYS.md`.

## Settings

Press **Shift+F** in the field, on the overworld or in battle to open the mod's settings. A small window appears in the middle of the screen, and every row is spoken. It never opens inside a game menu, and while it is open the game does not react to any key.

- **Categories:** W and S (or the arrow keys) move, Enter opens one, C or Escape closes the window.
- **Inside a category:** W and S move, A, D, Enter or Space switch the setting on or off, C or Escape go back to the categories.
- **Anywhere in the window:** Shift+F closes it, F2 repeats the row, F1 says these keys.

Every change is saved at once to `UserData/NocturneAccess.cfg` and takes effect straight away, except where the window says otherwise.

- **Speech:** speaker on every page; braille output; say totals with HP and MP ("HP 38 of 65", or only "HP 38"); speak only mod keys (off by default, 0.0.248): for players with limited hand or arm movement who read the screen themselves and remap the mod's keys. On, the screen reader speaks only the answers to the mod's keys (points of interest, filters, walks and their end, directions, the way on, where am I, the status keys, key help, the settings window) and the tutorial; dialogue, menus, battle lines, banners and wall and door cues are not spoken. Sounds keep their own settings. Silence the opening movie line (off by default, 1.0.3): the line said when the opening movie starts is not said.
- **Battle:**
  - Speak HP changes: the damage or healing after each action.
  - Enemy HP (off by default): an assist, since the game shows sighted players no numbers for enemies. On, an enemy picked as a target, the F4 enemy list, the HP left after a hit and the battle log (F5) give enemy HP. Off, none of them do, whatever the rows below say. The Analyze screen keeps HP, as the game shows it there.
  - Speak HP left after actions (off by default): the HP left after each hit or heal; enemies only while Enemy HP is on.
  - MP after actions (off by default): the party's MP left when MP is restored or drained.
  - Longer battle log (off by default): F5 says the last 8 turns, 4 of each side; off, only the latest turn of each side.
  - Not a setting: an ally picked as a target always says its HP and MP.
- **Navigation:** blobber mode (switched at once, and kept for the next start); falling minigame autopilot; door kinds; points of interest in map order; landmarks reached by leaving the area (experimental, off: landmarks reached only by leaving the area and coming back through other areas, by doors you have walked through; routes inside the area, "via 1 door", always work); the way on (off: Shift+End only says it is off, and its tone is not played). Unexplored filter (off by default, 1.0.3): Shift+Page Up and Page Down also offer "Unexplored", the doors, rooms and ladders of the area you have not gone through yet in this save file; named places such as the Terminal, shops, the Cathedral and the Fountain are left out, doors to other areas stay.
- **Sounds:** wall bump; door tone; way-on tone; alarm tones; camera change tones (0.0.212: a swish and a low note into a fixed-camera room, a higher note back to the free camera); secret area and section exit tones; chase pulse. Encounter heartbeat (off by default, 1.0.3): the panic meter as a sound, a soft low heartbeat while you walk where random battles happen, silent when the next battle is far, then quickening with every step from about one beat a second to about three a second just before a battle, and a little louder; it follows the game's own encounter counter.
- **Sound library** (0.0.234): every sound the mod makes, named by its meaning ("Wall bump: you walked into a wall", "Way on available in this area" ...). Enter plays it, even when that sound is switched off under Sounds.
- **Tutorial:** "Offer the tutorial" (on, the default: every new game offers it in the opening until it is finished; off: never) and "Restart tutorial", which in the opening restarts it there. Anywhere else that row is "Tutorial summary" (see "Tutorial" below).
- **Keys** (0.0.213): every player key. Enter on a row, then press the new key (with Shift, Ctrl or Alt if wanted); Escape cancels. A key another action has: Enter swaps the two. Game keys (W, A, S, D, Q, E, C, F, V, M, H, I, J, K, L, Tab, Escape, plus), the window's own keys (Enter, Space, Backspace, arrows), F9 to F12 and P (other software) and the debug keys are refused. The settings key must be pressed twice to confirm. "Reset all keys" (Enter twice) puts every key back to its default.

The window leaves out, on purpose, the content changes listed above (such as the Third Kalpa chase), switches that could silence the mod or need a restart, and the debug settings and keys. These are changed in `NocturneAccess.cfg` with the game closed.

### Tutorial

**The interactive tutorial.** In a new game (New Game, Chronicle or Maniax), once you can move in the opening, the mod offers a short tutorial: "Press F7 to start it, or just play on to skip it." It is offered in every new game until you finish it or switch the offer off.

- **What it teaches:** the mod's keys, and a few things about how the game works that matter without sight (fixed-camera rooms, the overhead map), never how to play Nocturne.
- **How it reacts:** a step you have already done is skipped, and some lessons come when something first happens (a wall thud, a door tone, a fixed-camera room). When a place has no more steps, it says so once, and the next steps come later in the opening.
- **Keys:** F7 repeats a step; F7 twice skips it. The mod's keys are named as you have set them; the game's own keys by their defaults.
- **When it speaks:** only when you can move and have stopped pressing keys, never over a scene or a dialogue box. A line cut short (any key press stops NVDA's speech) is resumed from the cut sentence once you are quiet again.
- **Where:** only before the Conception; it ends there.

**The summary.** Outside the opening, the settings window's Tutorial category has "Tutorial summary" in place of "Restart tutorial". It closes the window and speaks the tutorial as a short explanation, in sections, while you explore. F7 pauses and resumes it; a battle, dialogue or scene only holds it until you are exploring again. F7 never starts it, so a stray press cannot.

A player's guide is being written: `docs/USER-GUIDE.md`.

## Logs and bug reports

**Where the logs are.** Everything the mod writes goes to `MelonLoader/Latest.log` in the game folder. Each start of the game overwrites that file, so the mod keeps a copy of each session in `UserData/NocturneAccess/Logs` (`session_<date>_<time>.log`, the newest 20).

**What a log holds.** At the default level the log has the following. It holds no screen text other than what was spoken.

- the mod's version and settings file;
- every line the mod spoke (`[SPEECH]`);
- settings changes;
- battles starting and ending;
- field and area changes;
- doors explored;
- errors and warnings.

**Reporting a bug.** Say what you did and what you heard, and when. Then send the session log from `UserData/NocturneAccess/Logs`: the file whose name has that date and the time you started the game.

**Dumps, when asked.** These keys write what the mod sees at that moment. Each says "... data saved." when done.

- **Ctrl+Shift+F6:** the navigation data of the current area (walls, doors, people, boxes, events). The file goes to `UserData/NocturneAccess/NavDumps`, with a summary in the log.
- **Ctrl+F3:** in battle, the battle data (turn, Press Turns, every unit). The file goes to `UserData/NocturneAccess/BattleDumps`.
- **Ctrl+F6:** every text visible on screen, written to the log.

**More detail, when asked.** With the game closed, open `UserData/NocturneAccess.cfg`. Under `[NocturneAccess_Debug]`, set `LogDetail` to one of these values, then start the game again:

- `"Normal"`: the default.
- `"Detailed"`: everything, including the navigation trace and the raw battle data. About 1 MB of log an hour.
- `"Off"`: errors and warnings only (dumps are still written).

The dump keys work at every level.

## Planned

What the project owner plans for after the first release (8 Dec 2026). None of it has a date.

1. **Cutscene descriptions.** A written description of each cutscene, spoken while it plays.
2. **Navigation by audio beacons.** 3D spatial sound that leads you to a point, as an alternative to auto-walk.
3. **Controller support.** Not yet known whether this is feasible.
4. **Help beyond blind accessibility.** Support for players with other needs, such as players with no sight issues but with limited movement or missing limbs. Partly done already: the "Speak only mod keys" setting (Speech).

### Not planned

These will not be done, now or later. Each would take a great deal of work for a small part of the game, and the mod already deals with both (see "Content changed or skipped for accessibility"):

- an accessible version of the Puzzle Boy minigame in Asakusa;
- an accessible version of the Third Kalpa chase (Raidou's, or Dante's in Maniax mode).

## Building

1. Install the .NET 6 SDK or later.
2. Launch the game once with MelonLoader so it generates `MelonLoader/Il2CppAssemblies`.
3. Copy the build references from your install:

   ```bash
   powershell -ExecutionPolicy Bypass -File tools/copy-references.ps1 -GamePath "path to smt3hd"
   ```

4. Optional: copy `NocturneAccess.local.props.example` to `NocturneAccess.local.props` and set `GamePath`. Each build then copies the mod into the game's `Mods` folder.
5. Build:

   ```bash
   dotnet build NocturneAccess.sln -c Release
   ```

Game files and generated assemblies are never committed.

## Acknowledgements

**Spoiler warning:** this section and the next one name dungeons, puzzles and bosses that some players may consider spoilers.

Some parts of the game are solved by sight: the Obelisk's time puzzles, the order of the Moirai fights, and the route
through the Labyrinth of Amala. For these the mod's guidance was worked out with the help of fan walkthroughs, then matched
to the game's own data, so the mod speaks only the game's names and never the guides' text. Thanks to their authors:

- [Samurai Gamers](https://samurai-gamers.com/shin-megami-tensei-iii-nocturne-hd-remaster/walkthroughs-8/): the Obelisk
  puzzles and the Labyrinth of Amala, including the
  [Second Kalpa walkthrough](https://samurai-gamers.com/shin-megami-tensei-iii-nocturne-hd-remaster/second-kalpa-walkthrough/)
  behind the way on (Shift+End).
- [Ludo.guide](https://www.ludo.guide/guide/shin-megami-tensei-iii-nocturne-hd-remaster): the Obelisk puzzle routes.
- [Screen Rant](https://screenrant.com/), [GameFAQs](https://gamefaqs.gamespot.com/) and
  [Neoseeker](https://www.neoseeker.com/): the Moirai sisters' fights.
- [Samurai Gamers, Diet Building walkthrough](https://samurai-gamers.com/shin-megami-tensei-iii-nocturne-hd-remaster/tokyo-diet-building-walkthrough/)
  and [Game8](https://game8.co/games/Shin-Megami-Tensei-III-Nocturne/archives/333499): what the Diet Building's statue
  room asks of the player; the true statue itself is read from the game.

### Where the way on (Shift+End) has data, and its sources

**Spoiler warning:** the list below names dungeons, routes and bosses that some players may consider spoilers.

Each route below was read from the guides, then matched to the game's door table, area files and field script
(`src/NocturneAccess/Data/WayOn.txt` holds the details per area). Other places have no way on yet: Shift+End says
"None known for this area."

| Place | Field | Sources |
|---|---|---|
| Labyrinth of Amala, Second Kalpa | 42 | [Samurai Gamers, Second Kalpa walkthrough](https://samurai-gamers.com/shin-megami-tensei-iii-nocturne-hd-remaster/second-kalpa-walkthrough/) |
| Amala Network (second visit), the soul rooms of areas 5 and 8 | 28 | [LP Archive, FrankZP part 23](https://lparchive.org/Shin-Megami-Tensei-Nocturne-(by-FrankZP)/Update%2023/), [Neoseeker](https://www.neoseeker.com/shin-megami-tensei-iii-nocturne-hd-remaster/) (search summary); area 8 from the field script alone |
| Ikebukuro Tunnel, to the Asakusa exit | 26 | [Samurai Gamers, Kabukicho Prison and Ikebukuro Tunnel](https://samurai-gamers.com/shin-megami-tensei-iii-nocturne-hd-remaster/kabukicho-prison-and-ikebukuro-tunnel-walkthrough/), [LP Archive, FrankZP part 17](https://lparchive.org/Shin-Megami-Tensei-Nocturne-(by-FrankZP)/Update%2017/) |
| Asakusa Tunnel, Yushima to Gaienmae | 29 | [Game8, Yoyogi Park 2](https://game8.co/games/Shin-Megami-Tensei-III-Nocturne/archives/333251), [Neoseeker, Asakusa Tunnel](https://www.neoseeker.com/shin-megami-tensei-iii-nocturne-hd-remaster/Asakusa_Tunnel), [Samurai Gamers, part 8](https://samurai-gamers.com/?p=212902), [LP Archive, FrankZP part 25](https://lparchive.org/Shin-Megami-Tensei-Nocturne-(by-FrankZP)/Update%2025/) |
| Yoyogi Park, the construction site to the communication tower | 16 | [Samurai Gamers, Yoyogi Park Revisited](https://samurai-gamers.com/?p=212994), [LP Archive, FrankZP part 26](https://lparchive.org/Shin-Megami-Tensei-Nocturne-(by-FrankZP)/Update%2026/), [Game8, Yoyogi Park 2](https://game8.co/games/Shin-Megami-Tensei-III-Nocturne/archives/333251) |
| Amala Temple: Black Temple to Alciel, White Temple to Albion, Red Temple to Skadi | 34 | [Samurai Gamers, Amala Temple walkthrough](https://samurai-gamers.com/shin-megami-tensei-iii-nocturne-hd-remaster/amala-temple-walkthrough); the route itself read from the game's door table, area files and field script; the Red Temple's shadow maze (its alarm, reset tiles and one-way doors) solved offline from the game's files (`tools/unity/f2vol.pl`, `tools/unity/shadowroute.pl`), played through to Skadi on 6 Nov 2026 |
| Labyrinth of Amala, Third Kalpa: entrance to the ladder down to the chase (B1F), by the player's highest stat (Strength, Magic or Luck wing); on a second traversal (after the Kalpa is done, before the Fourth Kalpa's B2 switch), to the B1F side room's shaft down to that switch | 43 | read from the game's door table, area files and field script offline (`tools/unity/waybfs.pl`); no walkthrough used |
| Labyrinth of Amala, Fifth Kalpa: Hall of Candles to the lift into the deepest part, through the Voice of the Door hub (Magic 25 and Agility 20 demons) and the chain of one-way doors | 45 | read from the game's door table, area files and field script offline (`tools/unity/waybfs.pl`), checked against [Samurai Gamers, Fifth Kalpa walkthrough](https://samurai-gamers.com/shin-megami-tensei-iii-nocturne-hd-remaster/fifth-kalpa-walkthrough/) |
| Yurakucho Tunnel: Yurakucho Station to the exit north towards the Diet Building (Sannou-Nagatacho) | 21 | read from the game's door table, slides and area files (`tools/unity/wayregions.pl`, 0.0.183: each walkable part of an area, its exits nearest to the exit first; areas whose files lack collision count as one part); no floor-by-floor guide found ([Ludo.guide, Yurakucho Tunnel](https://www.ludo.guide/guide/shin-megami-tensei-iii-nocturne-hd-remaster/able-to-enter-the-world-to-which-i-travel-he-leave) describes its chutes, ladders and one-way doors) |
| Tower of Kagutsuchi: from the Terminal floor (175F) through the lift puzzles of 179F, 186F to 188F and the 196F to 231F shaft, to the lift into the upper tower past Ahriman (285F onwards not yet) | 32 | [Samurai Gamers, The Obelisk Revisited and Tower of Kagutsuchi](https://samurai-gamers.com/shin-megami-tensei-iii-nocturne-hd-remaster/the-obelisk-revisited-and-tower-of-kagutsuchi-walkthrough/), steps 7 to 15, matched to the game's door table, area files and field script; the 186F to 188F lifts gated on the blocks' positions (the game's gimmick flags) |
| Tower of Kagutsuchi, upper floors: from the second Terminal floor through the magic blocks (invisible switching walls) to the lift up past them, then past Noah to the lift into field 37 (field 37 not yet) | 36 | [Samurai Gamers, The Obelisk Revisited and Tower of Kagutsuchi](https://samurai-gamers.com/shin-megami-tensei-iii-nocturne-hd-remaster/the-obelisk-revisited-and-tower-of-kagutsuchi-walkthrough/), after Ahriman, steps 6 to 12, matched to the game's door table, area files and field script; the order of the magic-block tiles checked offline by running the tiles' own scripts (`tools/unity/hojisim.pl`) |
| Tower of Kagutsuchi after Thor: the warp-pad maze (field 37 areas 6 to 8) to the large lift down past it; from the S-Terminal floor (area 13) east to the lift up, the switching wall of area 20 and its fall, to the large door out, round the riding-block area (area 23: one lift up, then the slope) and through the Terminal corridor (area 21) and the magic-block room (area 22: six tiles) to the south lift up to the Baal Avatar (the pit maze below it is side content; side rooms have no way on); after the Baal Avatar, area 24's stairs and drop back to the S-Terminal floor and its lift up (area 25 onward checked from the game data only, verified 4 Dec 2026; the summit, area 26, three devices in one room, has no way on: solved by ear) | 37 | [Samurai Gamers, The Obelisk Revisited and Tower of Kagutsuchi](https://samurai-gamers.com/shin-megami-tensei-iii-nocturne-hd-remaster/the-obelisk-revisited-and-tower-of-kagutsuchi-walkthrough/), after Thor, steps 1 to 4, matched to the game's door table and field script; area 7's parts read from a navigation dump with the pads as walls; from the S-Terminal, step 7 onward matched to the door table and checked offline with `tools/unity/hojisim.pl` and navigation dumps of areas 13 and 23 |
| Bandou Shrine: the four pillars (each guarded by a Heavenly King, any order) through the warp pads between its two levels, then the Inner Sanctum | 38 | The game's field script (each pillar's flag, the fights, the flag that opens the Inner Sanctum), door table and area file; the warp pads' landings read from the area file. No walkthrough needed. A hidden "Examine" spot that skips the four fights is left in the Pages list but never named by the way on |

## License

GNU General Public License version 3. See `LICENSE` and `THIRD_PARTY_NOTICES.md`.

## Legal

- Nocturne Access is an unofficial fan project. It is not affiliated with, endorsed by or sponsored by ATLUS or SEGA. Shin Megami Tensei III Nocturne HD Remaster is (c) ATLUS / SEGA; its name, and the names of its places, characters and demons, are used here only to say what the mod works with.
- This repository holds no game files, no game assets, no assemblies generated from the game, and no decompiled game code. You need your own copy of the game.
- The mod speaks the game's text while you play, read from your own copy at run time; it ships no copy of that text. The documentation quotes only short interface lines and prompts where it must say what the player hears.
- The mod never touches the game's executable or its copy protection.

