using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    /// <summary>
    /// [2026-11-08 추가] 게임 흐름 UI의 참조 묶음 (메인·로비·로딩·엔딩 패널). 로직은 없다 — <see cref="GameFlowController"/>가 값을 넣고 버튼 이벤트를 받는다.
    /// 계층은 에디터 메뉴 ProjectEXO/Flow/Build Game Flow Scenes 가 만든다. 이후 아트는 이 참조만 유지하면 모양을 자유롭게 바꿔도 된다.
    /// 로딩·엔딩의 PlayableDirector는 선택 사항: 타임라인을 연결하면 패널이 열릴 때 재생하고 닫힐 때 멈춘다 (시네마틱 자리, DEC-057).
    /// </summary>
    public sealed class GameFlowView : MonoBehaviour
    {
        [Header("메인 화면")]
        [SerializeField] private GameObject MainMenuPanel;
        [SerializeField] private TMP_InputField NicknameInput;
        [SerializeField] private Button PlayButton;
        [SerializeField] private Button SettingsButton;
        [SerializeField] private Button QuitButton;
        [SerializeField] private TMP_Text MainStatusText;

        // [2026-11-08 변경] 게임 설정을 메인 화면 위에 뜨는 별도 패널로 (개발자 지시). 해상도 드롭다운 추가
        [Header("설정 패널 (메인 화면 위 오버레이)")]
        [SerializeField] private GameObject SettingsPanel;
        [SerializeField] private Slider VolumeSlider;
        [SerializeField] private Toggle FullscreenToggle;
        [SerializeField] private TMP_Dropdown ResolutionDropdown;
        [Tooltip("[2026-11-11 추가] 물결 수면 테셀레이션 켜기 (기본 켬)")]
        [SerializeField] private Toggle WaterTessellationToggle;
        [Tooltip("[2026-11-17 추가] 보이스챗 누르고 말하기 (기본 끔 = 항상 켜짐)")]
        [SerializeField] private Toggle PushToTalkToggle;
        [SerializeField] private Button SettingsCloseButton;

        // [2026-11-11 추가] 명식 입력·결과 창 (DEC-059). 메인 화면 "게임 시작"과 로비 사이에 뜨는 오버레이. 로직은 SajuSetupView가 가진다.
        [Header("명식 입력·결과 (메인 화면 위 오버레이)")]
        [SerializeField] private SajuSetupView SajuSetup;

        [Header("로비")]
        // [2026-11-11 변경] 로비의 "나의 일주 …" 줄(LobbySajuText) 제거 (개발자 지시 — 로비에 일주·오행을 표시하지 않는다).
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
        public Toggle PushToTalk => PushToTalkToggle; // [2026-11-17 추가] 씬에 없으면 null — 그때는 항상 켜짐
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
        /// <summary>[2026-11-11 추가] 명식 입력·결과 창. 씬에 아직 없으면 null (그때는 바로 로비로 간다).</summary>
        public SajuSetupView Saju => SajuSetup;

        /// <summary>메인·로비·엔딩 중 하나만 켠다. 로딩은 오버레이라 별도(<see cref="SetLoading"/>).</summary>
        public void ShowPanel(EGameFlowState State)
        {
            MainMenuPanel.SetActive(State == EGameFlowState.MainMenu);
            SettingsPanel.SetActive(false); // 화면이 바뀌면 설정 패널은 닫힌 상태로
            LobbyPanel.SetActive(State == EGameFlowState.Lobby);
            // [2026-11-11 추가] 명식 창은 로비로 넘어갈 때만 스스로 사라지게 두고(확인 연출), 그 밖의 전환에서는 바로 닫는다
            if (SajuSetup != null && State != EGameFlowState.Lobby)
            {
                SajuSetup.Close(true);
            }

            // [2026-11-14 변경] DEC-064 ②: 호스트 끊김 알림은 엔딩 패널(문구 + "메인으로" 버튼)을 재사용한다. 엔딩 시네마틱은 진짜 엔딩에서만 재생
            bool bEnding = State == EGameFlowState.Ending || State == EGameFlowState.Disconnected;
            if (EndingPanel.activeSelf != bEnding)
            {
                EndingPanel.SetActive(bEnding);
                ToggleCinematic(EndingCinematic, State == EGameFlowState.Ending);
            }
        }

        private string DefaultEndingText;

        /// <summary>[2026-11-14 추가] 엔딩 패널 문구를 바꾼다 (호스트 끊김 알림). null이면 씬에 적힌 원래 엔딩 문구로 되돌린다.</summary>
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

        /// <summary>세션 전: Host/코드 입력/Join. 세션 중: 참가 코드 + (호스트만) 시작 버튼.</summary>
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
