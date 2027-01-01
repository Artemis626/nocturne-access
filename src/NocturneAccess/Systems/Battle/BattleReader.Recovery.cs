using System;
using Il2Cpp;
using Il2Cppkernel_H;
using Il2Cppnewbattle_H;
using NocturneAccess.Core;
using NocturneAccess.Systems.Menus;
using NocturneAccess.Systems.Navigation;
using UnityEngine;

namespace NocturneAccess.Systems.Battle
{
    internal static partial class BattleReader
    {
        // Experimental, off by default. Only TickRecovery can initiate changes to the game.
        private const int HitVisual = 15;        // RunHitEffectKouka
        private const int WaitForEffects = 20;   // CheckAction_CHECK3
        private const int ShutdownPhase = 13;
        private const int MaxTasksToCheck = 128;
        private const int MaxEffectsToCheck = 128;
        private const int LevelUpFadeFrames = 15;
        private static int _recoveryBattle, _shutdownBattle;
        private static long _lastEffectPoll, _kernelAdvancedAt;
        private static uint _kernelTick, _failureKernelTick, _fadeStartTick;
        private static Application.LogCallback _recoveryCallback;
        private static bool _listening;
        private static IntPtr _failedAction, _fadeData;
        private static uint _failedActionTick;
        private static int _actionFailures, _expectedFadeFrame;
        private static long _fadeSince;

        private static bool RecoveryEnabled => Config.BattleFreezeRecovery?.Value == true
            && Config.BattleEnabled?.Value == true;

        internal static void TickRecovery()
        {
            // The party panel (and hence _active) can go away before rewards close.
            if (!RecoveryEnabled || _battleNo == 0 || _leftBattleField || !ExploredDoors.BattleField(_battleField)
                || ModSettings.IsOpen || !Application.isFocused || dds3KernelMain.dds3PauseSign != 0
                || CurrentField() != _battleField)
            {
                if (_recoveryBattle != 0)
                    StopRecovery();
                return;
            }
            if (_recoveryBattle != _battleNo)
            {
                StopRecovery();
                _recoveryBattle = _battleNo;
            }
            long now = Clock.ElapsedMilliseconds;
            if (!_resultsShown)
            {
                if (now - _lastEffectPoll >= DataPollMs)
                {
                    _lastEffectPoll = now;
                    ExpireStalledHitEffects();
                }
                return;
            }

            uint tick = dds3KernelMain.dds3GetKernelCount();
            if (!_listening)
            {
                _recoveryCallback ??= (Action<string, string, LogType>)OnRecoveryException;
                Application.add_logMessageReceived(_recoveryCallback);
                _listening = true;
                _kernelAdvancedAt = now;
            }
            if (_kernelTick != tick)
            {
                _kernelTick = tick;
                _kernelAdvancedAt = now;
                if (_failureKernelTick != tick)
                    _actionFailures = 0;
            }

            if (_actionFailures >= 2 && now - _kernelAdvancedAt >= 1000)
                RetireFailedAction();
            else
                ResumeStalledLevelUpFade(now);
        }

        internal static void StopRecovery()
        {
            _recoveryBattle = 0;
            _failedAction = _fadeData = IntPtr.Zero;
            _actionFailures = 0;
            _expectedFadeFrame = LevelUpFadeFrames;
            if (!_listening)
                return;
            _listening = false;
            try { Application.remove_logMessageReceived(_recoveryCallback); }
            catch (Exception ex) { Log.Warn($"[Battle:Recovery] Could not remove exception listener: {ex.Message}"); }
        }

        private static bool Named(dds3ProcessID_t task, string name)
        {
            var bytes = task.name;
            if (bytes == null || bytes.Length <= name.Length || bytes[name.Length] != 0)
                return false;
            for (int i = 0; i < name.Length; i++)
                if (bytes[i] != name[i])
                    return false;
            return true;
        }

