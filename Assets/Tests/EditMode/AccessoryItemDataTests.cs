using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using ProjectEXO.Networking.Flow;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class AccessoryItemDataTests
    {
        private static readonly int[] ExpectedIds =
        {
            101, 102, 103, 104, 105, 111, 112, 113, 114, 115, 121, 122, 123, 124, 125, 201, 202, 203, 204, 205, 206
        };

        private static readonly int[] SuperiorIds =
        {
            301, 302, 303, 304, 305, 311, 312, 313, 314, 315, 321, 322, 323, 324, 325
        };

        private const int SuperiorOffset = 200;
        private const float SuperiorQi = 1.5f;

        private static IEnumerable<int> AllIds()
        {
            foreach (int Id in ExpectedIds) yield return Id;
            foreach (int Id in SuperiorIds) yield return Id;
        }

        private static ItemCatalogData LoadCatalog() => AssetDatabase.LoadAssetAtPath<ItemCatalogData>("Assets/Data/Items/DA_ItemCatalog.asset");

        [Test]
        public void Catalog_HasAllNormalAccessories_WithValidData()
        {
            ItemCatalogData Catalog = LoadCatalog();
            Assert.That(Catalog, Is.Not.Null);
            List<string> Errors = new List<string>();
            Assert.That(Catalog.Validate(Errors), Is.True, string.Join(" / ", Errors));

            foreach (int Id in ExpectedIds)
            {
                Assert.That(Catalog.TryGet(Id, out ItemData Item), Is.True, $"Id {Id} 없음");
                Assert.That(Item.bAccessory, Is.True, $"{Id} Kind");
                Assert.That(Item.Tier, Is.EqualTo(EItemTier.Normal), $"{Id} Tier");
                Assert.That(Item.DropWeight, Is.GreaterThan(0f), $"{Id} DropWeight");
                Assert.That(Item.Icon, Is.Not.Null, $"{Id} Icon");
                Assert.That(Item.Effects.Length, Is.EqualTo(1), $"{Id} Effects");
                Assert.That(Item.MaxStack, Is.GreaterThanOrEqualTo(999), $"{Id} MaxStack");

                bool bVital = Id >= 200;
                Assert.That(Item.Type == EItemType.Vital, Is.EqualTo(bVital), $"{Id} Type");
                Assert.That(Item.Element == EFiveElement.None, Is.EqualTo(bVital), $"{Id} Element");
                if (!bVital)
                {
                    Assert.That((int)Item.Element, Is.EqualTo(Id % 10), $"{Id} 오행은 Id 끝자리 (1 목 ~ 5 수)");
                    Assert.That((int)Item.Type, Is.EqualTo((Id - 100) / 10 + 1), $"{Id} 종류는 Id 십의 자리 (0 기운, 1 판정, 2 태세)");
                }
            }
        }

        [Test]
        public void Accessories_DropPrefabs_PointBackAndAreNetworkRegistered()
        {
            ItemCatalogData Catalog = LoadCatalog();
            NetworkPrefabsList Prefabs = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/DefaultNetworkPrefabs.asset");
            HashSet<GameObject> Registered = new HashSet<GameObject>();
            foreach (NetworkPrefab Entry in Prefabs.PrefabList) Registered.Add(Entry.Prefab);

            foreach (int Id in AllIds())
            {
                Catalog.TryGet(Id, out ItemData Item);
                Assert.That(Item.DropPrefab, Is.Not.Null, $"{Id} DropPrefab");
                Assert.That(Item.DropPrefab.TryGetComponent(out WorldItem World), Is.True, $"{Id} WorldItem");
                Assert.That(World.Item, Is.SameAs(Item), $"{Id} 프리팹의 ItemAsset이 같은 아이템을 가리켜야 드랍 스폰이 된다");
                Assert.That(Item.DropPrefab.GetComponent<NetworkObject>(), Is.Not.Null, $"{Id} NetworkObject");
                Assert.That(Registered.Contains(Item.DropPrefab), Is.True, $"{Id} DefaultNetworkPrefabs 등록");
                Assert.That(Item.DropPrefab.GetComponentsInChildren<MeshCollider>(true).Length, Is.EqualTo(0), $"{Id} 메시 콜라이더 금지 (DEC-100)");
            }
        }

        [Test]
        public void ElementAccessories_TintMatchesSajuUiColor()
        {
            ItemCatalogData Catalog = LoadCatalog();
            SajuUiData SajuUi = AssetDatabase.LoadAssetAtPath<SajuUiData>("Assets/Data/UI/DA_SajuUi.asset");
            Assert.That(SajuUi, Is.Not.Null);
            foreach (int Id in AllIds())
            {
                Catalog.TryGet(Id, out ItemData Item);
                if (Item.Element == EFiveElement.None) continue;
                Color Expected = SajuUi.GetGlyphColor(Item.Element);
                Assert.That(Item.TintColor.r, Is.EqualTo(Expected.r).Within(0.01f), $"{Id} 색");
                Assert.That(Item.TintColor.g, Is.EqualTo(Expected.g).Within(0.01f), $"{Id} 색");
                Assert.That(Item.TintColor.b, Is.EqualTo(Expected.b).Within(0.01f), $"{Id} 색");
            }
        }

        [Test]
        public void Progression_SlotsGrowOneToFive_AndStackRatesMatchDesign()
        {
            ItemProgressionData Progression = LoadCatalog().Progression;
            Assert.That(Progression, Is.Not.Null, "DA_ItemCatalog.ProgressionRules");
            Assert.That(Progression.Rates, Is.EqualTo(new[] { 1f, 0.5f, 0.25f, 0f }));
            int Previous = 0;
            for (int I = 0; I < Progression.ZoneCount; I++)
            {
                int Slots = Progression.GetEquipSlotCount(I);
                Assert.That(Slots, Is.EqualTo(Previous + 1), $"구간 {Progression.GetZone(I).ZoneId} 칸");
                Previous = Slots;
                FZoneItemRule Zone = Progression.GetZone(I);
                if (Zone.EnterWhen == EZoneEnterCondition.BossKilled && I < Progression.ZoneCount - 1)
                {
                    Assert.That(Zone.EnterBoss, Is.Not.Null, $"{Zone.ZoneId} 진입 보스");
                }
            }

            Assert.That(Previous, Is.EqualTo(5));
            Assert.That(Progression.EquipSlotCapacity, Is.EqualTo(5));
        }

        [Test]
        public void SuperiorAccessories_MirrorNormal_WithoutCost()
        {
            ItemCatalogData Catalog = LoadCatalog();
            HashSet<GameObject> Prefabs = new HashSet<GameObject>();
            HashSet<Sprite> Icons = new HashSet<Sprite>();
            foreach (int Id in SuperiorIds)
            {
                Assert.That(Catalog.TryGet(Id, out ItemData Item), Is.True, $"Id {Id} 없음");
                Assert.That(Catalog.TryGet(Id - SuperiorOffset, out ItemData Normal), Is.True, $"{Id} 원본 {Id - SuperiorOffset} 없음");
                Assert.That(Item.bAccessory, Is.True, $"{Id} Kind");
                Assert.That(Item.Tier, Is.EqualTo(EItemTier.Superior), $"{Id} Tier");
                Assert.That(Item.DropWeight, Is.EqualTo(0f), $"{Id} 상급은 몹 드랍 표에서 빠진다");
                Assert.That(Item.Costs.Length, Is.EqualTo(0), $"{Id} 상급은 대가 없음");
                Assert.That(Item.Type, Is.EqualTo(Normal.Type), $"{Id} Type");
                Assert.That(Item.Element, Is.EqualTo(Normal.Element), $"{Id} Element");
                Assert.That(Item.Config.Category, Is.EqualTo(Normal.Config.Category), $"{Id} Category");
                Assert.That(Item.MaxStack, Is.EqualTo(Normal.MaxStack), $"{Id} MaxStack");
                Assert.That(Item.Icon, Is.Not.Null.And.Not.SameAs(Normal.Icon), $"{Id} 상급 아이콘");
                Assert.That(Item.DropPrefab, Is.Not.Null.And.Not.SameAs(Normal.DropPrefab), $"{Id} 상급 드랍 프리팹");
                Assert.That(Prefabs.Add(Item.DropPrefab) && Icons.Add(Item.Icon), Is.True, $"{Id} 프리팹·아이콘 중복");
                Assert.That(Item.Effects.Length, Is.EqualTo(Normal.Effects.Length), $"{Id} Effects");
                for (int I = 0; I < Item.Effects.Length; I++)
                {
                    FItemModifier A = Item.Effects[I];
                    FItemModifier B = Normal.Effects[I];
                    Assert.That(A.Field, Is.EqualTo(B.Field), $"{Id} Field");
                    Assert.That(A.Op, Is.EqualTo(B.Op), $"{Id} Op");
                    Assert.That(A.Condition, Is.EqualTo(B.Condition), $"{Id} Condition");
                    Assert.That(A.ConditionSkill, Is.EqualTo(B.ConditionSkill), $"{Id} ConditionSkill");
                    float Expected = A.Field == EItemStatField.SajuQi ? SuperiorQi : B.Value;
                    Assert.That(A.Value, Is.EqualTo(Expected).Within(0.0001f), $"{Id} Value");
                }
            }
        }

        [Test]
        public void NormalAccessories_HaveSuperiorCounterpart_ExceptVital()
        {
            ItemCatalogData Catalog = LoadCatalog();
            foreach (int Id in ExpectedIds)
            {
                Catalog.TryGet(Id, out ItemData Item);
                Assert.That(Catalog.TryGet(Id + SuperiorOffset, out _), Is.EqualTo(Item.Type != EItemType.Vital), $"{Id} 상급 짝");
            }
        }

        [Test]
        public void BossRewards_EveryPossiblePick_HasDroppableCatalogItem()
        {
            ItemCatalogData Catalog = LoadCatalog();
            ItemProgressionData Progression = Catalog.Progression;
            Assert.That(Progression.BossRewardCount, Is.GreaterThanOrEqualTo(2));
            for (int R = 0; R < Progression.BossRewardCount; R++)
            {
                FBossRewardRule Reward = Progression.GetBossReward(R);
                Assert.That(Reward.RewardId, Is.Not.Empty);
                Assert.That(Reward.TypePool, Is.Not.Empty, $"{Reward.RewardId} TypePool");
                Assert.That(Reward.PerPlayerCount, Is.GreaterThan(0), $"{Reward.RewardId} PerPlayerCount");
                for (int E = 1; E <= 5; E++)
                {
                    foreach (EItemType Type in Reward.TypePool)
                    {
                        bool bFound = false;
                        foreach (ItemData Item in Catalog.Items)
                        {
                            bFound |= Item != null && Item.bAccessory && Item.Tier == Reward.Tier && Item.Type == Type && Item.Element == (EFiveElement)E && Item.DropPrefab != null;
                        }

                        Assert.That(bFound, Is.True, $"{Reward.RewardId}: {Reward.Tier} {(EFiveElement)E} {Type}");
                    }
                }
            }

            Assert.That(Progression.GetBossReward(0).BossEnemy, Is.Not.Null, "BR01 보스 = 미니보스 1");
            Assert.That(Progression.StackHintReference, Is.Not.Null, "다음 단계 안내 기준 적");
            Assert.That(Progression.StackHintReference.Config.MaxPosture, Is.GreaterThan(0f));
            Assert.That(Progression.StackHintReference.Config.Rules.PostureDamageNoPrimary, Is.GreaterThan(0f));
        }

        [Test]
        public void InventoryTheme_RadarColors_MatchSajuUi()
        {
            SajuUiData SajuUi = AssetDatabase.LoadAssetAtPath<SajuUiData>("Assets/Data/UI/DA_SajuUi.asset");
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/PF_InventoryCanvas.prefab");
            Assert.That(SajuUi, Is.Not.Null);
            Assert.That(Prefab, Is.Not.Null);
            ProjectEXO.Networking.InventoryView View = Prefab.GetComponentInChildren<ProjectEXO.Networking.InventoryView>(true);
            Assert.That(View, Is.Not.Null);
            System.Reflection.FieldInfo Field = typeof(ProjectEXO.Networking.InventoryView).GetField("Theme", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            ProjectEXO.Networking.InventoryUiTheme Theme = (ProjectEXO.Networking.InventoryUiTheme)Field.GetValue(View);
            for (int E = 1; E <= 5; E++)
            {
                AssertColor(Theme.GetRadarElementColor((EFiveElement)E), SajuUi.GetGlyphColor((EFiveElement)E), $"오행 {(EFiveElement)E}");
            }

            AssertColor(Theme.StatDecrease, SajuUi.SealRed, "감소 색 = 인장 적색");
            AssertColor(Theme.RadarBeforeFill, SajuUi.RadarFillColor, "레이더 면");
            AssertColor(Theme.RadarBeforeOutline, SajuUi.RadarOutlineColor, "레이더 테두리");
        }

        private static void AssertColor(Color Actual, Color Expected, string Label)
        {
            Assert.That(Actual.r, Is.EqualTo(Expected.r).Within(0.01f), Label);
            Assert.That(Actual.g, Is.EqualTo(Expected.g).Within(0.01f), Label);
            Assert.That(Actual.b, Is.EqualTo(Expected.b).Within(0.01f), Label);
            Assert.That(Actual.a, Is.EqualTo(Expected.a).Within(0.01f), Label);
        }
    }
}
