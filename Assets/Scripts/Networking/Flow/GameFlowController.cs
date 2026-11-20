using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using ProjectEXO.Gameplay;
using ProjectEXO.Session;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ProjectEXO.Networking.Flow
{
    /// <summary>
    /// [2026-11-08 추가] 정식 게임 흐름 (DEC-057): 메인 화면 → 로비(호스트 방 생성·참가 코드 / 코드로 참가) → 호스트가 시작 → 로딩 → 게임 → 엔딩 → 메인 화면.
    /// LV_MainMenu 씬에 NetworkManager와 함께 놓이고 DontDestroyOnLoad로 살아남는다. 레벨 씬(LV_Game_*)에는 NetworkManager·부트스트랩·EventSystem이 없다.
    /// - 세션: 기존 <see cref="ISessionService"/>(UGS Relay / Direct) 그대로. "2명 모였는가"는 레벨의 NetworkSessionGate가 단일 출처이고,
    ///   로비 시작 버튼은 호스트의 NGO 접속 수 >= <see cref="MinPlayersToStart"/>일 때만 켠다.
    /// - 씬 전환: 호스트가 NetworkSceneManager.LoadScene(Single) → 모든 피어가 같이 레벨을 연다. 아트 씬은 레벨의 LevelSceneLoader가 각자 로컬로 붙인다 (DEC-049).
    /// - 플레이어 스폰: NetworkManager.PlayerPrefab 자동 스폰을 쓰지 않는다(로비에서 스폰되는 것 방지). 레벨 로드 완료(LoadEventCompleted) 후 호스트가 <see cref="PlayerPrefab"/>을 SpawnAsPlayerObject 한다.
    /// - 종료: <see cref="LevelEndTrigger.Ended"/>(모든 피어) → 엔딩 화면 → "메인으로" → 세션 나가기 → 메인 씬 로컬 로드. 연결 끊김도 같은 경로.
    /// - 로딩 화면: 씬 로드 시작(Load 이벤트)에 띄우고, 모든 피어 로드 완료 + 아트 씬 준비 + 최소 표시 시간 뒤에 내린다. 다른 시스템도 <see cref="ShowLoading"/>/<see cref="HideLoading"/>을 부를 수 있다.
    /// - 설정: 메인 화면의 "설정" 버튼이 여는 패널(소리 크기·전체 화면·해상도·[2026-11-11] 물결 수면 테셀레이션·[2026-11-17] 보이스챗 누르고 말하기). PlayerPrefs에 저장하고 바로 적용한다. 닉네임은 메인 화면에 둔다.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public sealed class GameFlowController : MonoBehaviour
    {
        public static GameFlowController Instance { get; private set; }
        /// <summary>[2026-11-17 추가] 보이스챗이 세션 상태·초대코드를 읽는다 (VoiceChatController).</summary>
        public ISessionService SessionService => Service;

        [SerializeField] private NetworkManager Manager;
        [SerializeField] private GameFlowView View;
        [Tooltip("레벨 로드 완료 후 호스트가 접속자마다 스폰할 플레이어 프리팹 (PF_Player). NetworkManager.PlayerPrefab은 비워 둔다.")]
        [SerializeField] private NetworkObject PlayerPrefab;
        [SerializeField] private LoadingTipsData LoadingTips;
        [SerializeField] private LevelSceneLoader.FLevelSceneEntry MainMenuScene;
        [SerializeField] private LevelSceneLoader.FLevelSceneEntry GameScene;

        [Header("세션")]
        [SerializeField] private ESessionBackend Backend = ESessionBackend.UnityGamingServices;
        [SerializeField] private string DirectAddress = "127.0.0.1";
        [SerializeField] private ushort DirectPort = 7777;
        [Tooltip("호스트가 시작 버튼을 누를 수 있는 최소 접속 수(호스트 포함). DEC-001은 2. 혼자 테스트하려면 1로 두고 레벨의 NetworkSessionGate.bAllowSoloForDebug도 켠다.")]
        [SerializeField, Min(1)] private int MinPlayersToStart = 2;

        [Header("로딩 화면")]
        [Tooltip("글귀를 읽을 수 있게 로딩 화면을 최소한 이만큼은 보여 준다(초).")]
        [SerializeField, Min(0f)] private float MinLoadingSeconds = 1.5f;

        private const string PrefNickname = "Settings.Nickname";
        private const string PrefVolume = "Settings.Volume";
        private const string PrefFullscreen = "Settings.Fullscreen";
        // [2026-11-08 추가] 해상도는 목록 번호가 아니라 가로·세로를 저장한다 (모니터가 바뀌어도 같은 해상도를 찾게)
        private const string PrefResolutionWidth = "Settings.ResolutionWidth";
        private const string PrefResolutionHeight = "Settings.ResolutionHeight";
        private const string PrefWaterTessellation = "Settings.WaterTessellation"; // [2026-11-11 추가] 기본 켬
        private const string PrefPushToTalk = "Settings.PushToTalk"; // [2026-11-17 추가] 보이스챗 누르고 말하기, 기본 끔(항상 켜짐)

        /// <summary>드롭다운 항목과 같은 순서의 해상도 (가로×세로 중복 제거, 주사율은 무시).</summary>
        private Resolution[] Resolutions = System.Array.Empty<Resolution>();

        private ISessionService Service;
        private EGameFlowState StateValue = EGameFlowState.MainMenu;
        private bool bBusy;
        private bool bReturning;
        private bool bLevelLoadCompleted;
        private float LoadingShownAt;
        private LevelSceneLoader LevelLoader;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // 메인 씬으로 되돌아오면 씬 안의 NetworkManager·GameFlow가 한 벌 더 생긴다. NGO는 두 번째 NetworkManager를 스스로 지우지 않으므로 여기서 둘 다 지운다.
                if (Manager != null && Manager != NetworkManager.Singleton)
                {
                    Manager.gameObject.SetActive(false);
                    Destroy(Manager.gameObject);
                }

                gameObject.SetActive(false); // Destroy는 프레임 끝에 실행되므로 그동안 UI·EventSystem이 두 벌 보이지 않게 먼저 끈다
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (Manager == null)
            {
                Manager = NetworkManager.Singleton;
            }

            Service = Backend == ESessionBackend.Direct
                ? new DirectSessionService(Manager, DirectAddress, DirectPort)
                : (ISessionService)new UgsSessionService();

            Manager.OnClientStarted += HandleClientStarted;
            Manager.OnClientStopped += HandleClientStopped;
            Manager.OnConnectionEvent += HandleConnectionEvent;
            LevelEndTrigger.Ended += HandleGameEnded;
            Service.StateChanged += HandleSessionStateChanged;

            BindView();
            LoadSettings();
        }

        private void Start()
        {
            EnterMainMenu(null);
        }

        private void OnDestroy()
        {
            if (Instance != this)
            {
                return;
            }

            Instance = null;
            if (Manager != null)
            {
                Manager.OnClientStarted -= HandleClientStarted;
                Manager.OnClientStopped -= HandleClientStopped;
                Manager.OnConnectionEvent -= HandleConnectionEvent;
            }

            LevelEndTrigger.Ended -= HandleGameEnded;
            if (Service != null)
            {
                Service.StateChanged -= HandleSessionStateChanged;
                Service.Dispose();
                Service = null;
            }
        }

        private void Update()
        {
            if (StateValue == EGameFlowState.Loading && bLevelLoadCompleted
                && (LevelLoader == null || LevelLoader.bIsReady)
                && Time.unscaledTime - LoadingShownAt >= MinLoadingSeconds)
            {
                HideLoading();
                SetState(EGameFlowState.InGame);
                SetCursorLocked(true);
            }

            if (StateValue == EGameFlowState.InGame)
            {
                TickCursor();
            }
        }

        // ---------- UI 바인딩 · 설정 ----------

        private void BindView()
        {
            // [2026-11-11 변경] 게임 시작 → 명식 입력·결과 창 → (확인) → 로비 (DEC-059). 창이 씬에 없으면 예전처럼 바로 로비.
            View.Play.onClick.AddListener(OnPlayClicked);
            if (View.Saju != null)
            {
                View.Saju.Confirmed += () => SetState(EGameFlowState.Lobby);
            }

            View.Quit.onClick.AddListener(() => Application.Quit());
            View.Host.onClick.AddListener(() => RunSession(() => Service.CreateAsync()));
            View.Join.onClick.AddListener(() => RunSession(() => Service.JoinAsync(View.JoinCode.text)));
            View.Start.onClick.AddListener(StartGame);
            View.Leave.onClick.AddListener(() => ReturnToMainMenu(null));
            View.Return.onClick.AddListener(() => ReturnToMainMenu(null));
            View.Settings.onClick.AddListener(() => View.SetSettingsOpen(true)); // [2026-11-08 추가] 설정 패널
            View.SettingsClose.onClick.AddListener(() => View.SetSettingsOpen(false));
            View.Nickname.onEndEdit.AddListener(_ => SaveSettings());
            View.Volume.onValueChanged.AddListener(_ => SaveSettings());
            View.Fullscreen.onValueChanged.AddListener(_ => SaveSettings());
            View.Resolution.onValueChanged.AddListener(_ => SaveSettings());
            View.WaterTessellation.onValueChanged.AddListener(_ => SaveSettings()); // [2026-11-11 추가]
            if (View.PushToTalk != null) View.PushToTalk.onValueChanged.AddListener(_ => SaveSettings()); // [2026-11-17 추가] 보이스챗
        }

        /// <summary>[2026-11-11 추가] 메인 화면에 있을 때만 명식 창을 연다 (확인 연출 중 다시 눌러도 겹쳐 열리지 않게).</summary>
        private void OnPlayClicked()
        {
            if (StateValue != EGameFlowState.MainMenu)
            {
                return;
            }

            if (View.Saju == null)
            {
                SetState(EGameFlowState.Lobby);
                return;
            }

            if (!View.Saju.bIsOpen)
            {
                View.Saju.Open();
            }
        }

        private void LoadSettings()
        {
            View.Nickname.SetTextWithoutNotify(PlayerPrefs.GetString(PrefNickname, string.Empty));
            View.Volume.SetValueWithoutNotify(PlayerPrefs.GetFloat(PrefVolume, 1f));
            View.Fullscreen.SetIsOnWithoutNotify(PlayerPrefs.GetInt(PrefFullscreen, Screen.fullScreen ? 1 : 0) == 1);
            BuildResolutionOptions(PlayerPrefs.GetInt(PrefResolutionWidth, Screen.width), PlayerPrefs.GetInt(PrefResolutionHeight, Screen.height));
            // [2026-11-11 추가] 테셀레이션을 못 쓰는 기기는 끈 채로 잠근다 (셰이더도 픽셀만 SubShader로 떨어진다)
            bool bTessSupported = SystemInfo.supportsTessellationShaders;
            View.WaterTessellation.SetIsOnWithoutNotify(bTessSupported && PlayerPrefs.GetInt(PrefWaterTessellation, 1) == 1);
            View.WaterTessellation.interactable = bTessSupported;
            if (View.PushToTalk != null) View.PushToTalk.SetIsOnWithoutNotify(PlayerPrefs.GetInt(PrefPushToTalk, 0) == 1); // [2026-11-17 추가]
            ApplySettings();
        }

        /// <summary>[2026-11-08 추가] 모니터가 지원하는 해상도를 가로×세로로 묶어 드롭다운에 넣고, 저장된(없으면 현재) 해상도를 고른다.</summary>
        private void BuildResolutionOptions(int SelectedWidth, int SelectedHeight)
        {
            var Unique = new List<Resolution>();
            var Labels = new List<string>();
            int Selected = -1;
            foreach (Resolution R in Screen.resolutions)
            {
                if (Unique.Exists(U => U.width == R.width && U.height == R.height))
                {
                    continue; // 주사율만 다른 항목
                }

                if (R.width == SelectedWidth && R.height == SelectedHeight)
                {
                    Selected = Unique.Count;
                }

                Unique.Add(R);
                Labels.Add($"{R.width} × {R.height}");
            }

            Resolutions = Unique.ToArray();
            View.Resolution.ClearOptions();
            View.Resolution.AddOptions(Labels);
            // 저장된 해상도가 목록에 없으면(모니터 변경) 가장 큰 것을 고른다. 목록이 비면(일부 에디터 환경) 드롭다운은 비어 있고 해상도는 바꾸지 않는다
            View.Resolution.SetValueWithoutNotify(Selected >= 0 ? Selected : Resolutions.Length - 1);
            View.Resolution.interactable = Resolutions.Length > 0;
        }

        private void SaveSettings()
        {
            PlayerPrefs.SetString(PrefNickname, View.Nickname.text);
            PlayerPrefs.SetFloat(PrefVolume, View.Volume.value);
            PlayerPrefs.SetInt(PrefFullscreen, View.Fullscreen.isOn ? 1 : 0);
            if (View.WaterTessellation.interactable) PlayerPrefs.SetInt(PrefWaterTessellation, View.WaterTessellation.isOn ? 1 : 0); // 미지원 기기의 강제 끔은 저장하지 않는다
            if (View.PushToTalk != null) PlayerPrefs.SetInt(PrefPushToTalk, View.PushToTalk.isOn ? 1 : 0); // [2026-11-17 추가]
            if (TryGetSelectedResolution(out Resolution Res))
            {
                PlayerPrefs.SetInt(PrefResolutionWidth, Res.width);
                PlayerPrefs.SetInt(PrefResolutionHeight, Res.height);
            }

            PlayerPrefs.Save();
            ApplySettings();
        }

        private void ApplySettings()
        {
            // 닉네임은 세션 참가 시 NetworkPlayer가 호스트에 보내고 PlayerIdentityRules가 검증·확정한다 (DEC-022 ③ 로비 확장 지점)
            LocalPlayerProfile.RequestedNickname = View.Nickname.text;
            AudioListener.volume = View.Volume.value;
            WaterRippleSystem.TessellationEnabled = View.WaterTessellation.isOn; // [2026-11-11 추가] 레벨의 물 영역이 켜질 때도 이 값을 읽는다
            VoiceChatController.bPushToTalk = View.PushToTalk != null && View.PushToTalk.isOn; // [2026-11-17 추가] 보이스챗 말하기 방식

            // [2026-11-08 변경] 해상도와 전체 화면은 한 호출로. 에디터 Game 뷰에서는 효과가 없다
            bool bFullscreen = View.Fullscreen.isOn;
            if (TryGetSelectedResolution(out Resolution Res))
            {
                if (Screen.width != Res.width || Screen.height != Res.height || Screen.fullScreen != bFullscreen)
                {
                    Screen.SetResolution(Res.width, Res.height, bFullscreen);
                }
            }
            else if (Screen.fullScreen != bFullscreen)
            {
                Screen.fullScreen = bFullscreen;
            }
        }

        private bool TryGetSelectedResolution(out Resolution Res)
        {
            int Index = View.Resolution.value;
            bool bValid = Index >= 0 && Index < Resolutions.Length;
            Res = bValid ? Resolutions[Index] : default;
            return bValid;
        }

        // ---------- 상태 · 로비 ----------

        private void SetState(EGameFlowState NewState)
        {
            StateValue = NewState;
            View.ShowPanel(NewState);
            // [2026-11-11 변경] 로비 상단의 내 일주·오행 표시 제거 (개발자 지시). 명식 자체는 NetworkPlayer가 계속 동기화한다.
            if (NewState != EGameFlowState.InGame)
            {
                SetCursorLocked(false);
            }

            RefreshLobby();
        }

        private void EnterMainMenu(string Message)
        {
            SetState(EGameFlowState.MainMenu);
            View.SetMainStatus(Message);
        }

        private int ConnectedCount => Manager != null && Manager.IsServer ? Manager.ConnectedClientsIds.Count : 0;

        private bool CanHostStart() => Manager != null && Manager.IsHost && ConnectedCount >= MinPlayersToStart;

        private void RefreshLobby()
        {
            if (StateValue != EGameFlowState.Lobby || Service == null)
            {
                return;
            }

            string Status = Service.State switch
            {
                ESessionState.Failed => $"실패: {Service.LastError}",
                ESessionState.Creating => "방을 만드는 중…",
                ESessionState.Joining => "참가하는 중…",
                ESessionState.Hosting => CanHostStart() ? "모두 모였습니다. 시작할 수 있습니다." : $"친구를 기다리는 중 ({ConnectedCount}/{MinPlayersToStart})",
                ESessionState.Joined => "참가 완료. 호스트가 시작하길 기다리는 중…",
                _ => string.Empty
            };

            bool bIsHost = Manager != null && Manager.IsHost;
            View.SetLobby(Service.bIsInSession, bIsHost, Service.JoinCode, Status, bIsHost && CanHostStart() && !bBusy, !bBusy);
        }

        private void HandleSessionStateChanged(ISessionService InService)
        {
            RefreshLobby();
        }

        private async void RunSession(Func<Task<FSessionResult>> Operation)
        {
            if (bBusy)
            {
                return;
            }

            bBusy = true;
            RefreshLobby();
            try
            {
                FSessionResult Result = await Operation();
                if (!Result.bSuccess)
                {
                    Debug.LogWarning($"[GameFlow] 세션 작업 실패: {Result.ErrorMessage}");
                }
            }
            finally
            {
                bBusy = false;
                if (this != null)
                {
                    RefreshLobby();
                }
            }
        }

        // ---------- 게임 시작 · 씬 전환 · 스폰 ----------

        private void StartGame()
        {
            if (bBusy || !CanHostStart() || Manager.SceneManager == null)
            {
                return;
            }

            // NetworkSceneManager는 경로가 아니라 씬 이름을 받는다 (빌드 목록에 있어야 한다)
            string SceneName = Path.GetFileNameWithoutExtension(GameScene.ScenePath);
            SceneEventProgressStatus Status = Manager.SceneManager.LoadScene(SceneName, LoadSceneMode.Single);
            if (Status != SceneEventProgressStatus.Started)
            {
                Debug.LogError($"[GameFlow] 레벨 로드 요청 실패: {Status}");
            }
            // 로딩 화면은 HandleSceneEvent(Load)에서 모든 피어가 같은 경로로 띄운다
        }

        private void HandleClientStarted()
        {
            if (Manager.SceneManager != null)
            {
                Manager.SceneManager.OnSceneEvent += HandleSceneEvent;
            }
        }

        private void HandleClientStopped(bool bWasHost)
        {
            if (Manager.SceneManager != null)
            {
                Manager.SceneManager.OnSceneEvent -= HandleSceneEvent;
            }

            // [2026-11-08 변경] 네트워크가 끝나면(호스트 전송 실패·참가자 끊김·상대가 방을 닫음) 메인으로.
            // 호스트·참가자 모두 NGO Shutdown 시 이 콜백이 오므로 "내 클라이언트 Disconnected" 이벤트 대신 이 하나로 처리한다.
            // 우리가 시작한 나가기(bReturning)는 이미 메인으로 가는 중이라 건너뛴다.
            if (bReturning || StateValue == EGameFlowState.MainMenu || StateValue == EGameFlowState.Disconnected)
            {
                return;
            }

            // [2026-11-14 변경] DEC-064 ② (개발자 지시): 호스트가 끊기면 방은 끝난다(AI·타이머를 이어받지 않는다).
            // 게임 중이던 참가자는 곧바로 메인으로 보내지 않고 알림 화면을 먼저 보여 주고, "메인으로" 버튼(ReturnToMainMenu)으로 나간다.
            // 엔딩 화면을 보던 중이면 그 화면을 유지한다. 로비의 참가자·호스트 자신(전송 실패)은 이전처럼 메인으로.
            if (!bWasHost && (StateValue == EGameFlowState.InGame || StateValue == EGameFlowState.Loading))
            {
                HideLoading();
                View.SetEndingMessage("호스트와의 연결이 끊어졌습니다.\n메인 화면으로 돌아갑니다.");
                SetState(EGameFlowState.Disconnected);
            }
            else if (StateValue != EGameFlowState.Ending)
            {
                ReturnToMainMenu("연결이 끊어졌습니다.");
            }
        }

        private void HandleSceneEvent(SceneEvent Event)
        {
            // [2026-11-08 추가] 진행 중 재접속: 초기 동기화가 끝났는데 활성 씬이 메인이 아니면 레벨에 들어온 것이다.
            // 이 이벤트는 호스트(ClientId = 동기화한 참가자)와 그 참가자(ClientId = 자기) 양쪽에 오므로, 참가자 화면 전환과 호스트 스폰을
            // 같은 조건 한 곳에서 처리한다 — 둘 중 하나만 일어나는 상황이 없다. 로비에서 정상 참가할 때는 양쪽 다 메인 씬이라 아무 일도 하지 않는다.
            if (Event.SceneEventType == SceneEventType.SynchronizeComplete)
            {
                if (SceneManager.GetActiveScene().path == MainMenuScene.ScenePath)
                {
                    return;
                }

                if (Event.ClientId == Manager.LocalClientId)
                {
                    ShowLoading();
                    SetState(EGameFlowState.Loading);
                    bLevelLoadCompleted = true; // 아트 씬 준비(LevelLoader.bIsReady)는 Update가 기다린다
                    LevelLoader = FindFirstObjectByType<LevelSceneLoader>();
                }
                else if (Manager.IsServer)
                {
                    ServerSpawnMissingPlayers(); // 참가자가 레벨을 다 받은 뒤에 스폰한다 (접속 직후보다 안전)
                }

                return;
            }

            if (Event.LoadSceneMode != LoadSceneMode.Single)
            {
                return;
            }

            if (Event.SceneEventType == SceneEventType.Load)
            {
                // 이 인스턴스가 레벨 로드를 시작했다 (호스트·클라이언트 각자)
                bLevelLoadCompleted = false;
                LevelLoader = null;
                ShowLoading();
                SetState(EGameFlowState.Loading);
            }
            else if (Event.SceneEventType == SceneEventType.LoadEventCompleted)
            {
                // 모든 피어가 레벨 로드를 마쳤다. 아트 씬(Additive)은 LevelSceneLoader.bIsReady를 Update에서 기다린다
                bLevelLoadCompleted = true;
                LevelLoader = FindFirstObjectByType<LevelSceneLoader>();
                if (Manager.IsServer)
                {
                    ServerSpawnMissingPlayers();
                }
            }
        }

        private void ServerSpawnMissingPlayers()
        {
            if (PlayerPrefab == null)
            {
                Debug.LogError("[GameFlow] PlayerPrefab이 비어 있어 플레이어를 스폰할 수 없다.", this);
                return;
            }

            foreach (ulong ClientId in Manager.ConnectedClientsIds)
            {
                if (Manager.ConnectedClients[ClientId].PlayerObject != null)
                {
                    continue;
                }

                // 위치는 NetworkPlayer가 스폰 시 활성 체크포인트로 직접 옮긴다 (DEC-018)
                NetworkObject Player = Instantiate(PlayerPrefab);
                Player.SpawnAsPlayerObject(ClientId);
            }
        }

        /// <summary>로비 인원 표시 갱신만. 끊김 → 메인 복귀는 HandleClientStopped, 재접속 스폰은 HandleSceneEvent(SynchronizeComplete)가 맡는다 (2026-11-08 변경).</summary>
        private void HandleConnectionEvent(NetworkManager InManager, ConnectionEventData Data)
        {
            RefreshLobby();
        }

        // ---------- 엔딩 · 메인으로 ----------

        private void HandleGameEnded()
        {
            if (StateValue == EGameFlowState.InGame || StateValue == EGameFlowState.Loading)
            {
                HideLoading();
                View.SetEndingMessage(null); // [2026-11-14 추가] 끊김 알림 문구가 남아 있지 않게 원래 엔딩 문구로
                SetState(EGameFlowState.Ending);
            }
        }

        private async void ReturnToMainMenu(string Message)
        {
            if (bReturning)
            {
                return;
            }

            bReturning = true;
            bBusy = true;
            bLevelLoadCompleted = false;
            try
            {
                // 게임 중에는 활성 씬이 아트 씬이라 메인 씬을 다시 연다. 로비에서 나갈 때는 이미 메인 씬이다
                bool bNeedSceneLoad = SceneManager.GetActiveScene().path != MainMenuScene.ScenePath;
                if (bNeedSceneLoad)
                {
                    ShowLoading();
                    SetState(EGameFlowState.Loading);
                }

                if (Service != null)
                {
                    await Service.LeaveAsync();
                }

                if (bNeedSceneLoad)
                {
                    AsyncOperation Op = SceneManager.LoadSceneAsync(MainMenuScene.ScenePath, LoadSceneMode.Single);
                    while (Op != null && !Op.isDone)
                    {
                        await Task.Yield();
                    }

                    if (this != null)
                    {
                        HideLoading();
                    }
                }
            }
            finally
            {
                bBusy = false;
                bReturning = false;
                if (this != null)
                {
                    EnterMainMenu(Message);
                }
            }
        }

        // ---------- 로딩 오버레이 · 커서 ----------

        /// <summary>로딩 화면을 띄운다 (글귀 무작위). 씬 전환 외의 긴 로딩에도 쓸 수 있다.</summary>
        public void ShowLoading()
        {
            LoadingShownAt = Time.unscaledTime;
            View.SetLoading(true, LoadingTips != null ? LoadingTips.PickRandom() : string.Empty);
        }

        public void HideLoading()
        {
            View.SetLoading(false, null);
        }

        /// <summary>NetworkSpikeBootstrap에서 옮긴 커서 정책: 클릭으로 잠금(카메라 회전·공격), Esc로 해제. 인벤토리가 열려 있으면 건드리지 않는다 (DESIGN-GAMEPLAY-INV-001 §9).</summary>
        private static void TickCursor()
        {
            if (LocalUiFocus.bInventoryOpen || LocalUiFocus.bInventoryClosedThisFrame)
            {
                return;
            }

            Keyboard CurrentKeyboard = Keyboard.current;
            if (CurrentKeyboard != null && CurrentKeyboard.escapeKey.wasPressedThisFrame)
            {
                SetCursorLocked(false);
            }

            Mouse CurrentMouse = Mouse.current;
            if (CurrentMouse != null && Cursor.lockState != CursorLockMode.Locked
                && (CurrentMouse.leftButton.wasPressedThisFrame || CurrentMouse.rightButton.wasPressedThisFrame))
            {
                SetCursorLocked(true);
            }
        }

        private static void SetCursorLocked(bool bLocked)
        {
            Cursor.lockState = bLocked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !bLocked;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            SyncScenePath(ref MainMenuScene);
            SyncScenePath(ref GameScene);
        }

        /// <summary>LevelSceneLoader와 같은 규칙: SceneAsset 직접 참조가 출처이고 경로는 자동 갱신 (DEC-027).</summary>
        private void SyncScenePath(ref LevelSceneLoader.FLevelSceneEntry Entry)
        {
            if (Entry.SceneAsset is UnityEditor.SceneAsset)
            {
                Entry.ScenePath = UnityEditor.AssetDatabase.GetAssetPath(Entry.SceneAsset);
            }
            else if (Entry.SceneAsset != null)
            {
                Debug.LogError("[GameFlowController] 씬 항목에는 씬 에셋만 넣을 수 있다.", this);
                Entry.SceneAsset = null;
            }
        }
#endif
    }
}
