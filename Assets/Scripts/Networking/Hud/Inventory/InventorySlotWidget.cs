using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectEXO.Networking
{
    public sealed class InventorySlotWidget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Button ClickButton;
        [SerializeField] private Image Background;
        public Sprite FrameSprite => Background != null ? Background.sprite : null;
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
        private float BaseAlpha = 1f;
        private bool bDragDim;
        private const float DragDimFactor = 0.4f;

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
            SetText(CountText, Info.bOwned && Info.Item.MaxStack > 1 ? Info.Count.ToString() : string.Empty);
            if (EquippedMarker != null) EquippedMarker.SetActive(Info.bEquippedByLocal);
            if (SelectionFrame != null) SelectionFrame.enabled = bSelected;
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
