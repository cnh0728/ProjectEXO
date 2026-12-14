using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Save;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public sealed partial class NetworkPlayer
    {
        public byte InventorySlot => PlayerSlot.Value;

        public static event System.Action<int> LocalItemPickedUp;
        public static event System.Action LocalItemUsed;
        public static event System.Action LocalInventoryFull;

        public void ServerNotifyPickup(int ItemId)
        {
            if (IsServer && ItemId > 0 && ItemId <= ushort.MaxValue)
            {
                NotifyPickupRpc((ushort)ItemId);
            }
        }

        [Rpc(SendTo.Owner)]
        private void NotifyPickupRpc(ushort ItemId)
        {
            LocalItemPickedUp?.Invoke(ItemId);
        }

        public void ServerNotifyInventoryFull()
        {
            if (IsServer)
            {
                NotifyInventoryFullRpc();
            }
        }

        [Rpc(SendTo.Owner)]
        private void NotifyInventoryFullRpc()
        {
            LocalInventoryFull?.Invoke();
        }

        public int GetOwnedCount(int ItemId)
        {
            PartyInventory Inventory = PartyInventory.Instance;
            return Inventory != null && Inventory.IsSpawned ? Inventory.GetCount(InventorySlot, ItemId) : 0;
        }

        public bool Owns(int ItemId)
        {
            return InventoryRules.IsOwned(GetOwnedCount(ItemId));
        }

        public bool IsSlotOwned(int Slot)
        {
            ItemData Item = Equipment != null ? Equipment.GetSlotItem(Slot) : null;
            return Item != null && Owns(Item.Id);
        }

        public bool HasWeaponSlotFor(int ItemId)
        {
            return Equipment != null && Equipment.TryGetSlotForItem(ItemId, out _);
        }

        public int CountEquipped(int ItemId)
        {
            return (EquippedItemId == ItemId ? 1 : 0) + CountEquippedAccessory(ItemId);
        }

        public bool TryEquipItem(int ItemId)
        {
            return Equipment != null && Equipment.TryGetSlotForItem(ItemId, out int Slot) && TryEquipSlot(Slot);
        }

        public bool TryEquipSlot(int Slot)
        {
            if (!IsSpawned || !IsOwner || Equipment == null || Slot < 0 || Slot >= Equipment.SlotCount || Combat.bIsDead || !Combat.bCanSwapWeapon)
            {
                return false;
            }

            if (!IsSlotOwned(Slot))
            {
                return false;
            }

            EquippedSlot.Value = (byte)Slot;
            return true;
        }

        private void OnEquippedSlotChanged(byte Previous, byte Current)
        {
            Equipment?.Equip(Current);
            if (IsServer)
            {
                ServerValidateEquip(Current);
            }

            RebuildItemStats();
            if (IsOwner)
            {
                LocalStateChanged?.Invoke();
            }
        }

        private void ServerValidateEquip(byte Slot)
        {
            PartyInventory Inventory = PartyInventory.Instance;
            if (Equipment == null || Inventory == null || !Inventory.IsSpawned)
            {
                return;
            }

            if (!IsSlotOwned(Slot))
            {
                Debug.LogWarning($"[NetworkPlayer] 보유하지 않은 무기 슬롯 {Slot} 장착 감지 (클라이언트 {OwnerClientId}) → 기본 슬롯으로 되돌림 요청", this);
                RevertEquipRpc();
            }
        }

        [Rpc(SendTo.Owner)]
        private void RevertEquipRpc()
        {
            EquippedSlot.Value = 0;
        }

        public bool RequestUseItem(int ItemId)
        {
            if (!IsSpawned || !IsOwner || Combat.bIsDead || ItemId <= 0 || ItemId > ushort.MaxValue || !Owns(ItemId))
            {
                return false;
            }

            UseItemRpc((ushort)ItemId);
            return true;
        }

        [Rpc(SendTo.Server)]
        private void UseItemRpc(ushort ItemId)
        {
            PartyInventory Inventory = PartyInventory.Instance;
            if (Inventory == null || !Inventory.IsSpawned || Health.Value <= 0f)
            {
                return;
            }

            if (!Inventory.TryGetItem(ItemId, out ItemData Item) || !Item.bUsable || Item.Kind != EItemKind.Consumable)
            {
                return;
            }

            if (InventoryRules.IsHealWasted(Health.Value, Combat.CombatConfig.MaxHealth, Item.HealAmount) || !Inventory.ServerTryConsume(InventorySlot, ItemId, 1))
            {
                return;
            }

            float Heal = ItemStatApplier.Apply(Item.HealAmount, EItemStatField.PotionHealBonus, Combat.ItemStats, ResolveProgression());
            Health.Value = InventoryRules.ApplyHeal(Health.Value, Combat.CombatConfig.MaxHealth, Heal);
            NotifyItemUsedRpc();
        }

        public bool RequestDropItem(int ItemId, int Amount)
        {
            if (!IsSpawned || !IsOwner || Combat.bIsDead || ItemId <= 0 || ItemId > ushort.MaxValue || Amount <= 0 || Amount > ushort.MaxValue || !Owns(ItemId))
            {
                return false;
            }

            DropItemRpc((ushort)ItemId, (ushort)Amount);
            return true;
        }

        [Rpc(SendTo.Server)]
        private void DropItemRpc(ushort ItemId, ushort Amount)
        {
            PartyInventory Inventory = PartyInventory.Instance;
            if (Inventory == null || !Inventory.IsSpawned)
            {
                return;
            }

            Inventory.ServerTryDrop(this, ItemId, Amount);
        }

        [Rpc(SendTo.Everyone)]
        private void NotifyItemUsedRpc()
        {
            Feedback?.PlayReplicated(EFeedbackCue.ItemUse);
            if (IsOwner) LocalItemUsed?.Invoke();
        }

        public void ServerApplySnapshot(FPlayerSnapshot Snapshot, FPartySnapshot Party)
        {
            if (!IsServer) return;
            PartyInventory.Instance?.ServerGrantStartingItemsWhenSynchronized(this);
            int Slot = Snapshot.EquippedSlot;
            ItemData SlotItem = Equipment != null ? Equipment.GetSlotItem(Slot) : null;
            if (Slot < 0 || Slot >= 8 || SlotItem == null || !Owns(SlotItem.Id)) Slot = 0;
            ulong SavedChart = unchecked((ulong)Snapshot.SajuChart);
            if (SajuChartRules.TryUnpack(SavedChart, out _, out _))
            {
                SajuChartValue.Value = SavedChart;
            }

            ServerRestoreAccessories(Snapshot.Accessories);
            ApplySnapshotOwnerValuesRpc((byte)Slot);
        }

        [Rpc(SendTo.Owner)]
        private void ApplySnapshotOwnerValuesRpc(byte Slot)
        {
            if (Equipment != null && Slot < Equipment.SlotCount)
            {
                EquippedSlot.Value = Slot;
            }
        }
    }
}
