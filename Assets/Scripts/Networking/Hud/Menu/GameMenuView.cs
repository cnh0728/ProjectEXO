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
        [SerializeField] private TMP_FontAsset Font;

        private Canvas MenuCanvas;
        private RectTransform MenuPage;
        private StatusView Status;
        private Button QuitButton;
        private TextMeshProUGUI QuitText;
        private Texture2D GradientTexture;
        private float NextStatusRefresh;

        public static GameMenuView Current { get; private set; }
        public bool bStatusOpen => Status != null && Status.bOpen;
        public RectTransform StatusButtonRect { get; private set; }
        public RectTransform PartnerColumnRect => Status != null ? Status.PartnerColumn : null;

        // Esc: open the menu, step back from 스테이터스, or close the menu. Scenes without a menu ignore the key.
        public static void HandleMenuKey()
        {
            if (Current == null || Current.MenuCanvas == null) return;
            if (!LocalUiFocus.bMenuOpen) LocalUiFocus.SetMenuOpen(true);
            else if (Current.bStatusOpen) Current.SetStatusOpen(false);
            else LocalUiFocus.SetMenuOpen(false);
        }

        private void Awake()
        {
            if (Data == null)
            {
                Debug.LogError($"{nameof(GameMenuView)}: {nameof(Data)}(DA_GameMenu) is not assigned; the Esc menu is disabled.", this);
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
            if (!LocalUiFocus.bMenuOpen || MenuCanvas == null) return;
            if (GameplayInputLock.bLocked)
            {
                LocalUiFocus.SetMenuOpen(false);
                return;
            }

            if (bStatusOpen && Time.unscaledTime >= NextStatusRefresh) RefreshStatus();
        }

        private void ApplyOpen(bool bOpen)
        {
            if (MenuCanvas == null) return;
            MenuCanvas.enabled = bOpen;
            SetStatusOpen(false);
            if (!bOpen) return;

            bool bCanQuit = GameFlowController.Instance != null;
            QuitButton.interactable = bCanQuit;
            if (QuitText != null) QuitText.color = bCanQuit ? Data.ButtonTextColor : Data.ButtonDisabledTextColor;
        }

        private void SetStatusOpen(bool bOpen)
        {
            Status.SetOpen(bOpen);
            MenuPage.gameObject.SetActive(!bOpen);
            if (bOpen) RefreshStatus();
        }

        private void RefreshStatus()
        {
            NextStatusRefresh = Time.unscaledTime + StatusRefreshSeconds;
            NetworkPlayer Local = NetworkPlayer.Local;
            Status.Refresh(Local, InventoryAccess.FindPartner(Local));
        }

        private void OnInventoryClicked()
        {
            // Inventory first so the cursor state saved when the menu opened carries over (LocalUiFocus keeps one saved state).
            LocalUiFocus.SetInventoryOpen(true);
            LocalUiFocus.SetMenuOpen(false);
        }

        private void OnQuitClicked()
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
            CreateButton("Inventory", Data.InventoryLabel, Position, out _).onClick.AddListener(OnInventoryClicked);
            Position.y += Data.ButtonSpacing;
            Button StatusButton = CreateButton("Status", Data.StatusLabel, Position, out _);
            StatusButton.onClick.AddListener(() => SetStatusOpen(true));
            StatusButtonRect = (RectTransform)StatusButton.transform;
            Position.y += Data.ButtonSpacing;
            Button Settings = CreateButton("Settings", Data.SettingsLabel, Position, out TextMeshProUGUI SettingsText);
            // shortcut: 설정 is disabled in game until the in-game settings screen exists (2026-12-06 decision).
            Settings.interactable = false;
            if (SettingsText != null) SettingsText.color = Data.ButtonDisabledTextColor;
            Position.y += Data.ButtonSpacing;
            QuitButton = CreateButton("Quit", Data.QuitLabel, Position, out QuitText);
            QuitButton.onClick.AddListener(OnQuitClicked);
            CreateBackHint(MenuPage, false);

            Status = new StatusView(CanvasRect, Data, SajuUi, Font);
            CreateBackHint(Status.Root, true);
        }

        private Button CreateButton(string Name, string Label, Vector2 TopLeft, out TextMeshProUGUI Text)
        {
            RectTransform Rect = HudWidgets.CreateTopLeftRect(MenuPage, Name, new Vector2(TopLeft.x, -TopLeft.y), Data.ButtonSize);
            Image Back = HudWidgets.AddImage(Rect, Color.white);
            Back.raycastTarget = true;
            Button Result = Rect.gameObject.AddComponent<Button>();
            Result.targetGraphic = Back;
            ColorBlock Colors = Result.colors;
            Colors.normalColor = Data.ButtonColor;
            Colors.highlightedColor = Data.ButtonHoverColor;
            Colors.pressedColor = Data.ButtonHoverColor;
            Colors.selectedColor = Data.ButtonColor;
            Colors.disabledColor = Data.ButtonColor;
            Colors.colorMultiplier = 1f;
            Result.colors = Colors;

            Text = HudWidgets.CreateLabel(Rect, "Label", Data.ButtonFontSize, Data.ButtonTextColor, TextAlignmentOptions.Center, 0f);
            if (Text != null)
            {
                Text.text = Label;
                if (Font != null) Text.font = Font;
            }

            return Result;
        }

        private void CreateBackHint(RectTransform Parent, bool bRight)
        {
            Vector2 Anchor = bRight ? new Vector2(1f, 0f) : Vector2.zero;
            Vector2 Margin = bRight ? new Vector2(-Data.BackMargin.x, Data.BackMargin.y) : Data.BackMargin;
            RectTransform Root = HudWidgets.CreateRect(Parent, "Back", Anchor, Anchor, Anchor, Margin, new Vector2(Data.BackKeySize * 4f, Data.BackKeySize));
            Image HitArea = HudWidgets.AddImage(Root, Color.clear);
            HitArea.raycastTarget = true;
            Root.gameObject.AddComponent<Button>().onClick.AddListener(HandleMenuKey);

            Vector2 KeyAnchor = bRight ? new Vector2(1f, 0.5f) : new Vector2(0f, 0.5f);
            RectTransform Key = HudWidgets.CreateRect(Root, "Key", KeyAnchor, KeyAnchor, KeyAnchor, Vector2.zero, new Vector2(Data.BackKeySize, Data.BackKeySize));
            HudWidgets.AddImage(Key, Data.BackKeyColor);
            TextMeshProUGUI KeyText = HudWidgets.CreateLabel(Key, "Text", Data.BackFontSize * 0.8f, Data.BackKeyTextColor, TextAlignmentOptions.Center, 0f);
            RectTransform LabelRect = HudWidgets.CreateRect(Root, "Label", KeyAnchor, KeyAnchor, KeyAnchor,
                new Vector2(bRight ? -Data.BackKeySize - 12f : Data.BackKeySize + 12f, 0f), new Vector2(Data.BackKeySize * 3f - 12f, Data.BackKeySize));
            TextMeshProUGUI Label = HudWidgets.AddText(LabelRect, Data.BackFontSize, Data.ButtonTextColor, bRight ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft, 0f);
            if (KeyText != null) KeyText.text = Data.BackKey;
            if (Label != null) Label.text = Data.BackLabel;
            if (Font != null)
            {
                if (KeyText != null) KeyText.font = Font;
                if (Label != null) Label.font = Font;
            }
        }
    }
}
