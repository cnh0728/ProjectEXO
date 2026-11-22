using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public sealed class PartyRespawnManager : NetworkBehaviour
    {
        public static PartyRespawnManager Instance { get; private set; }

        [SerializeField] private RespawnRuleData Rules;

        public readonly NetworkVariable<int> ActiveCheckpointIndex = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<double> WipeRespawnAtServerTime = new NetworkVariable<double>(-1.0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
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

            bool bRevivePaused = GameplayInputLock.bLocked;
            for (int I = 0; I < Players.Count; I++)
            {
                NetworkPlayer Dead = Players[I];
                if (!Dead.bIsDead || bRevivePaused) continue;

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
                    PartyInventory.Instance?.ServerRefillConsumables(Cfg);
                    Dead.ServerReviveInPlace(ReviveRules.ComputeRevivedHealth(Dead.CombatController.CombatConfig.MaxHealth, Cfg));
                }
            }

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
                WipeRespawnAtServerTime.Value = -1.0;
            }
        }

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
                CheckpointActivated?.Invoke(Index);
            }
        }

        public void ServerRespawnPlayerAtCheckpoint(NetworkPlayer Player)
        {
            if (!IsServer || Player == null) return;
            PartyInventory.Instance?.ServerRefillConsumables(Config);
            Player.ServerRespawnAt(GetCheckpointSpawnPosition(Player));
        }

        public Vector3 GetCheckpointSpawnPosition(NetworkPlayer Player)
        {
            int Slot = ResolveSlot(Player);
            if (Checkpoint.TryGetSpawnPosition(ActiveCheckpointIndex.Value, Slot, out Vector3 Position))
            {
                return Position;
            }

            return new Vector3(Slot * 2.5f, 0.05f, 0f);
        }

        private void ServerRespawnPartyAtCheckpoint()
        {
            FReviveRuleConfig Cfg = Config;
            PartyInventory.Instance?.ServerRefillConsumables(Cfg);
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
