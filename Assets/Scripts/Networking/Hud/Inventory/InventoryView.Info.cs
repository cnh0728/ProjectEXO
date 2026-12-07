using System.Text;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking
{
    // INV_E10 item info while the pointer is over a cell (no floating tooltip), INV_E11 3-second notice.
    public sealed partial class InventoryView
    {
        private readonly StringBuilder DescriptionText = new StringBuilder(256);
        private TextMeshProUGUI InfoName;
        private TextMeshProUGUI InfoDescription;
        private TextMeshProUGUI InfoEffect;
        private Image InfoIcon;
        private RectTransform NoticeRoot;
        private TextMeshProUGUI NoticeText;
        private float NoticeUntil = float.NegativeInfinity;
        private int HoveredItemId;

        private void BuildInfo()
        {
            InfoName = Label(InfoBlock, "Name", Data.InfoNamePosition, Data.InfoNameSize, Data.InfoNameFontSize, Data.TitleColor, TextAlignmentOptions.MidlineLeft, TitleFont);
            InfoDescription = Label(InfoBlock, "Description", Data.InfoDescriptionPosition, Data.InfoDescriptionSize, Data.InfoBodyFontSize, Data.BodyColor, TextAlignmentOptions.TopLeft, Font);
            InfoEffect = Label(InfoBlock, "Effect", Data.InfoEffectPosition, Data.InfoEffectSize, Data.InfoBodyFontSize, Data.InfoEffectColor, TextAlignmentOptions.TopLeft, Font);
            if (InfoDescription != null) InfoDescription.textWrappingMode = TextWrappingModes.Normal;
            if (InfoEffect != null) InfoEffect.textWrappingMode = TextWrappingModes.Normal;
            RectTransform IconRect = HudWidgets.CreateTopLeftRect(InfoBlock, "Icon", new Vector2(Data.InfoIconPosition.x, -Data.InfoIconPosition.y), new Vector2(Data.InfoIconSize, Data.InfoIconSize));
            InfoIcon = HudWidgets.AddImage(IconRect, Color.white);
            InfoIcon.preserveAspect = true;
            InfoIcon.enabled = false;
        }

        private void BuildNotice()
        {
            NoticeRoot = HudWidgets.CreateTopLeftRect(ScreenRoot, "Notice", new Vector2(Data.NoticePosition.x, -Data.NoticePosition.y), Data.NoticeSize);
            HudWidgets.AddImage(NoticeRoot, Data.NoticeBackColor);
            NoticeText = HudWidgets.CreateLabel(NoticeRoot, "Text", Data.NoticeFontSize, Data.BodyColor, TextAlignmentOptions.Center, 8f);
            SetFont(NoticeText, Font);
            NoticeRoot.gameObject.SetActive(false);
        }

        private void ShowNotice(string Message)
        {
            SetText(NoticeText, Message);
            NoticeUntil = Time.unscaledTime + Data.NoticeSeconds;
            NoticeRoot.gameObject.SetActive(true);
        }

        private void TickNotice(float Now)
        {
            if (NoticeRoot.gameObject.activeSelf && Now >= NoticeUntil) NoticeRoot.gameObject.SetActive(false);
        }

        private void OnWeaponHovered(int Index, bool bEnter)
        {
            SetHover(bEnter && Index >= 0 && Index < WeaponCellItemIds.Length ? WeaponCellItemIds[Index] : 0, bEnter);
        }

        private void OnStorageHovered(int Index, bool bEnter)
        {
            int Previous = HoveredStorage;
            HoveredStorage = bEnter ? Index : (HoveredStorage == Index ? -1 : HoveredStorage);
            if (Previous != HoveredStorage) MarkDirty();
            SetHover(bEnter && TryGetStorageCell(Index, out FStorageCell Cell) ? Cell.ItemId : 0, bEnter);
        }

        private void OnSummaryHovered(int Index, bool bEnter)
        {
            NetworkPlayer Local = NetworkPlayer.Local;
            int ItemId = 0;
            if (bEnter && Local != null) ItemId = Index < 0 ? Local.EquippedItemId : Local.GetAccessoryAt(Index);
            SetHover(ItemId, bEnter);
        }

        private void SetHover(int ItemId, bool bEnter)
        {
            if (!bEnter && ItemId == 0)
            {
                HoveredItemId = 0;
            }
            else if (bEnter)
            {
                HoveredItemId = ItemId;
            }

            RefreshInfo();
        }

        private void ClearHover()
        {
            if (HoveredItemId == 0 && HoveredStorage < 0) return;
            HoveredItemId = 0;
            HoveredStorage = -1;
            RefreshInfo();
        }

        private void RefreshInfo()
        {
            if (InfoBlock == null) return;
            ItemData Item = FindItem(HoveredItemId);
            if (Item == null)
            {
                SetText(InfoName, string.Empty);
                SetText(InfoDescription, string.Empty);
                SetText(InfoEffect, string.Empty);
                InfoIcon.enabled = false;
                return;
            }

            SetText(InfoName, Item.DisplayName);
            SetText(InfoDescription, ColorElementHanja(Item.Description));
            SetText(InfoEffect, Item.bAccessory ? AccessoryEffectText.Describe(Item, NetworkPlayer.Local, Data.EffectStrings) : string.Empty);
            InfoIcon.sprite = Item.Icon;
            InfoIcon.enabled = Item.Icon != null;
        }

        // UI 명세서 10-4 INV_E10: element hanja in the description take their element colour.
        private string ColorElementHanja(string Source)
        {
            if (string.IsNullOrEmpty(Source) || SajuUi == null) return Source ?? string.Empty;
            DescriptionText.Clear().Append(Source);
            for (EFiveElement E = EFiveElement.Wood; E <= EFiveElement.Water; E++)
            {
                string Hanja = SajuUi.GetElementHanja(E);
                if (string.IsNullOrEmpty(Hanja)) continue;
                DescriptionText.Replace(Hanja, "<color=#" + ColorUtility.ToHtmlStringRGBA(SajuUi.GetGlyphColor(E)) + ">" + Hanja + "</color>");
            }

            return DescriptionText.ToString();
        }
    }
}
