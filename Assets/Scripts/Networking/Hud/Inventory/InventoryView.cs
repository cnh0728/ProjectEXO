using System;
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
    public sealed partial class InventoryView : MonoBehaviour
    {
        private enum EDetailTab : byte { Item = 0, Saju = 1 }

        [Serializable]
        private sealed class FSajuMemberTexts
        {
            public TMP_Text Title;
            public TMP_Text Nickname;
            public TMP_Text Element;
            public TMP_Text Skill;
        }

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
        [Tooltip("우상단 'P1 나' 칩 텍스트.")]
        [SerializeField] private TMP_Text LocalChipText;
        [Tooltip("우상단 'P2 동료' 칩 텍스트.")]
        [SerializeField] private TMP_Text PartnerChipText;

        [Header("섹션 1 — 물약 (둘이 함께 사용)")]
        [SerializeField] private TMP_Text PotionHeaderText;
        [Tooltip("물약 행이 자식으로 들어가는 부모 (VerticalLayoutGroup).")]
        [SerializeField] private RectTransform PotionListRoot;
        [SerializeField] private InventoryItemCardWidget PotionRowPrefab;

        [Header("섹션 2 — 장비 (한 번에 한 명만 사용)")]
        [SerializeField] private TMP_Text EquipmentHeaderText;
        [Tooltip("장비 카드가 자식으로 들어가는 부모 (GridLayoutGroup 2열).")]
        [SerializeField] private RectTransform EquipmentRowRoot;
        [SerializeField] private InventoryItemCardWidget EquipmentCardPrefab;

        [Header("섹션 3 — 획득 아이템 (격자)")]
        [SerializeField] private TMP_Text LootHeaderText;
        [Tooltip("슬롯이 자식으로 들어가는 Grid (GridLayoutGroup 10열).")]
        [SerializeField] private RectTransform SlotGrid;
        [SerializeField] private InventorySlotWidget SlotPrefab;
        [Tooltip("[2026-11-08 변경] 격자 칸 수의 출처는 PartyInventory.LootSlotCapacity(데이터)다. 이 값은 인벤토리가 아직 스폰되지 않았을 때의 표시용 기본값 (10열 × 1행 = 10칸).")]
        [SerializeField] private int MinSlotCount = 10;
        [SerializeField] private TMP_Text SlotCountText;

        [Header("상세 패널 — 탭")]
        [SerializeField] private Button ItemTabButton;
        [Tooltip("우리 사주 탭. 이 오브젝트를 비활성화하면 탭과 페이지가 사라지고 아이템 정보만 남는다.")]
        [SerializeField] private Button SajuTabButton;
        [SerializeField] private TMP_Text ItemTabLabel;
        [SerializeField] private TMP_Text SajuTabLabel;
        [SerializeField] private Sprite TabIdleSprite;
        [SerializeField] private Sprite TabActiveSprite;
        [SerializeField] private GameObject ItemInfoPage;
        [SerializeField] private GameObject SajuPage;

        [Header("상세 패널 — 아이템 정보")]
        [Tooltip("선택 아이템 큰 아이콘 (선택, 비워도 됨).")]
        [SerializeField] private Image ItemIconImage;
        [SerializeField] private TMP_Text ItemNameText;
        [SerializeField] private TMP_Text ItemKindText;
        [SerializeField] private TMP_Text ItemDescriptionText;
        [Tooltip("아이템 효과 줄 (하트 아이콘 + 텍스트). 효과가 없는 아이템이면 숨긴다.")]
        [SerializeField] private GameObject ItemEffectRoot;
        [SerializeField] private TMP_Text ItemEffectText;
        [Tooltip("[2026-11-08 추가] 효과 줄의 하트 아이콘. 회복 효과일 때만 켜고 장비 보유 줄에서는 끈다.")]
        [SerializeField] private GameObject ItemEffectIcon;
        [SerializeField] private Button ActionButton;
        [SerializeField] private TMP_Text ActionLabel;

        [Header("상세 패널 — 우리 사주")]
        [SerializeField] private FSajuMemberTexts LocalMember = new FSajuMemberTexts();
        [SerializeField] private FSajuMemberTexts PartnerMember = new FSajuMemberTexts();

        [Header("푸터")]
        [SerializeField] private TMP_Text ControlsText;

        [Header("문자열·색 (한 곳에서 관리)")]
        [SerializeField] private InventoryUiStrings Strings = new InventoryUiStrings();
        [SerializeField] private InventoryUiTheme Theme = new InventoryUiTheme();

        [Header("아이템 드롭 (드래그)")]
        [Tooltip("[2026-11-09 추가] 인벤토리 패널 영역 (물약·장비·획득 아이템 패널 + 상세 패널을 감싸는 빈 RectTransform). 이 영역 밖에 놓으면 드롭한다. 비어 있으면 드롭하지 않는다.")]
        [SerializeField] private RectTransform DropBoundary;
        [Tooltip("[2026-11-09 추가] 드래그 고스트 이미지 한 변 크기 (캔버스 단위).")]
        [SerializeField] private float GhostSize = 72f;
        [Tooltip("[2026-11-09 추가] 드래그해서 놓을 때 한 번에 드롭하는 개수. 지금은 항상 1 — 절반·전량 드롭은 이 값(또는 호출 수량)만 바꿔 붙인다.")]
        [SerializeField] private int DropAmountPerDrag = 1;

        private readonly List<InventoryItemCardWidget> PotionPool = new List<InventoryItemCardWidget>(4);
        private readonly List<InventoryItemCardWidget> EquipmentPool = new List<InventoryItemCardWidget>(4);
        private readonly List<InventorySlotWidget> SlotPool = new List<InventorySlotWidget>(40);
        private readonly List<FInventorySlotInfo> PotionInfos = new List<FInventorySlotInfo>(4);
        private readonly List<FInventorySlotInfo> EquipmentInfos = new List<FInventorySlotInfo>(4);
        private readonly List<FInventorySlotInfo> LootInfos = new List<FInventorySlotInfo>(16);
        private InventoryAccess Access;
        private AccessorySlotsView AccessorySlots;
        private ItemNoticeToast Notice;
        private EDetailTab DetailTab = EDetailTab.Item;
        private bool bSajuTabEnabled;
        private int SelectedItemId;
        private bool bDirty;
        private bool bWarnedNoEventSystem;
        private float FadeTarget;
        private float Progress;

        private void Awake()
        {
            Access = new InventoryAccess();
            Access.Changed += MarkDirty;

            bSajuTabEnabled = SajuTabButton != null && SajuTabButton.gameObject.activeSelf;
            BindButton(ItemTabButton, () => SetDetailTab(EDetailTab.Item));
            BindButton(SajuTabButton, () => SetDetailTab(EDetailTab.Saju));
            BindButton(ActionButton, OnActionClicked);
            ApplyStaticStrings();
            CreateAccessoryWidgets();
        }

        private void CreateAccessoryWidgets()
        {
            TMP_FontAsset Font = LootHeaderText != null ? LootHeaderText.font : null;
            if (ContentGroup != null)
            {
                Sprite Frame = SlotPrefab != null ? SlotPrefab.FrameSprite : null;
                AccessorySlots = AccessorySlotsView.Create((RectTransform)ContentGroup.transform, Font, Frame, Strings, Theme, OnSlotClicked);
            }

            CreateSajuPreview(Font);

            if (transform is RectTransform Root)
            {
                Notice = ItemNoticeToast.Create(Root, Font, Strings, Theme);
            }
        }

        private void OnEnable()
        {
            LocalUiFocus.InventoryOpenChanged += OnOpenChanged;
            LocalUiFocus.ItemDragCancelRequested += CancelItemDrag;
            ApplyOpenState(LocalUiFocus.bInventoryOpen, true);
        }

        private void OnDisable()
        {
            LocalUiFocus.InventoryOpenChanged -= OnOpenChanged;
            LocalUiFocus.ItemDragCancelRequested -= CancelItemDrag;
            CancelItemDrag();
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
                CancelItemDrag();
                return;
            }

            if (!bWarnedNoEventSystem && EventSystem.current == null)
            {
                bWarnedNoEventSystem = true;
                Debug.LogWarning("[InventoryView] 씬에 EventSystem이 없어 버튼을 클릭할 수 없습니다 (EventSystem + InputSystemUIInputModule 필요).", this);
            }

            Access.Refresh();
            bDirty = true;
        }

        private void MarkDirty()
        {
            bDirty = true;
        }

        private void Update()
        {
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

        private void ApplyProgress(float T)
        {
            float Smooth = T * T * (3f - 2f * T);
            if (InkGroup != null) InkGroup.alpha = Smooth;
            if (InkRect != null) InkRect.localScale = Vector3.one * Mathf.Lerp(InkStartScale, 1f, Smooth);
            if (ContentGroup != null) ContentGroup.alpha = Mathf.Clamp01((T - 0.2f) / 0.55f);
        }

        private void LateUpdate()
        {
            if (!LocalUiFocus.bInventoryOpen)
            {
                return;
            }

            Access.PollRemoteState();

            if (!bDirty)
            {
                return;
            }

            bDirty = false;
            Rebuild();
        }

        private void ApplyStaticStrings()
        {
            SetText(TitleText, Strings.Title);
            SetText(PotionHeaderText, SectionHeader(EInventorySection.Potion));
            SetText(EquipmentHeaderText, SectionHeader(EInventorySection.Equipment));
            SetText(LootHeaderText, SectionHeader(EInventorySection.Loot));
            SetText(ItemTabLabel, Strings.DetailTabItem);
            SetText(SajuTabLabel, Strings.DetailTabSaju);
            SetText(ControlsText, Strings.Controls);
            if (LocalMember != null) SetText(LocalMember.Title, string.Empty);
            if (PartnerMember != null) SetText(PartnerMember.Title, string.Empty);
        }

        private string SectionHeader(EInventorySection Section)
        {
            string Hint = Strings.SectionHint(Section);
            return string.IsNullOrEmpty(Hint)
                ? $"<b>{Strings.SectionTitle(Section)}</b>"
                : string.Format(Strings.SectionHeaderFormat, Strings.SectionTitle(Section), Hint, Theme.MutedHex);
        }

        private void SetDetailTab(EDetailTab NewTab)
        {
            if (NewTab == EDetailTab.Saju && !bSajuTabEnabled)
            {
                NewTab = EDetailTab.Item;
            }

            if (DetailTab == NewTab)
            {
                return;
            }

            DetailTab = NewTab;
            Rebuild();
        }

        private void OnSlotClicked(int ItemId)
        {
            SelectedItemId = ItemId;
            if (DetailTab != EDetailTab.Item)
            {
                DetailTab = EDetailTab.Item;
            }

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
            else if (Info.bCanEquipAccessory)
            {
                NetworkPlayer.Local?.RequestEquipAccessory(Info.Item.Id);
            }
        }

        private bool TryFindInfo(int ItemId, out FInventorySlotInfo Result)
        {
            return TryFindIn(PotionInfos, ItemId, out Result) || TryFindIn(EquipmentInfos, ItemId, out Result) || TryFindIn(LootInfos, ItemId, out Result);
        }

        private static bool TryFindIn(List<FInventorySlotInfo> Infos, int ItemId, out FInventorySlotInfo Result)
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

            Access.BuildSection(EInventorySection.Potion, PotionInfos);
            Access.BuildSection(EInventorySection.Equipment, EquipmentInfos);
            Access.BuildSection(EInventorySection.Loot, LootInfos);
            if (SelectedItemId <= 0 || !TryFindInfo(SelectedItemId, out _))
            {
                SelectedItemId = PotionInfos.Count > 0 ? PotionInfos[0].Item.Id
                    : EquipmentInfos.Count > 0 ? EquipmentInfos[0].Item.Id
                    : LootInfos.Count > 0 ? LootInfos[0].Item.Id : 0;
            }

            BindCards(PotionPool, PotionRowPrefab, PotionListRoot, PotionInfos, "PotionRow");
            BindCards(EquipmentPool, EquipmentCardPrefab, EquipmentRowRoot, EquipmentInfos, "EquipCard");
            int Capacity = LootCapacity;
            BindLootSlots(Capacity);
            RefreshHeader();
            RefreshDetail();
            RefreshDetailTabs();
            SetText(SlotCountText, string.Format(Strings.SlotCountFormat, Access.CountOwnedKinds(EInventorySection.Loot), Capacity));
            if (AccessorySlots != null) AccessorySlots.Refresh();
        }

        private int LootCapacity => Access != null && Access.LootSlotCapacity > 0 ? Access.LootSlotCapacity : MinSlotCount;

        private void BindCards(List<InventoryItemCardWidget> Pool, InventoryItemCardWidget Prefab, RectTransform Root, List<FInventorySlotInfo> Infos, string NamePrefix)
        {
            if (Prefab == null || Root == null)
            {
                return;
            }

            while (Pool.Count < Infos.Count)
            {
                InventoryItemCardWidget Card = Instantiate(Prefab, Root);
                Card.name = $"{NamePrefix}_{Pool.Count:00}";
                Card.SetClickHandler(OnSlotClicked);
                AttachDragSource(Card.gameObject, () => Card.ItemId, Card.SetDragDim);
                Pool.Add(Card);
            }

            for (int I = 0; I < Pool.Count; I++)
            {
                bool bUsed = I < Infos.Count;
                if (Pool[I].gameObject.activeSelf != bUsed)
                {
                    Pool[I].gameObject.SetActive(bUsed);
                }

                if (bUsed)
                {
                    FInventorySlotInfo Info = Infos[I];
                    Pool[I].Bind(in Info, Info.Item.Id == SelectedItemId, Theme, Strings);
                }
            }
        }

        private void BindLootSlots(int Capacity)
        {
            int Needed = Mathf.Max(Capacity, LootInfos.Count);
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

                if (I < LootInfos.Count)
                {
                    FInventorySlotInfo Info = LootInfos[I];
                    Slot.Bind(in Info, Info.Item.Id == SelectedItemId, Theme);
                }
                else
                {
                    Slot.BindEmpty(Theme);
                }
            }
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
                AttachDragSource(Slot.gameObject, () => Slot.ItemId, Slot.SetDragDim);
                SlotPool.Add(Slot);
            }
        }

        private void RefreshHeader()
        {
            FPartyMemberInfo Local = Access.GetLocalMember();
            FPartyMemberInfo Partner = Access.GetPartnerMember();
            SetText(LocalChipText, Local.bPresent ? string.Format(Strings.MemberLocalFormat, Local.Slot) : Strings.Unknown);
            SetText(PartnerChipText, Partner.bPresent ? string.Format(Strings.MemberPartnerFormat, Partner.Slot) : Strings.MemberPartnerAbsent);
            if (LocalChipText != null) LocalChipText.color = Theme.Selected;
            if (PartnerChipText != null) PartnerChipText.color = Partner.bPresent ? Theme.Text : Theme.TextMuted;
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
