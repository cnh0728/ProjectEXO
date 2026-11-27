using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using Unity.Netcode;

namespace ProjectEXO.Networking
{
    public struct FInventorySlotInfo
    {
        public ItemData Item;
        public int Count;
        public bool bOwned;
        public bool bEquippedByLocal;
        public bool bEquippedByPartner;
        public int LocalSlot;
        public int PartnerSlot;
        public bool bLockedByPartner;
        public int HolderCount;
        public bool bCanUse;
        public bool bCanEquip;
        public int DroppableCount;
        public bool bCanDrop;
        public int EquippedAccessoryCount;
        public bool bCanEquipAccessory;
    }

    public struct FPartyMemberInfo
    {
        public bool bPresent;
        public bool bIsLocal;
        public int Slot;
        public string Nickname;
        public EFiveElement Element;
        public EPlayerSkill PrimarySkill;
    }

    public sealed class InventoryAccess : IDisposable
    {
        private PartyInventory Subscribed;
        private bool bSubscribedLocal;
        private int LastRemoteSignature;

        public event Action Changed;

        private static PartyInventory Inventory => PartyInventory.Instance;
        private static NetworkPlayer LocalPlayer => NetworkPlayer.Local;

        public bool bIsReady => Inventory != null && Inventory.IsSpawned && LocalPlayer != null && LocalPlayer.IsSpawned;

        public void Refresh()
        {
            if (!bSubscribedLocal)
            {
                bSubscribedLocal = true;
                NetworkPlayer.LocalStateChanged += OnSourceChanged;
            }

            PartyInventory Current = Inventory;
            if (Subscribed == Current)
            {
                return;
            }

            if (Subscribed != null)
            {
                Subscribed.Changed -= OnSourceChanged;
            }

            Subscribed = Current;
            if (Subscribed != null)
            {
                Subscribed.Changed += OnSourceChanged;
            }

            Changed?.Invoke();
        }

        public void Dispose()
        {
            if (bSubscribedLocal)
            {
                bSubscribedLocal = false;
                NetworkPlayer.LocalStateChanged -= OnSourceChanged;
            }

            if (Subscribed != null)
            {
                Subscribed.Changed -= OnSourceChanged;
                Subscribed = null;
            }
        }

        private void OnSourceChanged()
        {
            Changed?.Invoke();
        }

        public int GetCount(int ItemId)
        {
            NetworkPlayer Player = LocalPlayer;
            return Inventory != null && Player != null ? Inventory.GetCount(Player.InventorySlot, ItemId) : 0;
        }

        public int LootSlotCapacity => Inventory != null ? Inventory.LootSlotCapacity : 0;

        public int CountOwnedKinds(EInventorySection Section)
        {
            PartyInventory Source = Inventory;
            if (Source == null || Source.ItemCatalog == null)
            {
                return 0;
            }

            int Total = 0;
            IReadOnlyList<ItemData> Items = Source.ItemCatalog.Items;
            for (int I = 0; I < Items.Count; I++)
            {
                ItemData Item = Items[I];
                if (Item != null && InventoryRules.TryGetSection(Item.Kind, out EInventorySection ItemSection) && ItemSection == Section && GetCount(Item.Id) > 0)
                {
                    Total++;
                }
            }

            return Total;
        }

        public void BuildSection(EInventorySection Section, List<FInventorySlotInfo> Result)
        {
            Result.Clear();
            PartyInventory Source = Inventory;
            if (Source == null || Source.ItemCatalog == null)
            {
                return;
            }

            IReadOnlyList<ItemData> Items = Source.ItemCatalog.Items;
            for (int I = 0; I < Items.Count; I++)
            {
                ItemData Item = Items[I];
                if (Item == null || !InventoryRules.TryGetSection(Item.Kind, out EInventorySection ItemSection) || ItemSection != Section)
                {
                    continue;
                }

                Result.Add(GetSlotInfo(Item));
            }
        }

