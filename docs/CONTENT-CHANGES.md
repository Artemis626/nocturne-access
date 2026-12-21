# Content changed or skipped for accessibility

**Spoiler warning:** this page names places, characters, puzzles and bosses that some players may consider spoilers.

A few short parts of the game depend on reacting to what is on screen faster than speech or sound can tell you, or on reading a picture. Rather than hold back the whole mod for them, the mod changes them, and says so here. Each change to how the game plays can be switched off to play the game's original version: in `UserData/NocturneAccess.cfg` (with the game closed), or with a key or setting in game where noted. The last two items only add words to the Pages list and change nothing in the game. **Bosses are never skipped.**

## Changes

- **The Labyrinth of Amala, Third Kalpa: Raidou's chase (Dante's in Maniax mode).** A stealth section in real time: the pursuer runs faster than a player can react by ear, even with the mod's warning sounds. With `ChaseOff = true` (the default) he stands still and never catches you, and on first reaching the chase after loading a save the mod says so ("Chase disabled: set ChaseOff to false ..."); the rest of the section, its doors and the story go on as normal. **The boss fight against him at the end is never skipped.** The chase is built around seeing him coming, and no sound cue can make up for that, so it stays off by default. With `ChaseOff = false` you get the game's chase, with a low pulse that quickens as he closes in (`ChaseSound`).
- **The Labyrinth of Amala's falling minigame.** The mod steers the fall for you (a direction key takes over at once; the "Falling minigame autopilot" setting switches it off), and the party takes no damage from objects hit (`PipeNoDamage = true`, the default; macca lost to hits is unchanged).
- **Asakusa: the Puzzle Boy minigame (the Manikin child), a visual block puzzle the mod cannot read.** Its prize, the Geis Magatama, is needed for later challenges. Once you beat Metatron in the Labyrinth of Amala, the mod gives you Geis the way the Puzzle Boy does, and marks his prize as taken (`GeisGift = true`, the default; it says "Metatron defeated: the Puzzle Boy's prize is yours. Obtained the Geis Magatama."). With `GeisGift = false` the prize stays with the minigame.
- **Diet Building, East Wing 1F: the statue room.** Sighted players find the one statue whose floor reflection shows no figure. The game draws that statue at random (again after each wrong pick); the mod reads the game's choice and the Pages list says "Examine, true statue" for it. The other statues and the fight behind the true one are unchanged.
- **Tower of Kagutsuchi, 167F: the four Reason doors.** Four doors on the floor's cardinal axes, each reached by its own route's lift, and only the one of the player's Reason opens (Shijima north, Musubi west, Yosuga east, no Reason south: the game's script, and [AppMedia's tower chart](https://appmedia.jp/?p=5582803)). The game says this nowhere, so the Pages list adds the Reason to each of them ("Door, passage, Reason: Shijima") without saying which is yours. The doors themselves are unchanged.

## Not planned

Accessible versions of the Puzzle Boy minigame and of the Third Kalpa chase will not be made, now or later. Each would take a great deal of work for a small part of the game, and the changes above already deal with both.
