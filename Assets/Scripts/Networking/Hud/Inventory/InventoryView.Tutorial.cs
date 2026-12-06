using UnityEngine;

namespace ProjectEXO.Networking
{
    // Read-only lookups for the tutorial's in-inventory bubble (DEC-145 TUT04); the tutorial never drives the inventory.
    public sealed partial class InventoryView
    {
        public int TutorialSelectedItemId => SelectedItemId;

        public RectTransform TutorialActionRect => ActionButton != null && ActionButton.gameObject.activeInHierarchy ? (RectTransform)ActionButton.transform : null;

        public RectTransform FindTutorialItemRect(int ItemId)
        {
            if (ItemId <= 0) return null;
            for (int I = 0; I < EquipmentPool.Count; I++)
            {
                if (EquipmentPool[I].gameObject.activeInHierarchy && EquipmentPool[I].ItemId == ItemId) return (RectTransform)EquipmentPool[I].transform;
            }

            for (int I = 0; I < SlotPool.Count; I++)
            {
                if (SlotPool[I].gameObject.activeInHierarchy && SlotPool[I].ItemId == ItemId) return (RectTransform)SlotPool[I].transform;
            }

            return null;
        }

        // The picked-up accessory first; otherwise any owned accessory with a copy not yet equipped.
        public int FindTutorialAccessory(int Preferred)
        {
            int Fallback = 0;
            for (int I = 0; I < LootInfos.Count; I++)
            {
                FInventorySlotInfo Info = LootInfos[I];
                if (Info.Item == null || !Info.Item.bAccessory || Info.Count <= Info.EquippedAccessoryCount) continue;
                if (Info.Item.Id == Preferred) return Preferred;
                if (Fallback == 0) Fallback = Info.Item.Id;
            }

            return Fallback;
        }
    }
}
