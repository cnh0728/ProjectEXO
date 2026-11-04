using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;

namespace ProjectEXO.Networking
{
    /// <summary>인벤토리 목록 분류 탭.</summary>
    public enum EInventoryTab : byte
    {
        All = 0,
        Consumable = 1,
        Equipment = 2
    }

    /// <summary>UI 슬롯 한 칸에 필요한 값. UI는 NetworkList를 모르고 이 구조체만 본다.</summary>
    public struct FInventorySlotInfo
    {
        public ItemData Item;
        /// <summary>공유 보유 수량 (0이면 미보유).</summary>
        public int Count;
        public bool bOwned;
        /// <summary>로컬 플레이어가 지금 장착 중인가 (장비만).</summary>
        public bool bEquippedByLocal;
        public bool bCanUse;
        public bool bCanEquip;
    }

    /// <summary>
    /// [2026-11-04 추가] 접근 계층 (DESIGN-GAMEPLAY-INV-001 §4, 요청 §12): 공유 인벤토리 + 로컬 플레이어 상태를 합쳐 UI에 필요한 값만 준다.
    /// 인터페이스·추상 클래스 없는 평범한 클래스다. UI(InventoryView)는 이 클래스만 읽고 호출한다 —
    /// NetworkList·NetworkVariable을 직접 보거나 쓰지 않는다. 개인/혼합형 인벤토리로 바꿀 때는 이 클래스가 읽는 출처만 바꾸면 UI 프리팹을 그대로 쓴다.
    /// 요청 함수는 호스트 검증 경로(UseItemRpc, 장착 검증)로 간다. 여기서는 수량을 바꾸지 않는다.
    /// </summary>
    public sealed class InventoryAccess : IDisposable
    {
        private PartyInventory Subscribed;
        private bool bSubscribedLocal;

        /// <summary>공유 수량이나 로컬 장착 상태가 바뀌었다 (UI 갱신 트리거).</summary>
        public event Action Changed;

        private static PartyInventory Inventory => PartyInventory.Instance;
        private static NetworkPlayer LocalPlayer => NetworkPlayer.Local;

        public bool bIsReady => Inventory != null && Inventory.IsSpawned && LocalPlayer != null && LocalPlayer.IsSpawned;

        /// <summary>인벤토리/플레이어가 스폰될 수 있으므로 UI가 열릴 때마다 호출해 구독 대상을 맞춘다.</summary>
        public void Refresh()
        {
            if (!bSubscribedLocal)
            {
                bSubscribedLocal = true;
                NetworkPlayer.LocalStateChanged += OnSourceChanged; // 로컬 장착 슬롯·사망 상태 변화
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

        // ---- 조회 ----

        public int GetCount(int ItemId)
        {
            return Inventory != null ? Inventory.GetCount(ItemId) : 0;
        }

        public int Currency => GetCount(ItemIds.Currency);

        /// <summary>[2026-11-04 추가] 보유 중인 아이템 종류 수 (재화 제외). 인벤토리 하단 "수량 N / 칸 수" 표시용 — 값은 공유 인벤토리에서 읽기만 한다.</summary>
        public int CountOwnedKinds()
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
                if (Items[I] != null && Items[I].Kind != EItemKind.Currency && Source.Has(Items[I].Id))
                {
                    Total++;
                }
            }

            return Total;
        }

        /// <summary>탭에 맞는 슬롯 목록을 <paramref name="Result"/>에 채운다 (카탈로그 순서, 미보유 항목은 흐리게 표시되도록 포함). 재화는 하단에 따로 보여 주므로 제외.</summary>
        public void BuildSlots(EInventoryTab Tab, List<FInventorySlotInfo> Result)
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
                if (Item == null || Item.Kind == EItemKind.Currency || !MatchesTab(Item, Tab))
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
            Info.bEquippedByLocal = Player != null && Item.bEquippable && Player.EquippedItemId == Item.Id;
            Info.bCanUse = Info.bOwned && Item.bUsable && Item.Kind == EItemKind.Consumable && Player != null && !Player.bIsDead;
            Info.bCanEquip = Info.bOwned && Item.bEquippable && Player != null && !Info.bEquippedByLocal && Player.HasWeaponSlotFor(Item.Id);
            return Info;
        }

        private static bool MatchesTab(ItemData Item, EInventoryTab Tab)
        {
            switch (Tab)
            {
                case EInventoryTab.Consumable: return Item.Kind == EItemKind.Consumable;
                case EInventoryTab.Equipment: return Item.Kind == EItemKind.Equipment;
                default: return true;
            }
        }

        // ---- 요청 (호스트 검증 경로로 전달) ----

        /// <summary>아이템 사용 요청. 아이템 ID만 보낸다 — 수량·회복량은 호스트가 정한다.</summary>
        public bool RequestUse(int ItemId)
        {
            NetworkPlayer Player = LocalPlayer;
            return Player != null && Player.RequestUseItem(ItemId);
        }

        /// <summary>무기 장착 요청. 1·2 키와 같은 검증(<see cref="NetworkPlayer.TryEquipSlot"/>)을 탄다.</summary>
        public bool RequestEquip(int ItemId)
        {
            NetworkPlayer Player = LocalPlayer;
            return Player != null && Player.TryEquipItem(ItemId);
        }
    }
}
