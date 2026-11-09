using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectEXO.Networking
{
    /// <summary>
    /// [2026-11-08 추가] 물약 행(PF_InventoryPotionRow)과 장비 카드(PF_InventoryEquipCard)가 공용으로 쓰는 카드 위젯.
    /// 표시와 클릭만 담당하고 인벤토리 데이터·네트워크를 모른다 (<see cref="FInventorySlotInfo"/> 값만 받는다).
    /// 프리팹마다 쓰지 않는 필드는 비워 둔다 — 물약 행: 설명·게이지·수량, 장비 카드: 자물쇠·P1/P2 배지.
    /// 게이지 칸은 템플릿 하나를 MaxStack만큼 복제하므로 최대 수량이 데이터(ItemData.MaxStack)에서 바뀌어도 프리팹을 고치지 않는다.
    /// </summary>
    public sealed class InventoryItemCardWidget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("공통")]
        [SerializeField] private Button ClickButton;
        [SerializeField] private Image Background;
        [Tooltip("선택 강조용 테두리 Image (T_UI_SlotSelected). 선택 시에만 켜진다.")]
        [SerializeField] private Image SelectionFrame;
        [Tooltip("마우스 오버용 테두리 Image (T_UI_SlotHover).")]
        [SerializeField] private Image HoverFrame;
        [SerializeField] private Image IconImage;
        [Tooltip("아이콘이 없을 때 이름 앞 글자를 임시로 보여 주는 텍스트.")]
        [SerializeField] private TMP_Text PlaceholderText;
        [SerializeField] private TMP_Text NameText;
        [SerializeField] private CanvasGroup Group;

        [Header("물약 행")]
        [SerializeField] private TMP_Text DescriptionText;
        [Tooltip("게이지 칸이 들어가는 부모 (HorizontalLayoutGroup).")]
        [SerializeField] private RectTransform GaugeRoot;
        [Tooltip("게이지 칸 템플릿 (비활성). MaxStack 개수만큼 복제한다.")]
        [SerializeField] private Image GaugeCellTemplate;
        [Tooltip("현재/최대 수량 텍스트 (예 3/5).")]
        [SerializeField] private TMP_Text CountText;

        [Header("장비 카드")]
        [Tooltip("동료가 점유 중이라 장착할 수 없을 때 켜지는 자물쇠.")]
        [SerializeField] private GameObject LockIcon;
        [Tooltip("내가 장착 중일 때 켜지는 배지 (장착 중). [2026-11-08 변경] 동료 배지는 제거 — 동료 점유는 자물쇠 + 장착 버튼 비활성으로만 표현.")]
        [SerializeField] private GameObject LocalBadge;
        [SerializeField] private TMP_Text LocalBadgeText;

        private readonly System.Collections.Generic.List<Image> GaugeCells = new System.Collections.Generic.List<Image>(8);
        private int BoundItemId;
        private bool bSelected;
        private bool bHovering;
        private Action<int> Clicked;
        // [2026-11-09 추가] 드래그 중 원래 카드를 반투명하게 보이는 상태. 다시 그려도(Bind) 유지된다.
        private float BaseAlpha = 1f;
        private bool bDragDim;
        private const float DragDimFactor = 0.4f;

        /// <summary>[2026-11-09 추가] 드래그 중 원래 카드 반투명 on/off.</summary>
        public void SetDragDim(bool bDim)
        {
            bDragDim = bDim;
            ApplyAlpha();
        }

        private void ApplyAlpha()
        {
            if (Group != null)
            {
                Group.alpha = BaseAlpha * (bDragDim ? DragDimFactor : 1f);
            }
        }

        /// <summary>이 카드가 가리키는 아이템 ID (빈 카드면 0).</summary>
        public int ItemId => BoundItemId;

        private void Awake()
        {
            if (ClickButton != null)
            {
                ClickButton.onClick.AddListener(OnClick);
            }

            if (GaugeCellTemplate != null)
            {
                GaugeCellTemplate.gameObject.SetActive(false);
            }

            RefreshHover();
        }

        public void SetClickHandler(Action<int> Handler)
        {
            Clicked = Handler;
        }

        public void Bind(in FInventorySlotInfo Info, bool bInSelected, InventoryUiTheme Theme, InventoryUiStrings Strings)
        {
            if (Info.Item == null)
            {
                BoundItemId = 0;
                bSelected = false;
                if (SelectionFrame != null) SelectionFrame.enabled = false;
                RefreshHover();
                return;
            }

            BoundItemId = Info.Item.Id;
            bSelected = bInSelected;
            BaseAlpha = Info.bOwned ? 1f : Theme.UnownedAlpha;
            ApplyAlpha();

            string Initial = string.IsNullOrEmpty(Info.Item.DisplayName) ? "?" : Info.Item.DisplayName.Substring(0, 1);
            SetIcon(Info.Item.Icon, Initial);
            if (PlaceholderText != null) PlaceholderText.color = Theme.Text;
            SetText(NameText, Info.Item.DisplayName);
            if (NameText != null) NameText.color = Theme.Text;
            SetText(DescriptionText, Info.Item.ShortDescription);
            if (DescriptionText != null) DescriptionText.color = Theme.TextMuted;

            // 물약: 게이지 칸 = 최대 수량, 채움 = 현재 수량, 텍스트 "현재/최대"
            RebuildGauge(Info.Item.MaxStack, Info.Count, Theme);
            // 물약 행 "현재/최대", 장비 카드 "×보유 수량" (DEC-054: 수량 = 동시에 쓸 수 있는 인원)
            string CountLabel = Info.Item.bEquippable
                ? (Info.bOwned ? string.Format(Strings.EquipCountFormat, Info.Count) : string.Empty)
                : (Info.Item.MaxStack > 1 ? string.Format(Strings.StackFormat, Info.Count, Info.Item.MaxStack) : string.Empty);
            SetText(CountText, CountLabel);
            if (CountText != null) CountText.color = Theme.Text;

            // 장비: [2026-11-08 변경] 내가 장착 중이면 "장착 중" 배지 하나. 동료 점유(남은 사본 없음)는 자물쇠 + 상세 버튼 비활성으로만 보여 준다 (배지 2개가 카드를 넘치던 문제).
            if (LocalBadge != null) LocalBadge.SetActive(Info.bEquippedByLocal);
            if (Info.bEquippedByLocal) SetText(LocalBadgeText, Strings.BadgeEquipped);
            if (LockIcon != null) LockIcon.SetActive(Info.bLockedByPartner);

            if (SelectionFrame != null) SelectionFrame.enabled = bSelected;
            if (ClickButton != null) ClickButton.interactable = true; // 미보유도 선택해서 설명을 볼 수 있게
            RefreshHover();
        }

        private void RebuildGauge(int MaxStack, int Count, InventoryUiTheme Theme)
        {
            if (GaugeRoot == null || GaugeCellTemplate == null)
            {
                return;
            }

            int Wanted = MaxStack > 1 ? MaxStack : 0;
            while (GaugeCells.Count < Wanted)
            {
                Image Cell = Instantiate(GaugeCellTemplate, GaugeRoot);
                Cell.name = $"Cell_{GaugeCells.Count}";
                GaugeCells.Add(Cell);
            }

            for (int I = 0; I < GaugeCells.Count; I++)
            {
                bool bUsed = I < Wanted;
                if (GaugeCells[I].gameObject.activeSelf != bUsed) GaugeCells[I].gameObject.SetActive(bUsed);
                if (bUsed) GaugeCells[I].color = I < Count ? Theme.GaugeFilled : Theme.GaugeEmpty;
            }
        }

        public void OnPointerEnter(PointerEventData EventData)
        {
            bHovering = true;
            RefreshHover();
        }

        public void OnPointerExit(PointerEventData EventData)
        {
            bHovering = false;
            RefreshHover();
        }

        private void OnDisable()
        {
            bHovering = false;
            RefreshHover();
        }

        private void RefreshHover()
        {
            if (HoverFrame != null)
            {
                HoverFrame.enabled = bHovering && BoundItemId > 0 && !bSelected;
            }
        }

        private void SetIcon(Sprite Icon, string Fallback)
        {
            bool bHasIcon = Icon != null;
            if (IconImage != null)
            {
                IconImage.sprite = Icon;
                IconImage.enabled = bHasIcon;
            }

            SetText(PlaceholderText, bHasIcon ? string.Empty : Fallback);
        }

        private static void SetText(TMP_Text Target, string Value)
        {
            if (Target != null && Target.text != Value)
            {
                Target.text = Value;
            }
        }

        private void OnClick()
        {
            if (BoundItemId > 0)
            {
                Clicked?.Invoke(BoundItemId);
            }
        }
    }
}