        // CHECK3 counts effects with the same uniqueid. An old action can stay in the
        // running list after another actor reuses its slot, well before the final turn.
        private static void ExpireStalledHitEffects()
        {
            if (!RecoveryEnabled)
                return;
            var battle = nbMainProcess.nbGetMainProcessData();
            if (battle == null || battle.phase >= ShutdownPhase || battle.eventno != 0 || battle.EventProcessID != null)
                return;
            var task = battle.KoukaProcessID;
            if (task == null || (task.flag & 15) != 2 || !Named(task, "nb_kouka"))
                return;
            var effects = task.workdata?.TryCast<nbKoukaProcessData_t>();
            if (effects?.data?.Pointer != battle.Pointer)
                return;

            var p = effects.first;
            for (int i = 0; p != null && i < MaxEffectsToCheck; i++, p = p.next)
            {
                // On 19 Dec a zero-duration hit had already run 542 frames and still claimed
                // another 18,744. Leave scheduled, paused and normally timed effects alone.
                if (p.type != HitVisual || p.flag != 0 || p.startframe > 0 || p.time < 60
                    || p.framelength < 300 || p.framelengthF != 0f || p.form == null || (p.form.flag & 7) != 0)
                    continue;
                var waiting = FindWaitingAction(battle, p.uniqueid);
                if (waiting == null)
                    continue;
                Log.Warn($"[Battle:Recovery] Expiring hit visual for action {p.uniqueid}, CHECK3 for {waiting.seqtime} frames, "
                    + $"effect age {p.time}, remaining {p.framelength}, initial seconds {p.framelengthF}, "
                    + $"target {p.form.formindex}, phase {battle.phase}, battle tick {battle.battletime}.");
                // A negative remaining duration is the game's normal expiry condition. On its
                // next tick the game releases the effect and unlinks the packet itself.
                p.framelength = -1;
            }
        }

        private static nbActionProcessData_t FindWaitingAction(nbMainProcessData_t battle, int uid)
        {
            var task = dds3KernelCore.runninglistf;
            for (int i = 0; task != null && i < MaxTasksToCheck; i++, task = task.next)
            {
                if ((task.flag & 15) != 2 || !Named(task, "nb_action"))
                    continue;
                var action = task.workdata?.TryCast<nbActionProcessData_t>();
                if (action?.data?.Pointer == battle.Pointer && action.uniqueid == uid
                    && action.seq == WaitForEffects && action.seqtime >= 30 && (action.stat & 0x42) == 0)
                    return action;
            }
            return null;
        }

        // The main-thread Unity callback only counts repeated failures of one task at
        // one runtime tick. Never alter the scheduler or change Unity's logging settings here.
        private static void OnRecoveryException(string message, string stack, LogType type)
        {
            if (!_listening || type != LogType.Exception || !RecoveryEnabled || !_resultsShown
                || _battleNo != _recoveryBattle || message?.Contains("NullReferenceException") != true)
                return;
            try
            {
                var task = dds3KernelCore.runprocess;
                if (task == null || !Named(task, "nb_action"))
                    return;
                uint tick = dds3KernelMain.dds3GetKernelCount();
                if (_failedAction != task.Pointer || _failedActionTick != task.runtime || _failureKernelTick != tick)
                {
                    _failureKernelTick = tick;
                    _failedAction = task.Pointer;
                    _failedActionTick = task.runtime;
                    _actionFailures = 0;
                }
                _actionFailures++;
            }
            catch { _actionFailures = 0; }
        }

