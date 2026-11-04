using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Save;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    /// <summary>
    /// [2026-11-04 추가] 두 플레이어가 공유하는 인벤토리 (DESIGN-GAMEPLAY-INV-001). 씬 NetworkObject이며
    /// <see cref="PartyRespawnManager"/>·<see cref="CheckpointSaveService"/>와 같은 GameObject에 둔다.
    /// 호스트만 쓴다(NetworkList, Server 쓰기). 클라이언트는 읽기 동기화만 받고 직접 수량을 바꿀 수 없다 — 변경은 전부 호스트 검증 경로
    /// (월드 아이템 줍기 → <see cref="ServerTryAdd"/>, 회복약 사용 RPC → <see cref="ServerTryConsume"/>).
    /// 시작 아이템(검)은 이 오브젝트의 OnNetworkSpawn(호스트)에서 넣어 플레이어 스폰 순서와 무관하다.
    /// 게스트 접속·재접속 때 NetworkList 전체가 자동 동기화된다. 인씬 오브젝트라 씬당 하나만 스폰된다.
    /// 수량 판정은 <see cref="InventoryRules"/>(순수 함수)가 한다. 이 클래스는 NetworkList 읽기/쓰기와 이벤트만 맡는다.
    /// </summary>
    public sealed class PartyInventory : NetworkBehaviour
    {
        public static PartyInventory Instance { get; private set; }

        [Tooltip("아이템 ID 조회용 카탈로그 (DA_ItemCatalog). 호스트와 클라이언트가 같은 에셋을 참조한다.")]
        [SerializeField] private ItemCatalogData Catalog;
        [Tooltip("새 게임 시작 시 기본 보유 아이템 (검). 이어하기에서도 항상 보장된다.")]
        [SerializeField] private ItemData[] StartingItems = Array.Empty<ItemData>();

        /// <summary>보유 목록. 수량 0 항목은 두지 않는다 (없으면 미보유).</summary>
        public readonly NetworkList<FInventoryEntry> Entries = new NetworkList<FInventoryEntry>();

        /// <summary>수량이 바뀌었다 (모든 피어에서, 동기화 완료 시점). UI·HUD가 듣는다.</summary>
        public event Action Changed;

        public ItemCatalogData ItemCatalog => Catalog;

        public override void OnNetworkSpawn()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError("[PartyInventory] 이미 스폰된 PartyInventory가 있습니다. 씬에는 하나만 두세요 (중복 공유 인벤토리).", this);
            }

            Instance = this;
            Entries.OnListChanged += OnEntriesChanged;
            if (Catalog == null)
            {
                Debug.LogError("[PartyInventory] ItemCatalogData(DA_ItemCatalog)가 비어 있습니다. 아이템을 조회할 수 없습니다.", this);
            }

            if (IsServer)
            {
                Entries.Clear();
                ServerEnsureStartingItems();
            }

            Changed?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            Entries.OnListChanged -= OnEntriesChanged;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnEntriesChanged(NetworkListEvent<FInventoryEntry> ChangeEvent)
        {
            Changed?.Invoke();
        }

        // ---- 조회 (모든 피어) ----

        public int GetCount(int ItemId)
        {
            for (int I = 0; I < Entries.Count; I++)
            {
                if (Entries[I].ItemId == ItemId)
                {
                    return Entries[I].Count;
                }
            }

            return 0;
        }

        public bool Has(int ItemId)
        {
            return InventoryRules.IsOwned(GetCount(ItemId));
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

        // ---- 호스트 전용 변경 ----

        /// <summary>
        /// 아이템을 더한다. 카탈로그에 없거나 이미 최대 중첩(무기 중복 포함)이면 false — 호출자(월드 아이템)는 이때 아이템을 디스폰하지 않는다.
        /// </summary>
        public bool ServerTryAdd(ItemData Item, int Amount)
        {
            if (!IsServer || !IsSpawned || Item == null || Item.Id <= 0 || Item.Id > ushort.MaxValue)
            {
                return false;
            }

            if (!TryGetItem(Item.Id, out _))
            {
                Debug.LogWarning($"[PartyInventory] '{Item.name}'(Id {Item.Id})이 카탈로그에 없어 획득을 거부합니다.", this);
                return false;
            }

            if (!InventoryRules.TryAdd(GetCount(Item.Id), Amount, Item.MaxStack, out int NewCount))
            {
                return false;
            }

            ServerSetCount(Item.Id, NewCount);
            return true;
        }

        /// <summary>수량이 충분하면 뺀다. 호스트가 요청을 받은 순서대로 처리하므로 동시 사용에서도 수량이 0 미만이 되거나 두 번 소비되지 않는다.</summary>
        public bool ServerTryConsume(int ItemId, int Amount)
        {
            if (!IsServer || !IsSpawned)
            {
                return false;
            }

            if (!InventoryRules.TryConsume(GetCount(ItemId), Amount, out int NewCount))
            {
                return false;
            }

            ServerSetCount(ItemId, NewCount);
            return true;
        }

        /// <summary>
        /// 부활·전멸 재시작 리필: 소모품(회복약)을 최대 중첩으로 "설정"한다 (DEC-018 ③). 더하기가 아니라서 여러 번 불려도 결과가 같고,
        /// 값이 같으면 쓰지 않으므로 중복 호출이 동기화를 낭비하지 않는다.
        /// </summary>
        public void ServerRefillConsumables(FReviveRuleConfig Rules)
        {
            if (!IsServer || !IsSpawned || Catalog == null || Rules == null)
            {
                return;
            }

            IReadOnlyList<ItemData> Items = Catalog.Items;
            for (int I = 0; I < Items.Count; I++)
            {
                ItemData Item = Items[I];
                if (Item != null && Item.Kind == EItemKind.Consumable && Item.Id > 0)
                {
                    ServerSetCount(Item.Id, InventoryRules.ResolveRefill(GetCount(Item.Id), Item.MaxStack, Rules.bRefillConsumablesOnRevive));
                }
            }
        }

        /// <summary>체크포인트 저장용: 소모품을 뺀 보유 항목 (엽전·검·활 …). 회복약은 저장하지 않는다.</summary>
        public FPartySnapshot ServerCollectSnapshot()
        {
            List<FItemStackSnapshot> Items = new List<FItemStackSnapshot>(Entries.Count);
            for (int I = 0; I < Entries.Count; I++)
            {
                FInventoryEntry Entry = Entries[I];
                if (Entry.Count > 0 && TryGetItem(Entry.ItemId, out ItemData Item) && Item.Kind != EItemKind.Consumable)
                {
                    Items.Add(new FItemStackSnapshot { ItemId = Entry.ItemId, Count = Entry.Count });
                }
            }

            return new FPartySnapshot { Items = Items.ToArray() };
        }

        /// <summary>이어하기: 저장된 비소모품 수량을 적용한다 (집합 설정이라 두 번 적용해도 합산되지 않는다). 시작 아이템은 항상 보장.</summary>
        public void ServerApplySnapshot(FPartySnapshot Snapshot)
        {
            if (!IsServer || !IsSpawned || Catalog == null)
            {
                return;
            }

            IReadOnlyList<ItemData> Items = Catalog.Items;
            for (int I = 0; I < Items.Count; I++)
            {
                ItemData Item = Items[I];
                if (Item != null && Item.Id > 0 && Item.Kind != EItemKind.Consumable)
                {
                    ServerSetCount(Item.Id, InventoryRules.ClampLoaded(Snapshot.GetCount(Item.Id), Item.MaxStack));
                }
            }

            ServerEnsureStartingItems();
        }

        private void ServerEnsureStartingItems()
        {
            if (StartingItems == null)
            {
                return;
            }

            for (int I = 0; I < StartingItems.Length; I++)
            {
                ItemData Item = StartingItems[I];
                if (Item != null && Item.Id > 0 && GetCount(Item.Id) <= 0)
                {
                    ServerSetCount(Item.Id, 1);
                }
            }
        }

        private void ServerSetCount(int ItemId, int Count)
        {
            if (ItemId <= 0 || ItemId > ushort.MaxValue)
            {
                return;
            }

            int Index = -1;
            for (int I = 0; I < Entries.Count; I++)
            {
                if (Entries[I].ItemId == ItemId)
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

            FInventoryEntry Entry = new FInventoryEntry { ItemId = (ushort)ItemId, Count = Count };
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
