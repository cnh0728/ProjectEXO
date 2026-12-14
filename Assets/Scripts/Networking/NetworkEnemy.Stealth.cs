using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Gameplay;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public sealed partial class NetworkEnemy
    {
        // 일반몹이 감지한 플레이어 (유인/은신 기획안 3-3). 숨은 동료가 더 가까워도 감지한 쪽만 노린다. 전투가 끝나면 비운다.
        private readonly List<NetworkPlayer> DetectedPlayers = new List<NetworkPlayer>(2);
        private static readonly List<NetworkEnemy> HearingBuffer = new List<NetworkEnemy>(8);

        private Transform ServerSelectMobTarget()
        {
            if (!Brain.Mob.bEngaged)
            {
                DetectedPlayers.Clear();
            }

            CollectAlivePlayers();
            NetworkPlayer Best = null;
            float BestSqr = float.MaxValue;
            for (int I = 0; I < PlayerCache.Count; I++)
            {
                NetworkPlayer Candidate = PlayerCache[I];
                bool bKnown = DetectedPlayers.Contains(Candidate);
                if (!bKnown && Brain.CanDetectPlayer(Candidate.transform, Candidate.bIsCrouching, Candidate.ServerPlanarSpeed))
                {
                    DetectedPlayers.Add(Candidate);
                    bKnown = true;
                }

                float Sqr = (Candidate.transform.position - transform.position).sqrMagnitude;
                if (bKnown && Sqr < BestSqr)
                {
                    BestSqr = Sqr;
                    Best = Candidate;
                }
            }

            Brain.bMobTargetDetected = Best != null;
            return Best != null ? Best.transform : null;
        }

        private void ServerMarkDetected(NetworkPlayer Attacker)
        {
            if (Attacker != null && !DetectedPlayers.Contains(Attacker))
            {
                DetectedPlayers.Add(Attacker);
            }
        }

        // 방울 소리 (기획안 3-1). 반응한 몹끼리는 소리 위치를 둘러싸고 Spacing만큼 떨어져 선다.
        public static void ServerHearBell(Transform Ringer, float Now)
        {
            Vector3 Position = Ringer.position;
            HearingBuffer.Clear();
            for (int I = 0; I < Registry.Count; I++)
            {
                NetworkEnemy Enemy = Registry[I];
                if (Enemy == null || !Enemy.IsServer || !Enemy.IsSpawned || Enemy.Config == null || !Enemy.Config.bUsesMobRules)
                {
                    continue;
                }

                if (Enemy.bTutorialActive)
                {
                    Enemy.ServerRememberTutorialBell(Ringer, Now);
                    continue;
                }

                EEnemyState MobState = Enemy.Brain.Mob.State;
                if (MobState != EEnemyState.Patrol && MobState != EEnemyState.Investigate)
                {
                    continue;
                }

                Vector3 To = Enemy.transform.position - Position;
                To.y = 0f;
                if (To.magnitude <= Enemy.Config.Mob.BellHearRange)
                {
                    HearingBuffer.Add(Enemy);
                }
            }

            if (HearingBuffer.Count == 0)
            {
                return;
            }

            Vector3 First = HearingBuffer[0].transform.position - Position;
            float StartAngle = Mathf.Atan2(First.z, First.x);
            for (int I = 0; I < HearingBuffer.Count; I++)
            {
                NetworkEnemy Enemy = HearingBuffer[I];
                StealthRules.ArrivalOffset(I, HearingBuffer.Count, Enemy.Config.Mob.InvestigateSpacing, StartAngle, out float X, out float Z);
                Enemy.Brain.HearSound(Position, new Vector3(X, 0f, Z), Now);
            }
        }
    }
}
