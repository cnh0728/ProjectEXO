using System;
using System.Collections.Generic;
using System.IO;
using ProjectEXO.Save;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public struct FSnapshotCopyMessage : INetworkSerializable
    {
        public int Slot;
        public string Json;

        public void NetworkSerialize<T>(BufferSerializer<T> Serializer) where T : IReaderWriter
        {
            Serializer.SerializeValue(ref Slot);
            Serializer.SerializeValue(ref Json);
        }
    }

    public sealed class CheckpointSaveService : NetworkBehaviour
    {
        public static CheckpointSaveService Instance { get; private set; }

        private static readonly Comparison<NetworkPlayer> ByClientId = (A, B) => A.OwnerClientId.CompareTo(B.OwnerClientId);

        [SerializeField] private int SlotIndex = 0;
        [Tooltip("호스트가 방을 만들 때 저장 파일을 읽어 체크포인트·인벤토리·오행을 되살린다 (정식 이어하기 UI 전 임시 스위치).")]
        [SerializeField] private bool bResumeFromSnapshot = false;
        [Tooltip("2명 게이트가 시작되면 체크포인트 0 스냅샷을 1회 저장한다 (새 게임 = 기존 파일 덮어씀).")]
        [SerializeField] private bool bSaveAtGameStart = true;
        [SerializeField] private bool bSaveOnCheckpoint = true;
        [SerializeField] private bool bSendCopyToGuests = true;
        [Tooltip("게임 시작 저장을 게이트 시작 뒤 이만큼 미룬다 (이어하기 적용 RPC가 게스트에 도착할 시간).")]
        [SerializeField] private float InitialSaveDelay = 1f;

        private readonly List<NetworkPlayer> PlayerBuffer = new List<NetworkPlayer>(2);
        private readonly HashSet<ulong> AppliedPlayers = new HashSet<ulong>();
        private bool bSweepDone;
        private PartyRespawnManager Party;
        private ISnapshotStore Store;
        private FCheckpointSnapshot Loaded;
        private bool bHasLoaded;
        private bool bCheckpointApplied;
        private bool bInventoryApplied;
        private bool bApplyingResume;
        private bool bInitialSaveDone;
        private float InitialSaveAtTime = -1f;

        public bool bHasLoadedSnapshot => bHasLoaded;
        public string LastSaveReason { get; private set; }
        public int LastSavedCheckpoint { get; private set; } = -1;
        public float LastSaveTime { get; private set; } = -1f;
        public string LastSavedJson { get; private set; }
        public string SavePath => Store is FileSnapshotStore FileStore ? FileStore.GetPath(SlotIndex) : null;
        public static string DefaultRootDirectory => Path.Combine(Application.persistentDataPath, "Saves");

        public string StatusLine
        {
            get
            {
                string Line = LastSaveTime >= 0f
                    ? $"저장: {LastSaveReason} (체크포인트 {LastSavedCheckpoint}, {Time.time - LastSaveTime:0}s 전)"
                    : "저장: 없음";
                if (IsServer && bResumeFromSnapshot)
                {
                    Line += bHasLoaded ? "  · 이어하기 적용됨" : "  · 이어하기 ON (파일 없음)";
                }

                return Line;
            }
        }

        private void Awake()
        {
            Party = GetComponent<PartyRespawnManager>();
            Store ??= new FileSnapshotStore(DefaultRootDirectory);
        }

        public void SetStore(ISnapshotStore InStore)
        {
            if (!IsSpawned && InStore != null)
            {
                Store = InStore;
            }
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (!IsServer)
            {
                return;
            }

            bHasLoaded = false;
            bCheckpointApplied = false;
            bInventoryApplied = false;
            bSweepDone = false;
            AppliedPlayers.Clear();
            bInitialSaveDone = false;
            InitialSaveAtTime = -1f;
            if (Party != null)
            {
                Party.CheckpointActivated += OnCheckpointActivated;
            }

            if (bResumeFromSnapshot)
            {
                ServerLoadForResume();
            }
        }

        public override void OnNetworkDespawn()
        {
            if (Party != null)
            {
                Party.CheckpointActivated -= OnCheckpointActivated;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (!IsSpawned || !IsServer)
            {
                return;
            }

            EnsureCheckpointApplied();
            EnsureInventoryApplied();
            if (bHasLoaded && !bSweepDone)
            {
                bSweepDone = true;
                ServerApplyToAlreadySpawnedPlayers();
            }

            if (bInitialSaveDone || !bSaveAtGameStart)
            {
                return;
            }

            NetworkSessionGate Gate = NetworkSessionGate.Instance;
            if (Gate == null || !Gate.bIsStarted)
            {
                return;
            }

            if (InitialSaveAtTime < 0f)
            {
                InitialSaveAtTime = Time.time + InitialSaveDelay;
                return;
            }

            if (Time.time >= InitialSaveAtTime)
            {
                bInitialSaveDone = true;
                ServerSaveSnapshot("게임 시작");
            }
        }

        private void OnCheckpointActivated(int Index)
        {
            if (bSaveOnCheckpoint && !bApplyingResume)
            {
                ServerSaveSnapshot($"체크포인트 {Index}");
            }
        }

        private void ServerLoadForResume()
        {
            if (!Store.TryLoad(SlotIndex, out string Json))
            {
                Debug.Log($"[CheckpointSaveService] 이어하기: 저장 파일이 없어 새로 시작 ({SavePath})", this);
                return;
            }

            if (!SnapshotSerializer.TryFromJson(Json, out Loaded, out ESnapshotLoadError Error))
            {
                Debug.LogWarning($"[CheckpointSaveService] 이어하기: 저장 파일을 읽지 못해 새로 시작 ({Error}, {SavePath})", this);
                return;
            }

            bHasLoaded = true;
            DateTime SavedAt = new DateTime(Loaded.SavedAtUtcTicks, DateTimeKind.Utc).ToLocalTime();
            Debug.Log($"[CheckpointSaveService] 이어하기: 체크포인트 {Loaded.CheckpointIndex}, 플레이어 {Loaded.PlayerCount}명, 저장 {SavedAt:yyyy-MM-dd HH:mm}", this);
        }

        private void EnsureCheckpointApplied()
        {
            if (bCheckpointApplied || !bHasLoaded || Party == null || !Party.IsSpawned)
            {
                return;
            }

            bCheckpointApplied = true;
            bApplyingResume = true;
            Party.ServerActivateCheckpoint(Loaded.CheckpointIndex);
            bApplyingResume = false;
        }

        private void EnsureInventoryApplied()
        {
            if (bInventoryApplied || !bHasLoaded)
            {
                return;
            }

            PartyInventory Inventory = PartyInventory.Instance;
            if (Inventory == null || !Inventory.IsSpawned)
            {
                return;
            }

            bInventoryApplied = true;
            Inventory.ServerApplySnapshot(Loaded.Party);
        }

        public void ServerApplyToPlayer(NetworkPlayer Player)
        {
            if (!IsServer || Player == null || !bHasLoaded)
            {
                return;
            }

            EnsureCheckpointApplied();
            EnsureInventoryApplied();
            if (!AppliedPlayers.Add(Player.NetworkObjectId))
            {
                return;
            }

            int Slot = Player.OwnerClientId == NetworkManager.ServerClientId ? 0 : 1;
            if (Loaded.TryGetPlayer(Slot, out FPlayerSnapshot Snapshot))
            {
                Player.ServerApplySnapshot(Snapshot, Loaded.Party);
            }
        }

        private void ServerApplyToAlreadySpawnedPlayers()
        {
            foreach (KeyValuePair<ulong, NetworkClient> Pair in NetworkManager.ConnectedClients)
            {
                NetworkObject PlayerObject = Pair.Value.PlayerObject;
                if (PlayerObject == null || !PlayerObject.IsSpawned || AppliedPlayers.Contains(PlayerObject.NetworkObjectId)
                    || !PlayerObject.TryGetComponent(out NetworkPlayer Player))
                {
                    continue;
                }

                ServerApplyToPlayer(Player);
                Party.ServerRespawnPlayerAtCheckpoint(Player);
            }
        }

        public bool ServerSaveSnapshot(string Reason)
        {
            if (!IsServer || !IsSpawned || Party == null)
            {
                return false;
            }

            FCheckpointSnapshot Snapshot = ServerCollect();
            string Json = SnapshotSerializer.ToJson(Snapshot);
            if (!Store.TrySave(SlotIndex, Json))
            {
                Debug.LogError($"[CheckpointSaveService] 저장 실패 ({Reason}) → {SavePath}", this);
                return false;
            }

            LastSaveReason = Reason;
            LastSavedCheckpoint = Snapshot.CheckpointIndex;
            LastSaveTime = Time.time;
            LastSavedJson = Json;

            if (bSendCopyToGuests && NetworkManager.ConnectedClientsIds.Count > 1)
            {
                ReceiveSnapshotCopyRpc(new FSnapshotCopyMessage { Slot = SlotIndex, Json = Json });
            }

            Debug.Log($"[CheckpointSaveService] 저장({Reason}): 체크포인트 {Snapshot.CheckpointIndex}, 플레이어 {Snapshot.PlayerCount}명, {Json.Length}자 → {SavePath}", this);
            return true;
        }

        private FCheckpointSnapshot ServerCollect()
        {
            PlayerBuffer.Clear();
            foreach (KeyValuePair<ulong, NetworkClient> Pair in NetworkManager.ConnectedClients)
            {
                NetworkObject PlayerObject = Pair.Value.PlayerObject;
                if (PlayerObject != null && PlayerObject.TryGetComponent(out NetworkPlayer Player))
                {
                    PlayerBuffer.Add(Player);
                }
            }

            PlayerBuffer.Sort(ByClientId);

            FPlayerSnapshot[] Players = new FPlayerSnapshot[PlayerBuffer.Count];
            for (int I = 0; I < PlayerBuffer.Count; I++)
            {
                NetworkPlayer P = PlayerBuffer[I];
                Players[I] = new FPlayerSnapshot
                {
                    Element = (int)P.Element,
                    SajuChart = unchecked((long)P.SajuChartValue.Value),
                    EquippedSlot = P.EquippedSlot.Value,
                    Accessories = P.CollectAccessories()
                };
            }

            PartyInventory Inventory = PartyInventory.Instance;
            return new FCheckpointSnapshot
            {
                Version = SnapshotSerializer.CurrentVersion,
                CheckpointIndex = Party.ActiveCheckpointIndex.Value,
                SavedAtUtcTicks = DateTime.UtcNow.Ticks,
                Party = Inventory != null && Inventory.IsSpawned ? Inventory.ServerCollectSnapshot() : default,
                Players = Players
            };
        }

        [Rpc(SendTo.NotServer)]
        private void ReceiveSnapshotCopyRpc(FSnapshotCopyMessage Msg)
        {
            bool bOk = Store.TrySave(Msg.Slot, Msg.Json);
            LastSaveReason = bOk ? "호스트 사본" : "사본 저장 실패";
            LastSaveTime = Time.time;
            LastSavedJson = Msg.Json;
            if (SnapshotSerializer.TryFromJson(Msg.Json, out FCheckpointSnapshot Copy, out _))
            {
                LastSavedCheckpoint = Copy.CheckpointIndex;
            }

            if (bOk)
            {
                Debug.Log($"[CheckpointSaveService] 호스트 스냅샷 사본 저장 → {SavePath}", this);
            }
            else
            {
                Debug.LogError($"[CheckpointSaveService] 호스트 스냅샷 사본 저장 실패 → {SavePath}", this);
            }
        }
    }
}
