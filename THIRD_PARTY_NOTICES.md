# Third-party notices

Nocturne Access is licensed under the GNU General Public License version 3 (see `LICENSE`). Source: https://github.com/Artemis626/nocturne-access

The release's full zip (`NocturneAccess-<version>-full.zip`) bundles the components below, **unmodified**, each from its official release. The mod-only zip bundles none of them. None of their files are stored in this repository, except the LGPL 3.0 licence text in `licenses/`.

In the full zip, the licence texts are in the `Nocturne Access\licenses` folder, and MelonLoader's own documents stay where its release puts them, in `MelonLoader\Documentation`.

## MelonLoader 0.6.1

- Files: `version.dll`, `dobby.dll`, `NOTICE.txt` and the `MelonLoader` folder, exactly as in the official `MelonLoader.x64.zip` of release v0.6.1 (SHA-512 checked against the release's own `MelonLoader.x64.sha512`).
- Copyright: the MelonLoader authors (LavaGang). License: Apache License 2.0, in `MelonLoader\Documentation\LICENSE.md`, with its `NOTICE.txt`.
- Source: https://github.com/LavaGang/MelonLoader/tree/v0.6.1 . Release: https://github.com/LavaGang/MelonLoader/releases/tag/v0.6.1
- MelonLoader includes other libraries, each listed with its licence in `MelonLoader\Documentation\README.md` ("Licensing & Credits"): among them HarmonyX, MonoMod, Mono.Cecil, Tomlet and others (MIT), Dobby (Apache 2.0), Microsoft's .NET libraries in `MelonLoader\net6` (MIT), and **Il2CppInterop (GNU LGPL version 3)**, source https://github.com/BepInEx/Il2CppInterop . The LGPL 3.0 text is `licenses\LGPL-3.0.txt`; the GPL 3.0 text it builds on is `LICENSE`.
- On its first start MelonLoader downloads further tools (Cpp2IL, Il2CppDumper, Unity runtime libraries) under their own terms, as its README says. They are not in the zip.

## NVDA Controller Client

- File: `nvdaControllerClient.dll`, the 64-bit (`x64`) build from NV Access's `nvda_2026.3.1_controllerClient.zip`.
- Copyright: NV Access Limited. License: GNU Lesser General Public License version 2.1, in `licenses\NVDA-controllerClient-LGPL-2.1.txt` (the `license.txt` of that package).
- Source: https://github.com/nvaccess/nvda/tree/release-2026.3.1 (the library is built from `nvdaHelper/client`, its package files are in `extras/controllerClient`). Packages: https://download.nvaccess.org/releases/stable/
- The mod loads the library at run time and contains none of its code; you may replace it with any other 64-bit build of the same library.

## Prism 0.18.4

- File: `prism.dll`, from `dynamic\release\bin` of the official `prism-windows-x64.zip` of release v0.18.4.
- Copyright: Ethin Probst and the Prism contributors. License: Mozilla Public License 2.0, in `licenses\prism\LICENSES\prism\mpl-2.0.txt`.
- Source: https://github.com/ethindp/prism/tree/v0.18.4 . Release: https://github.com/ethindp/prism/releases/tag/v0.18.4
- Prism incorporates code from other projects (simdutf, fmt, Highway, Moderncom, dr_wav, concurrentqueue, NVGT and others): its `NOTICE` and the licence texts of its `LICENSES` folder are copied unchanged into `licenses\prism`.
- The mod loads the library at run time and contains none of its code. It is used only when NVDA is not running (README, "Screen reader support"); support for other screen readers is untested.

## Optional, not bundled

### Tolk

- Screen reader abstraction library by Davy Kager. License: GNU LGPL. Source: https://github.com/dkager/tolk
- Used only if the player places `Tolk.dll` beside `smt3hd.exe`.

## Design references

No code from these projects is included. If any is borrowed, it will be credited here with its license text.

- NocturneModernController, NocturneAddNewSkills (MIT, Gray Ghost): class and method names for field and skill data.
- MatthiewNocturne (MIT, Matthiew Purple): battle UI class names and object paths.
- Suikoden Access (Francesco): text-hooking design, `docs/TEXT-HOOKING-HANDOFF.md`.

## Game files

Shin Megami Tensei III Nocturne HD Remaster is © ATLUS / SEGA. No game files, game assets, assemblies generated from them or decompiled game code are included in this repository or its releases. The mod speaks the game's text at run time from the player's own copy; the documentation quotes only short interface lines and prompts, to say what the player hears (copyright check, 26 Nov 2026).
