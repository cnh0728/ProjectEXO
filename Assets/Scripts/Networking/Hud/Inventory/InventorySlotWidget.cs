using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectEXO.Networking
{
    /// <summary>
    /// [2026-11-04 추가] 인벤토리 슬롯 1칸 (PF_InventorySlot에 붙는다). 표시와 클릭만 담당한다 — 인벤토리 데이터·네트워크를 모른다
    /// (<see cref="FInventorySlotInfo"/> 값만 받는다). 아트팀이 프리팹의 모양을 바꿔도 이 필드 연결만 유지하면 로직은 그대로다.
    /// 상태: 보유 / 미보유(반투명) / 선택(금빛 테두리) / 마우스 오버(밝은 테두리) / 로컬 장착 중(마커) / 빈 칸.
    /// [2026-11-04 변경] 슬롯 배경은 스프라이트(T_UI_Slot)가 질감을 가지므로 코드가 배경색을 덮어쓰지 않는다. 오버 효과 추가.
    /// </summary>
    public sealed class InventorySlotWidget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Button ClickButton;
        [SerializeField] private Image Background;
        [Tooltip("선택 강조용 테두리 Image (T_UI_SlotSelected). 선택 시에만 켜진다.")]
        [SerializeField] private Image SelectionFrame;
        [Tooltip("마우스 오버용 테두리 Image (T_UI_SlotHover). 선택되지 않은 아이템 칸에 오버할 때 켜진다.")]
        [SerializeField] private Image HoverFrame;
        [SerializeField] private Image IconImage;
        [Tooltip("아이콘이 없을 때 이름 앞 글자를 임시로 보여 주는 텍스트.")]
        [SerializeField] private TMP_Text PlaceholderText;
        [SerializeField] private TMP_Text CountText;
        [Tooltip("로컬 플레이어가 장착 중일 때 켜지는 표시 (선택).")]
        [SerializeField] private GameObject EquippedMarker;
        [SerializeField] private CanvasGroup Group;

        private int BoundItemId;
        private bool bSelected;
        private bool bHovering;
        private Action<int> Clicked;
        // [2026-11-09 추가] 드래그 중 원래 슬롯을 반투명하게 보이는 상태. 다시 그려도(Bind) 유지된다.
        private float BaseAlpha = 1f;
        private bool bDragDim;
        private const float DragDimFactor = 0.4f;

        /// <summary>[2026-11-09 추가] 드래그 중 원래 슬롯 반투명 on/off.</summary>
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

        /// <summary>이 칸이 가리키는 아이템 ID (빈 칸이면 0).</summary>
        public int ItemId => BoundItemId;

        private void Awake()
        {
            if (ClickButton != null)
            {
                ClickButton.onClick.AddListener(OnClick);
            }

            RefreshHover();
        }

        public void SetClickHandler(Action<int> Handler)
        {
            Clicked = Handler;
        }

        /// <summary>빈 칸으로 만든다 (최소 칸 수를 채우는 용도). 빈 칸은 배경의 전통 문양만 보인다.</summary>
        public void BindEmpty(InventoryUiTheme Theme)
        {
            BoundItemId = 0;
            bSelected = false;
            BaseAlpha = 1f;
            ApplyAlpha();
            SetIcon(null, string.Empty);
            SetText(CountText, string.Empty);
            if (EquippedMarker != null) EquippedMarker.SetActive(false);
            if (SelectionFrame != null) SelectionFrame.enabled = false;
            if (ClickButton != null) ClickButton.interactable = false;
            RefreshHover();
        }

        public void Bind(in FInventorySlotInfo Info, bool bInSelected, InventoryUiTheme Theme)
        {
            if (Info.Item == null)
            {
                BindEmpty(Theme);
                return;
            }

            BoundItemId = Info.Item.Id;
            bSelected = bInSelected;
            BaseAlpha = Info.bOwned ? 1f : Theme.UnownedAlpha;
            ApplyAlpha();

            string Initial = string.IsNullOrEmpty(Info.Item.DisplayName) ? "?" : Info.Item.DisplayName.Substring(0, 1);
            SetIcon(Info.Item.Icon, Initial);
            if (PlaceholderText != null) PlaceholderText.color = Theme.Text;
            if (CountText != null) CountText.color = Theme.Text;
            // 수량: 소모품만 의미가 있다 (무기는 보유 여부뿐이라 숫자를 숨긴다)
            SetText(CountText, Info.bOwned && Info.Item.MaxStack > 1 ? Info.Count.ToString() : string.Empty);
            if (EquippedMarker != null) EquippedMarker.SetActive(Info.bEquippedByLocal);
            if (SelectionFrame != null) SelectionFrame.enabled = bSelected;
            // 미보유 칸도 선택해서 설명을 볼 수 있게 클릭은 허용한다
            if (ClickButton != null) ClickButton.interactable = true;
            RefreshHover();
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
