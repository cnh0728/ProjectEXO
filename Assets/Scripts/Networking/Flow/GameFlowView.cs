using System;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    // Reference bag for the flow screens; GameFlowController owns the logic. Art may restyle freely as long as these references stay.
    public sealed class GameFlowView : MonoBehaviour
    {
        [Header("메인 화면")]
        [SerializeField] private GameObject MainMenuPanel;
        [SerializeField] private TMP_InputField NicknameInput;
        [SerializeField] private Button PlayButton;
        [SerializeField] private Button SettingsButton;
        [SerializeField] private Button QuitButton;
        [SerializeField] private TMP_Text MainStatusText;
        [SerializeField] private UiCommonData UiCommon;
        [Tooltip("시작 화면 버튼·종료 확인 팝업 글꼴.")]
        [SerializeField] private TMP_FontAsset ButtonFont;
        [Tooltip("게임 종료 버튼 확인 팝업 문구 (TTL_E05).")]
        [SerializeField] private string QuitConfirmText = "게임을 종료하시겠습니까?";
        [Tooltip("시작·로딩 화면 배치와 아트 (DA_StartFlowUi). 비우면 예전 세로 배치·로딩 패널을 쓴다.")]
        [SerializeField] private StartFlowUiData StartFlowUi;

        [Header("설정 패널 (메인 화면 위 오버레이)")]
        [SerializeField] private GameObject SettingsPanel;
        [SerializeField] private Slider VolumeSlider;
        [SerializeField] private Slider BrightnessSlider;
        [SerializeField] private Toggle FullscreenToggle;
        [SerializeField] private TMP_Dropdown ResolutionDropdown;
        [Tooltip("물결 수면 테셀레이션 켜기 (기본 켬)")]
        [SerializeField] private Toggle WaterTessellationToggle;
        [Tooltip("보이스챗 누르고 말하기 (기본 끔 = 항상 켜짐)")]
        [SerializeField] private Toggle PushToTalkToggle;
        [SerializeField] private Button SettingsCloseButton;

        [Header("명식 입력·결과 (메인 화면 위 오버레이)")]
        [SerializeField] private SajuSetupView SajuSetup;

        [Header("도입: 다이얼로그·사주 확인 (UI 명세서 5·6장)")]
        [Tooltip("DA_IntroUi. 비우면 로딩 뒤 바로 게임으로 간다.")]
        [SerializeField] private IntroUiData IntroUi;
        [Tooltip("오행 색·한자·주스킬 이름 (DA_SajuUi).")]
        [SerializeField] private SajuUiData SajuUi;

        [Header("로비")]
        [SerializeField] private GameObject LobbyPanel;
        [SerializeField] private Button HostButton;
        [SerializeField] private TMP_InputField JoinCodeInput;
        [SerializeField] private Button JoinButton;
        [SerializeField] private TMP_Text JoinCodeText;
        [SerializeField] private TMP_Text LobbyStatusText;
        [SerializeField] private Button StartButton;
        [SerializeField] private Button LeaveButton;

        [Header("로딩 (다른 패널·씬 위에 덮는 오버레이)")]
        [SerializeField] private GameObject LoadingPanel;
        [SerializeField] private TMP_Text LoadingTipText;
        [SerializeField] private PlayableDirector LoadingCinematic;

        [Header("엔딩")]
        [SerializeField] private GameObject EndingPanel;
        [SerializeField] private TMP_Text EndingText;
        [SerializeField] private PlayableDirector EndingCinematic;
        [SerializeField] private Button ReturnButton;
        [Tooltip("DA_EndingCuts. 비우면 엔딩 컷씬 없이 예전 엔딩 패널을 띄운다.")]
        [SerializeField] private EndingCutData EndingCuts;
        [Tooltip("엔딩 크레딧 글꼴 (덕온공주체 KR_Deogon SDF). 비면 TMP 기본 글꼴.")]
        [SerializeField] private TMP_FontAsset CreditFont;

        public TMP_InputField Nickname => NicknameInput;
        public Slider Volume => VolumeSlider;
        public Slider Brightness => BrightnessSlider;
        public Toggle Fullscreen => FullscreenToggle;
        public TMP_Dropdown Resolution => ResolutionDropdown;
        public Toggle WaterTessellation => WaterTessellationToggle;
        // Null when the scene predates push-to-talk; voice then stays always on.
        public Toggle PushToTalk => PushToTalkToggle;
        public Button Settings => SettingsButton;
        public Button SettingsClose => SettingsCloseButton;
        public Button Play => PlayButton;
        public Button Quit => QuitButton;
        public Button Host => HostButton;
        public TMP_InputField JoinCode => JoinCodeInput;
        public Button Join => JoinButton;
        public Button Start => StartButton;
        public Button Leave => LeaveButton;
        public Button Return => ReturnButton;
        // Null when the scene has no chart screen; Play then goes straight to the lobby.
        public SajuSetupView Saju => SajuSetup;
        public event Action SajuRequested;
        public UiConfirmPopup QuitPopup { get; private set; }
        public string QuitConfirmMessage => QuitConfirmText;
        public StartFlowUiData StartFlow => StartFlowUi;
        public IntroUiData Intro => IntroUi;
        // Falls back to a default instance so lobby and ending copy keep one source even without DA_LobbyUi.
        public LobbyUiData LobbyText => StartFlowUi != null && StartFlowUi.Lobby != null ? StartFlowUi.Lobby : (FallbackLobby ??= ScriptableObject.CreateInstance<LobbyUiData>());
        public DialogueScreenView DialogueScreen { get; private set; }
        public SajuCheckView SajuCheckScreen { get; private set; }
        public IntroFadeView IntroFade { get; private set; }
        // Null without the intro UI or ending data; the old ending panel shows then.
        public EndingImageView EndingImages { get; private set; }
        public EndingCreditView EndingCredit { get; private set; }
        public EndingCutData Ending => EndingCuts;

        private TitleScreenView TitleScreen;
        private LoadingScreenView LoadingScreen;
        private LobbyEndingStyle LobbyStyle;
        private LobbyScreenStyle LobbyScreen;
        private LobbyUiData FallbackLobby;

        private void Awake()
        {
            if (UiCommon == null)
            {
                Debug.LogError($"{nameof(GameFlowView)}: {nameof(UiCommon)}(DA_UiCommon) is not assigned; title buttons keep their old look and Quit exits without asking.", this);
                return;
            }

            UiWidgets.StyleButton01(PlayButton, UiCommon, ButtonFont);
            UiWidgets.StyleButton01(SettingsButton, UiCommon, ButtonFont);
            UiWidgets.StyleButton01(QuitButton, UiCommon, ButtonFont);
            QuitPopup = UiConfirmPopup.Create(MainMenuPanel.transform, UiCommon, ButtonFont);
            BuildStartFlow();
            BuildLobbyStyle();
            BuildIntro();
        }

        private void BuildLobbyStyle()
        {
            if (StartFlowUi == null || StartFlowUi.Lobby == null)
            {
                Debug.LogError($"{nameof(GameFlowView)}: {nameof(StartFlowUiData.Lobby)}(DA_LobbyUi) is not assigned on DA_StartFlowUi; the lobby and ending keep the scene-built look.", this);
                return;
            }

            Transform Backdrop = SajuSetup != null ? SajuSetup.transform.Find("Backdrop") : null;
            LobbyStyle = new LobbyEndingStyle(StartFlowUi.Lobby, UiCommon, ButtonFont, new[] { LobbyPanel, EndingPanel, SettingsPanel },
                Backdrop != null ? Backdrop.GetComponent<Image>() : null, ReturnButton, SettingsCloseButton, SettingsPanel, EndingText);
            LobbyScreen = new LobbyScreenStyle(StartFlowUi.Lobby, UiCommon, ButtonFont, HostButton, JoinButton, StartButton, LeaveButton,
                NicknameInput, JoinCodeInput, JoinCodeText, LobbyStatusText);
            LobbyScreen.SajuButton.onClick.AddListener(() => SajuRequested?.Invoke());
        }

        public void SetLobbySaju(string PartnerLine, string ButtonLabel, bool bShowButton)
        {
            LobbyScreen?.SetSaju(PartnerLine, ButtonLabel, bShowButton);
        }

        private void BuildIntro()
        {
            if (IntroUi == null)
            {
                Debug.LogError($"{nameof(GameFlowView)}: {nameof(IntroUi)}(DA_IntroUi) is not assigned; the game starts right after loading without the dialogue and chart check.", this);
                return;
            }

            if (SajuUi == null) Debug.LogError($"{nameof(GameFlowView)}: {nameof(SajuUi)}(DA_SajuUi) is not assigned; the chart check shows no element colours or letters.", this);
            DialogueScreen = new DialogueScreenView(transform, IntroUi, UiCommon, ButtonFont);
            if (SajuSetup != null) SajuSetup.UseSkipHint(IntroUi, UiCommon, ButtonFont);
            SajuCheckScreen = new SajuCheckView(transform, IntroUi, SajuUi, UiCommon, ButtonFont);
            IntroFade = new IntroFadeView(transform, IntroUi.SortingOrder + 2);
            if (EndingCuts == null) return;
            EndingImages = new EndingImageView(transform, IntroUi.SortingOrder - 1);
            // 나레이션의 어두운 배경보다 위, 흰·검은 덮개보다 아래
            EndingCredit = new EndingCreditView(transform, EndingCuts.CreditStyle, CreditFont, IntroUi.SortingOrder + 1);
        }

        private void OnDestroy()
        {
            DialogueScreen?.Dispose();
        }

        private void BuildStartFlow()
        {
            if (StartFlowUi == null)
            {
                Debug.LogError($"{nameof(GameFlowView)}: {nameof(StartFlowUi)}(DA_StartFlowUi) is not assigned; the old title column and loading panel stay.", this);
                return;
            }

            float Now = Time.unscaledTime;
            Transform OldColumn = PlayButton.transform.parent;
            Transform OldTitle = OldColumn != null ? OldColumn.Find("Title") : null;
            MoveNicknameToLobby(NicknameInput, HostButton);

            TitleScreen = new TitleScreenView((RectTransform)MainMenuPanel.transform, StartFlowUi, UiCommon,
                new[] { PlayButton, SettingsButton, QuitButton }, (RectTransform)MainStatusText.transform,
                OldTitle != null ? OldTitle.gameObject : null, Now);
            LoadingScreen = new LoadingScreenView(transform, StartFlowUi, ButtonFont);
            if (LoadingPanel != null) LoadingPanel.SetActive(false);
        }

        // 명세 4장 시작 화면에는 닉네임 칸이 없어 방을 만들기 전 로비로 옮긴다.
        public static void MoveNicknameToLobby(TMP_InputField Nickname, Button Host)
        {
            Transform LobbyColumn = Host != null ? Host.transform.parent : null;
            if (Nickname == null || LobbyColumn == null) return;
            Nickname.transform.SetParent(LobbyColumn, false);
            Nickname.transform.SetSiblingIndex(1);
        }

        private void Update()
        {
            float Now = Time.unscaledTime;
            TitleScreen?.Tick(Now);
            LoadingScreen?.Tick(Now);
            IntroFade?.Tick(Now);
        }

        // Plays the title fade-out first when the start-flow screen is built; otherwise proceeds at once.
        public void LeaveTitle(Action Proceed)
        {
            if (TitleScreen == null) { Proceed?.Invoke(); return; }
            TitleScreen.BeginPlay(Time.unscaledTime, Proceed);
        }

        public bool bLeavingTitle => TitleScreen != null && TitleScreen.bFadingOut;

        public void RestoreTitle()
        {
            TitleScreen?.Restart(Time.unscaledTime);
        }

        public void ShowPanel(EGameFlowState State)
        {
            bool bWasMain = MainMenuPanel.activeSelf;
            MainMenuPanel.SetActive(State == EGameFlowState.MainMenu);
            if (State == EGameFlowState.MainMenu && !bWasMain) RestoreTitle();
            SettingsPanel.SetActive(false);
            if (QuitPopup != null && State != EGameFlowState.MainMenu) QuitPopup.Cancel();
            LobbyPanel.SetActive(State == EGameFlowState.Lobby);
            // The chart screen fades itself out on the way to the lobby; any other transition closes it at once.
            if (SajuSetup != null && State != EGameFlowState.Lobby)
            {
                SajuSetup.Close(true);
            }

            // DEC-064: the host-lost notice reuses the ending panel; the ending cinematic plays only for a real ending.
            bool bEnding = (State == EGameFlowState.Ending && EndingImages == null) || State == EGameFlowState.Disconnected;
            if (EndingPanel.activeSelf != bEnding)
            {
                EndingPanel.SetActive(bEnding);
                ToggleCinematic(EndingCinematic, State == EGameFlowState.Ending);
            }
        }

        public void SetEnding(bool bDisconnected)
        {
            if (LobbyStyle != null)
            {
                LobbyStyle.SetEnding(bDisconnected);
                return;
            }

            EndingText.text = bDisconnected ? LobbyText.DisconnectBody : LobbyText.EndingBody;
        }

        public void SetSettingsOpen(bool bOpen)
        {
            if (bOpen)
            {
                // 타이틀 로고·버튼이 런타임에 메인 메뉴 패널 뒤쪽 형제로 붙고 게임 중엔 그 패널이 꺼지므로, 캔버스 맨 위로 꺼내 그린다.
                SettingsPanel.transform.SetParent(MainMenuPanel.transform.parent, false);
                SettingsPanel.transform.SetAsLastSibling();
            }

            SettingsPanel.SetActive(bOpen);
        }

        public void SetMainStatus(string Message)
        {
            MainStatusText.text = Message ?? string.Empty;
        }

        public void SetLoading(bool bVisible, string Tip)
        {
            if (LoadingScreen != null)
            {
                bool bWasVisible = LoadingScreen.bShowsProgress;
                if (bVisible) LoadingScreen.ShowFlow(Time.unscaledTime, Tip);
                else LoadingScreen.HideFlow();
                if (bWasVisible != bVisible) ToggleCinematic(LoadingCinematic, bVisible);
                return;
            }

            if (bVisible && LoadingTipText != null)
            {
                LoadingTipText.text = Tip ?? string.Empty;
            }

            if (LoadingPanel.activeSelf == bVisible)
            {
                return;
            }

            LoadingPanel.SetActive(bVisible);
            ToggleCinematic(LoadingCinematic, bVisible);
        }

        public void SetLoadingProgress(float Target)
        {
            LoadingScreen?.SetProgress(Target, Time.unscaledTime);
        }

        // False when there is no start-flow loading screen, so the caller keeps its own black cover.
        public bool SetRestartCover(float Alpha)
        {
            if (LoadingScreen == null) return false;
            LoadingScreen.SetCover(Alpha);
            return true;
        }

        public void SetLobby(bool bInSession, bool bIsHost, string JoinCodeValue, string Status, bool bCanStart, bool bInteractable)
        {
            HostButton.gameObject.SetActive(!bInSession);
            if (TitleScreen != null && NicknameInput != null) NicknameInput.gameObject.SetActive(!bInSession);
            JoinCodeInput.gameObject.SetActive(!bInSession);
            JoinButton.gameObject.SetActive(!bInSession);
            JoinCodeText.gameObject.SetActive(bInSession);
            StartButton.gameObject.SetActive(bInSession && bIsHost);

            if (LobbyScreen == null) JoinCodeText.text = bInSession ? $"{LobbyText.CodeLabel}   {JoinCodeValue}" : string.Empty;
            LobbyStatusText.text = Status ?? string.Empty;
            HostButton.interactable = bInteractable;
            JoinButton.interactable = bInteractable;
            LeaveButton.interactable = bInteractable;
            StartButton.interactable = bCanStart;
            LobbyScreen?.SetSession(bInSession, bIsHost, JoinCodeValue, bInteractable);
        }

        private static void ToggleCinematic(PlayableDirector Director, bool bPlay)
        {
            if (Director == null || Director.playableAsset == null)
            {
                return;
            }

            if (bPlay)
            {
                Director.Play();
            }
            else
            {
                Director.Stop();
            }
        }
    }
}
