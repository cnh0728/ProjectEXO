using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using ProjectEXO.Networking.Flow;
using ProjectEXO.Networking.Hud;
using TMPro;
using UnityEngine;

namespace ProjectEXO.Networking
{
    // UI 명세서 10장 [UI_Inventory]: status block (left), weapon cells + 20-cell storage (centre), hover info (right). Stays open while playing.
    public sealed partial class InventoryView : MonoBehaviour
    {
        // HP and multipliers change slowly; a few refreshes a second avoids rebuilding text every frame.
        private const float RefreshSeconds = 0.2f;

        [SerializeField] private InventoryUiData Data;
        [SerializeField] private SajuUiData SajuUi;
        [SerializeField] private UiCommonData UiCommon;
        [Tooltip("본문 글꼴.")]
        [SerializeField] private TMP_FontAsset Font;
        [Tooltip("제목·이름·확인 팝업 글꼴 (본명조).")]
        [SerializeField] private TMP_FontAsset TitleFont;

        private InventoryAccess Access;
        private CanvasGroup ScreenGroup;
        private float FadeProgress;
        private float NextRefresh;
        private bool bDirty;
        private bool bBuilt;

        public static InventoryView Current { get; private set; }

        // Z06 (근정전) will set this when its zone data exists; while true the inventory only shows.
        public bool bReadOnlyByZone { get; set; }

        private bool bReadOnly
        {
            get
            {
                NetworkPlayer Local = NetworkPlayer.Local;
                return bReadOnlyByZone || Local == null || Local.bIsDead;
            }
        }

        private void Awake()
        {
            if (Data == null || UiCommon == null)
            {
                Debug.LogError($"{nameof(InventoryView)}: {nameof(Data)}(DA_InventoryUi) or {nameof(UiCommon)}(DA_UiCommon) is not assigned; the inventory is disabled.", this);
                return;
            }

            if (SajuUi == null) Debug.LogError($"{nameof(InventoryView)}: {nameof(SajuUi)}(DA_SajuUi) is not assigned; the chart and bars stay empty.", this);
            Access = new InventoryAccess();
            Access.Changed += MarkDirty;
            Build();
            bBuilt = true;
        }

        private void OnEnable()
        {
            Current = this;
            LocalUiFocus.InventoryOpenChanged += OnOpenChanged;
            if (bBuilt) ApplyOpen(LocalUiFocus.bInventoryOpen, true);
        }

        private void OnDisable()
        {
            LocalUiFocus.InventoryOpenChanged -= OnOpenChanged;
            if (Current == this) Current = null;
            if (DropPopup != null) DropPopup.Cancel();
        }

        private void OnDestroy()
        {
            if (Access == null) return;
            Access.Changed -= MarkDirty;
            Access.Dispose();
            Access = null;
        }

        private void MarkDirty() => bDirty = true;

        private void OnOpenChanged(bool bOpen) => ApplyOpen(bOpen, false);

        private void ApplyOpen(bool bOpen, bool bImmediate)
        {
            if (!bBuilt) return;
            if (bOpen)
            {
                ScreenRoot.gameObject.SetActive(true);
                Access.Refresh();
                bDirty = true;
                NextRefresh = 0f;
            }
            else
            {
                if (DropPopup != null) DropPopup.Cancel();
                ClearHover();
            }

            if (bImmediate || UiCommon.WindowFadeSeconds <= 0f)
            {
                FadeProgress = bOpen ? 1f : 0f;
                if (!bOpen) ScreenRoot.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (!bBuilt) return;
            float Now = Time.unscaledTime;
            TickFade();
            if (!ScreenRoot.gameObject.activeSelf) return;

            NetworkPlayer Local = NetworkPlayer.Local;
            bool bCombat = Local != null && Local.InCombat.Value && !Local.bIsDead;
            bool bAttacking = Local != null && Local.bIsAttackingLocally;
            if (LocalUiFocus.bInventoryOpen) LocalUiFocus.SetCursorSuppressed(bCombat || bAttacking);
            ApplyCombatLayout(bCombat, bCombat || bAttacking);
            TickNotice(Now);

            if (!LocalUiFocus.bInventoryOpen) return;
            Access.PollRemoteState();
            if (bDirty || Now >= NextRefresh)
            {
                bDirty = false;
                NextRefresh = Now + RefreshSeconds;
                RefreshAll(Local, Now);
            }

            Summary.Tick(Now);
        }

        private void TickFade()
        {
            float Target = LocalUiFocus.bInventoryOpen ? 1f : 0f;
            if (!Mathf.Approximately(FadeProgress, Target))
            {
                float Duration = UiCommon.WindowFadeSeconds;
                FadeProgress = Mathf.MoveTowards(FadeProgress, Target, Duration > 0f ? Time.unscaledDeltaTime / Duration : 1f);
                if (FadeProgress <= 0f && Target <= 0f) ScreenRoot.gameObject.SetActive(false);
            }
        }

        // UI 명세서 10-1 INV_S02 (전투 중): 40%, info hidden, blocks moved aside; INV_S03 (공격 중): 40% only.
        private void ApplyCombatLayout(bool bCombat, bool bDimmed)
        {
            ScreenGroup.alpha = FadeProgress * (bDimmed ? Data.CombatAlpha : 1f);
            bool bClickable = LocalUiFocus.bInventoryOpen && !bDimmed;
            ScreenGroup.interactable = bClickable;
            ScreenGroup.blocksRaycasts = bClickable;
            StatusBlock.anchoredPosition = new Vector2(bCombat ? Data.CombatStatusOffsetX : 0f, 0f);
            CenterBlock.anchoredPosition = new Vector2(bCombat ? Data.CombatStorageOffsetX : 0f, 0f);
            if (InfoBlock.gameObject.activeSelf == bCombat) InfoBlock.gameObject.SetActive(!bCombat);
            if (Background.enabled == bCombat) Background.enabled = !bCombat;
            if (bDimmed) ClearHover();
        }

        private void RefreshAll(NetworkPlayer Local, float Now)
        {
            if (Local == null) return;
            Summary.Refresh(Local, Now);
            RefreshStatusTexts(Local);
            RefreshWeaponCells();
            RefreshStorage(Local);
            RefreshInfo();
        }

        private void OnBackClicked()
        {
            UiKeyRouter.Apply(UiKeyRouter.ResolveEsc());
        }
    }
}
