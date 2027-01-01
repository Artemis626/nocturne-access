using MelonLoader;
using NocturneAccess.Capture;
using NocturneAccess.Core;
using NocturneAccess.Input;
using NocturneAccess.Speech;
using NocturneAccess.Systems.Battle;
using NocturneAccess.Systems.Dialogue;
using NocturneAccess.Systems.Menus;
using NocturneAccess.Systems.Navigation;

// Developer and game name exactly as MelonLoader reports them in Latest.log
// ("Game Developer: アトラス", "Game Name: smt3hd"), so the mod only loads in this game.
[assembly: MelonInfo(typeof(ModMain), ModMain.ModName, ModMain.ModVersion, ModMain.ModAuthor)]
[assembly: MelonGame("アトラス", "smt3hd")]
// Hooks are applied one by one through Patcher, so one bad hook cannot stop the others.
[assembly: HarmonyDontPatchAll]

namespace NocturneAccess.Core
{
    public sealed class ModMain : MelonMod
    {
        internal const string ModName = "Nocturne Access";
        internal const string ModVersion = "1.0.8";
        internal const string ModAuthor = "Artemis626";

        public override void OnInitializeMelon()
        {
            Log.Init(LoggerInstance);
            Config.Init();
            Log.Level = Config.LogLevelOf(Config.LogDetail.Value);
            Log.Always($"{ModName} {ModVersion} starting. Settings: {Config.FilePath}. Log detail: {Log.Level}.");
            if (Config.LayoutReset)
                Log.Info("[Config] Keys moved to the 0.0.204 layout (0.0.205 reset) (F1 key help, F2 repeat, F3 to F5 battle, F6 centre; debug keys on Ctrl).");

            SpeechManager.Init();

            Capture.PerfProbe.RegisterUpdates(System.Linq.Enumerable.Select(Updates, u => u.Name));
            Patcher.Init(HarmonyInstance);
            TmpRouter.Install();
            DialogueReader.Install();
            ChoiceReader.Install();
            MenuReader.Install();
            AnnouncementReader.Install();
            SaveListReader.Install();
            SaveChoiceReader.Install();
            ConfigReader.Install();
            NameEntryReader.Install();
            StatusReader.Install();
            CampListReader.Install();
            FusionReader.Install();
            FacilityReader.Install();
            RagReader.Install();
            BattleReader.Install();
            BattleAnalyze.Install();
            FieldState.Install();
            FirstPersonView.Install();
            PadInput.Install();
            PipePilot.Install();
            ChaseCues.Install();
            ExploredDoors.Install();
            GameFlagWatch.Install();
            ScriptWarps.Install();
            ModSettings.Install();
            // Capture.FadeWatch.Install(): off since 0.0.182 (Artemis626, 21 Nov 2026: the black screen comes from moving through doors
            // faster than the game's transition, with the way on and Home chaining doors; on 0.0.178 to 0.0.181; Capture/FadeWatch.cs kept).
            BlobberMode.Init();
            NavProbe.Install();
            EncounterMeter.Install();   // 1.0.3: the panic meter heartbeat (EncounterHeartbeat, off by default)
            MagatamaReader.Install();   // 1.0.3: "Not collected yet." on Magatama rows not owned
            Probes.Install();
            Patcher.LogSummary();

            Hotkeys.Init();
        }

        /// <summary>Runs once Unity is up, so this line proves the mod is live inside the game.</summary>
        public override void OnLateInitializeMelon()
        {
            using var voice = SpeechManager.ModKeyScope();   // 0.0.248: the start line is always said
            SpeechManager.Say("Nocturne Access loaded");
        }

        public override void OnSceneWasInitialized(int buildIndex, string sceneName)
        {
            Log.Info($"[Scene] Initialized: {sceneName} (build index {buildIndex})");
        }