        // Rewards have closed and nb_kouka is gone. In the captured hang CHECK3
        // kept trying to use the missing queue, preventing the kernel from advancing.
        private static void RetireFailedAction()
        {
            if (!RecoveryEnabled || _shutdownBattle == _battleNo || _failureKernelTick != _kernelTick)
                return;
            var task = dds3KernelCore.runprocess;
            if (task == null || task.Pointer != _failedAction || task.runtime != _failedActionTick
                || task.flag != 2 || task.child != null || task.func_ans == -1 || !Named(task, "nb_action"))
                return;
            var action = task.workdata?.TryCast<nbActionProcessData_t>();
            var battle = action?.data;
            if (battle == null || action.seq != WaitForEffects || (action.stat & 0x42) != 0
                || battle.phase != ShutdownPhase || battle.nextphase != -1 || battle.endtype != 1
                || battle.enemypcnt != 0 || battle.actionstackp != 0 || battle.eventno != 0
                || battle.EventProcessID != null || battle.ResultProcessID != null)
                return;
            var main = battle.MainProcessID;
            if (main == null || (main.flag & 15) != 3 || main.func_ans != -1 || task.parent?.Pointer != main.Pointer
                || main.workdata?.Pointer != battle.Pointer || !Named(main, "nb_main"))
                return;
            var slots = battle.ActionProcessID;
            if (slots == null || slots.Length == 0)
                return;
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] != null)
                    return;

            bool scheduled = false;
            var node = dds3KernelCore.runninglistf;
            for (int i = 0; node != null && i < MaxTasksToCheck; i++, node = node.next)
            {
                if (Named(node, "nb_kouka"))
                    return;
                scheduled |= node.Pointer == task.Pointer;
            }
            if (!scheduled || node != null)
                return;

            _shutdownBattle = _battleNo;
            Log.Warn($"[Battle:Recovery] Requesting normal shutdown of unregistered action {action.uniqueid}, "
                + $"task {task.id} at tick {task.runtime}, kernel {_kernelTick}, {_actionFailures} null references.");
            // The game's API queues just this task for its own shutdown callback. It does
            // not advance the battle phase, acknowledge rewards or change level-up data.
            int queued = dds3KernelCore.dds3KillProcess(ref task, 1);
            Log.Info($"[Battle:Recovery] Action shutdown request returned {queued}.");
        }

        // The level-up screen waits at sequence 0 for the initial black fade to finish.
        // Observe the live result data so enabling recovery requires no additional game patch.
        private static void ResumeStalledLevelUpFade(long now)
        {
            if (!RecoveryEnabled || _expectedFadeFrame <= 0)
                return;
            // A blocked kernel also stops the fade. Advancing the fade cannot fix that.
            if (_actionFailures >= 2 || now - _kernelAdvancedAt > 750)
            {
                _fadeData = IntPtr.Zero;
                return;
            }

            int frame = dds3KernelDraw.fadenow;
            var data = rstinit.GBWK;
            if ((dds3KernelDraw.dds3DrawFlag & 3) != 1 || dds3KernelDraw.fademax != LevelUpFadeFrames
                || frame != _expectedFadeFrame || data?.SeqInfo?.Current != 0)
            {
                if (_fadeData != IntPtr.Zero)
                    _expectedFadeFrame = 0;   // The game advanced on its own.
                return;
            }
            if (_fadeData == IntPtr.Zero)
            {
                if (frame != LevelUpFadeFrames)
                    return;
                _fadeData = data.Pointer;
                _fadeSince = now;
                _fadeStartTick = _kernelTick;
                return;
            }
            // A slow frame alone is insufficient. The kernel must have had enough ticks
            // to complete the entire fade while its first frame remained unchanged.
            if (_fadeData != data.Pointer || now - _fadeSince < 2000
                || _kernelTick < _fadeStartTick || _kernelTick - _fadeStartTick < LevelUpFadeFrames)
                return;
            if (frame == LevelUpFadeFrames)
            {
                var rgba = dds3KernelDraw.fadergba;
                if (rgba == null || rgba.Length < 4 || rgba[0] != 0 || rgba[1] != 0 || rgba[2] != 0 || rgba[3] != 128)
                    return;
                Log.Warn($"[Battle:Recovery] Resuming stalled level-up fade at frame {frame}, field {_battleField}.");
            }

            // At most one ordinary fade step per update. Never advance the result sequence.
            _expectedFadeFrame = 0;
            dds3KernelDraw.dds3FadeUpdate();
            int next = dds3KernelDraw.fadenow;
            if (next > 0 && next < frame && (dds3KernelDraw.dds3DrawFlag & 3) == 1)
                _expectedFadeFrame = next;
        }
    }
}
