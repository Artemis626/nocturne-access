using System.Diagnostics;
using Il2Cpp;
using Il2Cppfield_H;
using NocturneAccess.Core;
using NocturneAccess.Speech;

namespace NocturneAccess.Systems.Navigation
{
    /// <summary>
    /// A tone when the game switches the camera (0.0.212; Artemis626, 27 Nov 2026: the shift between the free camera and a
    /// fixed-camera room is obvious with sight and invisible without it, and the controls change with it; frequent early in the
    /// game). fldGlobalWork_t.cammode 0 is the free camera, where the mod's first person and blobber mode work; any other value is
    /// a fixed-camera room with the game's own controls (fldPlayer.fldPlayerCalc runs fldPlayerCalc_Nml for cammode 1 or 3,
    /// class index). The player's own V switch is spoken already and changes no cammode. Dungeons only. Config CameraSound.
    /// 0.0.214 (Artemis626, 29 Nov 2026: the tone played on every lift ride, and not for the fixed-camera room after the lift):
    /// a lift ride cuts to cammode 1 for its 2 to 4 seconds while the game moves the player, and an area change can show the free
    /// camera for 140 ms. A camera counts only once it has held SettleMs and the player has had movement back for ControlMs (the
    /// movement routines, FieldState.MoveCount, stop while the game has control: dialogue, events, rides), so the tone tells the
    /// controls the player now has, never a camera cut.
    /// </summary>
    internal static class CameraCue
    {
        private const long SettleMs = 600, ControlMs = 300, MoveGapMs = 250;
        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        private static int _last = -1;          // the camera told: -1 not yet; 0 free; 1 fixed
        private static int _seen = -1;          // the camera now
        private static long _seenSince, _moveMs = long.MinValue / 2, _controlSince = -1;
        private static int _moves = -1;

        internal static void Tick()
        {
            fldGlobalWork_t gb = fldGlobal.fldGb;
            if (gb == null || !FieldState.IsExploring || FieldState.WorldMap(gb))
            {
                _controlSince = -1;
                return;
            }
            long now = Clock.ElapsedMilliseconds;
            int moves = FieldState.MoveCount;
            if (moves != _moves)
            {
                _moves = moves;
                _moveMs = now;
            }
            int mode = gb.cammode != 0 ? 1 : 0;
            if (mode != _seen)
            {
                _seen = mode;
                _seenSince = now;
            }
            if (now - _moveMs > MoveGapMs)
            {
                _controlSince = -1;   // the game has movement (an event, a ride, a dialogue)
                return;
            }
            if (_controlSince < 0)
                _controlSince = now;
            if (mode == _last || now - _seenSince < SettleMs || now - _controlSince < ControlMs)
                return;
            bool first = _last < 0;
            _last = mode;
            // At the first reading only a fixed camera is news (a save loaded in a fixed-camera room).
            if (first && mode == 0)
                return;
            Tutorial.Camera(mode == 1);
            bool on = Config.CameraSound?.Value ?? true;
            Log.Detail($"[Nav] Camera: {(mode == 1 ? $"fixed (cammode {gb.cammode})" : "free")} in field {gb.fieldID} area {gb.areaID}, held {now - _seenSince} ms with movement back: tone{(on ? "" : " (off in the config)")}.");
            if (!on)
                return;
            if (mode == 1)
                Earcons.CameraFixed();
            else
                Earcons.CameraFree();
        }
    }
}
