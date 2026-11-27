using ProjectEXO.Combat.Data;
using TMPro;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public sealed partial class InventoryView
    {
        private SajuPreviewView SajuPreview;

        private void CreateSajuPreview(TMP_FontAsset Font)
        {
            if (ContentGroup != null)
            {
                SajuPreview = SajuPreviewView.Create((RectTransform)ContentGroup.transform, Font, Strings, Theme, Theme.RadarTopLeft);
                SajuPreview.Hide();
            }
        }

        private void RefreshSajuPreview()
        {
            if (SajuPreview == null)
            {
                return;
            }

            NetworkPlayer Player = NetworkPlayer.Local;
            if (DetailTab == EDetailTab.Saju && bSajuTabEnabled)
            {
                SajuPreview.ShowCurrent(Player);
                return;
            }

            ItemData Item = SelectedItemId > 0 && TryFindInfo(SelectedItemId, out FInventorySlotInfo Info) ? Info.Item : null;
            if (Item != null && Item.bAccessory)
            {
                SajuPreview.ShowItem(Player, Item);
            }
            else
            {
                SajuPreview.Hide();
            }
        }
    }
}
