using System;
using System.Collections.Generic;
using System.IO;
using ProjectEXO.Save;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    /// <summary>호스트 → 게스트: 방금 저장한 스냅샷 사본. 체크포인트마다 1회라 문자열 할당을 허용한다 (DEC-019 ③).</summary>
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

    /// <summary>
    /// [2026-11-01 추가] 체크포인트 스냅샷 저장·복원 (Phase F, DEC-019). <see cref="PartyRespawnManager"/>와 같은 오브젝트에 둔다.
    /// 저장: 게임 시작(2명 게이트 시작 + 지연) 1회와 체크포인트가 올라갈 때마다, 호스트가 NetworkVariable을 모아 버전 있는 JSON으로 파일에 쓰고 게스트에게 사본을 보낸다.
    /// 복원: <see cref="bResumeFromSnapshot"/>이면 호스트가 시작할 때 파일을 읽어 체크포인트를 올리고, 플레이어가 스폰될 때 슬롯별 값을 적용한다
    /// (<see cref="NetworkPlayer.ServerApplySnapshot"/>). 이어하기 진입 UI가 생기기 전까지 플래그는 인스펙터로 켠다.
    /// 상태 소유: 파일·불러온 스냅샷은 호스트만 다룬다. 게스트는 사본만 저장하고 HUD 표시만 한다.
    /// </summary>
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
        // [2026-11-01 추가] 이미 적용한 플레이어(NetworkObjectId). 스폰 경로와 첫 Update 일괄 적용이 겹치지 않게 한다.
        private readonly HashSet<ulong> AppliedPlayers = new HashSet<ulong>();
        private bool bSweepDone;
        private PartyRespawnManager Party;
        private ISnapshotStore Store;
        private FCheckpointSnapshot Loaded;
        private bool bHasLoaded;
        private bool bCheckpointApplied;
        private bool bInventoryApplied; // [2026-11-04 추가] 공유 인벤토리 스냅샷은 한 번만 적용
        private bool bApplyingResume;
        private bool bInitialSaveDone;
        private float InitialSaveAtTime = -1f;

        public bool bHasLoadedSnapshot => bHasLoaded;
        public string LastSaveReason { get; private set; }
        public int LastSavedCheckpoint { get; private set; } = -1;
        public float LastSaveTime { get; private set; } = -1f;
        /// <summary>디버그·스모크용: 마지막으로 쓴(또는 받은) JSON.</summary>
        public string LastSavedJson { get; private set; }
        public string SavePath => Store is FileSnapshotStore FileStore ? FileStore.GetPath(SlotIndex) : null;
        public static string DefaultRootDirectory => Path.Combine(Application.persistentDataPath, "Saves");

        /// <summary>임시 HUD 한 줄.</summary>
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

        /// <summary>테스트·디버그용 저장소 교체. 스폰 전에만.</summary>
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
            // 이어하기로 인덱스를 올리는 중에는 저장하지 않는다 (플레이어가 아직 없어 빈 스냅샷으로 덮어쓰게 됨)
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

        /// <summary>불러온 체크포인트를 매니저에 한 번만 적용한다. 컴포넌트 순서와 무관하게 첫 플레이어 스폰 또는 첫 Update에서.</summary>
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

        /// <summary>
        /// [2026-11-04 추가] 불러온 공유 인벤토리(엽전·무기 보유)를 한 번만 적용한다. 플레이어별 적용보다 먼저여야 한다:
        /// 장착 슬롯 복원 때 호스트가 보유 여부를 검증하므로 활이 이미 인벤토리에 있어야 되돌려지지 않는다.
        /// PartyInventory가 같은 오브젝트라 아직 스폰 전이면 다음 Update에 재시도한다.
        /// </summary>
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

        /// <summary><see cref="NetworkPlayer"/>가 호스트에서 스폰될 때 호출. 접속 순서 슬롯(호스트 0, 게스트 1)의 저장값을 적용한다.</summary>
        public void ServerApplyToPlayer(NetworkPlayer Player)
        {
            if (!IsServer || Player == null || !bHasLoaded)
            {
                return;
            }

            EnsureCheckpointApplied();
            EnsureInventoryApplied(); // [2026-11-04 추가] 공유 인벤토리 먼저 (장착 슬롯 검증이 보유 여부를 본다)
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

        /// <summary>
        /// [2026-11-01 추가] NGO는 호스트 플레이어를 씬 오브젝트보다 먼저 스폰한다
        /// (NetworkManager.HostServerInitialize: HandleConnectionApproval → ServerSpawnSceneObjectsOnStartSweep). 그래서 호스트 플레이어의
        /// OnNetworkSpawn 시점에는 이 서비스가 아직 없다. 첫 Update에서 이미 스폰된 플레이어에게 값을 적용하고 활성 체크포인트로 옮긴다
        /// (스폰 때는 체크포인트 0에 놓였음. 체력 전부·물약 리필은 게임 시작이라 무해). 1인 이어하기 스모크에서 발견(Checkpoint_Snapshot.md §6).
        /// </summary>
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

        /// <summary>지금 상태를 파일에 쓰고 게스트에게 사본을 보낸다. 디버그 버튼·스모크에서도 부른다.</summary>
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
                    // [2026-11-11 변경] 명식 8글자를 저장한다 (DEC-059). Element는 사람이 읽기 쉽게 일간 오행을 같이 적을 뿐이다.
                    Element = (int)P.Element,
                    SajuChart = unchecked((long)P.SajuChartValue.Value),
                    EquippedSlot = P.EquippedSlot.Value // [2026-11-04 변경] 재화·무기 보유는 공유 Party로 이동 (Version 2)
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

        /// <summary>게스트는 같은 JSON을 자기 저장 경로에 둔다. 호스트가 사라져도 같은 체크포인트에서 이어할 수 있게 (README §6).</summary>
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
