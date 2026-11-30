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
        private void OnBossPhaseChanged(EBossPhaseEvent PhaseEvent)
        {
            if (PhaseEvent == EBossPhaseEvent.TransitionStarted)
            {
                StateValue.Value = (byte)EEnemyState.PhaseChange;
            }
            else if (PhaseEvent == EBossPhaseEvent.TransitionEnded && State == EEnemyState.PhaseChange)
            {
                StateValue.Value = (byte)EEnemyState.Normal;
            }
        }

        private bool bBossInvulnerable => Config.bUsesBossRules && (Brain.Boss.bPhaseTransitioning || BossRules.IsWaitingForEngage(Brain.Boss, Config.Boss));

        private EEnemyState ServerInitialState => Config.bUsesBossRules && Config.Boss.bWaitsForEngage ? EEnemyState.PreFight : EEnemyState.Normal;

        private bool bWarnedMissingArena;
        private Quaternion BossSpawnRotation = Quaternion.identity;

        private void ServerTickBossPreFight(bool bSessionStarted)
        {
            if (IntroState.bRunning)
            {
                ServerTickIntroTurn();
                bool bSkip = bIntroSkipRequested;
                bIntroSkipRequested = false;
                if (BossIntroRules.Tick(IntroState, Intro != null ? Intro.Config : null, Time.time, bSkip) && BossRules.Engage(Brain.Boss))
                {
                    StateValue.Value = (byte)EEnemyState.Normal;
                }

                return;
            }

            if (State != EEnemyState.PreFight)
            {
                StateValue.Value = (byte)EEnemyState.PreFight;
            }

            if (!bSessionStarted)
            {
                return;
            }

            BossArena Arena = Brain.BossArena;
            bool bUsesRadius = Config.Boss.EngageRadius > 0f;
            bool bEntered = Arena == null && !bUsesRadius;
            if (Arena == null && !bWarnedMissingArena)
            {
                bWarnedMissingArena = true;
                Debug.LogError($"[NetworkEnemy] {name}: 전투 전 대기를 쓰는 보스인데 EnemyBrain.Arena(전투 구역)가 비어 있어 바로 전투를 시작합니다.", this);
            }

            Vector3 TriggerDirection = Vector3.zero;
            if (Arena != null || bUsesRadius)
            {
                CollectAlivePlayers();
                int MetCount = 0;
                for (int I = 0; I < PlayerCache.Count; I++)
                {
                    Vector3 PlayerPosition = PlayerCache[I].transform.position;
                    Vector3 ToPlayer = PlayerPosition - transform.position;
                    ToPlayer.y = 0f;
                    if (BossRules.IsEngageConditionMet(Config.Boss, Arena != null && Arena.Contains(PlayerPosition), ToPlayer.magnitude))
                    {
                        if (MetCount == 0) TriggerDirection = ToPlayer;
                        MetCount++;
                    }
                }

                bEntered = BossRules.IsEngageReady(Config.Boss, MetCount, PlayerCache.Count);
            }

            if (!bEntered)
            {
                return;
            }

            if (Intro != null && Intro.Config != null && BossIntroRules.TryBegin(IntroState, Intro.Config, Time.time))
            {
                bIntroSkipRequested = false;
                IntroTurnFrom = transform.rotation;
                IntroTurnTo = TriggerDirection.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(TriggerDirection.normalized, Vector3.up) : transform.rotation;
                StateValue.Value = (byte)EEnemyState.Intro;
                return;
            }

            if (BossRules.Engage(Brain.Boss))
            {
                StateValue.Value = (byte)EEnemyState.Normal;
            }
        }

        private BossIntroPlayer Intro;
        private readonly BossIntroState IntroState = new BossIntroState();
        private bool bIntroSkipRequested;
        private Quaternion IntroTurnFrom = Quaternion.identity;
        private Quaternion IntroTurnTo = Quaternion.identity;

        private void ServerTickIntroTurn()
        {
            float TurnSeconds = Intro != null && Intro.IntroData != null && Intro.IntroData.Presentation != null ? Intro.IntroData.Presentation.BossTurnSeconds : 0f;
            float Since = BossIntroRules.GetSinceBegin(IntroState, Time.time);
            if (TurnSeconds <= 0f || Since > TurnSeconds + Time.deltaTime)
            {
                return;
            }

            transform.rotation = Quaternion.Slerp(IntroTurnFrom, IntroTurnTo, BossIntroShotRules.EaseInOut(Since / TurnSeconds));
        }

        private void OnIntroSkipRequestedLocally()
        {
            if (IsSpawned && State == EEnemyState.Intro)
            {
                RequestSkipIntroRpc();
            }
        }

        [Rpc(SendTo.Server, RequireOwnership = false)]
        private void RequestSkipIntroRpc()
        {
            if (IntroState.bRunning)
            {
                bIntroSkipRequested = true;
            }
        }
    }
}