        public FInventorySlotInfo GetSlotInfo(ItemData Item)
        {
            FInventorySlotInfo Info = new FInventorySlotInfo { Item = Item };
            if (Item == null)
            {
                return Info;
            }

            Info.Count = GetCount(Item.Id);
            Info.bOwned = Info.Count > 0;
            NetworkPlayer Player = LocalPlayer;
            NetworkPlayer Partner = FindPartner(Player);
            Info.LocalSlot = Player != null ? Player.Slot : 0;
            Info.PartnerSlot = Partner != null ? Partner.Slot : 0;
            Info.bEquippedByLocal = Player != null && Item.bEquippable && Player.EquippedItemId == Item.Id;
            Info.bEquippedByPartner = false;
            Info.EquippedAccessoryCount = Player != null && Item.bAccessory ? Player.CountEquippedAccessory(Item.Id) : 0;
            Info.HolderCount = Player != null ? Player.CountEquipped(Item.Id) : 0;
            Info.bLockedByPartner = false;
            Info.bCanEquipAccessory = Info.bOwned && Item.bAccessory && Player != null && Player.CanEquipAccessory(Item.Id);
            Info.bCanUse = Info.bOwned && Item.bUsable && Item.Kind == EItemKind.Consumable && Player != null && !Player.bIsDead;
            Info.bCanEquip = Info.bOwned && Item.bEquippable && Player != null && !Info.bEquippedByLocal && !Info.bLockedByPartner && Player.HasWeaponSlotFor(Item.Id);
            Info.DroppableCount = Item.bDroppable ? InventoryRules.ResolveDropAmount(Info.Count, Info.HolderCount, Item.bEquippable || Item.bAccessory, Info.Count) : 0;
            Info.bCanDrop = Info.DroppableCount > 0 && Player != null && !Player.bIsDead;
            return Info;
        }

        public FPartyMemberInfo GetLocalMember()
        {
            return MakeMember(LocalPlayer, true);
        }

        public FPartyMemberInfo GetPartnerMember()
        {
            return MakeMember(FindPartner(LocalPlayer), false);
        }

        private static FPartyMemberInfo MakeMember(NetworkPlayer Player, bool bIsLocal)
        {
            FPartyMemberInfo Member = new FPartyMemberInfo { bIsLocal = bIsLocal };
            if (Player == null || !Player.IsSpawned)
            {
                return Member;
            }

            Member.bPresent = true;
            Member.Slot = Player.Slot;
            Member.Nickname = Player.Nickname.Value.ToString();
            Member.Element = Player.Element;
            Member.PrimarySkill = Player.PrimarySkill;
            return Member;
        }

        private static NetworkPlayer FindPartner(NetworkPlayer Local)
        {
            NetworkManager Manager = NetworkManager.Singleton;
            if (Local == null || Manager == null || Manager.SpawnManager == null)
            {
                return null;
            }

            IReadOnlyList<NetworkObject> Players = Manager.SpawnManager.PlayerObjects;
            for (int I = 0; I < Players.Count; I++)
            {
                NetworkObject Candidate = Players[I];
                if (Candidate != null && Candidate.TryGetComponent(out NetworkPlayer Other) && Other.IsSpawned && !Other.IsOwner && Other != Local)
                {
                    return Other;
                }
            }

            return null;
        }

        public bool PollRemoteState()
        {
            NetworkPlayer Local = LocalPlayer;
            NetworkPlayer Partner = FindPartner(Local);
            int Signature = 17;
            if (Local != null)
            {
                Signature = Signature * 31 + Local.Slot;
                Signature = Signature * 31 + (int)Local.Element;
                Signature = Signature * 31 + Local.Nickname.Value.GetHashCode();
            }

            if (Partner != null)
            {
                Signature = Signature * 31 + Partner.GetInstanceID();
                Signature = Signature * 31 + Partner.Slot;
                Signature = Signature * 31 + Partner.EquippedItemId;
                Signature = Signature * 31 + (int)Partner.Element;
                Signature = Signature * 31 + Partner.Nickname.Value.GetHashCode();
            }

            if (Signature == LastRemoteSignature)
            {
                return false;
            }

            LastRemoteSignature = Signature;
            Changed?.Invoke();
            return true;
        }

        public bool RequestUse(int ItemId)
        {
            NetworkPlayer Player = LocalPlayer;
            return Player != null && Player.RequestUseItem(ItemId);
        }

        public bool DropItem(int ItemId, int Amount)
        {
            NetworkPlayer Player = LocalPlayer;
            return Player != null && Player.RequestDropItem(ItemId, Amount);
        }

        public bool RequestEquip(int ItemId)
        {
            NetworkPlayer Player = LocalPlayer;
            return Player != null && Player.TryEquipItem(ItemId);
        }
    }
}
