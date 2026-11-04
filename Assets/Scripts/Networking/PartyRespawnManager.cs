using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    /// <summary>
    /// [2026-11-01 추가] 사망·부활·체크포인트의 호스트 소유 상태 (DEC-018). 씬에 하나 두는 NetworkObject.
    /// - 동료 부활: 사망한 플레이어마다, 살아 있는 플레이어가 반경 안에 있는 동안 <see cref="ReviveRules"/>로 게이지를 올리고 가득 차면 그 자리에서 부활(체력 비율, 물약 리필).
    /// - 전멸: 접속 플레이어 전원 사망이면 대기 시간 뒤 활성 체크포인트에서 전원 재시작(체력 전부, 물약 리필, 적 리셋).
    /// - 체크포인트: 중간보스(<see cref="NetworkEnemy"/>의 CheckpointIndexOnDeath)가 죽으면 호스트가 활성 인덱스를 올린다. 위치는 씬의 <see cref="Checkpoint"/>.
    /// 클라이언트는 NetworkVariable(활성 체크포인트, 전멸 재시작 시각)과 각 플레이어의 ReviveProgress를 읽어 HUD만 그린다.
    /// </summary>
    public sealed class PartyRespawnManager : NetworkBehaviour
    {
        public static PartyRespawnManager Instance { get; private set; }

        [SerializeField] private RespawnRuleData Rules;

        public readonly NetworkVariable<int> ActiveCheckpointIndex = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>전멸 재시작 예정 시각 (서버 시간, 초). 없으면 -1.</summary>
        public readonly NetworkVariable<double> WipeRespawnAtServerTime = new NetworkVariable<double>(-1.0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>[2026-11-01 추가] 호스트에서 활성 체크포인트가 올라갔을 때 (새 인덱스). 스냅샷 저장이 듣는다 (Phase F, DEC-019).</summary>
        public event Action<int> CheckpointActivated;

        private static readonly FReviveRuleConfig FallbackConfig = new FReviveRuleConfig();
        private readonly List<NetworkPlayer> Players = new List<NetworkPlayer>(2);
        private bool bWarnedMissingData;

        public FReviveRuleConfig Config
        {
            get
            {
                if (Rules != null) return Rules.Config;
                if (!bWarnedMissingData)
                {
                    bWarnedMissingData = true;
                    Debug.LogError("[PartyRespawnManager] RespawnRuleData(DA_RespawnRules)가 비어 있어 코드 기본값으로 동작합니다.", this);
                }

                return FallbackConfig;
            }
        }

        public bool bIsWipeCountdownRunning => WipeRespawnAtServerTime.Value >= 0.0;
        /// <summary>HUD용: 전멸 재시작까지 남은 초 (카운트다운 중이 아니면 0).</summary>
        public float WipeCountdownRemaining => bIsWipeCountdownRunning ? Mathf.Max(0f, (float)(WipeRespawnAtServerTime.Value - NetworkManager.ServerTime.Time)) : 0f;

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                ActiveCheckpointIndex.Value = 0;
                WipeRespawnAtServerTime.Value = -1.0;
            }
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!IsSpawned || !IsServer)
            {
                return;
            }

            CollectPlayers();
            if (Players.Count == 0)
            {
                return;
            }

            FReviveRuleConfig Cfg = Config;
            int Alive = 0;
            for (int I = 0; I < Players.Count; I++)
            {
                if (!Players[I].bIsDead) Alive++;
            }

            // 1) 동료 부활 게이지 (사망자마다 생존자 거리 확인)
            for (int I = 0; I < Players.Count; I++)
            {
                NetworkPlayer Dead = Players[I];
                if (!Dead.bIsDead) continue;

                bool bInRange = false;
                for (int J = 0; J < Players.Count && !bInRange; J++)
                {
                    NetworkPlayer Other = Players[J];
                    if (Other == Dead || Other.bIsDead) continue;
                    bInRange = ReviveRules.IsInReviveRange((Other.transform.position - Dead.transform.position).sqrMagnitude, Cfg);
                }

                float Next = ReviveRules.TickProgress(Dead.ReviveProgress.Value, bInRange, Time.deltaTime, Cfg);
                if (!Mathf.Approximately(Next, Dead.ReviveProgress.Value))
                {
                    Dead.ReviveProgress.Value = Next;
                }

                if (ReviveRules.IsComplete(Next, Cfg))
                {
                    // [2026-11-04 변경] 물약 리필은 공유 인벤토리에 한 번만 (플레이어별 리필 폐기)
                    PartyInventory.Instance?.ServerRefillConsumables(Cfg);
                    Dead.ServerReviveInPlace(ReviveRules.ComputeRevivedHealth(Dead.CombatController.CombatConfig.MaxHealth, Cfg));
                }
            }

            // 2) 전멸 → 대기 → 체크포인트 재시작
            NetworkSessionGate Gate = NetworkSessionGate.Instance;
            bool bStarted = Gate != null && Gate.bIsStarted;
            if (bStarted && PartyRules.IsPartyWiped(Alive, Players.Count))
            {
                double Now = NetworkManager.ServerTime.Time;
                if (!bIsWipeCountdownRunning)
                {
                    WipeRespawnAtServerTime.Value = PartyRules.ComputeRespawnTime(Now, Cfg);
                }
                else if (Now >= WipeRespawnAtServerTime.Value)
                {
                    ServerRespawnPartyAtCheckpoint();
                }
            }
            else if (bIsWipeCountdownRunning)
            {
                WipeRespawnAtServerTime.Value = -1.0; // 누군가 살아났으면 취소
            }
        }

        /// <summary>중간보스 처치 등으로 체크포인트를 올린다. 뒤로는 가지 않는다.</summary>
        public void ServerActivateCheckpoint(int Index)
        {
            if (!IsServer || Index < 0) return;
            if (Checkpoint.Find(Index) == null)
            {
                Debug.LogWarning($"[PartyRespawnManager] 체크포인트 {Index}가 씬에 없습니다.", this);
                return;
            }

            if (Index > ActiveCheckpointIndex.Value)
            {
                ActiveCheckpointIndex.Value = Index;
                CheckpointActivated?.Invoke(Index); // [2026-11-01 추가] 스냅샷 저장 훅 (Phase F)
            }
        }

        /// <summary>플레이어 한 명을 활성 체크포인트에서 재시작시킨다 (체력 전부, 물약 리필).</summary>
        public void ServerRespawnPlayerAtCheckpoint(NetworkPlayer Player)
        {
            if (!IsServer || Player == null) return;
            PartyInventory.Instance?.ServerRefillConsumables(Config); // [2026-11-04 변경] 공유 리필 (최대로 "설정"이라 반복 호출에 안전)
            Player.ServerRespawnAt(GetCheckpointSpawnPosition(Player));
        }

        public Vector3 GetCheckpointSpawnPosition(NetworkPlayer Player)
        {
            int Slot = ResolveSlot(Player);
            if (Checkpoint.TryGetSpawnPosition(ActiveCheckpointIndex.Value, Slot, out Vector3 Position))
            {
                return Position;
            }

            return new Vector3(Slot * 2.5f, 0.05f, 0f); // 체크포인트가 없는 씬의 임시 규칙
        }

        private void ServerRespawnPartyAtCheckpoint()
        {
            FReviveRuleConfig Cfg = Config;
            PartyInventory.Instance?.ServerRefillConsumables(Cfg); // [2026-11-04 변경] 전원 재시작에도 공유 인벤토리는 한 번만 리필
            for (int I = 0; I < Players.Count; I++)
            {
                Players[I].ServerRespawnAt(GetCheckpointSpawnPosition(Players[I]));
            }

            if (Cfg.bResetEnemiesOnCheckpointRespawn)
            {
                NetworkEnemy[] Enemies = FindObjectsByType<NetworkEnemy>(FindObjectsSortMode.None);
                for (int I = 0; I < Enemies.Length; I++)
                {
                    Enemies[I].ServerResetForCheckpoint();
                }
            }

            WipeRespawnAtServerTime.Value = -1.0;
        }

        /// <summary>접속 순서(클라이언트 ID 오름차순)로 0, 1 슬롯을 준다.</summary>
        private int ResolveSlot(NetworkPlayer Player)
        {
            CollectPlayers();
            int Slot = 0;
            for (int I = 0; I < Players.Count; I++)
            {
                if (Players[I] == Player) return Slot;
                Slot++;
            }

            return 0;
        }

        private void CollectPlayers()
        {
            Players.Clear();
            foreach (KeyValuePair<ulong, NetworkClient> Pair in NetworkManager.ConnectedClients)
            {
                NetworkObject PlayerObject = Pair.Value.PlayerObject;
                if (PlayerObject != null && PlayerObject.TryGetComponent(out NetworkPlayer Player))
                {
                    Players.Add(Player);
                }
            }

            Players.Sort((A, B) => A.OwnerClientId.CompareTo(B.OwnerClientId));
        }
    }
}
