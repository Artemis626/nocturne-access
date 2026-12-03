# Third-party notices

Nocturne Access is licensed under the GNU General Public License version 3 (see `LICENSE`). It uses the components below. None of their files are stored in this repository.

## Required at runtime, downloaded by the player

### NVDA Controller Client

- File: `nvdaControllerClient.dll` (64-bit). Not bundled: the player downloads it from NV Access and places it beside `smt3hd.exe` (README, "Screen reader support").
- Copyright: NV Access Limited.
- License: GNU Lesser General Public License version 2.1.
- Source: https://github.com/nvaccess/nvda (controller client), https://www.nvaccess.org/
- If a release ever bundles it, its full license text goes here.

## Required at runtime, not bundled

### MelonLoader

- License: Apache License 2.0.
- Install only from the official releases: https://github.com/LavaGang/MelonLoader/releases
- MelonLoader ships HarmonyX (MIT License) and Il2CppInterop (GNU LGPL version 3), which this mod links against at runtime.

## Optional, not bundled

### Prism

- Speech library by Ethin Probst, for screen readers other than NVDA and Windows voices. License: Mozilla Public License 2.0.
  Source: https://github.com/ethindp/prism
- Used only if the player places `prism.dll` (the unmodified 64-bit release build) beside `smt3hd.exe` or in `UserLibs`. The
  mod loads it at run time and contains none of its code.

### Tolk

- Screen reader abstraction library by Davy Kager. License: GNU LGPL. Source: https://github.com/dkager/tolk
- Used only if the player places `Tolk.dll` beside `smt3hd.exe`.

## Design references

No code from these projects is included yet. If any is borrowed, it will be credited here with its license text.

- NocturneModernController, NocturneAddNewSkills (MIT, Gray Ghost): class and method names for field and skill data.
- MatthiewNocturne (MIT, Matthiew Purple): battle UI class names and object paths.
- Suikoden Access (Francesco): text-hooking design, `docs/TEXT-HOOKING-HANDOFF.md`.

## Game files

Shin Megami Tensei III Nocturne HD Remaster is © ATLUS / SEGA. No game files, game assets, assemblies generated from them or decompiled game code are included in this repository or its releases. The mod speaks the game's text at run time from the player's own copy; the documentation quotes only short interface lines and prompts, to say what the player hears (copyright check, 26 Nov 2026).
