# Nocturne Access: player's guide

**Spoiler warning:** this document names places, bosses and events of the game that some players may consider spoilers.

Draft, started 26 Nov 2026. Written with AI help, to be reviewed by Artemis626. Chapters 1 (installing), 9 (settings) and 11 (logs) are written; the others list what they will cover.

## About this guide

- **For whom:** players who use the mod, mostly blind and with NVDA. Developers read `README.md`, `docs/KEYS.md` and `docs/TECHNICAL-OVERVIEW.md` instead.
- **How it is written:** one chapter per thing you do in the game, in the order you meet it. Short sections under headings, so you can move with NVDA's heading keys. No tables. Each key is named with what you hear when you press it.
- **What it is not:** a walkthrough of the game. It says how the mod helps, not where to go next.

## 1. Installing

### What you need

- The game, Steam version. The free Chronicle Pack DLC is recommended: the mod was played through in Chronicle mode.
- The .NET 6 Desktop Runtime, x64, from Microsoft: https://dotnet.microsoft.com/download/dotnet/6.0
- The release's full zip, `NocturneAccess-<version>-full.zip`. It holds MelonLoader 0.6.1, the mod and the speech files.

### Steps

1. Install the .NET 6 Desktop Runtime if you have not already.
2. Right-click the zip, choose Properties, tick "Unblock" if it is there, then OK.
3. In Steam, right-click the game, then Manage, then Browse local files. This opens the game folder, usually `steamapps\common\smt3hd`.
4. Extract the zip into that folder. `version.dll` must end up beside `smt3hd.exe`. Answer yes if Windows asks to replace files.
5. In Steam, open the game's Properties and type `--melonloader.hideconsole` under Launch Options.
6. Start the game and wait. The first start is slow and silent while MelonLoader prepares the game's files, and it needs the internet. Then you hear "Nocturne Access loaded".

### If you hear nothing

- Wait a few minutes more on the first start.
- Check that NVDA is running.
- Check the log, `MelonLoader\Latest.log` in the game folder (chapter 11).

### Updating

Extract the new mod-only zip, `NocturneAccess-<version>-mod-only.zip`, into the game folder. Your settings and explored doors are kept.

## 2. First steps

To write: the keys you need from the very start: F1 for the keys of the screen you are on, F2 to repeat, Delete for where you are. At launch, the opening movie line ("Opening movie, followed by title screen: press Enter to skip the movie, then press Enter again to access the main menu."). The difficulty screen opens with "Choose a difficulty." and says the highlighted level and its description ("NORMAL. The standard level of difficulty."). Name entry, with the buttons right of the letters ("Cursor forward button", "Cursor back button", "Delete button", "Done button") and its spoken help (once per run, and on F1: W A S D over the letters, Enter types, C deletes, Q and E change the character set, H finishes). Voiced scenes: interrupt speech with a key, or turn the voices down in Config. In the opening, before the Conception, the tutorial: F7 starts it, F7 repeats a step, twice skips it (README, "Tutorial"). Then the first save, with what you hear on each screen.

## 3. Hearing the game

To write: dialogue and speaker names, choices, prompts and the location banner, menus and their positions, and how the mod waits so the question comes before the options. When to press F1.

## 4. Exploring

To write, in this order:

- **The Pages list:** Page Up and Page Down, what a point says (kind, name, distance, direction, "explored", "empty"), the fixed map order, and the filters with Shift+Page Up and Shift+Page Down.
- **Getting there:** Home walks for you; End gives the directions so you walk yourself; how a walk stops and what "Walk interrupted by an event" means.
- **Blobber mode:** switched in the settings (chapter 9), first person with the game's own controls, grid steps, F6 to centre, the wall and opening cues.
- **Sounds you will hear:** wall bump, door knock, way-on tone and the others, with how to switch each off (chapter 9).
- **The overworld map:** entrances, and why some are listed only once you can walk there.
- **Doors you have been through:** what "explored" and "leads to unexplored doors" mean.

## 5. The way on

To write: Shift+End, where it has data (the hardest dungeons only), what it says, how Home then walks there, why it is a last resort, and how to switch it off (chapter 9).

