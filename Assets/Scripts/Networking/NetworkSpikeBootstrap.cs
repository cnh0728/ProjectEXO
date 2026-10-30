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

        private ISessionService Service;
        private string JoinCodeInput = string.Empty;
        private bool bBusy;

        public ISessionService SessionService => Service;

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

        private void OnDestroy()
        {
            Service?.Dispose();
            Service = null;
        }

        private void Update()
        {
            Keyboard CurrentKeyboard = Keyboard.current;
            if (CurrentKeyboard != null && CurrentKeyboard.escapeKey.wasPressedThisFrame)
            {
                SetCursorLocked(false);
            }

            Mouse CurrentMouse = Mouse.current;
            if (CurrentMouse != null && CurrentMouse.rightButton.wasPressedThisFrame && Service != null && Service.bIsInSession)
            {
                SetCursorLocked(true);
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

            GUILayout.Label("RMB: lock cursor / Esc: unlock");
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
