using ProjectEXO.Session;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectEXO.Networking
{
    /// <summary>
    /// 네트워크 스파이크용 부트스트랩 + 디버그 IMGUI. 세션 서비스를 고르고 Host/Join/Leave 버튼을 제공한다.
    /// 정식 UI(uGUI/UI Toolkit)가 생기면 이 클래스는 제거하거나 디버그 전용으로 남긴다.
    /// 커서: 우클릭으로 잠금(카메라 회전), Esc로 해제.
    /// </summary>
    public sealed class NetworkSpikeBootstrap : MonoBehaviour
    {
        public enum ESessionBackend : byte
        {
            /// <summary>UnityTransport 직접 연결. Multiplayer Play Mode / LAN 검증용.</summary>
            Direct = 0,
            /// <summary>Unity Multiplayer Services + Relay. 출시 경로. UGS 프로젝트 연결 필요.</summary>
            UnityGamingServices = 1
        }

        [SerializeField] private NetworkManager Manager;
        [SerializeField] private ESessionBackend Backend = ESessionBackend.Direct;

        [Header("Direct 설정")]
        [SerializeField] private string DirectAddress = "127.0.0.1";
        [SerializeField] private ushort DirectPort = 7777;

        [Header("Multiplayer Play Mode 자동 접속 [개발용]")]
        // [2026-10-31 추가] MPPM 플레이어 태그로 자동 Host/Join (AI 2인 스모크·반복 테스트용). 태그가 없으면 기존 버튼 조작 그대로.
        [SerializeField] private string AutoHostTag = "AutoHost";
        [SerializeField] private string AutoJoinTag = "AutoJoin";
        [SerializeField] private float AutoJoinRetryInterval = 2f;
        [SerializeField] private int AutoJoinMaxAttempts = 20;

        private ISessionService Service;
        private string JoinCodeInput = string.Empty;
        private bool bBusy;

        public ISessionService SessionService => Service;
        /// <summary>디버그 표시용: 이 인스턴스에 적용된 MPPM 태그.</summary>
        public string AutoRoleLabel { get; private set; } = string.Empty;

        private void Awake()
        {
            if (Manager == null)
            {
                Manager = NetworkManager.Singleton;
            }

            Service = Backend == ESessionBackend.Direct
                ? new DirectSessionService(Manager, DirectAddress, DirectPort)
                : new UgsSessionService();
        }

        private void Start()
        {
            // [2026-10-31 추가] MPPM 태그 읽기 (Unity.Multiplayer.PlayMode.CurrentPlayer, 빌드에서는 빈 배열)
            System.Collections.Generic.IReadOnlyList<string> Tags = Unity.Multiplayer.PlayMode.CurrentPlayer.ReadOnlyTags();
            if (Tags == null || Service == null)
            {
                return;
            }

            for (int I = 0; I < Tags.Count; I++)
            {
                if (Tags[I] == AutoHostTag)
                {
                    AutoRoleLabel = AutoHostTag;
                    RunCreate();
                    return;
                }

                if (Tags[I] == AutoJoinTag)
                {
                    AutoRoleLabel = AutoJoinTag;
                    bAutoJoinPending = true;
                    NextAutoJoinTime = Time.time + AutoJoinRetryInterval;
                    return;
                }
            }
        }

        private bool bAutoJoinPending;
        private float NextAutoJoinTime;
        private int AutoJoinAttempts;

        /// <summary>호스트가 아직 안 떠 있을 수 있으므로 세션에 들어갈 때까지 간격을 두고 Join을 재시도한다 (타임스탬프 비교, 코루틴 없음).</summary>
        private void TickAutoJoin()
        {
            if (!bAutoJoinPending || Service == null)
            {
                return;
            }

            if (Service.bIsInSession || AutoJoinAttempts >= AutoJoinMaxAttempts)
            {
                bAutoJoinPending = false;
                return;
            }

            if (!bBusy && Time.time >= NextAutoJoinTime)
            {
                AutoJoinAttempts++;
                NextAutoJoinTime = Time.time + AutoJoinRetryInterval;
                RunJoin();
            }
        }

        private void OnDestroy()
        {
            Service?.Dispose();
            Service = null;
        }

        private void Update()
        {
            TickAutoJoin();

            Keyboard CurrentKeyboard = Keyboard.current;
            if (CurrentKeyboard != null && CurrentKeyboard.escapeKey.wasPressedThisFrame)
            {
                SetCursorLocked(false);
            }

            // 좌·우클릭이 공격 입력이므로, 세션 중 커서가 풀려 있을 때 클릭하면 다시 잠근다 (패널 영역 밖).
            Mouse CurrentMouse = Mouse.current;
            if (CurrentMouse != null && Service != null && Service.bIsInSession && Cursor.lockState != CursorLockMode.Locked
                && (CurrentMouse.leftButton.wasPressedThisFrame || CurrentMouse.rightButton.wasPressedThisFrame))
            {
                Vector2 Pointer = CurrentMouse.position.ReadValue();
                bool bOverPanel = Pointer.x <= 350f && Screen.height - Pointer.y <= 310f;
                if (!bOverPanel)
                {
                    SetCursorLocked(true);
                }
            }
        }

        private static void SetCursorLocked(bool bLocked)
        {
            Cursor.lockState = bLocked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !bLocked;
        }

        private void OnGUI()
        {
            if (Service == null)
            {
                return;
            }

            GUILayout.BeginArea(new Rect(10f, 10f, 340f, 300f), GUI.skin.box);
            GUILayout.Label($"ProjectEXO Net Spike  |  Backend: {Backend}");
            GUILayout.Label($"State: {Service.State}");

            if (Service.State == ESessionState.Failed && !string.IsNullOrEmpty(Service.LastError))
            {
                GUILayout.Label($"Error: {Service.LastError}");
            }

            GUI.enabled = !bBusy;
            if (!Service.bIsInSession)
            {
                if (GUILayout.Button("Host (Create Session)"))
                {
                    RunCreate();
                }

                GUILayout.BeginHorizontal();
                GUILayout.Label("Code", GUILayout.Width(40f));
                JoinCodeInput = GUILayout.TextField(JoinCodeInput ?? string.Empty, 16);
                if (GUILayout.Button("Join", GUILayout.Width(60f)))
                {
                    RunJoin();
                }
                GUILayout.EndHorizontal();

                if (Backend == ESessionBackend.Direct)
                {
                    GUILayout.Label($"Direct: {DirectAddress}:{DirectPort} (code ignored)");
                }
            }
            else
            {
                GUILayout.Label($"Join code: {Service.JoinCode}");

                NetworkSessionGate Gate = NetworkSessionGate.Instance;
                if (Gate != null && Gate.IsSpawned)
                {
                    GUILayout.Label($"Players: {Gate.PlayerCount}/{Gate.RequiredPlayers}   Started: {Gate.bIsStarted}");
                }
                else
                {
                    GUILayout.Label("Players: (gate not spawned yet)");
                }

                if (Manager != null)
                {
                    GUILayout.Label($"Local client id: {Manager.LocalClientId}  Host: {Manager.IsHost}");
                }

                if (GUILayout.Button("Leave"))
                {
                    RunLeave();
                }
            }
            GUI.enabled = true;

            GUILayout.Label("클릭: 커서 잠금 / Esc: 해제");
            GUILayout.EndArea();
        }

        private async void RunCreate()
        {
            bBusy = true;
            try
            {
                FSessionResult Result = await Service.CreateAsync();
                if (!Result.bSuccess)
                {
                    Debug.LogWarning($"Create session failed: {Result.ErrorMessage}");
                }
            }
            finally
            {
                bBusy = false;
            }
        }

        private async void RunJoin()
        {
            bBusy = true;
            try
            {
                FSessionResult Result = await Service.JoinAsync(JoinCodeInput);
                if (!Result.bSuccess)
                {
                    Debug.LogWarning($"Join session failed: {Result.ErrorMessage}");
                }
            }
            finally
            {
                bBusy = false;
            }
        }

        private async void RunLeave()
        {
            bBusy = true;
            try
            {
                await Service.LeaveAsync();
                SetCursorLocked(false);
            }
            finally
            {
                bBusy = false;
            }
        }
    }
}
