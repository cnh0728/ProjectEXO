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

        [Header("설정 패널 (메인 화면 위 오버레이)")]
        [SerializeField] private GameObject SettingsPanel;
        [SerializeField] private Slider VolumeSlider;
        [SerializeField] private Toggle FullscreenToggle;
        [SerializeField] private TMP_Dropdown ResolutionDropdown;
        [Tooltip("물결 수면 테셀레이션 켜기 (기본 켬)")]
        [SerializeField] private Toggle WaterTessellationToggle;
        [Tooltip("보이스챗 누르고 말하기 (기본 끔 = 항상 켜짐)")]
        [SerializeField] private Toggle PushToTalkToggle;
        [SerializeField] private Button SettingsCloseButton;

        [Header("명식 입력·결과 (메인 화면 위 오버레이)")]
        [SerializeField] private SajuSetupView SajuSetup;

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

        public TMP_InputField Nickname => NicknameInput;
        public Slider Volume => VolumeSlider;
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
        public UiConfirmPopup QuitPopup { get; private set; }
        public string QuitConfirmMessage => QuitConfirmText;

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
        }

        public void ShowPanel(EGameFlowState State)
        {
            MainMenuPanel.SetActive(State == EGameFlowState.MainMenu);
            SettingsPanel.SetActive(false);
            if (QuitPopup != null && State != EGameFlowState.MainMenu) QuitPopup.Cancel();
            LobbyPanel.SetActive(State == EGameFlowState.Lobby);
            // The chart screen fades itself out on the way to the lobby; any other transition closes it at once.
            if (SajuSetup != null && State != EGameFlowState.Lobby)
            {
                SajuSetup.Close(true);
            }

            // DEC-064: the host-lost notice reuses the ending panel; the ending cinematic plays only for a real ending.
            bool bEnding = State == EGameFlowState.Ending || State == EGameFlowState.Disconnected;
            if (EndingPanel.activeSelf != bEnding)
            {
                EndingPanel.SetActive(bEnding);
                ToggleCinematic(EndingCinematic, State == EGameFlowState.Ending);
            }
        }

        private string DefaultEndingText;

        public void SetEndingMessage(string Message)
        {
            DefaultEndingText ??= EndingText.text;
            EndingText.text = Message ?? DefaultEndingText;
        }

        public void SetSettingsOpen(bool bOpen)
        {
            SettingsPanel.SetActive(bOpen);
        }

        public void SetMainStatus(string Message)
        {
            MainStatusText.text = Message ?? string.Empty;
        }

        public void SetLoading(bool bVisible, string Tip)
        {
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

        public void SetLobby(bool bInSession, bool bIsHost, string JoinCodeValue, string Status, bool bCanStart, bool bInteractable)
        {
            HostButton.gameObject.SetActive(!bInSession);
            JoinCodeInput.gameObject.SetActive(!bInSession);
            JoinButton.gameObject.SetActive(!bInSession);
            JoinCodeText.gameObject.SetActive(bInSession);
            StartButton.gameObject.SetActive(bInSession && bIsHost);

            JoinCodeText.text = bInSession ? $"참가 코드   {JoinCodeValue}" : string.Empty;
            LobbyStatusText.text = Status ?? string.Empty;
            HostButton.interactable = bInteractable;
            JoinButton.interactable = bInteractable;
            LeaveButton.interactable = bInteractable;
            StartButton.interactable = bCanStart;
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
