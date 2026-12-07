using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Networking
{
    // Read-only lookups for the tutorial's in-inventory bubble (DEC-145 TUT04); the tutorial never drives the inventory.
    public sealed partial class InventoryView
    {
        // No selection or equip button any more (UI 명세서 10장): the bubble always points at the cell itself.
        public int TutorialSelectedItemId => 0;

        public RectTransform TutorialActionRect => null;

        public RectTransform FindTutorialItemRect(int ItemId)
        {
            if (ItemId <= 0 || !bBuilt) return null;
            for (int I = 0; I < WeaponCellItemIds.Length; I++)
            {
                if (WeaponCellItemIds[I] == ItemId) return WeaponCells[I].Root;
            }

            int Fallback = -1;
            for (int I = 0; I < StorageCells.Count && I < StorageViews.Length; I++)
            {
                if (StorageCells[I].ItemId != ItemId) continue;
                if (!StorageCells[I].bEquipped) return StorageViews[I].Root;
                if (Fallback < 0) Fallback = I;
            }

            return Fallback >= 0 ? StorageViews[Fallback].Root : null;
        }

        // The picked-up accessory first; otherwise any stored accessory with a copy not yet equipped.
        public int FindTutorialAccessory(int Preferred)
        {
            int Fallback = 0;
            for (int I = 0; I < StorageCells.Count; I++)
            {
                if (StorageCells[I].bEquipped) continue;
                ItemData Item = FindItem(StorageCells[I].ItemId);
                if (Item == null || !Item.bAccessory) continue;
                if (Item.Id == Preferred) return Preferred;
                if (Fallback == 0) Fallback = Item.Id;
            }

            return Fallback;
        }
    }
}
