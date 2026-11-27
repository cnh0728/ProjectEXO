using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public sealed partial class NetworkPlayer
    {
        private const float CombatStateInterval = 0.25f;

        public readonly NetworkList<ushort> EquippedAccessories = new NetworkList<ushort>(null, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<bool> InCombat = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly ItemStatSheet ItemSheet = new ItemStatSheet();
        private readonly List<FItemModifierSet> ModifierBuffer = new List<FItemModifierSet>(5);
        private float NextCombatStateTime;

        public int AccessoryCount => EquippedAccessories.Count;
        public int GetAccessoryAt(int Index) => Index >= 0 && Index < EquippedAccessories.Count ? EquippedAccessories[Index] : 0;
        public bool bCanChangeAccessories => IsSpawned && !bIsDead && !InCombat.Value;

        public int AccessorySlotCount
        {
            get
            {
                PartyInventory Inventory = PartyInventory.Instance;
                return Inventory != null && Inventory.IsSpawned ? Inventory.EquipSlotCount : 0;
            }
        }

        public int CountEquippedAccessory(int ItemId)
        {
            int Count = 0;
            for (int I = 0; I < EquippedAccessories.Count; I++)
            {
                if (EquippedAccessories[I] == ItemId)
                {
                    Count++;
                }
            }

            return Count;
        }

        public bool CanEquipAccessory(int ItemId)
        {
            PartyInventory Inventory = PartyInventory.Instance;
            return bCanChangeAccessories && Inventory != null && Inventory.TryGetItem(ItemId, out ItemData Item) && Item.bAccessory
                   && EquippedAccessories.Count < AccessorySlotCount && GetOwnedCount(ItemId) > CountEquippedAccessory(ItemId);
        }

        public bool RequestEquipAccessory(int ItemId)
        {
            if (!IsOwner || ItemId <= 0 || ItemId > ushort.MaxValue || !CanEquipAccessory(ItemId))
            {
                return false;
            }

            EquipAccessoryRpc((ushort)ItemId);
            return true;
        }

        public bool RequestUnequipAccessory(int Index)
        {
            if (!IsOwner || !bCanChangeAccessories || Index < 0 || Index >= EquippedAccessories.Count)
            {
                return false;
            }

            UnequipAccessoryRpc((byte)Index);
            return true;
        }

        [Rpc(SendTo.Server)]
        private void EquipAccessoryRpc(ushort ItemId)
        {
            if (CanEquipAccessory(ItemId))
            {
                EquippedAccessories.Add(ItemId);
            }
        }

        [Rpc(SendTo.Server)]
        private void UnequipAccessoryRpc(byte Index)
        {
            if (bCanChangeAccessories && Index < EquippedAccessories.Count)
            {
                EquippedAccessories.RemoveAt(Index);
            }
        }

        private void ServerRestoreAccessories(int[] Saved)
        {
            EquippedAccessories.Clear();
            if (Saved == null)
            {
                return;
            }

            PartyInventory Inventory = PartyInventory.Instance;
            int Capacity = AccessorySlotCount;
            for (int I = 0; I < Saved.Length && EquippedAccessories.Count < Capacity; I++)
            {
                int Id = Saved[I];
                if (Id > 0 && Id <= ushort.MaxValue && Inventory != null && Inventory.TryGetItem(Id, out ItemData Item) && Item.bAccessory
                    && GetOwnedCount(Id) > CountEquippedAccessory(Id))
                {
                    EquippedAccessories.Add((ushort)Id);
                }
            }
        }

        public int[] CollectAccessories()
        {
            int[] Ids = new int[EquippedAccessories.Count];
            for (int I = 0; I < Ids.Length; I++)
            {
                Ids[I] = EquippedAccessories[I];
            }

            return Ids;
        }

        private void OnAccessoriesSpawn()
        {
            EquippedAccessories.OnListChanged += OnAccessoriesChanged;
            InCombat.OnValueChanged += OnInCombatChanged;
            SajuChartValue.OnValueChanged += OnSajuChartChanged;
            RebuildItemStats();
        }

        private void OnAccessoriesDespawn()
        {
            EquippedAccessories.OnListChanged -= OnAccessoriesChanged;
            InCombat.OnValueChanged -= OnInCombatChanged;
            SajuChartValue.OnValueChanged -= OnSajuChartChanged;
        }

        private void OnAccessoriesChanged(NetworkListEvent<ushort> ChangeEvent)
        {
            RebuildItemStats();
            if (IsOwner)
            {
                LocalStateChanged?.Invoke();
            }
        }

        private void OnInCombatChanged(bool Previous, bool Current)
        {
            if (IsOwner)
            {
                LocalStateChanged?.Invoke();
            }
        }

        private ItemProgressionData ResolveProgression()
        {
            PartyInventory Inventory = PartyInventory.Instance;
            return Inventory != null && Inventory.ItemCatalog != null ? Inventory.ItemCatalog.Progression : null;
        }

        public void RebuildItemStats()
        {
            PartyInventory Inventory = PartyInventory.Instance;
            ItemProgressionData Rules = ResolveProgression();
            ModifierBuffer.Clear();
            for (int I = 0; I < EquippedAccessories.Count; I++)
            {
                if (Inventory != null && Inventory.TryGetItem(EquippedAccessories[I], out ItemData Item))
                {
                    ModifierBuffer.Add(Item.ToModifierSet());
                }
                else
                {
                    ModifierBuffer.Add(default);
                }
            }

            WeaponDefinition Weapon = CurrentWeaponDefinition;
            ItemStatRules.Build(ItemSheet, ModifierBuffer, Weapon != null ? Weapon.Type : EWeaponType.Melee, Rules != null ? Rules.Rates : null);
            Combat.ApplyItemStats(ItemSheet, Rules);
            RebuildPrimarySkill();

            if (IsServer && Health.Value > Combat.CombatConfig.MaxHealth)
            {
                Health.Value = Combat.CombatConfig.MaxHealth;
            }
        }

        private void ServerTickCombatState(float Now)
        {
            if (Now < NextCombatStateTime)
            {
                return;
            }

            NextCombatStateTime = Now + CombatStateInterval;
            bool bNowInCombat = bIsDead;
            for (int I = 0; !bNowInCombat && I < NetworkEnemy.Registry.Count; I++)
            {
                NetworkEnemy Enemy = NetworkEnemy.Registry[I];
                bNowInCombat = Enemy != null && Enemy.ServerIsInCombatWith(this);
            }

            if (InCombat.Value != bNowInCombat)
            {
                InCombat.Value = bNowInCombat;
            }
        }
    }
}
