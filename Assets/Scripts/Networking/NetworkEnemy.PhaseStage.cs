using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace ProjectEXO.Networking
{
    // 페이즈 전환 중 전장 옮기기·건너뛰기. 화면 연출은 유지 연출(EEnemySustain.PhaseChange)이 각 피어에서 맡는다
    public sealed partial class NetworkEnemy
    {
        private FBossPhaseConfig ServerStagePhase;
        private float ServerStageBeganAt;
        private float ServerStageRelocateAt = -1f;
        private bool bServerStageRelocated;
        private bool bServerStageRetry;
        private bool bServerRunOutSent;
        private bool bServerRunsSent;
        private bool bServerLeapPending;
        private bool bServerLeaping;
        private bool bLeapControllerWasOn;
        private Vector3 ServerLeapFrom;
        private Transform ServerLeapTo;
        // 재도전으로 초기화해도 남는다 — 한 번 본 전환은 짧게
        private int ServerSeenPhaseMask;
        private int ClientEnteredPhases;
        private bool bPhaseSkipHooked;

        private void ServerBeginPhaseStage(float Now)
        {
            FBossRuleConfig Cfg = Config.Boss;
            int Phase = Brain.Boss.Phase;
            FBossPhaseConfig Entered = BossPhaseStageRules.GetEnteredPhase(Brain.Boss, Cfg);
            bool bRetry = BossPhaseStageRules.IsSeen(ServerSeenPhaseMask, Phase);
            ServerSeenPhaseMask = BossPhaseStageRules.MarkSeen(ServerSeenPhaseMask, Phase);

            Brain.SetPhaseCutStage(Phase);
            ServerStagePhase = Entered;
            ServerStageBeganAt = Now;
            bServerStageRelocated = false;
            bServerStageRetry = bRetry;
            bServerRunOutSent = false;
            bServerRunsSent = false;
            bServerLeapPending = false;
            ServerStageRelocateAt = Brain.GetArenaForStage(Phase) != Brain.GetArenaForStage(Phase - 1)
                ? BossPhaseStageRules.GetRelocateSeconds(Entered, bRetry)
                : -1f;
            ClearIntroSkipVotes();

            if (bRetry && Entered != null && Entered.RetryTransitionDuration >= 0f)
            {
                BossPhaseStageRules.LimitTransition(Brain.Boss, Now, Entered.RetryTransitionDuration);
            }
        }

        private void ServerTickPhaseStage(float Now)
        {
            if (State != EEnemyState.PhaseChange || ServerStagePhase == null)
            {
                return;
            }

            float Since = Now - ServerStageBeganAt;
            bool bSkip = BossPhaseStageRules.IsSkippable(ServerStagePhase) && ServerTickIntroSkipVotes() && BossPhaseStageRules.CanSkip(ServerStagePhase, Since);
            if (!bSkip && !bServerRunOutSent && !bServerStageRelocated && ServerStageRelocateAt >= 0f
                && BossPhaseStageRules.UsesRunOut(ServerStagePhase, bServerStageRetry) && Since >= ServerStagePhase.PlayerRunOutSeconds)
            {
                ServerSendRunOut();
            }

            if (!bServerStageRelocated && BossPhaseStageRules.IsRelocateDue(ServerStageRelocateAt, Since, bSkip))
            {
                ServerRelocateToPhaseArena(!bSkip);
            }

            ServerTickBossLeap(Since, bSkip);
            if (bSkip)
            {
                BossPhaseStageRules.LimitTransition(Brain.Boss, Now, 0f);
            }
        }

        private void ServerSendRunOut()
        {
            bServerRunOutSent = true;
            FBossPhaseConfig Phase = ServerStagePhase;
            BossArena Destination = Brain.GetArenaForStage(Brain.Boss.Phase);
            if (Destination == null) return;
            float Seconds = Phase.RelocateSeconds - Phase.PlayerRunOutSeconds;
            int Slot = 0;
            foreach (KeyValuePair<ulong, NetworkClient> Pair in NetworkManager.ConnectedClients)
            {
                NetworkObject PlayerObject = Pair.Value.PlayerObject;
                if (PlayerObject == null || !PlayerObject.TryGetComponent(out NetworkPlayer Player)) continue;
                Transform Point = Destination.GetPlayerRunOut(Slot++);
                if (Point == null) return;
                Player.ServerRunTo(Point.position, Point.rotation, Seconds, Phase.PlayerRunArriveRadius, Phase.PlayerRunTurnDegreesPerSecond);
            }
        }

        // 뛰어들기가 끝나기 전에 전환이 끝나거나 건너뛰면 도착 지점으로 바로 옮긴다
        private void ServerTickBossLeap(float Since, bool bFinishNow)
        {
            if (!bServerLeapPending)
            {
                return;
            }

            FBossPhaseConfig Phase = ServerStagePhase;
            float Progress = bFinishNow || Phase == null ? 1f : BossPhaseStageRules.GetLeapProgress(Phase, Since);
            if (Progress < 0f)
            {
                return;
            }

            if (!bServerLeaping)
            {
                if (Progress >= 1f)
                {
                    ServerFinishBossLeap();
                    return;
                }

                bServerLeaping = true;
                ServerLeapFrom = transform.position;
                bLeapControllerWasOn = Controller != null && Controller.enabled;
                if (Controller != null) Controller.enabled = false; // 꺼진 동안 EnemyBrain.Tick이 몸을 움직이지 않는다
                if (AnimatorDriver != null) AnimatorDriver.SetOptionalBool(Phase.BossLeapAnimatorBool, true);
            }

            if (Progress >= 1f)
            {
                ServerFinishBossLeap();
                return;
            }

            Vector3 To = ServerLeapTo.position;
            Vector3 Flat = To - ServerLeapFrom;
            Flat.y = 0f;
            Vector3 Position = Vector3.Lerp(ServerLeapFrom, To, Progress) + Vector3.up * BossPhaseStageRules.GetLeapArcHeight(Phase.BossLeapHeight, Progress);
            transform.SetPositionAndRotation(Position, Flat.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(Flat.normalized, Vector3.up) : transform.rotation);
        }

        private void ServerFinishBossLeap()
        {
            bServerLeapPending = false;
            if (ServerLeapTo != null) ServerTeleportBoss(ServerLeapTo.position, ServerLeapTo.rotation);
            if (bServerLeaping)
            {
                bServerLeaping = false;
                if (Controller != null) Controller.enabled = bLeapControllerWasOn;
                if (AnimatorDriver != null && ServerStagePhase != null) AnimatorDriver.SetOptionalBool(ServerStagePhase.BossLeapAnimatorBool, false);
            }
        }

        // 달리다 막힌 플레이어(소유자 권한)를 전투 시작 전에 도착 지점으로 맞춘다
        private void ServerSnapStrayRunners()
        {
            BossArena Target = Brain.BossArena;
            if (Target == null || ServerStagePhase == null) return;
            float Limit = ServerStagePhase.PlayerRunSnapDistance;
            int Slot = 0;
            foreach (KeyValuePair<ulong, NetworkClient> Pair in NetworkManager.ConnectedClients)
            {
                NetworkObject PlayerObject = Pair.Value.PlayerObject;
                if (PlayerObject == null || !PlayerObject.TryGetComponent(out NetworkPlayer Player)) continue;
                Transform Entry = Target.GetPlayerEntry(Slot++);
                if (Entry != null && (Player.transform.position - Entry.position).sqrMagnitude > Limit * Limit)
                {
                    Player.ServerTeleportKeepState(Entry.position, Entry.rotation);
                }
            }
        }

        private void ServerEndPhaseStage()
        {
            if (ServerStagePhase != null && !bServerStageRelocated && ServerStageRelocateAt >= 0f)
            {
                ServerRelocateToPhaseArena(false); // 전환이 이동 시각 전에 끝나도 전장은 옮긴다
            }

            if (bServerLeapPending) ServerFinishBossLeap();
            if (bServerRunsSent) ServerSnapStrayRunners();
            bServerRunsSent = false;
            ServerStagePhase = null;
            ClearIntroSkipVotes();
        }

        private void ServerResetPhaseStage()
        {
            if (bServerLeaping)
            {
                bServerLeaping = false;
                if (Controller != null) Controller.enabled = bLeapControllerWasOn;
                if (AnimatorDriver != null && ServerStagePhase != null) AnimatorDriver.SetOptionalBool(ServerStagePhase.BossLeapAnimatorBool, false);
            }

            bServerLeapPending = false;
            bServerRunsSent = false;
            ServerStagePhase = null;
            bServerStageRelocated = false;
            ServerStageRelocateAt = -1f;
        }

        private void ServerRelocateToPhaseArena(bool bChoreographed)
        {
            bServerStageRelocated = true;
            Brain.SetArenaStage(Brain.Boss.Phase);
            BossArena Target = Brain.BossArena;
            if (Target == null)
            {
                return;
            }

            FBossPhaseConfig Phase = ServerStagePhase;
            Transform BossEntry = Target.BossEntry;
            bool bLeap = bChoreographed && BossPhaseStageRules.UsesBossLeap(Phase, bServerStageRetry) && Target.BossLeapStart != null && BossEntry != null;
            if (bLeap)
            {
                Transform LeapStart = Target.BossLeapStart;
                ServerTeleportBoss(LeapStart.position, LeapStart.rotation);
                ServerLeapTo = BossEntry;
                bServerLeapPending = true;
            }
            else if (BossEntry != null)
            {
                ServerTeleportBoss(BossEntry.position, BossEntry.rotation);
            }
            else
            {
                Debug.LogError($"[NetworkEnemy] {name}: 페이즈 전장 {Target.name}에 보스 도착 지점이 없어 보스를 옮기지 않았습니다.", Target);
            }

            bool bRun = bChoreographed && BossPhaseStageRules.UsesRunOut(Phase, bServerStageRetry);
            float RunSeconds = Phase != null ? Phase.TransitionDuration - Phase.RelocateSeconds : 0f;
            int Slot = 0;
            foreach (KeyValuePair<ulong, NetworkClient> Pair in NetworkManager.ConnectedClients)
            {
                NetworkObject PlayerObject = Pair.Value.PlayerObject;
                if (PlayerObject == null || !PlayerObject.TryGetComponent(out NetworkPlayer Player))
                {
                    continue;
                }

                Transform RunStart = bRun ? Target.GetPlayerRunStart(Slot) : null;
                Transform Entry = Target.GetPlayerEntry(Slot++);
                if (Entry == null)
                {
                    Debug.LogError($"[NetworkEnemy] {name}: 페이즈 전장 {Target.name}에 플레이어 도착 지점이 없어 플레이어를 옮기지 않았습니다.", Target);
                    break;
                }

                if (RunStart != null)
                {
                    Player.ServerTeleportAndRun(RunStart.position, Entry.position, Entry.rotation, RunSeconds, Phase.PlayerRunArriveRadius, Phase.PlayerRunTurnDegreesPerSecond);
                    bServerRunsSent = true;
                }
                else
                {
                    Player.ServerTeleportKeepState(Entry.position, Entry.rotation);
                }
            }

            ApplyArenaLock(State);
        }

        private void ServerTeleportBoss(Vector3 Position, Quaternion Rotation)
        {
            bool bControllerWasOn = Controller != null && Controller.enabled;
            if (Controller != null) Controller.enabled = false;
            if (TryGetComponent(out NetworkTransform BossNetTransform))
            {
                BossNetTransform.Teleport(Position, Rotation, transform.localScale);
            }
            else
            {
                transform.SetPositionAndRotation(Position, Rotation);
            }

            if (Controller != null) Controller.enabled = bControllerWasOn;
        }

        // 클라이언트는 페이즈 번호를 받지 않으므로 전환에 들어간 횟수로 센다 (재도전은 전투 전 대기로 돌아가 0부터)
        private void ClientTrackArenaStage(EEnemyState Previous, EEnemyState Current)
        {
            if (IsServer || Config == null || !Config.bUsesBossRules)
            {
                return;
            }

            if (Current == EEnemyState.PreFight)
            {
                ClientEnteredPhases = 0;
            }
            else if (Current == EEnemyState.PhaseChange && Previous != EEnemyState.PhaseChange)
            {
                ClientEnteredPhases++;
            }

            Brain.SetArenaStage(ClientEnteredPhases);
            Brain.SetPhaseCutStage(ClientEnteredPhases);
        }

        private void HookPhaseSkip(bool bHook)
        {
            if (bHook == bPhaseSkipHooked) return;
            bPhaseSkipHooked = bHook;
            if (bHook) GameplayInputLock.SkipPressed += OnPhaseSkipPressedLocally;
            else GameplayInputLock.SkipPressed -= OnPhaseSkipPressedLocally;
        }

        private void OnPhaseSkipPressedLocally()
        {
            if (IsSpawned && State == EEnemyState.PhaseChange)
            {
                RequestSkipPhaseRpc();
            }
        }

        [Rpc(SendTo.Server, RequireOwnership = false)]
        private void RequestSkipPhaseRpc(RpcParams Params = default)
        {
            ulong Sender = Params.Receive.SenderClientId;
            if (State == EEnemyState.PhaseChange && ServerStagePhase != null
                && BossPhaseStageRules.CanSkip(ServerStagePhase, Time.time - ServerStageBeganAt)
                && !IntroSkipVoters.Contains(Sender))
            {
                IntroSkipVoters.Add(Sender);
            }
        }
    }
}