## 6. Battles

To write: the battle start, whose turn it is and the Press Turns, choosing skills and targets, what is said after each action (a skill that reaches a whole side adds "all enemy units" or "all friendly units" to its name, 0.0.248), F3 (your party; outside battle too), F4 (the enemies), F5 (the battle log), the HP-after-actions setting (chapter 9), summoning, Analyze, results.

## 7. Menus, shops and fusion

To write: the pause menu, items and skills, Stats, the Demon Compendium, the Junk Shop, the Fountain of Life, the Terminal and Amala Link, Rag's Jewelry, and the Cathedral of Shadows (both fusion tables, skill inheritance).

## 8. Special places

To write, short sections: the Obelisk's time puzzles ("Next step"), the Labyrinth of Amala (the falling minigame autopilot, the stat and demon doors, the cursed areas, the Fourth Kalpa without a map), the Amala Temple, the Diet Building statue room, the Tower of Kagutsuchi's Reason doors and its cursed floors.

## 9. Settings

Press **Shift+F** in the field, on the overworld or in battle. A small window appears in the middle of the screen and every row is spoken. It does not open inside a game menu: there Shift+F says "Mod settings open only in the field or in battle."

While the window is open the game does not react to any key, so nothing you press there moves you or opens a menu.

### Moving in the window

The window has two levels.

- **The categories:** Speech, Battle, Navigation, Sounds, Sound library, Tutorial and Keys. W and S, or the up and down arrows, move. Enter, Space, A, D or the left and right arrows open one. C, Escape or Backspace close the window.
- **The settings of a category:** W and S move. A, D, Enter, Space or the arrows switch the setting on or off. C, Escape or Backspace go back to the categories.
- **Anywhere:** Shift+F closes the window, F2 repeats the row you are on, F1 says these keys.

The list does not wrap round: at the first or last row, the same row is said again. Each category remembers the row you left it on.

### What you hear

- On opening: "Mod settings. W and S: move. Enter: open. C: back. Speech, 3 settings, 1 of 7."
- Opening a category: its name, then the first row: "Sounds. Wall bump sound, On, 1 of 6."
- Changing a setting: "Wall bump sound, Off."
- Closing: "Mod settings closed."

Every change is saved at once and takes effect straight away. Blobber mode is also kept for the next time you start the game.

### The settings

- **Speech:**
  - Speaker on every page: the speaker's name before every dialogue page; off, only when the speaker changes.
  - Braille output: every spoken line also goes to your braille display.
  - Say totals with HP and MP: on (default), "HP 38 of 65"; off, only "HP 38". Everywhere the mod says HP or MP: battle lines, F2, F3, F5, party lists, the Fountain, the Stats screen.
  - Speak only mod keys (off by default): for players with limited hand or arm movement who read the screen themselves. On, the screen reader speaks only what answers the mod's keys (points of interest, filters, Home walks and how they end, End directions, the way on, Delete, F1 to F5, the settings window) and the tutorial. Dialogue, menus, battle lines, place banners and the wall and door cues are not spoken. The sounds keep their own settings under Sounds.
  - Silence the opening movie line (off by default): on, the line said when the opening movie starts ("press Enter to skip the movie, then press Enter again") is not said.
- **Battle:**
  - Speak HP changes: the damage or healing after each hit or heal ("27 damage").
  - Enemy HP (off by default): on, an enemy picked as a target, each enemy in the F4 list, the HP left after a hit (with "Speak HP left after actions" on) and the battle log (F5) give enemy HP. Off, none of them do, and the rows below apply to allies only. An assist: sighted players see no numbers for enemies, only their animations (the Analyze screen, which shows them, keeps them).
  - Speak HP left after actions (off by default): also the HP left ("27 damage, HP 38 of 65"); for enemies only while Enemy HP is on.
  - MP after actions (off by default): also the party's MP left when MP is restored or drained ("83 MP restored, MP 233 of 294").
  - Longer battle log (off by default): F5 says the last 8 turns of the battle, 4 of each side. Off: only the latest turn of each side, yours and the enemies'.
  - **Battle freeze recovery (experimental)** is off by default. If battles freeze on a hit or when returning from rewards, you can turn it on in Mod settings (Shift+F) under Battle. It can expire a stuck hit effect, ask the game to end a repeatedly failing action after rewards, or resume a stalled level-up fade. These operations change the running game. Leave it off during normal play. Recovery requires battle reading and logs each intervention under `[Battle:Recovery]`.
  - Not a setting: an ally picked as a target always says HP and MP ("Raidou, HP 390 of 390, MP 131 of 171"); an enemy only its HP, and only with Enemy HP on.
