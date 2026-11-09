using System;
using ProjectEXO.Combat.Core;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking.Flow
{
    /// <summary>
    /// [2026-11-08 추가] 게임 종료(엔딩) 조건의 단일 출처. 레벨 씬에 하나 두는 NetworkObject (DEC-057).
    /// 호스트만 판정한다: ① <see cref="FinalBoss"/>가 지정되어 있고 Dead 상태가 되면, ② 이 오브젝트의 트리거 콜라이더(선택)에 플레이어가 들어오면.
    /// 결과는 NetworkVariable로 모든 피어에 퍼지고, 각 피어의 GameFlowController가 <see cref="Ended"/>를 받아 엔딩 화면을 띄운다.
    /// 다른 종료 조건(퀘스트·컷신 끝)은 호스트 코드에서 <see cref="ServerEnd"/>를 부르면 된다.
    /// </summary>
    public sealed class LevelEndTrigger : NetworkBehaviour
    {
        [Tooltip("이 적이 죽으면 게임이 끝난다. 비워 두면 트리거 콜라이더만 쓴다.")]
        [SerializeField] private NetworkEnemy FinalBoss;

        private readonly NetworkVariable<bool> bEndedValue = new NetworkVariable<bool>(false);

        /// <summary>모든 피어에서 한 번 발생. 늦게 스폰된 피어는 OnNetworkSpawn에서 현재 값으로 발생한다.</summary>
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

        private void Update()
        {
            if (IsServer && IsSpawned && !bEndedValue.Value && FinalBoss != null && FinalBoss.IsSpawned && FinalBoss.State == EEnemyState.Dead)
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

        /// <summary>호스트 전용. 이미 끝났으면 무시.</summary>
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
