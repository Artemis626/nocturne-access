using System;
using Il2Cpp;
using Il2Cpplibsdf_H;
using NocturneAccess.Core;
using NocturneAccess.Speech;

namespace NocturneAccess.Systems.Navigation
{
    internal static partial class FieldState
    {
        // UIDispCheck(0) in both dungeon movement routines reads the L3 trigger through
        // GetConfigPadMap. It restores the actual panels, their positions and UIDispFlag.
        // Let that code run. Changing the flag or overriding the movement check would leave
        // the screen hidden. Never press a movement button on behalf of a manual request.
        internal enum HudRequest { None, Manual, Walk, Centre }

        private const long HudTimeoutMs = 900;
        private static HudRequest _hudRequest;
        private static int _hudField, _hudArea;
        private static long _hudRequestedAt;
        private static bool _hudArmed, _hudSent, _movementHeld;

        private static bool CanHandleHud() => UnityEngine.Application.isFocused
            && dds3KernelMain.dds3PauseSign == 0 && (dds3KernelDraw.dds3DrawFlag & 3) == 0
            && !MovementSuspended;

        internal static void RequestHud(HudRequest action)
        {
            var gb = fldGlobal.fldGb;
            if (!HudBlocksMovement || !CanHandleHud() || !Config.PadInjection.Value || gb == null
                || WorldMap(gb) || ExploredDoors.BattleField(gb.fieldID) || gb.NoInpPlCnt > 0)
            {
                if (action != HudRequest.Manual)
                    SpeakHiddenHud(requested: true);
                return;
            }
            if (_hudRequest == HudRequest.None)
            {
                _hudField = gb.fieldID;
                _hudArea = gb.areaID;
                _hudRequestedAt = Clock.ElapsedMilliseconds;
                _hudSent = false;
                Log.Info($"[Nav:HUD] Restore requested by {action}, field {_hudField}/{_hudArea}, frame {dds3KernelMain.dds3FrameCount}.");
            }
            _hudRequest = action;
        }

        private static bool SameHudContext()
        {
            var gb = fldGlobal.fldGb;
            return gb != null && gb.fieldID == _hudField && gb.areaID == _hudArea
                && gb.NoInpPlCnt <= 0 && CanHandleHud() && Config.PadInjection.Value;
        }

        // Called only on entry to a real movement routine. InMovement is deliberately false
        // while the HUD is hidden, so neither the grid walker nor a stale route can trigger this.
        private static void CheckHiddenMovement()
        {
            try
            {
                if (!Config.PadInjection.Value || !CanHandleHud())
                    return;
                bool moving = PadInput.Real(SDF_PADMAP.U, 0) || PadInput.Real(SDF_PADMAP.D, 0)
                    || PadInput.Real(SDF_PADMAP.L, 0) || PadInput.Real(SDF_PADMAP.R, 0)
                    || PadInput.Real(SDF_PADMAP.L1, 1) || PadInput.Real(SDF_PADMAP.R1, 1);
                if (moving && !_movementHeld && _hudRequest == HudRequest.None)
                    RequestHud(HudRequest.Manual);
                _movementHeld = moving;
                _hudArmed = _hudRequest != HudRequest.None && !_hudSent && SameHudContext()
                    && Clock.ElapsedMilliseconds - _hudRequestedAt < HudTimeoutMs
                    && dds3KernelMain.UIDispCount != dds3KernelMain.dds3FrameCount
                    && !dds3KernelMain.GetUIDispFlag();
            }
            catch (Exception ex)
            {
                CancelHudRequest();
                if (++_errors <= 3)
                    Log.Warn($"[Nav:HUD] Could not read movement: {ex.Message}");
            }
        }

        // Existing SteamInputAssign.keycheck postfix, only CMN_UIDisp / TRIG. No new global
        // keyboard hook. A physical press and a pending request produce a single toggle.
        internal static bool HudTrigger(bool pressed)
        {
            if (!_hudArmed || !InPlayerCalc || !_ranMovement || !_hiddenHud)
                return pressed;
            _hudArmed = false;
            _hudSent = true;
            return true;
        }

        private static void CancelHudRequest()
        {
            _hudRequest = HudRequest.None;
            _hudArmed = _hudSent = false;
        }

        private static void UpdateHudRequest()
        {
            _hudArmed = false;
            if (!HudBlocksMovement || !CanHandleHud())
                _movementHeld = false;
            if (_hudRequest == HudRequest.None)
                return;
            if (!SameHudContext() || (!HudBlocksMovement && !MovementReady))
            {
                CancelHudRequest();
                return;
            }

            long elapsed = Clock.ElapsedMilliseconds - _hudRequestedAt;
            if (elapsed >= HudTimeoutMs)
            {
                Log.Warn($"[Nav:HUD] Restore timed out, request {_hudRequest}, trigger {_hudSent}, "
                    + $"frame {dds3KernelMain.dds3FrameCount}, toggle {dds3KernelMain.UIDispCount}.");
                CancelHudRequest();
                if (HudBlocksMovement)
                    SpeakHiddenHud(requested: true);
                return;
            }

            // AfterCalc must have observed the game's visible HUD and accepted movement in
            // this same room. Only now pass a saved navigation command to the normal queue.
            if (!MovementReady || !dds3KernelMain.GetUIDispFlag())
                return;
            var action = _hudRequest;
            CancelHudRequest();
            Log.Info($"[Nav:HUD] Restored for {action} in {elapsed} ms, frame {dds3KernelMain.dds3FrameCount}.");
            if (action == HudRequest.Walk)
                AutoWalk.Request();
            else if (action == HudRequest.Centre)
                BlobberMode.RequestCentre();
            else
                SpeechManager.Say("Interface shown. You can move again.", interrupt: false);
        }
    }
}
