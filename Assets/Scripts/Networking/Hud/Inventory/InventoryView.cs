using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectEXO.Networking
{
    /// <summary>
    /// [2026-11-04 추가] 인벤토리 화면 (DESIGN-GAMEPLAY-INV-001 §8). PF_InventoryCanvas 프리팹 루트에 붙는다.
    /// 계층·크기·스프라이트는 에디터에서 만든 실제 프리팹이 가진다 — 이 클래스는 데이터 바인딩(슬롯 목록 채우기), 탭·선택, 사용/장착 버튼 이벤트,
    /// 열기·닫기 페이드만 한다. <see cref="InventoryAccess"/>만 읽고 호출하며 NetworkList·NetworkVariable은 모른다.
    /// 열림/닫힘은 로컬 전용 <see cref="LocalUiFocus"/>를 따른다 (한 플레이어가 열어도 다른 플레이어에는 영향 없음, Time.timeScale 변경 없음).
    /// [2026-11-04 변경] 한국풍 리디자인: 40칸(8×5) 그리드, 탭 스프라이트 전환, 아이템 큰 아이콘·효과 줄, 수량 N/40, 짧은 페이드(unscaled).
    /// </summary>
    public sealed class InventoryView : MonoBehaviour
    {
        [Header("루트")]
        [Tooltip("열림/닫힘에 따라 켜고 끄는 패널 루트 (InventoryPanel). 이 컴포넌트가 붙은 Canvas 오브젝트 자체는 항상 켜 둔다.")]
        [SerializeField] private GameObject PanelRoot;
        [Tooltip("PanelRoot의 CanvasGroup. [2026-11-04 변경] 알파는 건드리지 않고 클릭 허용(interactable/blocksRaycasts)만 제어한다 (알파 중복 적용 방지).")]
        [SerializeField] private CanvasGroup FadeGroup;
        [Header("열기·닫기 연출 (수묵화 먹 번짐)")]
        [Tooltip("먹 번짐 배경(BackgroundDimmer)의 CanvasGroup. 열릴 때 서서히 나타난다.")]
        [SerializeField] private CanvasGroup InkGroup;
        [Tooltip("먹 번짐 배경의 RectTransform. 열릴 때 작게 시작해 번지듯 커진다.")]
        [SerializeField] private RectTransform InkRect;
        [Tooltip("인벤토리 내용(InventoryRoot)의 CanvasGroup. 먹보다 조금 늦게 짧게 나타난다.")]
        [SerializeField] private CanvasGroup ContentGroup;
        [Tooltip("열기·닫기 시간(초, unscaled). 권장 0.2~0.35. 0이면 즉시.")]
        [SerializeField] private float FadeSeconds = 0.3f;
        [Tooltip("먹 번짐이 열릴 때 시작하는 크기 비율 (1이면 크기 변화 없음).")]
        [SerializeField] private float InkStartScale = 0.94f;

        [Header("헤더")]
        [SerializeField] private TMP_Text TitleText;
        [SerializeField] private TMP_Text SubtitleText;
        [SerializeField] private TMP_Text SharedLabelText;
        [SerializeField] private Button AllTabButton;
        [SerializeField] private Button ConsumableTabButton;
        [SerializeField] private Button EquipmentTabButton;
        [SerializeField] private TMP_Text AllTabLabel;
        [SerializeField] private TMP_Text ConsumableTabLabel;
        [SerializeField] private TMP_Text EquipmentTabLabel;
        [SerializeField] private Sprite TabIdleSprite;
        [SerializeField] private Sprite TabActiveSprite;
        [SerializeField] private TMP_Text CurrencyText;

        [Header("슬롯 영역")]
        [Tooltip("슬롯이 자식으로 들어가는 Grid (GridLayoutGroup 8열).")]
        [SerializeField] private RectTransform SlotGrid;
        [SerializeField] private InventorySlotWidget SlotPrefab;
        [Tooltip("아이템이 적어도 이 칸 수만큼 슬롯을 만든다 (시안: 8열 × 5행 = 40칸).")]
        [SerializeField] private int MinSlotCount = 40;
        [SerializeField] private TMP_Text SlotCountText;

        [Header("상세 패널")]
        [SerializeField] private Image ItemIconImage;
        [SerializeField] private TMP_Text ItemNameText;
        [SerializeField] private TMP_Text ItemKindText;
        [SerializeField] private TMP_Text ItemDescriptionText;
        [SerializeField] private TMP_Text ItemCountText;
        [Tooltip("아이템 효과 줄 (하트 아이콘 + 텍스트). 효과가 없는 아이템이면 숨긴다.")]
        [SerializeField] private GameObject ItemEffectRoot;
        [SerializeField] private TMP_Text ItemEffectText;
        [SerializeField] private Button ActionButton;
        [SerializeField] private TMP_Text ActionLabel;

        [Header("푸터")]
        [SerializeField] private TMP_Text ControlsText;

        [Header("문자열·색 (한 곳에서 관리)")]
        [SerializeField] private InventoryUiStrings Strings = new InventoryUiStrings();
        [SerializeField] private InventoryUiTheme Theme = new InventoryUiTheme();

        private readonly List<InventorySlotWidget> SlotPool = new List<InventorySlotWidget>(40);
        private readonly List<FInventorySlotInfo> Infos = new List<FInventorySlotInfo>(16);
        private InventoryAccess Access;
        private EInventoryTab Tab = EInventoryTab.All;
        private int SelectedItemId;
        private bool bDirty;
        private bool bWarnedNoEventSystem;
        private float FadeTarget;
        /// <summary>0(닫힘)~1(열림). 먹 알파·크기·내용 알파가 모두 이 값 하나에서 계산된다.</summary>
        private float Progress;

        private void Awake()
        {
            Access = new InventoryAccess();
            Access.Changed += MarkDirty;

            BindButton(AllTabButton, () => SetTab(EInventoryTab.All));
            BindButton(ConsumableTabButton, () => SetTab(EInventoryTab.Consumable));
            BindButton(EquipmentTabButton, () => SetTab(EInventoryTab.Equipment));
            BindButton(ActionButton, OnActionClicked);
            ApplyStaticStrings();
        }

        private void OnEnable()
        {
            LocalUiFocus.InventoryOpenChanged += OnOpenChanged;
            ApplyOpenState(LocalUiFocus.bInventoryOpen, true);
        }

        private void OnDisable()
        {
            LocalUiFocus.InventoryOpenChanged -= OnOpenChanged;
        }

        private void OnDestroy()
        {
            if (Access != null)
            {
                Access.Changed -= MarkDirty;
                Access.Dispose();
                Access = null;
            }
        }

        private static void BindButton(Button Target, UnityEngine.Events.UnityAction Handler)
        {
            if (Target != null)
            {
                Target.onClick.AddListener(Handler);
            }
        }

        private void OnOpenChanged(bool bOpen)
        {
            ApplyOpenState(bOpen, false);
        }

        private void ApplyOpenState(bool bOpen, bool bImmediate)
        {
            FadeTarget = bOpen ? 1f : 0f;
            if (FadeGroup != null)
            {
                // 닫는 중에는 클릭을 받지 않는다 (페이드 아웃 동안 슬롯이 눌리는 것 방지)
                FadeGroup.interactable = bOpen;
                FadeGroup.blocksRaycasts = bOpen;
            }

            if (bOpen && PanelRoot != null)
            {
                PanelRoot.SetActive(true);
            }

            if (FadeSeconds <= 0f || bImmediate)
            {
                Progress = FadeTarget;
                ApplyProgress(Progress);
                if (PanelRoot != null) PanelRoot.SetActive(bOpen);
            }

            if (!bOpen)
            {
                return;
            }

            if (!bWarnedNoEventSystem && EventSystem.current == null)
            {
                bWarnedNoEventSystem = true;
                Debug.LogWarning("[InventoryView] 씬에 EventSystem이 없어 버튼을 클릭할 수 없습니다 (EventSystem + InputSystemUIInputModule 필요).", this);
            }

            Access.Refresh();
            bDirty = true; // 열 때마다 최신 상태로 다시 그린다
        }

        private void MarkDirty()
        {
            bDirty = true;
        }

        private void Update()
        {
            // 먹 번짐 열기·닫기 연출. Time.timeScale·게임 진행과 무관하게 unscaled 시간으로만 움직인다 (코루틴 없음).
            if (Mathf.Approximately(Progress, FadeTarget))
            {
                return;
            }

            float Step = FadeSeconds <= 0f ? 1f : Time.unscaledDeltaTime / FadeSeconds;
            Progress = Mathf.MoveTowards(Progress, FadeTarget, Step);
            ApplyProgress(Progress);
            if (FadeTarget <= 0f && Progress <= 0f && PanelRoot != null)
            {
                PanelRoot.SetActive(false);
            }
        }

        /// <summary>
        /// 진행도 T(0~1)에서 각 레이어를 계산한다. 먹은 부드러운 곡선으로 나타나며 살짝 퍼지고, 내용은 먹이 20% 진행된 뒤부터 짧게 나타난다.
        /// 닫을 때는 같은 곡선을 거꾸로 따라가므로 내용이 먼저 사라지고 먹이 서서히 걷힌다. 각 CanvasGroup 알파는 한 곳에서만 쓰므로 중복 적용이 없다.
        /// </summary>
        private void ApplyProgress(float T)
        {
            float Smooth = T * T * (3f - 2f * T);
            if (InkGroup != null) InkGroup.alpha = Smooth;
            if (InkRect != null) InkRect.localScale = Vector3.one * Mathf.Lerp(InkStartScale, 1f, Smooth);
            if (ContentGroup != null) ContentGroup.alpha = Mathf.Clamp01((T - 0.2f) / 0.55f);
        }

        private void LateUpdate()
        {
            // 한 프레임에 여러 번 바뀌어도 한 번만 다시 그린다. 닫혀 있으면 그리지 않는다 (열 때 다시 그림).
            if (!bDirty || !LocalUiFocus.bInventoryOpen)
            {
                return;
            }

            bDirty = false;
            Rebuild();
        }

        private void ApplyStaticStrings()
        {
            SetText(TitleText, Strings.Title);
            SetText(SubtitleText, Strings.Subtitle);
            SetText(SharedLabelText, Strings.SharedLabel);
            SetText(AllTabLabel, Strings.TabAll);
            SetText(ConsumableTabLabel, Strings.TabConsumable);
            SetText(EquipmentTabLabel, Strings.TabEquipment);
            SetText(ControlsText, Strings.Controls);
        }

        private void SetTab(EInventoryTab NewTab)
        {
            if (Tab == NewTab)
            {
                return;
            }

            Tab = NewTab;
            SelectedItemId = 0;
            Rebuild();
        }

        private void OnSlotClicked(int ItemId)
        {
            SelectedItemId = ItemId;
            Rebuild();
        }

        private void OnActionClicked()
        {
            if (Access == null || SelectedItemId <= 0 || !TryFindInfo(SelectedItemId, out FInventorySlotInfo Info))
            {
                return;
            }

            if (Info.bCanUse)
            {
                Access.RequestUse(Info.Item.Id);
            }
            else if (Info.bCanEquip)
            {
                Access.RequestEquip(Info.Item.Id);
            }
            // 결과(수량·장착 상태)는 호스트/소유자 값이 바뀐 뒤 Changed 이벤트로 돌아와 다시 그려진다
        }

        private bool TryFindInfo(int ItemId, out FInventorySlotInfo Result)
        {
            for (int I = 0; I < Infos.Count; I++)
            {
                if (Infos[I].Item != null && Infos[I].Item.Id == ItemId)
                {
                    Result = Infos[I];
                    return true;
                }
            }

            Result = default;
            return false;
        }

        private void Rebuild()
        {
            if (Access == null)
            {
                return;
            }

            Access.BuildSlots(Tab, Infos);
            if ((SelectedItemId <= 0 || !TryFindInfo(SelectedItemId, out _)) && Infos.Count > 0)
            {
                SelectedItemId = Infos[0].Item.Id; // 선택이 없거나 사라졌으면 첫 항목
            }

            int Needed = Mathf.Max(MinSlotCount, Infos.Count);
            EnsureSlotPool(Needed);
            for (int I = 0; I < SlotPool.Count; I++)
            {
                InventorySlotWidget Slot = SlotPool[I];
                bool bUsed = I < Needed;
                if (Slot.gameObject.activeSelf != bUsed)
                {
                    Slot.gameObject.SetActive(bUsed);
                }

                if (!bUsed)
                {
                    continue;
                }

                if (I < Infos.Count)
                {
                    FInventorySlotInfo Info = Infos[I];
                    Slot.Bind(in Info, Info.Item.Id == SelectedItemId, Theme);
                }
                else
                {
                    Slot.BindEmpty(Theme);
                }
            }

            RefreshDetail();
            RefreshTabs();
            SetText(CurrencyText, string.Format(Strings.CurrencyFormat, Access.Currency));
            SetText(SlotCountText, string.Format(Strings.SlotCountFormat, Access.CountOwnedKinds(), MinSlotCount));
        }

        private void EnsureSlotPool(int Count)
        {
            if (SlotPrefab == null || SlotGrid == null)
            {
                return;
            }

            while (SlotPool.Count < Count)
            {
                InventorySlotWidget Slot = Instantiate(SlotPrefab, SlotGrid);
                Slot.name = $"Slot_{SlotPool.Count:00}";
                Slot.SetClickHandler(OnSlotClicked);
                SlotPool.Add(Slot);
            }
        }

        private void RefreshDetail()
        {
            if (SelectedItemId <= 0 || !TryFindInfo(SelectedItemId, out FInventorySlotInfo Info) || Info.Item == null)
            {
                SetText(ItemNameText, Strings.NoSelection);
                SetText(ItemKindText, string.Empty);
                SetText(ItemDescriptionText, string.Empty);
                SetText(ItemCountText, string.Empty);
                SetIcon(null);
                if (ItemEffectRoot != null) ItemEffectRoot.SetActive(false);
                SetAction(Strings.ActionUnavailable, false);
                return;
            }

            ItemData Item = Info.Item;
            SetText(ItemNameText, Item.DisplayName);
            SetText(ItemKindText, Strings.KindName(Item.Kind));
            SetText(ItemDescriptionText, Item.Description);
            SetText(ItemCountText, Info.bOwned ? string.Format(Strings.CountFormat, Info.Count) : Strings.NotOwned);
            SetIcon(Item.Icon);

            // 효과 줄: 회복약처럼 HP를 회복하는 소모품만. 값은 ItemData(DA_Item_*)에서 읽는다 — 하드코딩 없음.
            bool bHasEffect = Item.Kind == EItemKind.Consumable && Item.HealAmount > 0f;
            if (ItemEffectRoot != null) ItemEffectRoot.SetActive(bHasEffect);
            if (bHasEffect) SetText(ItemEffectText, string.Format(Strings.EffectHealFormat, Mathf.RoundToInt(Item.HealAmount)));

            if (Item.Kind == EItemKind.Consumable)
            {
                SetAction(Strings.ActionUse, Info.bCanUse);
            }
            else if (Item.Kind == EItemKind.Equipment)
            {
                SetAction(Info.bEquippedByLocal ? Strings.ActionEquipped : Strings.ActionEquip, Info.bCanEquip);
            }
            else
            {
                SetAction(Strings.ActionUnavailable, false);
            }
        }

        private void SetIcon(Sprite Icon)
        {
            if (ItemIconImage != null)
            {
                ItemIconImage.sprite = Icon;
                ItemIconImage.enabled = Icon != null;
            }
        }

        private void SetAction(string Label, bool bInteractable)
        {
            SetText(ActionLabel, Label);
            if (ActionButton != null)
            {
                ActionButton.interactable = bInteractable;
            }
        }

        private void RefreshTabs()
        {
            TintTab(AllTabButton, AllTabLabel, Tab == EInventoryTab.All);
            TintTab(ConsumableTabButton, ConsumableTabLabel, Tab == EInventoryTab.Consumable);
            TintTab(EquipmentTabButton, EquipmentTabLabel, Tab == EInventoryTab.Equipment);
        }

        /// <summary>선택된 탭은 밝은 황동 스프라이트 + 어두운 글씨, 나머지는 어두운 목재 스프라이트 + 옅은 글씨.</summary>
        private void TintTab(Button Target, TMP_Text Label, bool bActive)
        {
            if (Target != null && Target.targetGraphic is Image TabImage)
            {
                Sprite Wanted = bActive ? TabActiveSprite : TabIdleSprite;
                if (Wanted != null && TabImage.sprite != Wanted)
                {
                    TabImage.sprite = Wanted;
                }
            }

            if (Label != null)
            {
                Label.color = bActive ? Theme.TabTextActive : Theme.TabTextIdle;
            }
        }

        private static void SetText(TMP_Text Target, string Value)
        {
            if (Target != null && Target.text != Value)
            {
                Target.text = Value;
            }
        }
    }
}
