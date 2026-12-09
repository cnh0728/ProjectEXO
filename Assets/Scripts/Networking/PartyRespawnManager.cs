using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    // 사망·동료 부활·전멸·체크포인트 (UI 명세서 12·13장, DEC-161·DEC-176). 쓰러진 사람은 동료가 근처에 머물면 그 자리에서, 아니면 다음 구역 체크포인트가 열릴 때 복귀한다. 둘 다 쓰러지면 둘이 부활하기를 눌러 재도전한다.
    public sealed class PartyRespawnManager : NetworkBehaviour
    {
        public static PartyRespawnManager Instance { get; private set; }

        [SerializeField] private RespawnRuleData Rules;

        public readonly NetworkVariable<int> ActiveCheckpointIndex = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<double> WipeShowAtServerTime = new NetworkVariable<double>(-1.0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<byte> WipeReadyMask = new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<double> RestartAtServerTime = new NetworkVariable<double>(-1.0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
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

        private double ServerNow => NetworkManager.ServerTime.Time;
        public bool bWipeDeclared => WipeShowAtServerTime.Value >= 0.0;
        public bool bWipeShown => bWipeDeclared && IsSpawned && ServerNow >= WipeShowAtServerTime.Value;
        public bool bRestarting => RestartAtServerTime.Value >= 0.0;

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                ActiveCheckpointIndex.Value = 0;
                ServerClearWipe();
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

            if (bRestarting)
            {
                if (ServerNow >= RestartAtServerTime.Value) ServerRespawnPartyAtCheckpoint();
                return;
            }

            int Alive = 0;
            for (int I = 0; I < Players.Count; I++)
            {
                if (!Players[I].bIsDead) Alive++;
            }

            NetworkSessionGate Gate = NetworkSessionGate.Instance;
            bool bWiped = Gate != null && Gate.bIsStarted && PartyDeathRules.IsPartyWiped(Alive, Players.Count);
            if (bWiped && !bWipeDeclared)
            {
                // 두 번째 사람의 쓰러지는 동작이 끝난 뒤 두 화면에 같은 서버 시각으로 띄운다 (13-1).
                WipeReadyMask.Value = 0;
                WipeShowAtServerTime.Value = ServerNow + Mathf.Max(0f, Config.FallSeconds);
            }
            else if (!bWiped && bWipeDeclared)
            {
                // 체크포인트 복귀가 전멸 화면보다 먼저 일어나면 복귀가 이긴다 (14-7).
                ServerClearWipe();
            }

            bool bPlaying = Gate != null && Gate.bIsStarted && !bWipeDeclared;
            ServerTickRevive(bPlaying ? Time.deltaTime : 0f, bPlaying);
            if (bPlaying) ServerTickCheckpointEntry();
        }

        private void ServerTickRevive(float DeltaSeconds, bool bCanRevive)
        {
            FReviveRuleConfig Cfg = Config;
            for (int I = 0; I < Players.Count; I++)
            {
                NetworkPlayer Downed = Players[I];
                if (!Downed.bIsDead || !bCanRevive)
                {
                    if (Downed.ServerReviveProgress != 0f) Downed.ServerSetReviveProgress(0f);
                    continue;
                }

                bool bNear = false;
                Vector3 DownedPosition = Downed.transform.position;
                for (int J = 0; J < Players.Count; J++)
                {
                    if (J != I && !Players[J].bIsDead && ReviveRules.IsInRange((Players[J].transform.position - DownedPosition).sqrMagnitude, Cfg.ReviveRadius))
                    {
                        bNear = true;
                        break;
                    }
                }

                float Progress = ReviveRules.TickProgress(Downed.ServerReviveProgress, bNear, DeltaSeconds, Cfg.ReviveSeconds);
                if (ReviveRules.IsComplete(Progress)) Downed.ServerReviveInPlace(Cfg.ReviveHealthRatio);
                else Downed.ServerSetReviveProgress(Progress);
            }
        }

        // 살아 있는 사람 한 명이 다음 구역 입구에 들어오면 그 체크포인트가 켜진다 (보스 처치로는 켜지 않는다, DEC-176).
        private void ServerTickCheckpointEntry()
        {
            for (int I = 0; I < Players.Count; I++)
            {
                if (Players[I].bIsDead) continue;
                int Entered = Checkpoint.FindEnteredAfter(Players[I].transform.position, ActiveCheckpointIndex.Value);
                if (Entered >= 0) ServerActivateCheckpoint(Entered);
            }
        }

        public void ServerMarkReady(NetworkPlayer Player)
        {
            if (!IsServer || Player == null || bRestarting || !PartyDeathRules.CanAcceptReady(ServerNow, WipeShowAtServerTime.Value))
            {
                return;
            }

            byte Mask = PartyDeathRules.MarkReady(WipeReadyMask.Value, Player.Slot);
            if (Mask != WipeReadyMask.Value) WipeReadyMask.Value = Mask;

            CollectPlayers();
            byte Required = 0;
            for (int I = 0; I < Players.Count; I++)
            {
                Required |= PartyDeathRules.SlotBit(Players[I].Slot);
            }

            if (PartyDeathRules.AreAllReady(Mask, Required))
            {
                RestartAtServerTime.Value = ServerNow + Mathf.Max(0f, Config.RestartFadeSeconds);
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
                ServerReturnDownedPlayers();
            }
        }

        // 12-5: 살아 있는 동료가 다음 체크포인트에 도착하면 쓰러진 사람이 그곳에서 최대 HP로 복귀한다. 물약은 채우지 않는다.
        private void ServerReturnDownedPlayers()
        {
            if (bRestarting) return;
            CollectPlayers();
            for (int I = 0; I < Players.Count; I++)
            {
                if (Players[I].bIsDead) Players[I].ServerRespawnAt(GetCheckpointSpawnPosition(Players[I]));
            }
        }

        // 이어하기로 들어온 플레이어를 저장된 체크포인트에 세운다 (CheckpointSaveService).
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

            ServerClearWipe();
        }

        private void ServerClearWipe()
        {
            WipeShowAtServerTime.Value = -1.0;
            WipeReadyMask.Value = 0;
            RestartAtServerTime.Value = -1.0;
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
