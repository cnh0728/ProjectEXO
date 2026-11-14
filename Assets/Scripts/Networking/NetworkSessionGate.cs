using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    /// <summary>
    /// "2명이 모였을 때만 시작" 규칙(DEC-001)의 단일 출처. 씬에 하나 배치하는 NetworkObject.
    /// 호스트가 NGO 연결 수를 세어 NetworkVariable로 알리고, 양쪽 플레이어는 bIsStarted를 읽어 이동 가능 여부를 정한다.
    /// 세션 서비스의 인원 수 대신 NGO 연결 수를 쓰는 이유: 세션 참가와 NGO 접속 완료 사이에 시차가 있고, 직접 연결 모드에는 세션 인원 개념이 없다.
    /// 접속자 이탈 시 다시 false가 되어 이동이 멈춘다. 이탈 정책(일시 정지/방 종료)은 미확정이며 이후 결정으로 바꾼다.
    /// </summary>
    public sealed class NetworkSessionGate : NetworkBehaviour
    {
        public static NetworkSessionGate Instance { get; private set; }

        [SerializeField, Min(1)] private int RequiredPlayerCount = 2;

        [Tooltip("개발 편의용. 켜면 혼자서도 시작한다. 출시 빌드에서는 꺼 둔다.")]
        [SerializeField] private bool bAllowSoloForDebug = false;

        private readonly NetworkVariable<int> ConnectedPlayerCount = new NetworkVariable<int>(0);
        private readonly NetworkVariable<bool> bIsStartedValue = new NetworkVariable<bool>(false);

        public int PlayerCount => ConnectedPlayerCount.Value;
        public int RequiredPlayers => RequiredPlayerCount;
        public bool bIsStarted => bIsStartedValue.Value;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning($"{nameof(NetworkSessionGate)}: duplicate instance on {name}; keeping the first.", this);
                return;
            }

            Instance = this;
        }

        public override void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            base.OnDestroy();
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer)
            {
                return;
            }

            NetworkManager.OnConnectionEvent += HandleConnectionEvent;
            Refresh();
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer && NetworkManager != null)
            {
                NetworkManager.OnConnectionEvent -= HandleConnectionEvent;
            }
        }

        /// <summary>
        /// [2026-11-14 추가] DEC-065: 개발 씬(LV_DEV)이 LV_Game의 게이트를 그대로 쓰면서 혼자 테스트할 수 있게 하는 통로.
        /// 게이트는 LV_Game에 하나만 있고 씬 값은 2인 규칙(끔)이다 — 개발용 부트스트랩이 런타임에만 켠다. 정식 흐름에서는 아무도 부르지 않는다.
        /// </summary>
        public void SetAllowSoloForDebug(bool bAllow)
        {
            bAllowSoloForDebug = bAllow;
            if (IsSpawned && IsServer)
            {
                Refresh();
            }
        }

        private void HandleConnectionEvent(NetworkManager InManager, ConnectionEventData Data)
        {
            if (Data.EventType == ConnectionEvent.ClientConnected || Data.EventType == ConnectionEvent.ClientDisconnected)
            {
                Refresh();
            }
        }

        private void Refresh()
        {
            int Count = NetworkManager.ConnectedClientsIds.Count;
            ConnectedPlayerCount.Value = Count;
            bool bStarted = Count >= RequiredPlayerCount || (bAllowSoloForDebug && Count >= 1);
            bIsStartedValue.Value = bStarted;
        }
    }
}
