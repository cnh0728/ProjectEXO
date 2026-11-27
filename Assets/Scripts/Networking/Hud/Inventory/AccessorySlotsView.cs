using ProjectEXO.Combat.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking
{
    public sealed class AccessorySlotsView : MonoBehaviour
    {
        private const int MaxSlots = 5;
        private const float CellSize = 80f;
        private const float CellSpacing = 10f;

        private TMP_Text Header;
        private TMP_Text LockText;
        private readonly Image[] Frames = new Image[MaxSlots];
        private readonly Image[] Icons = new Image[MaxSlots];
        private readonly TMP_Text[] Rates = new TMP_Text[MaxSlots];
        private InventoryUiStrings Strings;
        private InventoryUiTheme Theme;
        private System.Action<int> SelectItem;

        public static AccessorySlotsView Create(RectTransform Parent, TMP_FontAsset Font, Sprite FrameSprite, InventoryUiStrings InStrings, InventoryUiTheme InTheme, System.Action<int> OnSelectItem)
        {
            RectTransform Root = NewRect("AccessorySlots", Parent);
            Root.anchorMin = Root.anchorMax = Root.pivot = new Vector2(0f, 1f);
            Root.anchoredPosition = new Vector2(96f, -880f);
            Root.sizeDelta = new Vector2(1020f, 130f);

            AccessorySlotsView View = Root.gameObject.AddComponent<AccessorySlotsView>();
            View.Strings = InStrings;
            View.Theme = InTheme;
            View.SelectItem = OnSelectItem;
            View.Header = NewText(Root, "Header", Font, 26f, new Vector2(0f, 0f), new Vector2(300f, 36f), TextAlignmentOptions.MidlineLeft);
            View.LockText = NewText(Root, "Lock", Font, 24f, new Vector2(320f, 0f), new Vector2(600f, 36f), TextAlignmentOptions.MidlineLeft);
            for (int I = 0; I < MaxSlots; I++)
            {
                RectTransform Cell = NewRect("Slot" + I, Root);
                Cell.anchorMin = Cell.anchorMax = Cell.pivot = new Vector2(0f, 1f);
                Cell.anchoredPosition = new Vector2(I * (CellSize + CellSpacing), -40f);
                Cell.sizeDelta = new Vector2(CellSize, CellSize);
                Image Frame = Cell.gameObject.AddComponent<Image>();
                Frame.sprite = FrameSprite;
                Frame.type = FrameSprite != null ? Image.Type.Sliced : Image.Type.Simple;
                View.Frames[I] = Frame;

                RectTransform IconRt = NewRect("Icon", Cell);
                IconRt.anchorMin = Vector2.zero;
                IconRt.anchorMax = Vector2.one;
                IconRt.offsetMin = new Vector2(8f, 14f);
                IconRt.offsetMax = new Vector2(-8f, -4f);
                Image Icon = IconRt.gameObject.AddComponent<Image>();
                Icon.preserveAspect = true;
                Icon.raycastTarget = false;
                View.Icons[I] = Icon;

                View.Rates[I] = NewText(Cell, "Rate", Font, 18f, new Vector2(0f, -CellSize + 20f), new Vector2(CellSize, 20f), TextAlignmentOptions.Center);
                int Index = I;
                Button Click = Cell.gameObject.AddComponent<Button>();
                Click.onClick.AddListener(() => View.OnSlotClicked(Index));
            }

            return View;
        }

        public void Refresh()
        {
            NetworkPlayer Player = NetworkPlayer.Local;
            PartyInventory Inventory = PartyInventory.Instance;
            bool bReady = Player != null && Player.IsSpawned && Inventory != null && Inventory.IsSpawned;
            int Open = bReady ? Player.AccessorySlotCount : 0;
            int Used = bReady ? Player.AccessoryCount : 0;
            Header.text = string.Format(Strings.AccessoryHeaderFormat, Used, Open);
            Header.color = Theme.Text;
            LockText.text = bReady && Player.InCombat.Value ? Strings.AccessoryCombatLocked : string.Empty;
            LockText.color = Theme.TextMuted;

            for (int I = 0; I < MaxSlots; I++)
            {
                bool bOpen = I < Open;
                bool bFilled = I < Used;
                ItemData Item = null;
                if (bFilled)
                {
                    Inventory.TryGetItem(Player.GetAccessoryAt(I), out Item);
                }

                Frames[I].color = bOpen ? Color.white : new Color(1f, 1f, 1f, 0.25f);
                Icons[I].enabled = Item != null && Item.Icon != null;
                Icons[I].sprite = Item != null ? Item.Icon : null;
                Rates[I].color = Theme.TextMuted;
                Rates[I].text = Item == null ? string.Empty : DescribeRate(Player, I);
            }
        }

        private string DescribeRate(NetworkPlayer Player, int Index)
        {
            Combat.Core.ItemStatSheet Sheet = Player.CombatController.ItemStats;
            if (!Sheet.IsItemActive(Index))
            {
                return Strings.AccessoryWeaponOff;
            }

            float Rate = Sheet.GetItemRate(Index);
            return Rate <= 0f ? Strings.AccessoryNoEffect : string.Format(Strings.AccessoryRateFormat, Mathf.RoundToInt(Rate * 100f));
        }

        private void OnSlotClicked(int Index)
        {
            NetworkPlayer Player = NetworkPlayer.Local;
            if (Player == null || Index >= Player.AccessoryCount)
            {
                return;
            }

            SelectItem?.Invoke(Player.GetAccessoryAt(Index));
            Player.RequestUnequipAccessory(Index);
        }

        private static RectTransform NewRect(string Name, Transform Parent)
        {
            GameObject Go = new GameObject(Name, typeof(RectTransform));
            Go.layer = Parent.gameObject.layer;
            Go.transform.SetParent(Parent, false);
            return (RectTransform)Go.transform;
        }

        private static TMP_Text NewText(RectTransform Parent, string Name, TMP_FontAsset Font, float Size, Vector2 Position, Vector2 SizeDelta, TextAlignmentOptions Align)
        {
            RectTransform Rt = NewRect(Name, Parent);
            Rt.anchorMin = Rt.anchorMax = Rt.pivot = new Vector2(0f, 1f);
            Rt.anchoredPosition = Position;
            Rt.sizeDelta = SizeDelta;
            TextMeshProUGUI Label = Rt.gameObject.AddComponent<TextMeshProUGUI>();
            Label.font = Font;
            Label.fontSize = Size;
            Label.alignment = Align;
            Label.richText = true;
            Label.raycastTarget = false;
            Label.enableWordWrapping = false;
            return Label;
        }
    }
}
