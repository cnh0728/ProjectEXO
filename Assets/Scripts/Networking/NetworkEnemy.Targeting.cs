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
        private readonly List<FBossTargetCandidate> BossCandidates = new List<FBossTargetCandidate>(2);
        private NetworkPlayer BossTarget;

        private Transform ServerSelectBossTarget()
        {
            if (BossRules.IsWaitingForEngage(Brain.Boss, Config.Boss))
            {
                BossTarget = null;
                return null;
            }

            bool bBusy = Playback.bIsPlaying || BossRules.IsActionInProgress(Brain.Boss);
            if (bBusy && Brain.Boss.bComboActive && !Brain.Boss.bComboBreakRequested && ShouldBreakBossCombo())
            {
                BossRules.RequestComboBreak(Brain.Boss);
            }

            if (bBusy && BossTarget != null)
            {
                return BossTarget.transform;
            }

            CollectAlivePlayers();
            Brain.BossAlivePlayerCount = PlayerCache.Count;
            BossCandidates.Clear();
            for (int I = 0; I < PlayerCache.Count; I++)
            {
                Vector3 PlayerPosition = PlayerCache[I].transform.position;
                Vector3 To = PlayerPosition - transform.position;
                bool bOnStage = Brain.BossArena != null && Brain.BossArena.ContainsStage(PlayerPosition);
                BossCandidates.Add(new FBossTargetCandidate(PlayerCache[I].OwnerClientId, new Vector2(To.x, To.z).magnitude, bOnStage));
            }

            BossTarget = null;
            if (BossRules.SelectTarget(Brain.Boss, Config.Boss, BossCandidates, out ulong TargetId))
            {
                for (int I = 0; I < PlayerCache.Count; I++)
                {
                    if (PlayerCache[I].OwnerClientId == TargetId)
                    {
                        BossTarget = PlayerCache[I];
                        break;
                    }
                }
            }

            return BossTarget != null ? BossTarget.transform : null;
        }

        // 연속 행동 중 타겟이 쓰러지거나 끊김, 다른 플레이어 한 명만 꽃자리 위 → 하던 행동만 마치고 연속 중단 (기획 5-3 N16 예외).
        private bool ShouldBreakBossCombo()
        {
            if (BossTarget == null || BossTarget.bIsDead)
            {
                return true;
            }

            if (Brain.BossArena == null)
            {
                return false;
            }

            CollectAlivePlayers();
            NetworkPlayer OnStage = null;
            int StageCount = 0;
            for (int I = 0; I < PlayerCache.Count; I++)
            {
                if (Brain.BossArena.ContainsStage(PlayerCache[I].transform.position))
                {
                    OnStage = PlayerCache[I];
                    StageCount++;
                }
            }

            return StageCount == 1 && OnStage != BossTarget;
        }

        private void CollectAlivePlayers()
        {
            PlayerCache.Clear();
            foreach (KeyValuePair<ulong, NetworkClient> Pair in NetworkManager.ConnectedClients)
            {
                NetworkObject PlayerObject = Pair.Value.PlayerObject;
                if (PlayerObject != null && PlayerObject.TryGetComponent(out NetworkPlayer Player) && !Player.bIsDead)
                {
                    PlayerCache.Add(Player);
                }
            }
        }

        private Transform FindNearestAlivePlayer()
        {
            CollectAlivePlayers();

            bool bPreferVisible = Config != null && Config.bUsesMobRules;
            Transform Best = null;
            Transform BestVisible = null;
            float BestSqr = float.MaxValue;
            float BestVisibleSqr = float.MaxValue;
            for (int I = 0; I < PlayerCache.Count; I++)
            {
                Transform Candidate = PlayerCache[I].transform;
                float Sqr = (Candidate.position - transform.position).sqrMagnitude;
                if (Sqr < BestSqr)
                {
                    BestSqr = Sqr;
                    Best = Candidate;
                }

                if (bPreferVisible && Sqr < BestVisibleSqr && Brain.CanSee(Candidate))
                {
                    BestVisibleSqr = Sqr;
                    BestVisible = Candidate;
                }
            }

            return BestVisible != null ? BestVisible : Best;
        }
    }
}
