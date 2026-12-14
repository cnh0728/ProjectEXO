using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Save;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public sealed partial class PartyInventory : NetworkBehaviour
    {
        public const byte LegacySharedOwner = 0;
        public const byte HostOwnerSlot = 1;

        public static PartyInventory Instance { get; private set; }

        [Tooltip("아이템 ID 조회용 카탈로그 (DA_ItemCatalog). 호스트와 클라이언트가 같은 에셋을 참조한다.")]
        [SerializeField] private ItemCatalogData Catalog;
        [Tooltip("플레이어가 처음 들어올 때 보장하는 기본 보유 아이템 (쌍검·활·회복 물약, DEC-177). 이어하기에서도 항상 보장된다.")]
        [SerializeField] private ItemData[] StartingItems = Array.Empty<ItemData>();
        [Tooltip("시작 아이템을 플레이어마다 몇 개씩 보장할지 (개인 인벤토리, DEC-102). 아이템의 MaxStack을 넘지 않는다.")]
        [SerializeField] private int StartingItemCount = 1;
        [Tooltip("보관함 칸 수 = 플레이어 한 명이 가질 수 있는 장신구·획득 아이템 개수 (칸 1개 = 아이템 1개, 장착 중 포함, UI 명세서 10-4). 0 이하면 제한 없음.")]
        [SerializeField] private int LootSlots = 20;

        public readonly NetworkList<FInventoryEntry> Entries = new NetworkList<FInventoryEntry>();

        public event Action Changed;

        public ItemCatalogData ItemCatalog => Catalog;
        public int LootSlotCapacity => LootSlots;

        public int CountLootItems(byte OwnerSlot)
        {
            int Total = 0;
            for (int I = 0; I < Entries.Count; I++)
            {
                if (Entries[I].OwnerSlot == OwnerSlot && Entries[I].Count > 0 && TryGetItem(Entries[I].ItemId, out ItemData Item)
                    && InventoryRules.TryGetSection(Item.Kind, out EInventorySection Section) && Section == EInventorySection.Loot)
                {
                    Total += Entries[I].Count;
                }
            }

            return Total;
        }

        // Kinds in the order their first copy arrived (Entries keeps insertion order), for the storage grid.
        public void CollectLootKinds(byte OwnerSlot, List<ItemData> Result)
        {
            Result.Clear();
            for (int I = 0; I < Entries.Count; I++)
            {
                if (Entries[I].OwnerSlot == OwnerSlot && Entries[I].Count > 0 && TryGetItem(Entries[I].ItemId, out ItemData Item)
                    && InventoryRules.TryGetSection(Item.Kind, out EInventorySection Section) && Section == EInventorySection.Loot)
                {
                    Result.Add(Item);
                }
            }
        }

        public override void OnNetworkSpawn()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError("[PartyInventory] 이미 스폰된 PartyInventory가 있습니다. 씬에는 하나만 두세요.", this);
            }

            Instance = this;
            Entries.OnListChanged += OnEntriesChanged;
            if (Catalog == null)
            {
                Debug.LogError("[PartyInventory] ItemCatalogData(DA_ItemCatalog)가 비어 있습니다. 아이템을 조회할 수 없습니다.", this);
            }

            OnJoinSyncSpawn();
            if (IsServer)
            {
                Entries.Clear();
                ServerResetProgression();
                ServerEnsureStartingItemsForSpawnedPlayers();
            }

            OnProgressionSpawn();
            Changed?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            Entries.OnListChanged -= OnEntriesChanged;
            OnProgressionDespawn();
            OnJoinSyncDespawn();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnEntriesChanged(NetworkListEvent<FInventoryEntry> ChangeEvent)
        {
            Changed?.Invoke();
        }

        public int GetCount(byte OwnerSlot, int ItemId)
        {
            for (int I = 0; I < Entries.Count; I++)
            {
                if (Entries[I].OwnerSlot == OwnerSlot && Entries[I].ItemId == ItemId)
                {
                    return Entries[I].Count;
                }
            }

            return 0;
        }

        public bool Has(byte OwnerSlot, int ItemId)
        {
            return InventoryRules.IsOwned(GetCount(OwnerSlot, ItemId));
        }

        public bool TryGetItem(int ItemId, out ItemData Item)
        {
            if (Catalog != null)
            {
                return Catalog.TryGet(ItemId, out Item);
            }

            Item = null;
            return false;
        }

        public bool ServerTryAdd(byte OwnerSlot, ItemData Item, int Amount)
        {
            if (!IsServer || !IsSpawned || OwnerSlot == LegacySharedOwner || Item == null || Item.Id <= 0 || Item.Id > ushort.MaxValue)
            {
                return false;
            }

            if (!TryGetItem(Item.Id, out _))
            {
                Debug.LogWarning($"[PartyInventory] '{Item.name}'(Id {Item.Id})이 카탈로그에 없어 획득을 거부합니다.", this);
                return false;
            }

            int Current = GetCount(OwnerSlot, Item.Id);
            if (InventoryRules.TryGetSection(Item.Kind, out EInventorySection Section) && Section == EInventorySection.Loot
                && !InventoryStorageRules.CanAddItems(CountLootItems(OwnerSlot), Amount, LootSlotCapacity))
            {
                return false;
            }

            if (!InventoryRules.TryAdd(Current, Amount, Item.MaxStack, out int NewCount))
            {
                return false;
            }

            ServerSetCount(OwnerSlot, Item.Id, NewCount);
            return true;
        }

        public bool ServerTryConsume(byte OwnerSlot, int ItemId, int Amount)
        {
            if (!IsServer || !IsSpawned)
            {
                return false;
            }

            if (!InventoryRules.TryConsume(GetCount(OwnerSlot, ItemId), Amount, out int NewCount))
            {
                return false;
            }

            ServerSetCount(OwnerSlot, ItemId, NewCount);
            return true;
        }

        public bool ServerTryDrop(NetworkPlayer Requester, int ItemId, int Amount)
        {
            if (!IsServer || !IsSpawned || Requester == null || Requester.bIsDead || Catalog == null)
            {
                return false;
            }

            if (!TryGetItem(ItemId, out ItemData Item) || !Item.bDroppable)
            {
                return false;
            }

            ItemDropRulesData Rules = Catalog.Drop;
            if (Rules == null)
            {
                Debug.LogError("[PartyInventory] DA_ItemCatalog에 ItemDropRulesData(DA_ItemDropRules)가 연결돼 있지 않아 드롭할 수 없습니다.", this);
                return false;
            }

            byte Owner = Requester.InventorySlot;
            int Allowed = InventoryRules.ResolveDropAmount(GetCount(Owner, ItemId), Requester.CountEquipped(ItemId), Item.bEquippable || Item.bAccessory, Amount);
            if (Allowed <= 0)
            {
                return false;
            }

            Vector3 Position = ItemDropSpawner.ComputeDropPosition(Requester.transform, Rules.Config);
            NetworkObject Spawned = ItemDropSpawner.Spawn(Item, Allowed, Position, Rules.Config, Time.time);
            if (Spawned == null)
            {
                return false;
            }

            if (!ServerTryConsume(Owner, ItemId, Allowed))
            {
                Spawned.Despawn(true);
                return false;
            }

            return true;
        }

        public void ServerRefillConsumables(FReviveRuleConfig Rules)
        {
            if (Rules != null && Rules.bRefillConsumablesOnRevive)
            {
                ServerRefillConsumables();
            }
        }

        public void ServerRefillConsumables()
        {
            if (!IsServer || !IsSpawned || Catalog == null || NetworkManager == null)
            {
                return;
            }

            IReadOnlyList<NetworkObject> Players = NetworkManager.SpawnManager.PlayerObjects;
            for (int P = 0; P < Players.Count; P++)
            {
                if (Players[P] == null || !Players[P].TryGetComponent(out NetworkPlayer Player) || Player.InventorySlot == LegacySharedOwner)
                {
                    continue;
                }

                IReadOnlyList<ItemData> Items = Catalog.Items;
                for (int I = 0; I < Items.Count; I++)
                {
                    ItemData Item = Items[I];
                    if (Item != null && Item.Kind == EItemKind.Consumable && Item.Id > 0)
                    {
                        ServerSetCount(Player.InventorySlot, Item.Id, InventoryRules.ResolveRefill(GetCount(Player.InventorySlot, Item.Id), Item.MaxStack, true));
                    }
                }
            }
        }

        public FPartySnapshot ServerCollectSnapshot()
        {
            List<FItemStackSnapshot> Items = new List<FItemStackSnapshot>(Entries.Count);
            for (int I = 0; I < Entries.Count; I++)
            {
                FInventoryEntry Entry = Entries[I];
                if (Entry.Count > 0 && TryGetItem(Entry.ItemId, out ItemData Item) && Item.Kind != EItemKind.Consumable)
                {
                    Items.Add(new FItemStackSnapshot { ItemId = Entry.ItemId, Count = Entry.Count, OwnerSlot = Entry.OwnerSlot });
                }
            }

            FPartySnapshot Snapshot = new FPartySnapshot { Items = Items.ToArray() };
            ServerCollectProgression(ref Snapshot);
            return Snapshot;
        }

        public void ServerApplySnapshot(FPartySnapshot Snapshot)
        {
            if (!IsServer || !IsSpawned || Catalog == null)
            {
                return;
            }

            for (int I = Entries.Count - 1; I >= 0; I--)
            {
                if (TryGetItem(Entries[I].ItemId, out ItemData Existing) && Existing.Kind != EItemKind.Consumable)
                {
                    Entries.RemoveAt(I);
                }
            }

            if (Snapshot.Items != null)
            {
                for (int I = 0; I < Snapshot.Items.Length; I++)
                {
                    FItemStackSnapshot Stack = Snapshot.Items[I];
                    byte Owner = Stack.OwnerSlot <= LegacySharedOwner || Stack.OwnerSlot > byte.MaxValue ? HostOwnerSlot : (byte)Stack.OwnerSlot;
                    if (Stack.Count > 0 && TryGetItem(Stack.ItemId, out ItemData Item) && Item.Kind != EItemKind.Consumable)
                    {
                        ServerSetCount(Owner, Item.Id, InventoryRules.ClampLoaded(GetCount(Owner, Item.Id) + Stack.Count, Item.MaxStack));
                    }
                }
            }

            ServerApplyProgression(Snapshot);
            ServerEnsureStartingItemsForSpawnedPlayers();
        }

        private void ServerEnsureStartingItemsForSpawnedPlayers()
        {
            if (NetworkManager == null || NetworkManager.SpawnManager == null)
            {
                return;
            }

            IReadOnlyList<NetworkObject> Players = NetworkManager.SpawnManager.PlayerObjects;
            for (int I = 0; I < Players.Count; I++)
            {
                if (Players[I] != null && Players[I].TryGetComponent(out NetworkPlayer Player) && Player.IsSpawned)
                {
                    ServerGrantStartingItemsWhenSynchronized(Player);
                }
            }
        }

        public void ServerEnsureStartingItems(byte OwnerSlot)
        {
            if (!IsServer || !IsSpawned || StartingItems == null || OwnerSlot == LegacySharedOwner)
            {
                return;
            }

            for (int I = 0; I < StartingItems.Length; I++)
            {
                ItemData Item = StartingItems[I];
                if (Item == null || Item.Id <= 0)
                {
                    continue;
                }

                int Wanted = Mathf.Clamp(StartingItemCount, 1, Mathf.Max(1, Item.MaxStack));
                if (GetCount(OwnerSlot, Item.Id) < Wanted)
                {
                    ServerSetCount(OwnerSlot, Item.Id, Wanted);
                }
            }
        }

        private void ServerSetCount(byte OwnerSlot, int ItemId, int Count)
        {
            if (ItemId <= 0 || ItemId > ushort.MaxValue)
            {
                return;
            }

            int Index = -1;
            for (int I = 0; I < Entries.Count; I++)
            {
                if (Entries[I].OwnerSlot == OwnerSlot && Entries[I].ItemId == ItemId)
                {
                    Index = I;
                    break;
                }
            }

            if (Count <= 0)
            {
                if (Index >= 0)
                {
                    Entries.RemoveAt(Index);
                }

                return;
            }

            FInventoryEntry Entry = new FInventoryEntry { OwnerSlot = OwnerSlot, ItemId = (ushort)ItemId, Count = Count };
            if (Index < 0)
            {
                Entries.Add(Entry);
            }
            else if (Entries[Index].Count != Count)
            {
                Entries[Index] = Entry;
            }
        }
    }
}
