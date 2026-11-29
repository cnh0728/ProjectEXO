using ProjectEXO.Combat.Data;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public sealed partial class NetworkEnemy
    {
        private void OnStateChanged(byte Previous, byte Current)
        {
            ApplyStateVisuals((EEnemyState)Current);
            ApplyArenaLock((EEnemyState)Current);
            ApplyStatePresentation((EEnemyState)Current);
            if (Feedback != null) Feedback.NotifyStateChanged((EEnemyState)Previous, (EEnemyState)Current);
        }

        private EnemyFeedbackPlayer Feedback;

        private void ApplyStatePresentation(EEnemyState NewState)
        {
            if (AnimatorDriver != null)
            {
                AnimatorDriver.SetPreFight(NewState == EEnemyState.PreFight);
                AnimatorDriver.SetPhaseChange(NewState == EEnemyState.PhaseChange);
            }
            if (Intro != null) Intro.SetRunning(NewState == EEnemyState.Intro);
        }

        private void OnHealthChangedForFeedback(float Previous, float Current)
        {
            if (Feedback != null && Current < Previous)
            {
                Feedback.NotifyHit();
            }
        }

        private void ServerSendHitPoint(in FMeleeHitReportMessage Msg, bool bCoopCompleted)
        {
            if (Feedback == null || !Feedback.WantsHitPoint((EPlayerSkill)Msg.Skill == EPlayerSkill.Ranged, Msg.Point))
            {
                return;
            }

            HitPointRpc(new FEnemyHitPointMessage { Point = Msg.Point, bCoopCompleted = bCoopCompleted });
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void HitPointRpc(FEnemyHitPointMessage Msg)
        {
            if (Feedback != null)
            {
                Feedback.NotifyConfirmedHit(Msg.Point, Msg.bCoopCompleted);
            }
        }

        private void ApplyStateVisuals(EEnemyState NewState)
        {
            if (LockTarget != null)
            {
                LockTarget.bIsTargetable = NewState != EEnemyState.Dead;
            }

            if (HurtCollider != null)
            {
                HurtCollider.enabled = NewState != EEnemyState.Dead;
            }

            if (Controller != null && NewState == EEnemyState.Dead)
            {
                Controller.enabled = false;
            }

            AnimatorDriver?.SetGroggy(NewState == EEnemyState.Groggy);
        }

        private void ApplyArenaLock(EEnemyState NewState)
        {
            FEnemyCombatConfig Cfg = Config;
            if (Cfg == null || !Cfg.bUsesBossRules || !Cfg.Boss.bLocksPlayersInArena || Brain.BossArena == null)
            {
                return;
            }

            Brain.BossArena.SetPlayersLocked(NewState != EEnemyState.PreFight && NewState != EEnemyState.Dead);
        }
    }
}
