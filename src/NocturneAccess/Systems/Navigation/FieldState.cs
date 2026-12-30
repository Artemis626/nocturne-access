using System;
using System.Diagnostics;
using HarmonyLib;
using Il2Cpp;
using Il2Cppkernel_H;
using NocturneAccess.Core;
using NocturneAccess.Speech;
using NocturneAccess.Systems.Menus;

namespace NocturneAccess.Systems.Navigation
{
    /// <summary>
    /// Whether the player is exploring a field right now, and whether the field update is running.
    ///
    /// fldPlayer.fldPlayerCalc() is the field's per-tick player update (Proxy; the dispatcher to
    /// fldPlayerCalc_Nml / fldPlayerCalc_Nml_syukan, CONFIRMED by NocturneModernController, MIT).
    /// - Exploring: fldPlayerCalc ran recently. The field can keep updating during menus and events.
    /// - InMovement: true only in one of the game's movement routines, where synthetic pad input can be read.
    /// </summary>
    internal static partial class FieldState
    {
        private const long ExploringWindowMs = 100;
        private const long HiddenHudHintMs = 1500;

        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        private static long _lastCalcMs = long.MinValue / 2;
        private static int _lastCalcFrame = int.MinValue / 2;
        private static int _errors;
        private static bool _campOpen;
        private static bool _ranMovement;
        private static bool _acceptedMovement;
        private static bool _hiddenHud;
        private static bool _hudHintSpoken;
        private static long _hiddenSince = -1;

        internal static bool InPlayerCalc { get; private set; }
        internal static bool InMovement { get; private set; }
        private static bool MovementSuspended => _campOpen || ModSettings.Blocking;
        internal static bool MovementReady => IsExploring && !MovementSuspended && _acceptedMovement;
        internal static bool HudBlocksMovement => _hiddenHud && IsExploring && !MovementSuspended;

        /// <summary>
        /// Also counted in Unity frames (0.0.51): a route search of about 100 ms inside the field update (the Amala Network,
        /// 4 Oct 2026: 131 200 cells) made the next frame see 101 ms without a call, and every walk planned there ended at once
        /// as "no longer exploring". Exploring holds while the last call was in this frame or the one before.
        /// </summary>
        internal static bool IsExploring => Clock.ElapsedMilliseconds - _lastCalcMs <= ExploringWindowMs
                                            || UnityEngine.Time.frameCount - _lastCalcFrame <= 1;

        /// <summary>fldPlayerCalc calls since start; the probe reads differences.</summary>
        internal static int CalcCount { get; private set; }

        /// <summary>
        /// fldPlayerCalc_Nml_syukan (first-person movement) calls since start. It does not run during dialogue and events
        /// although fldPlayerCalc does (0.0.18 log, the Soul's dialogue): a change means the game took movement.
        /// </summary>
        internal static int SyukanCount { get; private set; }

        /// <summary>fldPlayerCalc_Nml (third-person movement) calls since start; with SyukanCount, a change means the game took movement.</summary>
        internal static int NmlCount { get; private set; }

        /// <summary>
        /// fldPlayerCalc_Wm2 (world-map movement) calls since start (0.0.42). fldPlayerCalc runs it only while movement is
        /// allowed (fldProcess.fldProcCheckFlag(0x40), read offline): with SyukanCount and NmlCount, a change means the game
        /// took movement on the world map too.
        /// </summary>
        internal static int WmCount { get; private set; }

        /// <summary>Movement routine runs of every kind: AutoWalk's test that the game is still taking movement.</summary>
        internal static int MoveCount => SyukanCount + NmlCount + WmCount;

        /// <summary>
        /// The world map: the game's own test. fldPlayer.fldPlayerCalc runs fldPlayerCalc_Wm2 (the world map's movement)
        /// instead of the dungeon routines when fldGb.fieldID is below 10 (read offline, RVA 0x206D2A3, 2 Oct 2026): the
        /// Vortex World (field 2) and the prologue's Tokyo map (field 1, session of 1 Oct 2026 19:57).
        /// </summary>
        internal static bool WorldMap(Il2Cppfield_H.fldGlobalWork_t gb) => gb != null && WorldMapField(gb.fieldID);

