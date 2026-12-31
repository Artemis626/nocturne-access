using System;
using System.Diagnostics;
using Il2Cpp;
using NocturneAccess.Core;
using NocturneAccess.Speech;
using NocturneAccess.Systems.Battle;

namespace NocturneAccess.Systems.Navigation
{
    /// <summary>
    /// The game's own "UI On/Off" key (Config, KEYBOARD; pad L3), told by speech (1.0.8). It hides the whole interface without a
    /// sound, and while it is hidden the game takes no movement and opens no command menu: fldPlayerCalc_Nml_syukan and _Nml ask
    /// dds3KernelMain.UIDispCheck(0) and clear every movement button when it answers false (read offline, RVA 0x2065B69), as
    /// fldProcess.ProcCampCheck does for the menu. A blind player takes it for a freeze: a player's log of 30 Dec 2026, 11:34, shows
    /// seven walks in the Labyrinth's entrance hall, north and south, each "Blocked." after 56 updates without a step.
    ///
    /// The flag is only read (UIDispFlag); the mod never turns the interface back on by itself. Said while the player has control or
    /// in battle, once it has held for SettleMs, so a scene that hides the interface for itself stays silent.
    ///
    /// The game also pauses itself while its window is not in front (dds3DefaultMain.OnApplicationFocus, PauseResume): logged, so a
    /// silent stretch in a player's log can be told from a freeze.
    /// </summary>
    internal static class InterfaceWatch
    {
        internal const string OffWords = "UI off. You cannot move while it is off. The game's UI On/Off key turns it on again.";
        private const string OnWords = "UI on.";
        private const long SettleMs = 300;

        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        private static long _offSince = -1;
        private static bool _told, _focused = true, _failed;

        /// <summary>The interface is hidden: the game ignores movement.</summary>
        internal static bool Hidden => !_failed && !dds3KernelMain.UIDispFlag;

        internal static void Tick()
        {
            if (_failed)
                return;
            try
            {
                bool focused = UnityEngine.Application.isFocused;
                if (focused != _focused)
                {
                    _focused = focused;
                    Log.Info($"[Focus] The game's window {(focused ? "is in front again" : "is no longer in front: the game pauses itself")}.");
                }

                if (!Hidden)
                {
                    _offSince = -1;
                    if (!_told)
                        return;
                    _told = false;
                    Log.Info("[Interface] On again.");
                    SpeechManager.Say(OnWords, interrupt: true, force: true);
                    return;
                }
                long now = Clock.ElapsedMilliseconds;
                if (_offSince < 0)
                    _offSince = now;
                if (_told || now - _offSince < SettleMs || FieldState.ControlMs == 0 && !BattleReader.Active)
                    return;
                _told = true;
                Log.Info("[Interface] Off (the game's UI On/Off key): the game takes no movement.");
                SpeechManager.Say(OffWords, interrupt: true, force: true);
            }
            catch (Exception ex)
            {
                _failed = true;
                Log.Warn($"[Interface] The interface state could not be read: {ex.Message}");
            }
        }
    }
}
