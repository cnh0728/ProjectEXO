using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    [DisallowMultipleComponent]
    public sealed class QuickSlotView : MonoBehaviour
    {
        [Tooltip("이 칸에 놓을 아이템 (회복약 = DA_Item_Potion). 아이콘·사용 경로는 이 데이터를 그대로 쓴다.")]
        [SerializeField] private ItemData Item;
        [Tooltip("사용 키 표시에 쓸 입력 액션 (Player/UseItem). 키 글자는 바인딩에서 읽는다.")]
        [SerializeField] private InputActionReference UseAction;
        [Tooltip("키 글자를 읽을 컨트롤 스킴 그룹. 비우면 모든 바인딩을 이어서 보여 준다.")]
        [SerializeField] private string BindingGroup = "Keyboard&Mouse";
        [SerializeField] private Canvas RootCanvas;
        [SerializeField] private Button SlotButton;
        [SerializeField] private Image Icon;
        [SerializeField] private TMP_Text KeyLabel;
        [SerializeField] private TMP_Text CountLabel;
        [SerializeField] private Canvas CountCanvas;
        [SerializeField] private Canvas CheatIndicatorCanvas;
        [SerializeField] private Color UsableTint = Color.white;
        [SerializeField] private Color EmptyTint = new Color(0.35f, 0.35f, 0.35f, 0.85f);
        [SerializeField] private Color UsableCountColor = Color.white;
        [SerializeField] private Color EmptyCountColor = new Color(0.6f, 0.6f, 0.6f, 1f);

        private readonly InventoryAccess Access = new InventoryAccess();
        private int ShownCount = -1;
        private int ShownUsable = -1;
        private int ShownVisible = -1;

        public int DisplayedCount => ShownCount;
        public bool bDisplayedUsable => ShownUsable == 1;

        private void Awake()
        {
            if (Icon != null && Item != null)
            {
                Icon.sprite = Item.Icon;
            }

            if (KeyLabel != null && UseAction != null && UseAction.action != null)
            {
                KeyLabel.text = string.IsNullOrEmpty(BindingGroup)
                    ? UseAction.action.GetBindingDisplayString()
                    : UseAction.action.GetBindingDisplayString(InputBinding.MaskByGroup(BindingGroup));
            }

            if (SlotButton != null)
            {
                SlotButton.onClick.AddListener(OnSlotClicked);
            }

#if !(UNITY_EDITOR || DEVELOPMENT_BUILD)
            if (CheatIndicatorCanvas != null)
            {
                CheatIndicatorCanvas.gameObject.SetActive(false);
                CheatIndicatorCanvas = null;
            }
#endif
        }

        private void OnEnable()
        {
            Access.Changed += Refresh;
            NetworkPlayer.LocalStateChanged += OnLocalStateChanged;
            BossAttackPauseCheat.AnyStateChanged += RefreshCheatIndicator;
            CinematicScreen.ActiveChanged += OnCinematicChanged;
            Access.Refresh();
            Refresh();
            RefreshCheatIndicator();
        }

        private void OnDisable()
        {
            Access.Changed -= Refresh;
            NetworkPlayer.LocalStateChanged -= OnLocalStateChanged;
            BossAttackPauseCheat.AnyStateChanged -= RefreshCheatIndicator;
            CinematicScreen.ActiveChanged -= OnCinematicChanged;
            Access.Dispose();
        }

        private void OnDestroy()
        {
            if (SlotButton != null)
            {
                SlotButton.onClick.RemoveListener(OnSlotClicked);
            }
        }

        private void Update()
        {
            if (ShownVisible != 1)
            {
                Access.Refresh();
                Refresh();
            }
        }

        private void OnLocalStateChanged()
        {
            Access.Refresh();
            Refresh();
        }

        private void OnCinematicChanged(bool bActive)
        {
            Refresh();
        }

        private void OnSlotClicked()
        {
            if (Item != null && ShownUsable == 1)
            {
                Access.RequestUse(Item.Id);
            }
        }

        public void Refresh()
        {
            bool bVisible = ShouldShow(Access.bIsReady, CinematicScreen.bActive);
            SetVisible(bVisible);
            if (!bVisible || Item == null)
            {
                return;
            }

            FInventorySlotInfo Info = Access.GetSlotInfo(Item);
            Apply(Info.Count, Info.bCanUse);
        }

        public static bool ShouldShow(bool bInventoryReady, bool bCinematicActive)
        {
            return bInventoryReady && !bCinematicActive;
        }

        public void Apply(int Count, bool bCanUse)
        {
            if (Count != ShownCount && CountLabel != null)
            {
                ShownCount = Count;
                CountLabel.SetText("{0}", Count);
            }

            int Usable = bCanUse ? 1 : 0;
            if (Usable == ShownUsable)
            {
                return;
            }

            ShownUsable = Usable;
            if (Icon != null) Icon.color = bCanUse ? UsableTint : EmptyTint;
            if (CountLabel != null) CountLabel.color = bCanUse ? UsableCountColor : EmptyCountColor;
            if (SlotButton != null) SlotButton.interactable = bCanUse;
        }

        private void SetVisible(bool bVisible)
        {
            int Visible = bVisible ? 1 : 0;
            if (Visible == ShownVisible)
            {
                return;
            }

            ShownVisible = Visible;
            if (RootCanvas != null) RootCanvas.enabled = bVisible;
            if (CountCanvas != null) CountCanvas.enabled = bVisible;
            RefreshCheatIndicator();
        }

        private void RefreshCheatIndicator()
        {
            if (CheatIndicatorCanvas != null)
            {
                CheatIndicatorCanvas.enabled = ShownVisible == 1 && BossAttackPauseCheat.bAnyPaused;
            }
        }
    }
}
