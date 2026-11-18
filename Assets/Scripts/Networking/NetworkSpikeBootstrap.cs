using ProjectEXO.Gameplay;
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
        // [2026-11-08 변경] ESessionBackend는 Networking/ESessionBackend.cs로 이동 (GameFlowController와 공유)

        [SerializeField] private NetworkManager Manager;
        [SerializeField] private ESessionBackend Backend = ESessionBackend.Direct;

        // [2026-11-07 추가] 아트 씬을 Additive로 붙이는 레벨(DEV 씬)용 (DEC-049). 비어 있으면 기존 동작(LV_NetSpike) 그대로.
        // 있으면 ① 로드가 끝나기 전에는 Host/Join을 막고 ② 서버 시작 시 NGO 클라이언트 동기화를 Additive로 바꿔
        // 클라이언트가 이미 로컬로 연 아트·시스템 씬을 다시 로드하지 않고 재사용하게 한다.
        [SerializeField] private LevelSceneLoader LevelLoader;

        [Header("Direct 설정")]
        [SerializeField] private string DirectAddress = "127.0.0.1";
        [SerializeField] private ushort DirectPort = 7777;

        [Header("Multiplayer Play Mode 자동 접속 [개발용]")]
        // [2026-10-31 추가] MPPM 플레이어 태그로 자동 Host/Join (AI 2인 스모크·반복 테스트용). 태그가 없으면 기존 버튼 조작 그대로.
        [SerializeField] private string AutoHostTag = "AutoHost";
        [SerializeField] private string AutoJoinTag = "AutoJoin";
        [SerializeField] private float AutoJoinRetryInterval = 2f;
        [SerializeField] private int AutoJoinMaxAttempts = 20;

        // [2026-11-02 추가] 세션 중 패널 높이. 세션 전(300px)보다 내용이 적다. 좌상단은 CombatHud(DEC-021 ⑥)가 쓴다.
        private const float PanelWidth = 340f;
        private const float LobbyPanelHeight = 300f;
        private const float InSessionPanelHeight = 180f;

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

            if (DebugStartPoint != null) Checkpoint.SetDebugStartOverride(DebugStartPoint); // [2026-11-18 추가] 개발용 시작 지점

            Service = Backend == ESessionBackend.Direct
                ? new DirectSessionService(Manager, DirectAddress, DirectPort)
                : new UgsSessionService();

            // [2026-11-07 추가] UGS 경로는 패키지가 NetworkManager를 시작하므로 세션 서비스가 아니라 OnServerStarted에서 설정한다 (DEC-049)
            if (Manager != null && LevelLoader != null)
            {
                Manager.OnServerStarted += HandleServerStarted;
            }
        }

        /// <summary>[2026-11-07 추가] 레벨이 Additive 씬 구성이면 클라이언트 접속 동기화를 Additive로 (기본 Single은 클라이언트 씬을 모두 내리고 다시 연다).</summary>
        private void HandleServerStarted()
        {
            if (Manager != null && Manager.SceneManager != null && LevelLoader != null && LevelLoader.AdditiveSceneCount > 0)
            {
                Manager.SceneManager.SetClientSynchronizationMode(UnityEngine.SceneManagement.LoadSceneMode.Additive);
            }
        }

        /// <summary>[2026-11-07 추가] Additive 레벨 씬 로드가 끝났는가 (로더가 없으면 항상 true).</summary>
        // [2026-11-14 변경] DEC-065: 이 씬의 로더 하나가 아니라 모든 로더를 본다 — LV_DEV 로더가 부른 LV_Game 안의 로더(아트 씬)까지 끝나야 한다
        private bool bIsLevelReady => LevelSceneLoader.bAllReady;

        // [2026-11-14 추가] DEC-065: 게이트가 LV_Game에 하나만 있게 되면서(씬 값 = 2인 규칙) 개발 씬에서 혼자 테스트하려면 여기서 켠다.
        [Tooltip("개발 편의용. 켜면 씬의 NetworkSessionGate가 혼자서도 시작한다 (LV_DEV처럼 게이트를 다른 씬에서 불러오는 경우).")]
        [SerializeField] private bool bAllowSoloForDebug = false;
        private bool bSoloApplied;

        // [2026-11-18 추가] 개발 편의(개발자 지시 "플레이 시작 지점을 경회루 입구로"): 비우면 LV_Game의 0번 체크포인트에서 시작한다
        [Tooltip("개발 편의용. 지정하면 이 위치(오른쪽으로 슬롯 간격)에서 시작한다 — 시작 체크포인트(0번) 대신. 정식 흐름에는 영향 없음.")]
        [SerializeField] private Transform DebugStartPoint;

        /// <summary>게이트가 생기는 대로(불러온 씬이 로드된 뒤) 한 번 켠다. Host 전에 적용되므로 게이트가 스폰될 때 이미 반영돼 있다.</summary>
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

        /// <summary>[2026-11-07 추가] AutoHost 태그도 레벨 로드가 끝난 뒤에 Host한다 (바닥 콜라이더 없이 스폰되는 것 방지).</summary>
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
                    bAutoHostPending = true; // [2026-11-07 변경] 즉시 RunCreate → 레벨 로드 후 TickAutoHost에서 (DEC-049)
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

            // [2026-11-07 변경] 레벨 로드 전에는 Join하지 않는다 (DEC-049)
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
                Manager.OnServerStarted -= HandleServerStarted; // [2026-11-07 추가]
            }

            Service?.Dispose();
            Service = null;
            if (DebugStartPoint != null) Checkpoint.SetDebugStartOverride(null); // [2026-11-18 추가]
        }

        private void Update()
        {
            TickSoloGate(); // [2026-11-14 추가] DEC-065 — Host보다 먼저
            TickAutoHost(); // [2026-11-07 추가]
            TickAutoJoin();

            // [2026-11-04 추가] 인벤토리가 열려 있거나 이 프레임에 Esc로 막 닫혔으면 커서 정책을 건드리지 않는다.
            // Esc는 인벤토리 닫기가 우선이고, 닫으면 LocalUiFocus가 열기 전 커서 상태로 복귀시킨다 (DESIGN-GAMEPLAY-INV-001 §9).
            if (LocalUiFocus.bInventoryOpen || LocalUiFocus.bInventoryClosedThisFrame)
            {
                return;
            }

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
                // [2026-11-02 변경] 패널 위치가 세션 중 좌하단으로 바뀌므로 같은 Rect(GUI 좌표계, 여백 10px)로 판정한다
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

        /// <summary>[2026-11-02 추가] 세션 전에는 좌상단, 세션 중에는 좌하단 (좌상단 전투 HUD와 겹치지 않게, DEC-021 ⑥).</summary>
        private Rect GetPanelRect()
        {
            bool bInSession = Service != null && Service.bIsInSession;
            float Height = bInSession ? InSessionPanelHeight : LobbyPanelHeight;
            float Y = bInSession ? Screen.height - Height - 10f : 10f;
            return new Rect(10f, Y, PanelWidth, Height);
        }

        private void OnGUI()
        {
            // [2026-11-18 변경] DEC-073: 컷씬 화면 동안 숨긴다 (IMGUI는 레터박스 위에 그려진다)
            if (Service == null || ProjectEXO.Gameplay.CinematicScreen.bActive)
            {
                return;
            }

            // [2026-11-02 변경] 고정 Rect(10,10,340,300) → 세션 상태에 따른 위치
            GUILayout.BeginArea(GetPanelRect(), GUI.skin.box);
            GUILayout.Label($"ProjectEXO Net Spike  |  Backend: {Backend}");
            GUILayout.Label($"State: {Service.State}");

            if (Service.State == ESessionState.Failed && !string.IsNullOrEmpty(Service.LastError))
            {
                GUILayout.Label($"Error: {Service.LastError}");
            }

            // [2026-11-07 변경] 레벨(Additive 아트 씬) 로드 전에는 Host/Join 버튼을 막는다 (DEC-049)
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
