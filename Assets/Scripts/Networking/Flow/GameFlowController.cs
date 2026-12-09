using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using ProjectEXO.Combat.Core;
using ProjectEXO.Gameplay;
using ProjectEXO.Session;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ProjectEXO.Networking.Flow
{
    [DefaultExecutionOrder(-500)]
    public sealed partial class GameFlowController : MonoBehaviour
    {
        public static GameFlowController Instance { get; private set; }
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
        [Tooltip("DA_StartFlowUi가 없을 때만 쓴다. 글귀를 읽을 수 있게 로딩 화면을 최소한 이만큼은 보여 준다(초).")]
        [SerializeField, Min(0f)] private float MinLoadingSeconds = 1.5f;

        private ISessionService Service;
        private EGameFlowState StateValue = EGameFlowState.MainMenu;
        private bool bBusy;
        private bool bReturning;
        private bool bLevelLoadCompleted;
        private LevelSceneLoader LevelLoader;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (Manager != null && Manager != NetworkManager.Singleton)
                {
                    Manager.gameObject.SetActive(false);
                    Destroy(Manager.gameObject);
                }

                gameObject.SetActive(false);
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
            TickLoading();
            TickInGameSettings();

            if (StateValue == EGameFlowState.InGame)
            {
                TickCursor();
            }
            else if (StateValue == EGameFlowState.MainMenu)
            {
                TickQuitPopupKeys();
            }
            else if (StateValue == EGameFlowState.Intro)
            {
                TickIntro();
            }
        }

        private void BindView()
        {
            View.Play.onClick.AddListener(OnPlayClicked);
            if (View.Saju != null)
            {
                View.Saju.Confirmed += () => SetState(EGameFlowState.Lobby);
                View.Saju.Cancelled += View.RestoreTitle;
            }

            View.Quit.onClick.AddListener(OnQuitClicked);
            View.Host.onClick.AddListener(() => RunSession(() => Service.CreateAsync()));
            View.Join.onClick.AddListener(() => RunSession(() => Service.JoinAsync(View.JoinCode.text)));
            View.Start.onClick.AddListener(StartGame);
            View.Leave.onClick.AddListener(() => ReturnToMainMenu(null));
            View.Return.onClick.AddListener(() => ReturnToMainMenu(null));
            View.Settings.onClick.AddListener(() => View.SetSettingsOpen(true));
            View.SettingsClose.onClick.AddListener(CloseSettings);
            View.Nickname.onEndEdit.AddListener(_ => SaveSettings());
            View.Volume.onValueChanged.AddListener(_ => SaveSettings());
            View.Fullscreen.onValueChanged.AddListener(_ => SaveSettings());
            View.Resolution.onValueChanged.AddListener(_ => SaveSettings());
            View.WaterTessellation.onValueChanged.AddListener(_ => SaveSettings());
            if (View.PushToTalk != null) View.PushToTalk.onValueChanged.AddListener(_ => SaveSettings());
        }

        private void OnPlayClicked()
        {
            if (StateValue != EGameFlowState.MainMenu || View.bLeavingTitle || (View.Saju != null && View.Saju.bIsOpen))
            {
                return;
            }

            View.LeaveTitle(ProceedFromTitle);
        }

        private void ProceedFromTitle()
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

        private void SetState(EGameFlowState NewState)
        {
            if (StateValue == EGameFlowState.Intro && NewState != EGameFlowState.Intro) FinishIntro();
            StateValue = NewState;
            View.ShowPanel(NewState);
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

        private void StartGame()
        {
            if (bBusy || !CanHostStart() || Manager.SceneManager == null)
            {
                return;
            }

            string SceneName = Path.GetFileNameWithoutExtension(GameScene.ScenePath);
            SceneEventProgressStatus Status = Manager.SceneManager.LoadScene(SceneName, LoadSceneMode.Single);
            if (Status != SceneEventProgressStatus.Started)
            {
                Debug.LogError($"[GameFlow] 레벨 로드 요청 실패: {Status}");
            }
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

            if (bReturning || StateValue == EGameFlowState.MainMenu || StateValue == EGameFlowState.Disconnected)
            {
                return;
            }

            if (!bWasHost && (StateValue == EGameFlowState.InGame || StateValue == EGameFlowState.Loading || StateValue == EGameFlowState.Intro))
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
                    bLevelLoadCompleted = true;
                    LevelLoader = FindFirstObjectByType<LevelSceneLoader>();
                }
                else if (Manager.IsServer)
                {
                    RequestServerSpawn();
                }

                return;
            }

            if (Event.LoadSceneMode != LoadSceneMode.Single)
            {
                return;
            }

            if (Event.SceneEventType == SceneEventType.Load)
            {
                bLevelLoadCompleted = false;
                LevelLoader = null;
                ShowLoading();
                LevelLoadOp = Event.AsyncOperation;
                SetState(EGameFlowState.Loading);
            }
            else if (Event.SceneEventType == SceneEventType.LoadEventCompleted)
            {
                bLevelLoadCompleted = true;
                LevelLoader = FindFirstObjectByType<LevelSceneLoader>();
                if (Manager.IsServer)
                {
                    RequestServerSpawn();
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

                NetworkObject Player = Instantiate(PlayerPrefab);
                Player.SpawnAsPlayerObject(ClientId);
            }
        }

        private void HandleConnectionEvent(NetworkManager InManager, ConnectionEventData Data)
        {
            RefreshLobby();
        }

        private void HandleGameEnded()
        {
            if (StateValue == EGameFlowState.InGame || StateValue == EGameFlowState.Loading || StateValue == EGameFlowState.Intro)
            {
                HideLoading();
                View.SetEndingMessage(null);
                SetState(EGameFlowState.Ending);
            }
        }

        public void LeaveToMainMenu() => ReturnToMainMenu(null);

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
                    LevelLoadOp = Op;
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

        private static void TickCursor()
        {
            if (LocalUiFocus.bPanelOpenOrClosedThisFrame)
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
