using ProjectEXO.Gameplay;
using ProjectEXO.Session;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectEXO.Networking
{
    public sealed class NetworkSpikeBootstrap : MonoBehaviour
    {
        [SerializeField] private NetworkManager Manager;
        [SerializeField] private ESessionBackend Backend = ESessionBackend.Direct;

        [SerializeField] private LevelSceneLoader LevelLoader;

        [Header("Direct 설정")]
        [SerializeField] private string DirectAddress = "127.0.0.1";
        [SerializeField] private ushort DirectPort = 7777;

        [Header("Multiplayer Play Mode 자동 접속 [개발용]")]
        [SerializeField] private string AutoHostTag = "AutoHost";
        [SerializeField] private string AutoJoinTag = "AutoJoin";
        [SerializeField] private float AutoJoinRetryInterval = 2f;
        [SerializeField] private int AutoJoinMaxAttempts = 20;

        private const float PanelWidth = 340f;
        private const float LobbyPanelHeight = 300f;
        private const float InSessionPanelHeight = 180f;

        private ISessionService Service;
        private string JoinCodeInput = string.Empty;
        private bool bBusy;

        public ISessionService SessionService => Service;
        public string AutoRoleLabel { get; private set; } = string.Empty;

        private void Awake()
        {
            if (Manager == null)
            {
                Manager = NetworkManager.Singleton;
            }

            if (DebugStartPoint != null) Checkpoint.SetDebugStartOverride(DebugStartPoint);

            Service = Backend == ESessionBackend.Direct
                ? new DirectSessionService(Manager, DirectAddress, DirectPort)
                : new UgsSessionService();

            if (Manager != null && LevelLoader != null)
            {
                Manager.OnServerStarted += HandleServerStarted;
            }
        }

        private void HandleServerStarted()
        {
            if (Manager != null && Manager.SceneManager != null && LevelLoader != null && LevelLoader.AdditiveSceneCount > 0)
            {
                Manager.SceneManager.SetClientSynchronizationMode(UnityEngine.SceneManagement.LoadSceneMode.Additive);
            }
        }

        private bool bIsLevelReady => LevelSceneLoader.bAllReady;

        [Tooltip("개발 편의용. 켜면 씬의 NetworkSessionGate가 혼자서도 시작한다 (LV_DEV처럼 게이트를 다른 씬에서 불러오는 경우).")]
        [SerializeField] private bool bAllowSoloForDebug = false;
        private bool bSoloApplied;

        [Tooltip("개발 편의용. 지정하면 이 위치(오른쪽으로 슬롯 간격)에서 시작한다 — 시작 체크포인트(0번) 대신. 정식 흐름에는 영향 없음.")]
        [SerializeField] private Transform DebugStartPoint;

        private void TickSoloGate()
        {
            if (!bAllowSoloForDebug || bSoloApplied || NetworkSessionGate.Instance == null)
            {
                return;
            }

            bSoloApplied = true;
            NetworkSessionGate.Instance.SetAllowSoloForDebug(true);
        }

        private bool bAutoHostPending;

        private void TickAutoHost()
        {
            if (!bAutoHostPending || !bIsLevelReady || bBusy)
            {
                return;
            }

            bAutoHostPending = false;
            RunCreate();
        }

        private void Start()
        {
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
                    bAutoHostPending = true;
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

            if (!bBusy && bIsLevelReady && Time.time >= NextAutoJoinTime)
            {
                AutoJoinAttempts++;
                NextAutoJoinTime = Time.time + AutoJoinRetryInterval;
                RunJoin();
            }
        }

        private void OnDestroy()
        {
            if (Manager != null)
            {
                Manager.OnServerStarted -= HandleServerStarted;
            }

            Service?.Dispose();
            Service = null;
            if (DebugStartPoint != null) Checkpoint.SetDebugStartOverride(null);
        }

        private void Update()
        {
            TickSoloGate();
            TickAutoHost();
            TickAutoJoin();

            if (LocalUiFocus.bInventoryOpen || LocalUiFocus.bInventoryClosedThisFrame)
            {
                return;
            }

            if (GameplayInputLock.bLockedOrReleasedThisFrame)
            {
                if (Cursor.lockState != CursorLockMode.Locked) SetCursorLocked(true);
                return;
            }

            Keyboard CurrentKeyboard = Keyboard.current;
            if (CurrentKeyboard != null && CurrentKeyboard.escapeKey.wasPressedThisFrame)
            {
                SetCursorLocked(false);
            }

            Mouse CurrentMouse = Mouse.current;
            if (CurrentMouse != null && Service != null && Service.bIsInSession && Cursor.lockState != CursorLockMode.Locked
                && (CurrentMouse.leftButton.wasPressedThisFrame || CurrentMouse.rightButton.wasPressedThisFrame))
            {
                Vector2 Pointer = CurrentMouse.position.ReadValue();
                Rect Panel = GetPanelRect();
                Panel.xMin -= 10f; Panel.xMax += 10f; Panel.yMin -= 10f; Panel.yMax += 10f;
                bool bOverPanel = Panel.Contains(new Vector2(Pointer.x, Screen.height - Pointer.y));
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

        private Rect GetPanelRect()
        {
            bool bInSession = Service != null && Service.bIsInSession;
            float Height = bInSession ? InSessionPanelHeight : LobbyPanelHeight;
            float Y = bInSession ? Screen.height - Height - 10f : 10f;
            return new Rect(10f, Y, PanelWidth, Height);
        }

        private void OnGUI()
        {
            if (Service == null || ProjectEXO.Gameplay.CinematicScreen.bActive)
            {
                return;
            }

            GUILayout.BeginArea(GetPanelRect(), GUI.skin.box);
            GUILayout.Label($"ProjectEXO Net Spike  |  Backend: {Backend}");
            GUILayout.Label($"State: {Service.State}");

            if (Service.State == ESessionState.Failed && !string.IsNullOrEmpty(Service.LastError))
            {
                GUILayout.Label($"Error: {Service.LastError}");
            }

            if (!bIsLevelReady)
            {
                GUILayout.Label("Level loading...");
            }
            GUI.enabled = !bBusy && bIsLevelReady;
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
