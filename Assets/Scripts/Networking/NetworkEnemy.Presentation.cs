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
            ClientTrackArenaStage((EEnemyState)Previous, (EEnemyState)Current);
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
            ApplyHiddenBeforeFight(NewState);
        }

        private readonly List<Renderer> HiddenRenderers = new List<Renderer>(8);
        private BossDeathDissolve DeathDissolve;

        private bool IsHiddenBeforeFight(EEnemyState CurrentState) => Config != null && Config.bHiddenBeforeFight
            && (CurrentState == EEnemyState.PreFight || (CurrentState == EEnemyState.Intro && Intro != null && !Intro.bHasRevealed));

        private void OnIntroRevealed()
        {
            ApplyHiddenBeforeFight(State);
        }

        private void ApplyHiddenBeforeFight(EEnemyState CurrentState)
        {
            if (Config == null || !Config.bHiddenBeforeFight)
            {
                return;
            }

            bool bHidden = IsHiddenBeforeFight(CurrentState);
            // 다른 컴포넌트가 끄고 켜는 렌더러(약점 빛남 등)를 건드리지 않게, 숨길 때 켜져 있던 것만 기억했다가 그것만 되켠다
            if (bHidden && HiddenRenderers.Count == 0)
            {
                foreach (Renderer Each in GetComponentsInChildren<Renderer>(true))
                {
                    if (Each.enabled)
                    {
                        Each.enabled = false;
                        HiddenRenderers.Add(Each);
                    }
                }
            }
            else if (!bHidden)
            {
                for (int I = 0; I < HiddenRenderers.Count; I++)
                {
                    if (HiddenRenderers[I] != null) HiddenRenderers[I].enabled = true;
                }

                HiddenRenderers.Clear();
            }

            if (LockTarget != null) LockTarget.bIsTargetable = !bHidden && CurrentState != EEnemyState.Dead;
            if (HurtCollider != null) HurtCollider.enabled = !bHidden && CurrentState != EEnemyState.Dead;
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

        public static event System.Action CoopCompleted;

        // Separate from HitPointRpc because that one is skipped when the enemy's feedback wants no hit point.
        [Rpc(SendTo.ClientsAndHost)]
        private void CoopCompletedRpc()
        {
            CoopCompleted?.Invoke();
        }

        // Separate from HitPointRpc so ranged marks and completions spark even when ranged hits play no hit point.
        [Rpc(SendTo.ClientsAndHost)]
        private void MarkSparkRpc(Vector3 Point, NetworkObjectReference AttackerRef)
        {
            if (Feedback != null)
            {
                NetworkPlayer Attacker = AttackerRef.TryGet(out NetworkObject AttackerObject) ? AttackerObject.GetComponent<NetworkPlayer>() : null;
                Feedback.NotifyMarkHit(Point, Attacker != null ? Attacker.ElementGlowColor : Color.white);
            }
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
            // 분해로 꺼 둔 렌더러를 먼저 되켜야 아래 전투 전 숨김이 그것까지 기억한다
            if (DeathDissolve != null) DeathDissolve.SetDead(NewState == EEnemyState.Dead);
            // 리셋 RPC와 상태 값 도착 순서가 바뀌어도 숨김이 이기도록 실제 현재 상태로 다시 맞춘다
            ApplyHiddenBeforeFight(State);
        }

        private void ApplyArenaLock(EEnemyState NewState)
        {
            FEnemyCombatConfig Cfg = Config;
            if (Cfg == null || !Cfg.bUsesBossRules || !Cfg.Boss.bLocksPlayersInArena)
            {
                return;
            }

            // 전장을 옮기는 전환 동안에는 어느 구역도 잠그지 않는다 — 플레이어가 옛 구역에서 새 구역으로 옮겨 가는 중이다
            bool bMovingArena = NewState == EEnemyState.PhaseChange && Brain.bHasPhaseArenas;
            bool bLocked = NewState != EEnemyState.PreFight && NewState != EEnemyState.Dead && !bMovingArena;
            BossArena Current = Brain.BossArena;
            for (int I = 0; I < Brain.BossArenaCount; I++)
            {
                BossArena Each = Brain.GetBossArenaAt(I);
                if (Each != null) Each.SetPlayersLocked(bLocked && Each == Current);
            }
        }
    }
}