        // Every system updated each frame, in this order. Each one runs guarded, so an exception in one cannot skip the
        // others for that frame, and a repeating one is logged a few times instead of every frame.
        private static readonly (string Name, System.Action Tick)[] Updates =
        {
            ("hotkeys", Hotkeys.Update),
            ("dialogue", DialogueReader.Tick),
            ("menus", MenuReader.Tick),
            ("magatama", MagatamaReader.Tick),
            ("announcements", AnnouncementReader.Tick),
            ("save list", SaveListReader.Tick),
            ("save choice", SaveChoiceReader.Tick),
            ("config", ConfigReader.Tick),
            ("name entry", NameEntryReader.Tick),
            ("difficulty", DifficultyReader.Tick),
            ("opening movie", OpeningMovie.Tick),
            ("status", StatusReader.Tick),
            ("camp lists", CampListReader.Tick),
            ("party status", PartyStatus.Tick),
            ("fusion tables", FusionReader.Tick),
            ("facility numbers", FacilityReader.Tick),
            ("rag lists", RagReader.Tick),
            ("battle", BattleReader.Tick),
            ("battle recovery", BattleReader.TickRecovery),
            ("field state", FieldState.Tick),
            ("first person", FirstPersonView.Tick),
            ("navigation probe", NavProbe.Tick),
            ("encounter meter", EncounterMeter.Tick),
            ("explored doors", ExploredDoors.Tick),
            ("plane shift", PlaneShift.Tick),
            ("fourth kalpa cues", FourthKalpaCues.Tick),
            ("time puzzle", TimePuzzle.Tick),
            // ("pipe probe", PipeProbe.Tick): off since 0.0.151 (the falling minigame's autopilot was built from it and verified 23 Oct 2026; Capture/PipeProbe.cs kept)
            // ("chase probe", ChaseProbe.Tick): off since 0.0.148 (Artemis626, 3 Nov 2026; the chase is off by default; Capture/ChaseProbe.cs kept for a later accessible chase)
            ("chase cues", ChaseCues.Tick),
            ("puzzle warning", PuzzleWarning.Tick),
            ("camera cue", CameraCue.Tick),
            ("prize gifts", Systems.PrizeGifts.Tick),
            ("tutorial", Systems.Tutorial.Tick),
            // ("magatama probe", Capture.MagatamaProbe.Tick): off since 0.0.223 (Artemis626, 1 Dec 2026: the missing Magatama is Murakumo, seen on screen; Capture/MagatamaProbe.cs kept)
            ("script warps", ScriptWarps.Tick),
            ("pipe autopilot", PipePilot.Tick),
            ("way-on tone", WayOn.Tick),
            ("alarm cue", AlarmCue.Tick),
            ("switch result", SwitchResult.Tick),
            ("interface watch", InterfaceWatch.Tick),
            ("area routes", AreaRoutes.Tick),
            ("blobber exploring", BlobberMode.CheckExploring),
            ("blobber", BlobberMode.Tick),
            ("wall bump", WallBump.Tick),
            ("auto-walk", AutoWalk.Tick),
            // ("screen fade", Capture.FadeWatch.Tick): off since 0.0.182
            ("log archive", LogArchive.Tick),
            ("probes", Probes.Tick),
        };

        private static readonly int[] UpdateErrors = new int[Updates.Length];
        private static int _perfErrors;

        public override void OnUpdate()
        {
            // The timing probe (0.0.246, log only): guarded on its own, so it can never stop a system's update.
            try
            {
                PerfProbe.FrameStart();
            }
            catch (System.Exception ex)
            {
                if (++_perfErrors <= 3)
                    Log.Error($"[Perf] Frame probe failed: {ex}");
            }

            for (int i = 0; i < Updates.Length; i++)
            {
                long t0 = PerfProbe.Stamp(), a0 = PerfProbe.Allocated();
                try
                {
                    Updates[i].Tick();
                }
                catch (System.Exception ex)
                {
                    if (++UpdateErrors[i] <= 3)
                        Log.Error($"[Update] {Updates[i].Name} failed: {ex}");
                }
                PerfProbe.End(PerfProbe.UpdateSlot(i), t0, a0);
            }
        }

        public override void OnDeinitializeMelon()
        {
            // Only the first 3 errors of each system are written as they happen: the totals show one that kept failing (0.0.56).
            for (int i = 0; i < Updates.Length; i++)
                if (UpdateErrors[i] > 3)
                    Log.Warn($"[Update] {Updates[i].Name} failed {UpdateErrors[i]} times this session.");
            BattleReader.StopRecovery();
            PerfProbe.WriteTotals("at quit");
            Probes.FlushAll();
            SpeechManager.Shutdown();
            LogArchive.ArchiveCurrentSession();
        }
    }
}
