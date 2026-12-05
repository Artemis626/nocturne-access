# Ideas from Resident Access HD (plan, 3 Dec 2026)

Francesco's request (2 Dec 2026): six features of RetroSanity's Resident Access HD
(https://github.com/RetroSanity/Resident-Access-HD) looked like good ideas for Nocturne Access too. This file records how each
could fit. Resident Access HD has no licence, so its code is never copied: only the ideas are taken.

Suggested order: 1 other screen readers (started), 2 audio beacon, 3 installer and 4 updater (before the packaged release),
5 controllers, 6 audio description (Francesco, later).

## 1. Other screen readers (step 1 built in 0.0.224)

Nocturne Access stays an NVDA mod: the direct calls to `nvdaControllerClient.dll` are lean, reliable and fast, and NVDA is the
only reader it is tested with. Other readers are an optional extra that Francesco cannot test.

- **Library:** Prism (https://github.com/ethindp/prism, MPL-2.0, Windows 10 or later). One `prism.dll` (64-bit, from the
  release zip's `dynamic/release/bin`) speaks through JAWS, Narrator, ZDSR, NVDA and others, and through Windows voices (SAPI,
  OneCore) when no reader runs. MPL-2.0 allows shipping the unchanged DLL beside a GPL mod; for now the player downloads it,
  as with the NVDA client.
- **Step 1 (0.0.224):** `Speech/PrismBackend.cs`, loaded only when `prism.dll` sits beside `smt3hd.exe` (or in `UserLibs`).
  Auto order: NVDA direct when NVDA runs; else Prism's best backend when it is a screen reader; else NVDA direct when its DLL
  is there (NVDA started after the game); else Prism's best backend (a Windows voice); else Tolk; else log only. Config
  `Backend` also takes `prism`. When Prism speaks, the first line says which voice it chose.
- **Step 2 (later):** a Speech row in the settings window to pick the backend; Prism's voice, rate and volume for Windows
  voices; a test by a JAWS or Narrator user before calling it supported.
- **Step 3 (with the packaged release):** decide whether the release zip carries `prism.dll` (licence allows it; Francesco's
  call, as he chose not to bundle the NVDA client).

## 2. Audio beacon on the route

An optional sound placed at the next corner of the route to the selected point (Page Up / Down), so the player can walk to it
by ear instead of by spoken directions. Stereo panning first (NAudio or the mod's own `winmm` output), 3D sound (OpenAL Soft
with HRTF) only if panning is not enough. Third person is kept available partly for this: its free 360-degree movement suits a beacon better than grid steps (Francesco, 5 Dec 2026). Direction relative to the camera on the world map and free camera, to the character
in fixed-camera rooms. A setting, off by default, with a free key (F7 or F8) if Francesco wants one. Never moves the player.

## 3. Self-installing batch file

`install.bat` starting a PowerShell script: find Steam's library and `smt3hd`, check the .NET 6 desktop runtime, download
MelonLoader 0.6.1 from its official GitHub release and check its checksum, copy the mod, look for the NVDA client and say where
to get it if missing, tell the player to add `--melonloader.hideconsole`. Every step spoken through plain console text. The
same script with `uninstall` removes the mod and MelonLoader.

## 4. Self-updating

A small MelonLoader plugin (in `Plugins`, so it runs before the mod loads) that checks the repository's GitHub Releases at
start, asks before installing (a console line or a spoken prompt), checks the download's checksum, keeps the old DLL as a
backup, and can be switched off. Only after the first packaged release.

## 5. Controllers

The mod's keys today are keyboard keys. A chord: one controller button held (Francesco chooses which, for example the back or
the right stick button) turns the other buttons into mod actions while held, and the game sees none of them meanwhile (the
same input gate as the settings window). F1's key help names the buttons. Needs a check of which buttons the game leaves free.

## 6. Audio description

Cutscene descriptions written by Francesco, the old way: each cutscene found by its event id, his text spoken at the right
moment (start, or timed cues). The mod gives him the event ids and a text file to fill in; it never writes descriptions itself.
Francesco does this at a later moment.
