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
                ServerBeginPhaseStage(Time.time);
                StateValue.Value = (byte)EEnemyState.PhaseChange;
            }
            else if (PhaseEvent == EBossPhaseEvent.TransitionEnded && State == EEnemyState.PhaseChange)
            {
                ServerEndPhaseStage();
                StateValue.Value = (byte)EEnemyState.Normal;
            }
        }

        private bool bBossInvulnerable => Config.bUsesBossRules && (Brain.Boss.bPhaseTransitioning || BossRules.IsWaitingForEngage(Brain.Boss, Config.Boss));

        private EEnemyState ServerInitialState => Config.bUsesBossRules && Config.Boss.bWaitsForEngage ? EEnemyState.PreFight : EEnemyState.Normal;

        private bool bWarnedMissingArena;
        private bool bEngageNeedsClear;
        private Quaternion BossSpawnRotation = Quaternion.identity;

        private void ServerTickBossPreFight(bool bSessionStarted)
        {
            if (IntroState.bRunning)
            {
                ServerTickIntroTurn();
                bool bSkip = ServerTickIntroSkipVotes();
                if (BossIntroRules.Tick(IntroState, Intro != null ? Intro.Config : null, Time.time, bSkip) && BossRules.Engage(Brain.Boss, Config.Boss, Time.time))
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

                bEntered = BossRules.ResolveEngageAfterReset(ref bEngageNeedsClear, MetCount, BossRules.IsEngageReady(Config.Boss, MetCount, PlayerCache.Count));
            }

            if (!bEntered)
            {
                return;
            }

            if (Intro != null && Intro.Config != null && BossIntroRules.TryBegin(IntroState, Intro.Config, Time.time))
            {
                ClearIntroSkipVotes();
                BeginIntroTurn(TriggerDirection);
                StateValue.Value = (byte)EEnemyState.Intro;
                return;
            }

            if (BossRules.Engage(Brain.Boss, Config.Boss, Time.time))
            {
                StateValue.Value = (byte)EEnemyState.Normal;
            }
        }

        private BossIntroPlayer Intro;
        private readonly BossIntroState IntroState = new BossIntroState();
        private readonly List<ulong> IntroSkipVoters = new List<ulong>(2);
        private int SentSkipVotes = -1;
        private int SentSkipNeeded = -1;
        private float IntroTurnFromYaw;
        private float IntroTurnDeltaYaw;
        private float IntroTurnDelay;
        private float IntroTurnSeconds;
        private bool bIntroFaceAwayPending;
        private float IntroFaceAwayDelay;

        private void BeginIntroTurn(Vector3 TriggerDirection)
        {
            FBossIntroPresentation P = Intro != null && Intro.IntroData != null ? Intro.IntroData.Presentation : null;
            float TargetYaw = TriggerDirection.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(TriggerDirection.normalized, Vector3.up).eulerAngles.y : transform.eulerAngles.y;
            bool bOpening = P != null && P.bOpeningFaceAway && IntroState.StartOffset <= 0f; // 재도전은 오프닝을 건너뛰므로 기존처럼 바로 돈다
            bIntroFaceAwayPending = bOpening;
            if (bOpening)
            {
                IntroTurnFromYaw = TargetYaw + 180f;
                IntroFaceAwayDelay = P.OpeningFaceAwayDelay;
                IntroTurnDeltaYaw = P.bOpeningTurnRight ? 180f : -180f;
                IntroTurnDelay = P.OpeningTurnDelay;
                IntroTurnSeconds = P.OpeningTurnSeconds;
                ServerTickIntroTurn();
            }
            else
            {
                IntroTurnFromYaw = transform.eulerAngles.y;
                IntroTurnDeltaYaw = Mathf.DeltaAngle(IntroTurnFromYaw, TargetYaw);
                IntroTurnDelay = 0f;
                IntroTurnSeconds = P != null ? P.BossTurnSeconds : 0f;
            }
        }

        private void ServerTickIntroTurn()
        {
            if (bIntroFaceAwayPending && BossIntroRules.GetSinceBegin(IntroState, Time.time) >= IntroFaceAwayDelay)
            {
                bIntroFaceAwayPending = false;
                // 순간이동으로 보내야 클라이언트가 180°를 보간하며 도는 모습이 보이지 않는다
                Quaternion AwayRotation = Quaternion.Euler(0f, IntroTurnFromYaw, 0f);
                if (TryGetComponent(out NetworkTransform NetTransform)) NetTransform.Teleport(transform.position, AwayRotation, transform.localScale);
                else transform.rotation = AwayRotation;
            }

            float Since = BossIntroRules.GetSinceBegin(IntroState, Time.time) - IntroTurnDelay;
            if (IntroTurnSeconds <= 0f || Since < 0f || Since > IntroTurnSeconds + Time.deltaTime)
            {
                return;
            }

            float Ratio = BossIntroShotRules.EaseInOut(Since / IntroTurnSeconds);
            transform.rotation = Quaternion.Euler(0f, IntroTurnFromYaw + IntroTurnDeltaYaw * Ratio, 0f);
        }

        private void OnIntroSkipRequestedLocally()
        {
            if (IsSpawned && State == EEnemyState.Intro)
            {
                RequestSkipIntroRpc();
            }
        }

        [Rpc(SendTo.Server, RequireOwnership = false)]
        private void RequestSkipIntroRpc(RpcParams Params = default)
        {
            ulong Sender = Params.Receive.SenderClientId;
            if (Intro != null && BossIntroRules.CanSkip(IntroState, Intro.Config, Time.time) && !IntroSkipVoters.Contains(Sender))
            {
                IntroSkipVoters.Add(Sender);
            }
        }

        private void ClearIntroSkipVotes()
        {
            IntroSkipVoters.Clear();
            SentSkipVotes = -1;
            SentSkipNeeded = -1;
        }

        private bool ServerTickIntroSkipVotes()
        {
            IReadOnlyList<ulong> Connected = NetworkManager.ConnectedClientsIds;
            for (int I = IntroSkipVoters.Count - 1; I >= 0; I--)
            {
                bool bStillHere = false;
                for (int J = 0; J < Connected.Count && !bStillHere; J++) bStillHere = Connected[J] == IntroSkipVoters[I];
                if (!bStillHere) IntroSkipVoters.RemoveAt(I);
            }

            int Needed = Connected.Count;
            if (IntroSkipVoters.Count != SentSkipVotes || Needed != SentSkipNeeded)
            {
                SentSkipVotes = IntroSkipVoters.Count;
                SentSkipNeeded = Needed;
                IntroSkipVotesRpc((byte)Mathf.Min(SentSkipVotes, 255), (byte)Mathf.Min(Needed, 255));
            }

            return BossIntroRules.IsSkipAgreed(IntroSkipVoters.Count, Needed);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void IntroSkipVotesRpc(byte Votes, byte Needed)
        {
            CinematicScreen.SetSkipVotes(Votes, Needed);
        }
    }
}
