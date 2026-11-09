using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// [2026-11-04 추가] 아이템 정의·카탈로그 검증 (DESIGN-GAMEPLAY-INV-001 §6): ID 중복·누락 검사 + 실제 DA_Item_* 에셋 값 확인.
    /// 에셋 테스트는 Editor 전용 AssetDatabase로 읽는다 (EditMode asmdef는 Editor 플랫폼).
    /// </summary>
    public sealed class ItemCatalogTests
    {
        private const string ItemDir = "Assets/Data/Items/";
        private readonly List<Object> Created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object Instance in Created)
            {
                if (Instance != null) Object.DestroyImmediate(Instance);
            }

            Created.Clear();
        }

        private ItemData MakeItem(int Id, EItemKind Kind = EItemKind.Equipment, int MaxStack = 1)
        {
            ItemData Item = ScriptableObject.CreateInstance<ItemData>();
            Item.name = "Item_" + Id;
            Item.Configure(new FItemConfig { Id = Id, DisplayName = "Item " + Id, Kind = Kind, MaxStack = MaxStack });
            Created.Add(Item);
            return Item;
        }

        private ItemCatalogData MakeCatalog(params ItemData[] Items)
        {
            ItemCatalogData Catalog = ScriptableObject.CreateInstance<ItemCatalogData>();
            Catalog.SetEntries(Items);
            Created.Add(Catalog);
            return Catalog;
        }

        [Test]
        public void Validate_CleanCatalog_Passes()
        {
            ItemCatalogData Catalog = MakeCatalog(MakeItem(1, EItemKind.Currency, 999), MakeItem(10));
            List<string> Errors = new List<string>();
            Assert.That(Catalog.Validate(Errors), Is.True, string.Join(" / ", Errors));
        }

        [Test]
        public void Validate_DuplicateId_IsReported()
        {
            ItemCatalogData Catalog = MakeCatalog(MakeItem(10), MakeItem(10));
            List<string> Errors = new List<string>();
            Assert.That(Catalog.Validate(Errors), Is.False);
            Assert.That(string.Join(" ", Errors), Does.Contain("중복"));
        }

        [Test]
        public void Validate_NullEntryAndBadIdAndBadStack_AreReported()
        {
            ItemCatalogData Catalog = MakeCatalog(null, MakeItem(0), MakeItem(5, EItemKind.Consumable, 0));
            List<string> Errors = new List<string>();
            Assert.That(Catalog.Validate(Errors), Is.False);
            Assert.That(Errors.Count, Is.EqualTo(3));
        }

        [Test]
        public void TryGet_ReturnsItemById_AndMissingIdFails()
        {
            ItemData Bow = MakeItem(11);
            ItemCatalogData Catalog = MakeCatalog(MakeItem(10), Bow);
            Assert.That(Catalog.TryGet(11, out ItemData Found), Is.True);
            Assert.That(Found, Is.SameAs(Bow));
            Assert.That(Catalog.TryGet(99, out _), Is.False, "카탈로그에 없는 ID");
        }

        // ---- 실제 에셋 ----

        private static T Load<T>(string Name) where T : Object
        {
            T Asset = AssetDatabase.LoadAssetAtPath<T>(ItemDir + Name + ".asset");
            Assert.That(Asset, Is.Not.Null, $"{ItemDir}{Name}.asset 에셋이 없습니다");
            return Asset;
        }

        [Test]
        public void RealAssets_HaveExpectedIdsAndSettings()
        {
            ItemData Currency = Load<ItemData>("DA_Item_Currency");
            ItemData Potion = Load<ItemData>("DA_Item_Potion");
            ItemData Sword = Load<ItemData>("DA_Item_Sword");
            ItemData Bow = Load<ItemData>("DA_Item_Bow");

            Assert.That(Currency.Id, Is.EqualTo(ItemIds.Currency));
            Assert.That(Potion.Id, Is.EqualTo(ItemIds.Potion));
            Assert.That(Sword.Id, Is.EqualTo(ItemIds.Sword));
            Assert.That(Bow.Id, Is.EqualTo(ItemIds.Bow));

            Assert.That(Currency.Kind, Is.EqualTo(EItemKind.Currency));
            Assert.That(Potion.Kind, Is.EqualTo(EItemKind.Consumable));
            Assert.That(Potion.MaxStack, Is.EqualTo(5), "회복약 최대 5개");
            Assert.That(Potion.bUsable, Is.True);
            Assert.That(Potion.HealAmount, Is.EqualTo(40f), "회복약 회복량 40 통일");
            Assert.That(Sword.Kind, Is.EqualTo(EItemKind.Equipment));
            // [2026-11-08 변경] DEC-054: 장비는 2개까지 (두 플레이어가 하나씩, 수량 = 동시에 쓸 수 있는 인원)
            Assert.That(Sword.MaxStack, Is.EqualTo(2), "쌍검 2개로 시작해 둘 다 장착");
            Assert.That(Bow.MaxStack, Is.EqualTo(2), "활은 두 개 주우면 두 명이 쓴다");
            Assert.That(Sword.bUsable, Is.False);
        }

        [Test]
        public void RealCatalog_EveryEquipment_HoldsOneCopyPerPlayer()
        {
            // DEC-054: 모든 장비의 최대 수량 = 플레이어 수(2). 1이면 한 명만 쓰고, 3 이상이면 남는 사본이 생긴다
            ItemCatalogData Catalog = Load<ItemCatalogData>("DA_ItemCatalog");
            int Equipment = 0;
            foreach (ItemData Item in Catalog.Items)
            {
                if (Item != null && Item.Kind == EItemKind.Equipment)
                {
                    Assert.That(Item.MaxStack, Is.EqualTo(2), $"'{Item.name}' 장비 최대 수량은 플레이어 수 2");
                    Equipment++;
                }
            }

            Assert.That(Equipment, Is.GreaterThanOrEqualTo(2), "쌍검·활");
        }

        // ---- [2026-11-09 추가] 아이템 드롭 데이터 ↔ 프리팹 어긋남 검사 (DEC-027) ----

        [Test]
        public void RealAssets_DropPrefabs_AreConsistent()
        {
            ItemCatalogData Catalog = Load<ItemCatalogData>("DA_ItemCatalog");
            Assert.That(Catalog.Drop, Is.Not.Null, "DA_ItemCatalog에 DA_ItemDropRules가 연결돼 있어야 드롭할 수 있다");
            ProjectEXO.Combat.Data.FItemDropConfig Rules = Catalog.Drop.Config;
            Assert.That(Rules.ForwardMin, Is.GreaterThan(0f));
            Assert.That(Rules.ForwardMax, Is.GreaterThanOrEqualTo(Rules.ForwardMin));
            Assert.That(Rules.PickupDelaySeconds, Is.GreaterThan(0f), "드롭 직후 자동 획득 쿨다운");

            foreach (ItemData Item in Catalog.Items)
            {
                if (Item == null) continue;
                if (Item.Kind == EItemKind.Currency)
                {
                    Assert.That(Item.bDroppable, Is.False, $"'{Item.name}' 재화는 드롭 대상이 아니다");
                    continue;
                }

                // 물약·검·활은 모두 드롭 프리팹이 있어야 한다. 프리팹은 이 아이템을 가리키는 WorldItem + NetworkObject를 가져야 한다
                Assert.That(Item.DropPrefab, Is.Not.Null, $"'{Item.name}'에 DropPrefab이 없다 (드롭 불가)");
                Assert.That(Item.DropPrefab.GetComponent<Unity.Netcode.NetworkObject>(), Is.Not.Null, $"'{Item.DropPrefab.name}'에 NetworkObject 없음");
                ProjectEXO.Networking.NetworkWorldItem Network = Item.DropPrefab.GetComponent<ProjectEXO.Networking.NetworkWorldItem>();
                Assert.That(Network, Is.Not.Null, $"'{Item.DropPrefab.name}'에 NetworkWorldItem 없음");
                ProjectEXO.Gameplay.WorldItem World = Item.DropPrefab.GetComponent<ProjectEXO.Gameplay.WorldItem>();
                Assert.That(World, Is.Not.Null, $"'{Item.DropPrefab.name}'에 WorldItem 없음");
                Assert.That(World.Item, Is.SameAs(Item), $"'{Item.DropPrefab.name}'의 ItemAsset이 '{Item.name}'과 다르다 (주우면 다른 아이템이 들어간다)");
            }
        }

        [Test]
        public void RealCatalog_IsValid_AndContainsEveryItemAsset()
        {
            ItemCatalogData Catalog = Load<ItemCatalogData>("DA_ItemCatalog");
            List<string> Errors = new List<string>();
            Assert.That(Catalog.Validate(Errors), Is.True, string.Join(" / ", Errors));

            // 카탈로그 누락 검사: Assets/Data/Items 의 모든 ItemData가 카탈로그에 들어 있어야 한다
            string[] Guids = AssetDatabase.FindAssets("t:ItemData", new[] { "Assets/Data/Items" });
            Assert.That(Guids.Length, Is.GreaterThanOrEqualTo(4));
            foreach (string Guid in Guids)
            {
                ItemData Item = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(Guid));
                Assert.That(Catalog.TryGet(Item.Id, out ItemData InCatalog), Is.True, $"'{Item.name}'(Id {Item.Id})이 DA_ItemCatalog에 없음");
                Assert.That(InCatalog, Is.SameAs(Item), $"Id {Item.Id}가 다른 에셋을 가리킴");
            }
        }
    }
}
