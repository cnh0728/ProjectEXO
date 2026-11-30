using System;
using ProjectEXO.Combat.Core;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking.Flow
{
    // 게임 종료 조건의 단일 출처 (DEC-057). 호스트만 판정하고 결과는 NetworkVariable로 퍼진다.
    public sealed class LevelEndTrigger : NetworkBehaviour
    {
        [Tooltip("이 적이 죽으면 게임이 끝난다. 비워 두면 트리거 콜라이더만 쓴다.")]
        [SerializeField] private NetworkEnemy FinalBoss;

        private readonly NetworkVariable<bool> bEndedValue = new NetworkVariable<bool>(false);

        public static event Action Ended;

        public override void OnNetworkSpawn()
        {
            bEndedValue.OnValueChanged += HandleEndedChanged;
            if (bEndedValue.Value)
            {
                Ended?.Invoke();
            }
        }

        public override void OnNetworkDespawn()
        {
            bEndedValue.OnValueChanged -= HandleEndedChanged;
        }

        private float FinalBossDeadSince = -1f;

        private void Update()
        {
            if (!IsServer || !IsSpawned || bEndedValue.Value || FinalBoss == null || !FinalBoss.IsSpawned)
            {
                return;
            }

            if (FinalBoss.State != EEnemyState.Dead)
            {
                FinalBossDeadSince = -1f;
                return;
            }

            if (FinalBossDeadSince < 0f) FinalBossDeadSince = Time.time;
            // 사망 동작·흩어짐·왕이 고개 드는 연출을 본 뒤 엔딩으로 넘어간다
            float Delay = FinalBoss.Config != null ? FinalBoss.Config.Boss.EndingDelaySeconds : 0f;
            if (BossStageRules.IsEndingDue(FinalBossDeadSince, Time.time, Delay))
            {
                ServerEnd();
            }
        }

        private void OnTriggerEnter(Collider Other)
        {
            if (IsServer && IsSpawned && !bEndedValue.Value && Other.GetComponentInParent<NetworkPlayer>() != null)
            {
                ServerEnd();
            }
        }

        public void ServerEnd()
        {
            if (IsServer && !bEndedValue.Value)
            {
                bEndedValue.Value = true;
            }
        }

        private static void HandleEndedChanged(bool Previous, bool Current)
        {
            if (Current)
            {
                Ended?.Invoke();
            }
        }
    }
}