- **Navigation:**
  - Blobber mode: on or off now, and kept for the next start.
  - Falling minigame autopilot: the mod steers the Labyrinth's falling minigame; a direction key still takes over at once.
  - Door kinds: whether a door leads to a room, a passage or an exit.
  - Points of interest order: Fixed (default), the list goes north to south and west to east and keeps its order while you walk; Proximity relative, nearest first, so the order changes as you move.
  - Landmarks reached by leaving the area (experimental, off by default): the Pages list also lists landmarks (named doors and rooms, exits) you can only reach by leaving the area and coming back through other areas, by doors you have walked through ("via 1 other area"); Home walks there door by door. Other points are never listed this way. Routes inside the area ("via 1 door", "via 1 ladder") always work, whatever this setting says.
  - Way on: off, Shift+End only says "Way on is off", and the way-on tone is not played. For players who prefer to find their own way.
  - Unexplored filter (off by default): Shift+Page Up and Shift+Page Down also offer the filter Unexplored: the doors, rooms and ladders of this area you have not gone through yet in this save file. Named places (the Terminal, shops, the Cathedral of Shadows, the Fountain of Life, named rooms) are left out; doors to other areas stay. Not on the world map.
  - Numbers on points (from 1.0.7, off by default): each door, ladder, warp, exit, item box and action of an area gets a number of its own ("Door 3, passage", "Climb Ladder 2", "Item box 1"). The number never changes, whatever the filter, the order of the list or where you stand, so it also works with Points of interest order on Proximity relative. A missing number is a point you cannot reach or use now. The two ends of a ladder share one number. Named places (the Terminal, shops), people and demons have none, nor does the only point of its kind in an area. Not on the world map.
  - Not a setting: in the Assembly of Nihilo's switch rooms and at Kabukicho Prison's wall buttons (from 1.0.7), after a switch or button is used the mod says what changed for you: "Now reachable: ...", "No longer reachable: ...", or "Nothing new to reach from here." In Kabukicho Prison, Delete adds "In the mirage" while you are in the mirage version of the building.