        internal static bool WorldMapField(int fieldId) => fieldId < 10;

        internal static void Install()
        {
            Patcher.Prefix("Navigation", typeof(fldPlayer), nameof(fldPlayer.fldPlayerCalc), Type.EmptyTypes,
                AccessTools.Method(typeof(FieldState), nameof(BeforeCalc)));
            Patcher.Postfix("Navigation", typeof(fldPlayer), nameof(fldPlayer.fldPlayerCalc), Type.EmptyTypes,
                AccessTools.Method(typeof(FieldState), nameof(AfterCalc)));
            Patcher.Prefix("Navigation", typeof(fldPlayer), nameof(fldPlayer.fldPlayerCalc_Nml_syukan), Type.EmptyTypes,
                AccessTools.Method(typeof(FieldState), nameof(BeforeSyukan)));
            Patcher.Prefix("Navigation", typeof(fldPlayer), nameof(fldPlayer.fldPlayerCalc_Nml), Type.EmptyTypes,
                AccessTools.Method(typeof(FieldState), nameof(BeforeNml)));
            Patcher.Prefix("Navigation", typeof(fldPlayer), nameof(fldPlayer.fldPlayerCalc_Wm2), Type.EmptyTypes,
                AccessTools.Method(typeof(FieldState), nameof(BeforeWm)));
            var afterMove = AccessTools.Method(typeof(FieldState), nameof(AfterMovement));
            foreach (string routine in new[] { nameof(fldPlayer.fldPlayerCalc_Nml_syukan), nameof(fldPlayer.fldPlayerCalc_Nml), nameof(fldPlayer.fldPlayerCalc_Wm2) })
                Patcher.Postfix("Navigation", typeof(fldPlayer), routine, Type.EmptyTypes, afterMove);
            if (Patcher.Postfix("Navigation", typeof(cmpInit), nameof(cmpInit.cmpDestroy), new[] { typeof(dds3ProcessID_t) },
                AccessTools.Method(typeof(FieldState), nameof(AfterCampClose))))
            {
                Patcher.Postfix("Navigation", typeof(cmpInit), nameof(cmpInit.cmpProcessStart), Type.EmptyTypes,
                    AccessTools.Method(typeof(FieldState), nameof(AfterCampStart)));
            }
        }

        internal static void Tick()
        {
            // OnUpdate never runs inside the game's field update.
            InPlayerCalc = false;
            InMovement = false;
            if (!IsExploring)
            {
                _acceptedMovement = false;
                _hiddenHud = false;
            }
            UpdateHudRequest();
            if (!HudBlocksMovement || !CanHandleHud())
            {
                _hiddenSince = -1;
                if (_hudHintSpoken && MovementReady)
                    Log.Info("[Nav] Movement available again after hidden HUD.");
                _hudHintSpoken = false;
                return;
            }
            long now = Clock.ElapsedMilliseconds;
            if (_hiddenSince < 0)
                _hiddenSince = now;
            if (!_hudHintSpoken && now - _hiddenSince >= HiddenHudHintMs && ControlMs >= HiddenHudHintMs)
                SpeakHiddenHud(requested: false);
        }

        private static void SpeakHiddenHud(bool requested)
        {
            _hudHintSpoken = true;
            Log.Info($"[Nav] Dungeon movement blocked by hidden HUD, field {fldGlobal.fldGb?.fieldID}, "
                + $"game frame {dds3KernelMain.dds3FrameCount}, HUD count {dds3KernelMain.UIDispCount}, requested {requested}.");
            string hint = !requested && Config.PadInjection.Value
                ? "Interface hidden. Move or start a walk to show it."
                : "Interface hidden. Use the game's Show/Hide Interface control to move again.";
            SpeechManager.Say(hint, interrupt: requested, force: requested);
        }

