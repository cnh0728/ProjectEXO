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
    /// <summary>
    /// [2026-11-04 추가] 인벤토리 화면 (DESIGN-GAMEPLAY-INV-001 §8). PF_InventoryCanvas 프리팹 루트에 붙는다.
    /// 계층·크기·스프라이트는 에디터에서 만든 실제 프리팹이 가진다 — 이 클래스는 데이터 바인딩, 선택, 사용/장착 버튼 이벤트, 열기·닫기 페이드만 한다.
    /// <see cref="InventoryAccess"/>만 읽고 호출하며 NetworkList·NetworkVariable은 모른다.
    /// 열림/닫힘은 로컬 전용 <see cref="LocalUiFocus"/>를 따른다 (한 플레이어가 열어도 다른 플레이어에는 영향 없음, Time.timeScale 변경 없음).
    /// [2026-11-04 변경] 한국풍 리디자인: 40칸 그리드, 짧은 페이드(unscaled).
    /// [2026-11-08 변경] 탭(전체/소모품/장비)·엽전 표시 제거. 왼쪽 패널을 섹션 3개(물약 → 장비 → 획득 아이템)로 재구성하고,
    /// 헤더에 P1 나 / P2 동료 칩, 장비 카드에 사용자 배지, 상세 패널에 "아이템 정보 / 우리 사주" 탭을 뒀다.
    /// 우리 사주 탭은 프리팹에서 <see cref="SajuTabButton"/> 오브젝트를 비활성화하면 레이아웃을 깨지 않고 사라진다 (검토 중인 선택 기능).
    /// </summary>
    public sealed class InventoryView : MonoBehaviour
    {
        private enum EDetailTab : byte { Item = 0, Saju = 1 }

        /// <summary>우리 사주 탭의 파티원 한 명 텍스트 묶음.</summary>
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
        private EDetailTab DetailTab = EDetailTab.Item;
        private bool bSajuTabEnabled;
        private int SelectedItemId;
        private bool bDirty;
        private bool bWarnedNoEventSystem;
        private float FadeTarget;
        /// <summary>0(닫힘)~1(열림). 먹 알파·크기·내용 알파가 모두 이 값 하나에서 계산된다.</summary>
        private float Progress;

        // [2026-11-09 추가] 아이템 드래그 상태 (로컬 UI 전용)
        private InventoryDragSource ActiveDragSource;
        private int DragItemId;
        private RectTransform GhostRect;
        private Canvas GhostCanvas;

        private void Awake()
        {
            Access = new InventoryAccess();
            Access.Changed += MarkDirty;

            // 우리 사주 탭은 프리팹에서 오브젝트를 꺼 두는 것만으로 제거된다 (레이아웃 그룹이 남은 탭을 채운다)
            bSajuTabEnabled = SajuTabButton != null && SajuTabButton.gameObject.activeSelf;
            BindButton(ItemTabButton, () => SetDetailTab(EDetailTab.Item));
            BindButton(SajuTabButton, () => SetDetailTab(EDetailTab.Saju));
            BindButton(ActionButton, OnActionClicked);
            ApplyStaticStrings();
        }

        private void OnEnable()
        {
            LocalUiFocus.InventoryOpenChanged += OnOpenChanged;
            LocalUiFocus.ItemDragCancelRequested += CancelItemDrag; // [2026-11-09 추가] 드래그 중 Esc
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
                CancelItemDrag(); // [2026-11-09 추가] 닫히면 진행 중인 드래그를 취소한다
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
            // 닫혀 있으면 그리지 않는다 (열 때 다시 그림).
            if (!LocalUiFocus.bInventoryOpen)
            {
                return;
            }

            // [2026-11-08 추가] 동료 장착·오행·닉네임은 변경 이벤트가 없어 열려 있는 동안만 서명 비교로 감지한다 (바뀌면 Changed → bDirty).
            Access.PollRemoteState();

            // 한 프레임에 여러 번 바뀌어도 한 번만 다시 그린다.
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
                DetailTab = EDetailTab.Item; // 아이템을 고르면 아이템 정보 탭으로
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
            // 결과(수량·장착 상태)는 호스트/소유자 값이 바뀐 뒤 Changed 이벤트로 돌아와 다시 그려진다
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
                // 선택이 없거나 사라졌으면 화면 순서대로 첫 항목 (물약 → 장비 → 획득)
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
        }

        /// <summary>[2026-11-08 추가] 격자 칸 수: 데이터(PartyInventory.LootSlotCapacity)가 있으면 그 값, 없으면 표시 기본값.</summary>
        private int LootCapacity => Access != null && Access.LootSlotCapacity > 0 ? Access.LootSlotCapacity : MinSlotCount;

        /// <summary>카드 풀을 목록 수만큼 맞추고 바인딩한다 (물약 행·장비 카드 공용). 종류가 늘어도 프리팹 복제만 늘어난다.</summary>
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
                AttachDragSource(Card.gameObject, () => Card.ItemId, Card.SetDragDim); // [2026-11-09 추가]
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
                AttachDragSource(Slot.gameObject, () => Slot.ItemId, Slot.SetDragDim); // [2026-11-09 추가]
                SlotPool.Add(Slot);
            }
        }

        // ---- [2026-11-09 추가] 아이템 드래그 드롭 ----
        // 좌클릭 드래그 → 고스트 이미지가 커서를 따라다니고 원래 칸은 반투명. 인벤토리 영역 밖에서 놓으면 DropAmountPerDrag개 드롭 요청(호스트가 스폰·차감),
        // 영역 안·화면 밖에서 놓거나 Esc면 아무 일도 없다 (슬롯 이동 기능은 없음). 실제 드롭 로직은 InventoryAccess.DropItem 하나로 모았다.

        private static void AttachDragSource(GameObject Target, Func<int> GetItemId, Action<bool> ApplyDim, InventoryView Owner)
        {
            InventoryDragSource Source = Target.GetComponent<InventoryDragSource>();
            if (Source == null)
            {
                Source = Target.AddComponent<InventoryDragSource>();
            }

            Source.Init(Owner, GetItemId, ApplyDim);
        }

        private void AttachDragSource(GameObject Target, Func<int> GetItemId, Action<bool> ApplyDim)
        {
            AttachDragSource(Target, GetItemId, ApplyDim, this);
        }

        // 연결이 없으면 영역 밖 판정이 불가능하므로 드롭하지 않는다 (InventoryRoot는 전체 화면이라 대신 쓸 수 없다)
        private RectTransform Boundary => DropBoundary;

        /// <summary>드래그를 시작한다. 빈 칸이거나 드롭할 수 없는 아이템(DropPrefab 없음·장착 중인 장비·사망)이면 false.</summary>
        public bool BeginItemDrag(InventoryDragSource Source, int ItemId, PointerEventData EventData)
        {
            if (Access == null || DragItemId > 0 || ItemId <= 0 || !TryFindInfo(ItemId, out FInventorySlotInfo Info) || Info.Item == null || !Info.bCanDrop)
            {
                return false;
            }

            Canvas OwnCanvas = GetComponentInParent<Canvas>();
            GhostCanvas = OwnCanvas != null ? OwnCanvas.rootCanvas : null;
            if (GhostCanvas == null)
            {
                return false;
            }

            DragItemId = ItemId;
            ActiveDragSource = Source;
            Source.SetDim(true);
            CreateGhost(Info.Item);
            MoveGhost(EventData);
            LocalUiFocus.SetItemDragging(true);
            return true;
        }

        public void UpdateItemDrag(PointerEventData EventData)
        {
            if (DragItemId > 0)
            {
                MoveGhost(EventData);
            }
        }

        /// <summary>놓았다: 인벤토리 영역 밖(화면 안)이면 드롭 요청, 아니면 취소와 같다. Esc로 이미 취소됐으면 아무것도 하지 않는다.</summary>
        public void EndItemDrag(PointerEventData EventData)
        {
            if (DragItemId <= 0)
            {
                return;
            }

            int ItemId = DragItemId;
            Camera EventCamera = GhostCanvas != null && GhostCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? GhostCanvas.worldCamera : null;
            RectTransform Area = Boundary;
            bool bInsideScreen = EventData.position.x >= 0f && EventData.position.y >= 0f && EventData.position.x <= Screen.width && EventData.position.y <= Screen.height;
            bool bOutside = bInsideScreen && Area != null && !RectTransformUtility.RectangleContainsScreenPoint(Area, EventData.position, EventCamera);
            ClearItemDrag();
            if (bOutside && Access != null)
            {
                Access.DropItem(ItemId, DropAmountPerDrag);
                // 결과(수량 감소)는 호스트가 목록을 바꾼 뒤 Changed 이벤트로 돌아와 다시 그려진다
            }
        }

        /// <summary>드래그를 취소하고 원래 상태로 되돌린다 (Esc·인벤토리 닫힘·칸 비활성화). 진행 중이 아니면 아무것도 하지 않는다.</summary>
        public void CancelItemDrag()
        {
            if (DragItemId > 0)
            {
                ClearItemDrag();
            }
        }

        private void ClearItemDrag()
        {
            DragItemId = 0;
            if (ActiveDragSource != null)
            {
                ActiveDragSource.SetDim(false);
            }

            ActiveDragSource = null;
            if (GhostRect != null)
            {
                Destroy(GhostRect.gameObject);
                GhostRect = null;
            }

            LocalUiFocus.SetItemDragging(false);
        }

        /// <summary>최상위 Canvas의 마지막 자식으로 만든다 — 다른 UI에 가려지지 않고 레이캐스트도 받지 않는다. 아이콘이 없으면 이름 첫 글자.</summary>
        private void CreateGhost(ItemData Item)
        {
            GameObject GhostObject = new GameObject("InventoryDragGhost", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            GhostRect = (RectTransform)GhostObject.transform;
            GhostRect.SetParent(GhostCanvas.transform, false);
            GhostRect.SetAsLastSibling();
            GhostRect.sizeDelta = new Vector2(GhostSize, GhostSize);
            CanvasGroup Group = GhostObject.GetComponent<CanvasGroup>();
            Group.alpha = 0.85f;
            Group.blocksRaycasts = false;
            Group.interactable = false;
            Image Picture = GhostObject.GetComponent<Image>();
            Picture.raycastTarget = false;
            Picture.preserveAspect = true;
            if (Item.Icon != null)
            {
                Picture.sprite = Item.Icon;
                return;
            }

            Picture.color = Theme.Selected;
            GameObject LabelObject = new GameObject("Initial", typeof(RectTransform), typeof(TextMeshProUGUI));
            RectTransform LabelRect = (RectTransform)LabelObject.transform;
            LabelRect.SetParent(GhostRect, false);
            LabelRect.anchorMin = Vector2.zero;
            LabelRect.anchorMax = Vector2.one;
            LabelRect.offsetMin = Vector2.zero;
            LabelRect.offsetMax = Vector2.zero;
            TextMeshProUGUI Label = LabelObject.GetComponent<TextMeshProUGUI>();
            Label.raycastTarget = false;
            if (ItemNameText != null)
            {
                Label.font = ItemNameText.font; // 프로젝트 폰트(한글)를 상세 패널 텍스트에서 빌려 쓴다
            }

            Label.alignment = TextAlignmentOptions.Center;
            Label.fontSize = GhostSize * 0.5f;
            Label.color = Theme.Text;
            Label.text = string.IsNullOrEmpty(Item.DisplayName) ? "?" : Item.DisplayName.Substring(0, 1);
        }

        private void MoveGhost(PointerEventData EventData)
        {
            if (GhostRect == null || GhostCanvas == null)
            {
                return;
            }

            Camera EventCamera = GhostCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? GhostCanvas.worldCamera : null;
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)GhostCanvas.transform, EventData.position, EventCamera, out Vector3 World))
            {
                GhostRect.position = World;
            }
        }

        /// <summary>[2026-11-08 추가] 우상단 칩: 내 슬롯 번호 "P1 나", 동료 "P2 동료" (동료 미접속이면 대기 문구).</summary>
        private void RefreshHeader()
        {
            FPartyMemberInfo Local = Access.GetLocalMember();
            FPartyMemberInfo Partner = Access.GetPartnerMember();
            SetText(LocalChipText, Local.bPresent ? string.Format(Strings.MemberLocalFormat, Local.Slot) : Strings.Unknown);
            SetText(PartnerChipText, Partner.bPresent ? string.Format(Strings.MemberPartnerFormat, Partner.Slot) : Strings.MemberPartnerAbsent);
            if (LocalChipText != null) LocalChipText.color = Theme.Selected;
            if (PartnerChipText != null) PartnerChipText.color = Partner.bPresent ? Theme.Text : Theme.TextMuted;
        }

        private void RefreshDetail()
        {
            if (SelectedItemId <= 0 || !TryFindInfo(SelectedItemId, out FInventorySlotInfo Info) || Info.Item == null)
            {
                SetText(ItemNameText, Strings.NoSelection);
                SetText(ItemKindText, string.Empty);
                SetText(ItemDescriptionText, string.Empty);
                SetIcon(null);
                if (ItemEffectRoot != null) ItemEffectRoot.SetActive(false);
                SetAction(Strings.ActionUnavailable, false);
                return;
            }

            ItemData Item = Info.Item;
            SetText(ItemNameText, Item.DisplayName);
            SetText(ItemKindText, Strings.KindName(Item.Kind));
            SetText(ItemDescriptionText, Info.bOwned || Item.Kind == EItemKind.Consumable ? Item.Description : $"{Strings.NotOwned}\n{Item.Description}");
            SetIcon(Item.Icon);

            // 효과 줄: 회복약처럼 HP를 회복하는 소모품만. 값은 ItemData(DA_Item_*)와 공유 수량에서 읽는다 — 하드코딩 없음.
            bool bHeal = Item.Kind == EItemKind.Consumable && Item.HealAmount > 0f;
            bool bEquipInfo = Item.bEquippable && Info.bOwned; // [2026-11-08 추가] DEC-054: 장비는 "보유 N · 사용 중 M"
            if (ItemEffectRoot != null) ItemEffectRoot.SetActive(bHeal || bEquipInfo);
            if (ItemEffectIcon != null) ItemEffectIcon.SetActive(bHeal);
            if (bHeal) SetText(ItemEffectText, string.Format(Strings.EffectHealFormat, Mathf.RoundToInt(Item.HealAmount), Info.Count, Item.MaxStack));
            else if (bEquipInfo) SetText(ItemEffectText, string.Format(Strings.EffectEquipFormat, Info.Count, Info.HolderCount));

            if (Item.Kind == EItemKind.Consumable)
            {
                SetAction(Strings.ActionUse, Info.bCanUse);
            }
            else if (Item.Kind == EItemKind.Equipment)
            {
                string Label = Info.bEquippedByLocal ? Strings.ActionEquipped : Info.bLockedByPartner ? Strings.ActionLockedByPartner : Strings.ActionEquip;
                SetAction(Label, Info.bCanEquip);
            }
            else
            {
                SetAction(Strings.ActionUnavailable, false);
            }
        }

        /// <summary>[2026-11-08 추가] 상세 패널 탭 전환 + 우리 사주 페이지 채우기. 값이 없으면 "미정".</summary>
        private void RefreshDetailTabs()
        {
            bool bSaju = DetailTab == EDetailTab.Saju && bSajuTabEnabled;
            if (ItemInfoPage != null && ItemInfoPage.activeSelf == bSaju) ItemInfoPage.SetActive(!bSaju);
            if (SajuPage != null && SajuPage.activeSelf != bSaju) SajuPage.SetActive(bSaju);
            TintTab(ItemTabButton, ItemTabLabel, !bSaju);
            TintTab(SajuTabButton, SajuTabLabel, bSaju);

            if (!bSaju)
            {
                return;
            }

            FillMember(LocalMember, Access.GetLocalMember(), Strings.MemberLocalFormat);
            FillMember(PartnerMember, Access.GetPartnerMember(), Strings.MemberPartnerFormat);
        }

        private void FillMember(FSajuMemberTexts Texts, FPartyMemberInfo Member, string TitleFormat)
        {
            if (Texts == null)
            {
                return;
            }

            SetText(Texts.Title, Member.bPresent ? string.Format(TitleFormat, Member.Slot) : (Member.bIsLocal ? Strings.Unknown : Strings.MemberPartnerAbsent));
            SetText(Texts.Nickname, string.Format(Strings.SajuLineFormat, Strings.SajuNicknameLabel, Member.bPresent && !string.IsNullOrEmpty(Member.Nickname) ? Member.Nickname : Strings.Unknown));
            SetText(Texts.Element, string.Format(Strings.SajuLineFormat, Strings.SajuElementLabel, Member.bPresent ? Strings.ElementName(Member.Element) : Strings.Unknown));
            SetText(Texts.Skill, string.Format(Strings.SajuLineFormat, Strings.SajuSkillLabel, Member.bPresent ? Strings.SkillName(Member.PrimarySkill) : Strings.Unknown));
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