- **Sounds:**
  - Wall bump sound, door tone, way-on tone, alarm tones (the Amala Temple), camera change tones (a soft swish and a low note when the game switches to a fixed camera, with its own controls; a higher note when the free camera returns), secret area and section exit tones (the Labyrinth), chase pulse (the Labyrinth's chase, when it is on).
  - Encounter heartbeat (off by default): the panic meter as a sound. While you walk where random battles happen, a soft low heartbeat: silent when the next battle is far and where there are no battles; from a third of the way it starts at about one beat a second and quickens with every step to about three a second just before a battle, a little louder too. It follows the game's own encounter counter, the one the compass alert shows.
- **Sound library:** every sound the mod makes, named by what it means: "Wall bump: you walked into a wall", "Door: a door can be gone through from here", "Fixed camera room: entering", "Free camera: back from a fixed camera room", "Way on available in this area", and the rarer ones. Enter plays the sound, even when it is switched off under Sounds.
- **Tutorial:**
  - Offer the tutorial: on, every new game offers the tutorial before the Conception until you finish it (F7 starts it); off, it is never offered.
  - Restart tutorial (in the opening of a new game): Enter, and the tutorial is offered again there, from the start. Anywhere else this row is "Tutorial summary": Enter closes the settings and plays a spoken summary of the tutorial while you explore. F7 pauses and resumes it; a battle, dialogue or scene only holds it until you are exploring again.

### Keys

The Keys category lists every key of the mod, with the key it has now: "Repeat, F2, 2 of 19." The list scrolls, ten rows at a time on screen.

- **To change a key:** Enter (or Space, A, D, the arrows) on its row. You hear "Press the new key for Repeat. Escape cancels." Press the new key, with Shift, Ctrl or Alt if you want a combination. You hear the row again with its new key, and the key works at once.
- **A key another action already has:** "F3 is used by Party status. Enter swaps them, Escape cancels." Enter gives the other action your old key.
- **Keys you cannot choose:** the game's own keys (W, A, S, D, Q, E, C, F, V, M, H, I, J, K, L, Tab, Escape, plus), the window's keys (Enter, Space, Backspace, the arrows), F9 to F12 and P (used by other software), and the debug keys. You hear why, and you can press another key.
- **The settings key itself:** press the new key twice to confirm, so a slip cannot lock the window away.
- **Reset all keys:** the last row. Enter, then Enter again, puts every key back to its default.

### What is not in the window

Some settings are changed only in `UserData/NocturneAccess.cfg`, with the game closed:

- The content changes for accessibility, such as the Third Kalpa chase, the Geis gift and the falling minigame's damage (chapter 10).
- Switches that could leave the mod silent or need a restart, such as reading dialogue, menus or battles.
- Debug settings and debug keys.

## 10. Content changed for accessibility

The list of changes, each with what it changes, why, and how to switch it back to the game's original, is in `CONTENT-CHANGES.md` (spoiler warning: it names places, characters, puzzles and bosses).

## 11. When something goes wrong

Still to write: the black screen after fast door changes, and what to do if speech stops.

### If the character will not move

- **The interface is off.** The game has its own "UI On/Off" key: the left bracket key, `[`, unless you changed it (Config, KEYBOARD+MOUSE); on a gamepad, pressing the left stick. It works with or without mods. It hides the whole interface without a sound, and while it is hidden the game takes no movement and opens no menu. From 1.0.8 the mod says "UI off. You cannot move while it is off. The game's UI On/Off key turns it on again."; press the same key, and you hear "UI on."
- **The game's window is not in front.** The game pauses itself while another window is in front of it. Go back to it with Alt+Tab.

### Where the log is

- **`MelonLoader/Latest.log`** in the game folder holds the current session. Each start of the game overwrites it.
- **`UserData/NocturneAccess/Logs`** holds a copy of each session, named by the date and time the game started (`session_2026-12-07_18-39-38.log`). The newest 20 are kept.

At the normal level, the log has the mod's version, every line the mod spoke, settings changes, battles starting and ending, field and area changes, doors explored, and any error. It does not record your key presses.

### Reporting a problem

1. Note what you did, what you heard (or did not hear), and about when.
2. Quit the game, or wait a minute: the copy in `Logs` is updated every 30 seconds.
3. Send the session file from `UserData/NocturneAccess/Logs` whose name has that date and the time you started the game.

### Dumps a developer may ask for

Press the key at the spot where the problem is. The mod says "... data saved." when it is done.

- **Ctrl+Shift+F6:** the navigation data of the area you are in. The file goes to `UserData/NocturneAccess/NavDumps`, with a summary in the log. Send that file with the log.
- **Ctrl+F3:** in battle, the battle data of that moment. The file goes to `UserData/NocturneAccess/BattleDumps`.
- **Ctrl+F6:** every text on screen, written into the log.

The dump keys work at every log level. They are not in the settings window, and cannot be remapped there.

### More detail in the log

If asked for a detailed log:

1. Close the game.
2. Open `UserData/NocturneAccess.cfg` in a text editor.
3. Find the section `[NocturneAccess_Debug]` and set `LogDetail = "Detailed"`.
4. Play until the problem happens again, then send that session's log.

The three levels:

- **Normal:** the default.
- **Detailed:** everything, including the navigation trace and the raw battle data. About 1 MB of log an hour.
- **Off:** errors and warnings only (dumps are still written).

When you are done, set the level back to `"Normal"`.

## Still to decide

- Wording of the chapters, and whether the guide is one file or one file per chapter.
- Whether it also goes on the website as a page.
- Translation, later.