        private static void BeforeCalc()
        {
            _lastCalcMs = Clock.ElapsedMilliseconds;
            _lastCalcFrame = UnityEngine.Time.frameCount;
            CalcCount++;
            InPlayerCalc = true;
            InMovement = false;
            _ranMovement = false;
            _hudArmed = false;
            if (MovementSuspended)
                return;
            // Each system guarded on its own: one failing must not stop the other's update. Pad buttons held by a system
            // that failed are let go, so a repeating error cannot leave the player walking on their own.
            try
            {
                using var probe = Capture.PerfProbe.Time(Capture.PerfProbe.FieldBlobber);
                if (MovementReady)
                    BlobberMode.BeforeCalc();
            }
            catch (Exception ex)
            {
                PadInput.ReleaseAll();
                if (++_errors <= 3)
                    Log.Error($"[Nav] Blobber update failed: {ex}");
            }
            try
            {
                using var probe = Capture.PerfProbe.Time(Capture.PerfProbe.FieldAutoWalk);
                AutoWalk.BeforeCalc();
            }
            catch (Exception ex)
            {
                PadInput.ReleaseAll();
                try
                {
                    AutoWalk.Stop("error", null);
                }
                catch
                {
                    // Nothing may reach the game's field update from this prefix.
                }
                if (++_errors <= 3)
                    Log.Error($"[Nav] Auto-walk update failed: {ex}");
            }
        }

        private static void BeforeSyukan()
        {
            SyukanCount++;
            Moved();
        }

        private static void BeforeNml()
        {
            NmlCount++;
            Moved();
        }

        private static void BeforeWm()
        {
            WmCount++;
            Moved();
        }

        private const long ControlGapMs = 250;
        private static long _lastMoveMs = long.MinValue / 2, _controlSinceMs;

        private static void Moved()
        {
            _ranMovement = true;
            InMovement = InPlayerCalc && MovementReady;
            long now = Clock.ElapsedMilliseconds;
            if (now - _lastMoveMs > ControlGapMs)
                _controlSinceMs = now;
            _lastMoveMs = now;
            if (_hiddenHud && InPlayerCalc)
                CheckHiddenMovement();
        }

        /// <summary>
        /// How long the player has had control without a break, or 0 (0.0.236, the tutorial: Artemis626, 5 Dec 2026). The game runs a
        /// movement routine (_Nml_syukan, _Nml, _Wm2) only while the player may move: never in scenes, dialogue boxes, menus or
        /// phone messages, although fldPlayerCalc and IsExploring go on through some of them (the opening train: exploring from
        /// 09:55:24, the routine first ran 09:56:33).
        /// </summary>
        internal static long ControlMs
        {
            get
            {
                long now = Clock.ElapsedMilliseconds;
                return now - _lastMoveMs <= ControlGapMs ? now - _controlSinceMs : 0;
            }
        }

        private static void AfterCalc()
        {
            InPlayerCalc = false;
            InMovement = false;
            _lastCalcMs = Clock.ElapsedMilliseconds;   // the end of a long update counts too
            var gb = fldGlobal.fldGb;
            // Both dungeon routines discard the movement keys when UIDispCheck(0) is false. Read its cached result.
            bool world = WorldMap(gb);
            bool canMove = _ranMovement && !MovementSuspended && gb != null && (world || gb.NoInpPlCnt <= 0);
            _hiddenHud = canMove && !world && !dds3KernelMain.GetUIDispFlag();
            bool ready = canMove && !_hiddenHud;
            if (_acceptedMovement && !ready)
                BlobberMode.ResetMovement("game took movement");
            _acceptedMovement = ready;
        }

        private static void AfterMovement()
        {
            _hudArmed = false;
            InMovement = false;
        }

        private static void AfterCampStart()
        {
            _campOpen = true;
            ResetForMenu();
            AutoWalk.CancelForMenu();
        }

        private static void AfterCampClose()
        {
            if (!_campOpen)
                return;
            _campOpen = false;
            ResetForMenu();
        }

        private static void ResetForMenu()
        {
            CancelHudRequest();
            _acceptedMovement = false;
            _hiddenHud = false;
            _ranMovement = false;
            InMovement = false;
            PadInput.ReleaseAll();
            BlobberMode.ResetMovement("command menu");
        }
    }
}
