# New chat prompt: release step 4, logging and debug tools

Written 7 Dec 2026 for a fresh chat. Paste everything below the line.

---

Release plan step 4 for Nocturne Access: logging and debug tools off by default, but still available, because testers try the mod in the coming days.

**Read first:** `CLAUDE.md`, then `docs/RELEASE-PLAN.md` step 4 (the study of 7 Dec 2026: what is logged today, by tag and volume, which switches exist, the proposed design), then the last entries of `docs/HANDOFF.md`. Current build: 0.0.249, everything verified (whole-side target words, the conference hall, "Speak only mod keys"). Release steps 1 to 3 are done; the timing probe is off.

**The hard rule:** nothing the mod says, plays, presses or decides may change. This step changes only what is written to the log, and which config defaults a new player gets. A change that could affect behaviour is a proposal: list it and wait for my choice.

**The goal:**

1. One setting for the log's detail, in the cfg file only (`[NocturneAccess_Debug]`), not in the settings window. Proposed levels:
   - Normal: the default for players and testers.
   - Detailed: my own config.
   - Off: errors only.

   At Normal, the log must still be enough to diagnose a tester's report: start and version, patch summary, errors and warnings, the `[SPEECH]` mirror, settings changes, battle start and end, area changes, explored-door facts, and one line per dump. The advanced lines go to Detailed: the navigation trace and changes (`NavProbe`), `[Battle:Data]`, the `[Nav:Poi]` lists, the `[Nav:Walk]` grid lines, `[Text]` classifications, `[Nav:Blob]`, the game flag watch and the per-system detail lines.
2. A cheap gate. A `Log.Detail(...)` style call, or a check before building the string, so the noisy sites cost nothing at Normal.
3. The debug keys stay available: Ctrl+F3 battle dump, Ctrl+F6 UI dump, Ctrl+Shift+F6 navigation dump, Ctrl+F7 text probe. A tester can then send a dump when I ask.
4. Existing configs. Mine keeps `Diagnostics = true` unless the entry is renamed. Decide how a new default reaches existing players: a new entry name, as `TraceIntervalMsV2` and `TextProbe` did. Mind `SetFilePath` reloading the whole file into every category.
5. A fresh-config check. Start from no `NocturneAccess.cfg` and confirm every default is the one a new player should get.
6. Docs:
   - README: a short "Logs and bug reports" section, saying where the logs and dumps are, which keys make dumps, and how to raise the detail when asked.
   - `docs/USER-GUIDE.md`.
   - `docs/RELEASE-PLAN.md` step 4.
   - `docs/HANDOFF.md`.
   - `docs/NEXT-SESSION.md`.
   - `CLAUDE.md`.

**Ask me before building (one question each):**

- Level names and the default: Normal / Detailed / Off?
- Keep the `[SPEECH]` mirror at Normal? I lean yes: it shows what a tester heard.
- Debug keys active at every level, or only at Detailed?
- The dormant probes (`Capture/FadeWatch.cs`, `ChaseProbe.cs`, `PipeProbe.cs`, `MagatamaProbe.cs`, `PerfProbe.cs` with `On = false`): keep the files or remove them?
- Log archive: keep 20 sessions, or fewer for players?

**How to work:**

1. First inventory every log call site by tag: 353 `Log.Info` sites. Give me a table of tag, file, how many lines an hour, and the proposed level. Base the rates on the archived logs in `smt3hd\UserData\NocturneAccess\Logs`.
2. Report, and wait for my choices. Then build, with every behaviour unchanged.
3. Build with the game closed: `dotnet build NocturneAccess.sln -c Release`. Bump the version in `Core/ModMain.cs` and `NocturneAccess.csproj`.
4. Give me exact test steps:
   - a session at Normal: the log should be short and still readable;
   - one at Detailed: the same as today;
   - a dump key at each level.
5. Read the logs yourself after my run. Commit and push at every working state.
6. Every reply uses Markdown headings.
