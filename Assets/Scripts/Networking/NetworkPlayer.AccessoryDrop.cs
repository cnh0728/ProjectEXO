using ProjectEXO.Combat.Core;
using Unity.Netcode;

namespace ProjectEXO.Networking
{
    // UI 명세서 10-4 INV_E04·E09·E12: click an equipped copy to unequip it, confirm to drop an equipped copy (host unequips then drops in one step).
    public sealed partial class NetworkPlayer
    {
        public bool RequestUnequipAccessoryItem(int ItemId)
        {
            int Index = FindLastAccessoryIndex(ItemId);
            return Index >= 0 && RequestUnequipAccessory(Index);
        }

        public bool RequestDropEquippedAccessory(int ItemId)
        {
            if (!IsOwner || !bCanChangeAccessories || ItemId <= 0 || ItemId > ushort.MaxValue
                || !InventoryStorageRules.CanDropEquippedCopy(GetOwnedCount(ItemId), CountEquippedAccessory(ItemId)))
            {
                return false;
            }

            DropEquippedAccessoryRpc((ushort)ItemId);
            return true;
        }

        [Rpc(SendTo.Server)]
        private void DropEquippedAccessoryRpc(ushort ItemId)
        {
            PartyInventory Inventory = PartyInventory.Instance;
            int Index = FindLastAccessoryIndex(ItemId);
            if (Inventory == null || !Inventory.IsSpawned || !bCanChangeAccessories || Index < 0
                || !InventoryStorageRules.CanDropEquippedCopy(GetOwnedCount(ItemId), CountEquippedAccessory(ItemId)))
            {
                return;
            }

            EquippedAccessories.RemoveAt(Index);
            if (!Inventory.ServerTryDrop(this, ItemId, 1))
            {
                EquippedAccessories.Insert(Index, ItemId);
            }
        }

        private int FindLastAccessoryIndex(int ItemId)
        {
            for (int I = EquippedAccessories.Count - 1; I >= 0; I--)
            {
                if (EquippedAccessories[I] == ItemId) return I;
            }

            return -1;
        }
    }
}
