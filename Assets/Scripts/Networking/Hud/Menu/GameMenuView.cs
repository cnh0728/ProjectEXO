using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using ProjectEXO.Networking.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    // Esc menu (UI 명세서 3-3, 9장). No pause: the partner keeps playing while it is open (UI 명세서 3-1).
    public sealed class GameMenuView : MonoBehaviour
    {
        // Status values (HP, multipliers) change slowly; a few refreshes a second avoids rebuilding text every frame.
        private const float StatusRefreshSeconds = 0.2f;

        [SerializeField] private GameMenuData Data;
        [SerializeField] private SajuUiData SajuUi;
        [Tooltip("스테이터스 화면 글꼴.")]
        [SerializeField] private TMP_FontAsset Font;
        [SerializeField] private UiCommonData UiCommon;
        [Tooltip("메뉴 버튼·돌아가기 안내·확인 팝업 글꼴.")]
        [SerializeField] private TMP_FontAsset ButtonFont;

        private Canvas MenuCanvas;
        private RectTransform MenuPage;
        private StatusView Status;
        private Button QuitButton;
        private Button SettingsButton;
        private UiConfirmPopup QuitPopup;
        private Texture2D GradientTexture;
        private float NextStatusRefresh;
        private float SlideStartTime = float.NegativeInfinity;

        public static GameMenuView Current { get; private set; }
        public bool bStatusOpen => Status != null && Status.bOpen;
        public RectTransform StatusButtonRect { get; private set; }
        public RectTransform PartnerColumnRect => Status != null ? Status.PartnerColumn : null;

        // The back hint click acts like Esc.
        public static void HandleMenuKey()
        {
            UiKeyRouter.Apply(UiKeyRouter.ResolveEsc());
        }

        public static bool bExists => Current != null && Current.MenuCanvas != null;

        private void Awake()
        {
            if (Data == null || UiCommon == null)
            {
                Debug.LogError($"{nameof(GameMenuView)}: {nameof(Data)}(DA_GameMenu) or {nameof(UiCommon)}(DA_UiCommon) is not assigned; the Esc menu is disabled.", this);
                return;
            }

            if (SajuUi == null) Debug.LogError($"{nameof(GameMenuView)}: {nameof(SajuUi)}(DA_SajuUi) is not assigned; the status screen shows no chart.", this);
            Build();
            MenuCanvas.enabled = false;
        }

        private void OnEnable()
        {
            Current = this;
            LocalUiFocus.MenuOpenChanged += ApplyOpen;
        }

        private void OnDisable()
        {
            LocalUiFocus.MenuOpenChanged -= ApplyOpen;
            if (Current == this) Current = null;
            LocalUiFocus.SetMenuOpen(false);
        }

        private void OnDestroy()
        {
            if (GradientTexture != null) Destroy(GradientTexture);
        }

        private void Update()
        {
            if (MenuCanvas == null) return;
            if (GameplayInputLock.bLocked && (LocalUiFocus.bMenuOpen || QuitPopup.bIsOpen))
            {
                QuitPopup.Cancel();
                LocalUiFocus.SetMenuOpen(false);
                return;
            }

            if (!LocalUiFocus.bMenuOpen) return;
            TickSlide();
            if (!bStatusOpen) return;
            NetworkPlayer Local = NetworkPlayer.Local;
            bool bCombat = Local != null && Local.InCombat.Value && !Local.bIsDead;
            Status.SetCombat(bCombat);
            if (Time.unscaledTime >= NextStatusRefresh) RefreshStatus();
            Status.Tick(Time.unscaledTime);
        }

        private void TickSlide()
        {
            float Duration = UiCommon.WindowFadeSeconds;
            float T = Duration > 0f ? Mathf.Clamp01((Time.unscaledTime - SlideStartTime) / Duration) : 1f;
            float Eased = 1f - (1f - T) * (1f - T);
            MenuPage.anchoredPosition = new Vector2(-Data.OverlayWidth * (1f - Eased), 0f);
        }

        private void ApplyOpen(bool bOpen)
        {
            if (MenuCanvas == null) return;
            MenuCanvas.enabled = bOpen;
            SetStatusOpen(false);
            if (!bOpen)
            {
                QuitPopup.Cancel();
                return;
            }

            SlideStartTime = Time.unscaledTime;
            TickSlide();
            UiWidgets.SetButtonInteractable(QuitButton, GameFlowController.Instance != null, UiCommon);
            UiWidgets.SetButtonInteractable(SettingsButton, GameFlowController.Instance != null, UiCommon);
        }

        public void SetStatusOpen(bool bOpen)
        {
            if (Status == null) return;
            Status.SetOpen(bOpen);
            MenuPage.gameObject.SetActive(!bOpen);
            if (bOpen) RefreshStatus();
        }

        private void RefreshStatus()
        {
            NextStatusRefresh = Time.unscaledTime + StatusRefreshSeconds;
            NetworkPlayer Local = NetworkPlayer.Local;
            Status.Refresh(Local, InventoryAccess.FindPartner(Local), Time.unscaledTime);
        }

        private void OnInventoryClicked()
        {
            UiKeyRouter.Apply(EUiKeyAction.MenuToInventory);
        }

        private static void OnSettingsClicked()
        {
            // The title screen's settings panel lives on the DontDestroyOnLoad flow canvas, so the game reuses it.
            GameFlowController.Instance?.OpenSettingsInGame();
        }

        private void OnQuitClicked()
        {
            if (GameFlowController.Instance == null) return;
            QuitPopup.Open(Data.QuitConfirmText, ConfirmQuit);
        }

        private static void ConfirmQuit()
        {
            GameFlowController Flow = GameFlowController.Instance;
            if (Flow == null) return;
            LocalUiFocus.SetMenuOpen(false);
            Flow.LeaveToMainMenu();
        }

        private void Build()
        {
            MenuCanvas = HudWidgets.CreateOverlayCanvas(transform, "GameMenuCanvas", Data.ReferenceResolution, Data.SortingOrder);
            MenuCanvas.gameObject.AddComponent<GraphicRaycaster>();
            RectTransform CanvasRect = (RectTransform)MenuCanvas.transform;

            MenuPage = HudWidgets.CreateStretchRect(CanvasRect, "Menu");
            RectTransform Overlay = HudWidgets.CreateRect(MenuPage, "Overlay", Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(Data.OverlayWidth, 0f));
            RawImage Gradient = Overlay.gameObject.AddComponent<RawImage>();
            GradientTexture = new Texture2D(2, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            GradientTexture.SetPixels(new[] { Data.OverlayLeftColor, Data.OverlayRightColor });
            GradientTexture.Apply();
            Gradient.texture = GradientTexture;
            // Sampling between the two texel centres gives a full left-to-right blend.
            Gradient.uvRect = new Rect(0.25f, 0f, 0.5f, 1f);

            Vector2 Position = Data.FirstButtonPosition;
            CreateMenuButton("Inventory", Data.InventoryLabel, ref Position).onClick.AddListener(OnInventoryClicked);
            Button StatusButton = CreateMenuButton("Status", Data.StatusLabel, ref Position);
            StatusButton.onClick.AddListener(() => SetStatusOpen(true));
            StatusButtonRect = (RectTransform)StatusButton.transform;
            SettingsButton = CreateMenuButton("Settings", Data.SettingsLabel, ref Position);
            SettingsButton.onClick.AddListener(OnSettingsClicked);
            QuitButton = CreateMenuButton("Quit", Data.QuitLabel, ref Position);
            QuitButton.onClick.AddListener(OnQuitClicked);
            CreateBackHint(MenuPage, false);

            Status = new StatusView(CanvasRect, Data, SajuUi, Font);
            CreateBackHint(Status.Root, true);

            QuitPopup = UiConfirmPopup.Create(CanvasRect, UiCommon, ButtonFont);
        }

        private Button CreateMenuButton(string Name, string Label, ref Vector2 TopLeft)
        {
            Button Result = UiWidgets.CreateButton01(MenuPage, Name, Label, UiCommon, ButtonFont);
            RectTransform Rect = (RectTransform)Result.transform;
            Rect.anchorMin = Rect.anchorMax = Rect.pivot = new Vector2(0f, 1f);
            Rect.anchoredPosition = new Vector2(TopLeft.x, -TopLeft.y);
            TopLeft.y += Data.ButtonSpacing;
            return Result;
        }

        private void CreateBackHint(RectTransform Parent, bool bRight)
        {
            Vector2 Anchor = bRight ? new Vector2(1f, 0f) : Vector2.zero;
            Vector2 Offset = bRight ? new Vector2(-Data.BackMargin.x, Data.BackMargin.y) : Data.BackMargin;
            RectTransform Root = UiWidgets.CreateKeyHint(Parent, "Back", Data.BackKey, Data.BackLabel, Anchor, Offset, bRight, UiCommon, ButtonFont);
            Image HitArea = HudWidgets.AddImage(Root, Color.clear);
            HitArea.raycastTarget = true;
            Root.gameObject.AddComponent<Button>().onClick.AddListener(HandleMenuKey);
        }
    }
}
