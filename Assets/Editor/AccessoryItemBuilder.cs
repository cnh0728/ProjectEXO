using System.Collections.Generic;
using System.IO;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using ProjectEXO.Networking.Flow;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.EditorTools
{
    public static partial class AccessoryItemBuilder
    {
        public const string ItemFolder = "Assets/Data/Items/Accessories";
        public const string IconFolder = "Assets/Art/UI/Icons/Items";
        public const string PrefabFolder = "Assets/Prefabs/Items/Accessories";
        public const string ProgressionPath = "Assets/Data/Items/DA_ItemProgression.asset";
        private const string CatalogPath = "Assets/Data/Items/DA_ItemCatalog.asset";
        private const string SajuUiPath = "Assets/Data/UI/DA_SajuUi.asset";
        private const string SourcePrefabPath = "Assets/Prefabs/Items/PF_Item_Potion.prefab";
        private const string NetworkPrefabsPath = "Assets/DefaultNetworkPrefabs.asset";
        private const string MiniBoss01Path = "Assets/Data/Combat/DA_Enemy_MiniBoss01.asset";
        private const int IconSize = 128;

        private struct FRow
        {
            public int Id;
            public string Ident;
            public string Name;
            public EItemType Type;
            public EFiveElement Element;
            public FItemModifier Effect;
            public bool bHasCost;
            public FItemModifier Cost;
            public string Short;
            public string Detail;
            public int VitalIndex;
            public EItemTier Tier;
        }

        private static readonly string[] ElementIdent = { "", "Wood", "Fire", "Earth", "Metal", "Water" };
        private static readonly string[] ElementColorName = { "", "청", "적", "황", "백", "흑" };
        private static readonly string[] ElementLetter = { "", "목", "화", "토", "금", "수" };
        private static readonly string[] ElementHanja = { "", "木", "火", "土", "金", "水" };
        private static readonly string[] SkillName = { "", "일반공격", "강공격", "원거리", "반격", "회피공격" };

        private static readonly Color[] VitalColors =
        {
            new Color32(0xE8, 0x8F, 0xAE, 0xFF), new Color32(0x9C, 0xC9, 0x5E, 0xFF), new Color32(0x6F, 0xC2, 0xB0, 0xFF),
            new Color32(0x8C, 0x60, 0x3A, 0xFF), new Color32(0x96, 0x70, 0xC8, 0xFF), new Color32(0xE8, 0x93, 0x3A, 0xFF)
        };

        [MenuItem("ProjectEXO/Items/Build Accessory Items (아이템 기획안 1·2차)")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(ItemFolder);
            Directory.CreateDirectory(IconFolder);
            Directory.CreateDirectory(PrefabFolder);

            SajuUiData SajuUi = AssetDatabase.LoadAssetAtPath<SajuUiData>(SajuUiPath);
            List<FRow> Rows = BuildRows();
            AddSuperiorRows(Rows);

            ItemCatalogData Catalog = AssetDatabase.LoadAssetAtPath<ItemCatalogData>(CatalogPath);
            GameObject CharmBase = EnsureBasePrefab("PF_Item_Charm", PrimitiveType.Cube, new Vector3(0.22f, 0.32f, 0.04f));
            GameObject PouchBase = EnsureBasePrefab("PF_Item_Pouch", PrimitiveType.Sphere, new Vector3(0.26f, 0.3f, 0.26f));

            List<ItemData> Created = new List<ItemData>(Rows.Count);
            foreach (FRow Row in Rows)
            {
                Color Tint = Row.Type == EItemType.Vital ? VitalColors[Row.VitalIndex] : (SajuUi != null ? SajuUi.GetGlyphColor(Row.Element) : Color.white);
                Sprite Icon = BuildIcon(Row, Tint, SajuUi);
                ItemData Item = EnsureItem(Row, Tint, Icon);
                GameObject Prefab = EnsureVariant(Row.Type == EItemType.Vital ? PouchBase : CharmBase, Row, Item);
                Item.Config.DropPrefab = Prefab;
                EditorUtility.SetDirty(Item);
                RegisterNetworkPrefab(Prefab);
                Created.Add(Item);
            }

            ItemProgressionData Progression = EnsureProgression();
            if (Catalog != null)
            {
                RegisterInCatalog(Catalog, Created, Progression);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[AccessoryItemBuilder] 장신구 {Created.Count}종 생성·갱신 완료 (드랍 프리팹·카탈로그·DA_ItemProgression, 아이콘은 없는 것만 생성).");
        }

        private static List<FRow> BuildRows()
        {
            List<FRow> Rows = new List<FRow>(21);
            for (int E = 1; E <= 5; E++)
            {
                EFiveElement Element = (EFiveElement)E;
                EFiveElement Overcome = SajuStatCalculator.GetOvercome(Element);
                Rows.Add(new FRow
                {
                    Id = 100 + E, Ident = "Qi_" + ElementIdent[E], Name = ElementColorName[E] + " 기운패", Type = EItemType.Qi, Element = Element,
                    Effect = new FItemModifier(EItemStatField.SajuQi, 1f),
                    Short = $"{ElementLetter[E]} 기운 +1.0 → {SkillName[E]} 배율 증가",
                    Detail = $"사주에 {ElementLetter[E]}({ElementHanja[E]}) 글자 하나를 빌려 온다. {SkillName[E]} 배율이 오른다.\n대가: {ElementLetter[(int)Overcome]}({SkillName[(int)Overcome]}) 배율 감소 (상극)."
                });
            }

            AddJudge(Rows, EFiveElement.Wood, EItemStatField.LightComboGrace, 0.2f, EItemCondition.WeaponMelee, EItemStatField.LightFinisherMultiplier, -0.1f,
                "연속 입력 유예 +0.2초", "일반공격 연속 입력 유예 +0.2초 (쌍검).\n대가: 연속 마지막 타 배율 -0.1.");
            AddJudge(Rows, EFiveElement.Fire, EItemStatField.BackAttackArcDegrees, 30f, EItemCondition.WeaponMelee, EItemStatField.BackAttackMultiplier, -0.1f,
                "백어택 범위 +30°", "강공격 백어택 판정 범위 +30° (쌍검).\n대가: 백어택 배율 -0.1.");
            AddJudge(Rows, EFiveElement.Earth, EItemStatField.WeakPointHitRadius, 0.1f, EItemCondition.WeaponRanged, EItemStatField.BowMaxMultiplier, -0.03f,
                "약점 판정 반경 +0.1m", "화살의 약점 판정 반경 +0.1m (활).\n대가: 활 최대 배율 -0.03.");
            AddJudge(Rows, EFiveElement.Metal, EItemStatField.ParryWindow, 0.05f, EItemCondition.Always, EItemStatField.CounterMultiplier, -0.1f,
                "반격 창 +0.05초", "반격(패링) 판정 창 +0.05초.\n대가: 반격 배율 -0.1.");
            AddJudge(Rows, EFiveElement.Water, EItemStatField.PreciseDodgeWindow, 0.05f, EItemCondition.Always, EItemStatField.DodgeAttackMultiplier, -0.1f,
                "정밀 회피 창 +0.05초", "정밀 회피 판정 창 +0.05초.\n대가: 회피공격 배율 -0.1.");

            AddPosture(Rows, EFiveElement.Wood, new FItemModifier(EItemStatField.MarkCooldown, -1.5f, EItemCondition.OwnMark), new FItemModifier(EItemStatField.MarkDuration, -0.5f, EItemCondition.OwnMark),
                "연계 표시 재사용 -1.5초", "내가 만든 연계 표시의 재사용 대기 -1.5초.\n대가: 내 연계 표시 유지 -0.5초.");
            AddPosture(Rows, EFiveElement.Fire, new FItemModifier(EItemStatField.GroggyDuration, 1f, EItemCondition.OwnGroggy), new FItemModifier(EItemStatField.GroggyStateMultiplier, -0.3f, EItemCondition.OwnGroggy),
                "그로기 시간 +1초", "내가 완성한 연계로 들어간 그로기 +1초.\n대가: 그 그로기 동안 내 피해 배율 -0.3.");
            AddPosture(Rows, EFiveElement.Earth, new FItemModifier(EItemStatField.WeakPointActiveSeconds, 3f, EItemCondition.WeaponRanged), new FItemModifier(EItemStatField.WeakPointDamageMultiplier, -0.1f, EItemCondition.WeaponRanged),
                "약점 열림 +3초 (내 화살)", "약점이 닫힌 뒤에도 내 화살에는 3초 더 약점 판정 (활).\n대가: 내 약점 피해 배율 -0.1.");
            AddPosture(Rows, EFiveElement.Metal, new FItemModifier(EItemStatField.NoPrimaryPostureBonus, 0.25f, EItemCondition.NoPrimaryLink, EPlayerSkill.Counter), new FItemModifier(EItemStatField.ParryStaminaCost, 3f),
                "태세 감소 +25% (주스킬 0명 연계, 반격)", "주스킬 0명 연계에 반격으로 참여하면 태세 감소 +25%.\n대가: 가드·패링 1회 기력 +3.");
            AddPosture(Rows, EFiveElement.Water, new FItemModifier(EItemStatField.NoPrimaryPostureBonus, 0.25f, EItemCondition.NoPrimaryLink, EPlayerSkill.DodgeAttack), new FItemModifier(EItemStatField.DodgeStaminaCost, 4f),
                "태세 감소 +25% (주스킬 0명 연계, 회피공격)", "주스킬 0명 연계에 회피공격으로 참여하면 태세 감소 +25%.\n대가: 회피 기력 +4.");

            AddVital(Rows, 0, "MaxHealth", "생명 주머니", new FItemModifier(EItemStatField.MaxHealth, 20f), null, "최대 HP +20", "최대 HP +20.");
            AddVital(Rows, 1, "MaxStamina", "숨 주머니", new FItemModifier(EItemStatField.MaxStamina, 20f), new FItemModifier(EItemStatField.StaminaRegenDelay, 0.3f), "최대 기력 +20", "최대 기력 +20.\n대가: 기력 회복 대기 +0.3초.");
            AddVital(Rows, 2, "RegenDelay", "고른숨 주머니", new FItemModifier(EItemStatField.StaminaRegenDelay, -0.3f), new FItemModifier(EItemStatField.MaxStamina, -10f), "기력 회복 대기 -0.3초", "기력 회복 대기 -0.3초.\n대가: 최대 기력 -10.");
            AddVital(Rows, 3, "RegenRate", "단숨 주머니", new FItemModifier(EItemStatField.StaminaRegenPerSecond, 5f), new FItemModifier(EItemStatField.MaxHealth, -10f), "기력 회복 초당 +5", "기력 회복 초당 +5.\n대가: 최대 HP -10.");
            AddVital(Rows, 4, "Sturdy", "든든 주머니", new FItemModifier(EItemStatField.MaxHealth, 30f), new FItemModifier(EItemStatField.MaxStamina, -20f), "최대 HP +30", "최대 HP +30.\n대가: 최대 기력 -20.");
            AddVital(Rows, 5, "PotionHeal", "약효 주머니", new FItemModifier(EItemStatField.PotionHealBonus, 10f), null, "회복 물약 회복량 +10", "회복 물약 1개 회복량 +10.");
            return Rows;
        }

        private static void AddJudge(List<FRow> Rows, EFiveElement Element, EItemStatField Field, float Value, EItemCondition Condition, EItemStatField CostField, float CostValue, string Short, string Detail)
        {
            int E = (int)Element;
            Rows.Add(new FRow
            {
                Id = 110 + E, Ident = "Judge_" + ElementIdent[E], Name = ElementColorName[E] + " 판정패", Type = EItemType.Judge, Element = Element,
                Effect = new FItemModifier(Field, Value, Condition), bHasCost = true, Cost = new FItemModifier(CostField, CostValue, Condition), Short = Short, Detail = Detail
            });
        }

        private static void AddPosture(List<FRow> Rows, EFiveElement Element, FItemModifier Effect, FItemModifier Cost, string Short, string Detail)
        {
            int E = (int)Element;
            Rows.Add(new FRow
            {
                Id = 120 + E, Ident = "Posture_" + ElementIdent[E], Name = ElementColorName[E] + " 태세패", Type = EItemType.Posture, Element = Element,
                Effect = Effect, bHasCost = true, Cost = Cost, Short = Short, Detail = Detail
            });
        }

        private static void AddVital(List<FRow> Rows, int Index, string Ident, string Name, FItemModifier Effect, FItemModifier? Cost, string Short, string Detail)
        {
            Rows.Add(new FRow
            {
                Id = 201 + Index, Ident = "Vital_" + Ident, Name = Name, Type = EItemType.Vital, Element = EFiveElement.None, VitalIndex = Index,
                Effect = Effect, bHasCost = Cost.HasValue, Cost = Cost ?? default, Short = Short, Detail = Detail
            });
        }

        private static ItemData EnsureItem(FRow Row, Color Tint, Sprite Icon)
        {
            string Path = $"{ItemFolder}/DA_Item_{Row.Ident}.asset";
            ItemData Item = AssetDatabase.LoadAssetAtPath<ItemData>(Path);
            if (Item == null)
            {
                Item = ScriptableObject.CreateInstance<ItemData>();
                AssetDatabase.CreateAsset(Item, Path);
            }

            FItemConfig Cfg = Item.Config;
            Cfg.Id = Row.Id;
            Cfg.DisplayName = Row.Name;
            Cfg.Description = Row.Detail;
            Cfg.ShortDescription = Row.Short;
            Cfg.Kind = EItemKind.Accessory;
            Cfg.Icon = Icon;
            Cfg.MaxStack = 999;
            Cfg.bUsable = false;
            Cfg.HealAmount = 0f;
            Cfg.Category = Row.Type == EItemType.Vital ? EItemCategory.Vital : EItemCategory.Element;
            Cfg.Type = Row.Type;
            Cfg.Element = Row.Element;
            Cfg.Tier = Row.Tier;
            Cfg.Effects = new[] { Row.Effect };
            Cfg.Costs = Row.bHasCost ? new[] { Row.Cost } : new FItemModifier[0];
            Cfg.DropWeight = Row.Tier == EItemTier.Normal ? 1f : 0f;
            Cfg.TintColor = Tint;
            EditorUtility.SetDirty(Item);
            return Item;
        }

        private static GameObject EnsureBasePrefab(string Name, PrimitiveType Shape, Vector3 Scale)
        {
            string Path = $"{PrefabFolder}/{Name}.prefab";
            GameObject Existing = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            if (Existing != null)
            {
                return Existing;
            }

            GameObject Source = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefabPath);
            GameObject Instance = (GameObject)PrefabUtility.InstantiatePrefab(Source);
            PrefabUtility.UnpackPrefabInstance(Instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Instance.name = Name;
            Transform Visual = Instance.transform.Find("Visual");
            if (Visual != null && Visual.TryGetComponent(out MeshFilter Filter))
            {
                GameObject Primitive = GameObject.CreatePrimitive(Shape);
                Filter.sharedMesh = Primitive.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(Primitive);
                Visual.localScale = Scale;
            }

            GameObject Saved = PrefabUtility.SaveAsPrefabAsset(Instance, Path);
            Object.DestroyImmediate(Instance);
            return Saved;
        }

        private static GameObject EnsureVariant(GameObject Base, FRow Row, ItemData Item)
        {
            string Path = $"{PrefabFolder}/PF_Item_{Row.Ident}.prefab";
            GameObject Existing = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            if (Existing == null)
            {
                GameObject Instance = (GameObject)PrefabUtility.InstantiatePrefab(Base);
                Instance.name = $"PF_Item_{Row.Ident}";
                Existing = PrefabUtility.SaveAsPrefabAsset(Instance, Path);
                Object.DestroyImmediate(Instance);
            }

            GameObject Contents = PrefabUtility.LoadPrefabContents(Path);
            WorldItem World = Contents.GetComponent<WorldItem>();
            SerializedObject So = new SerializedObject(World);
            So.FindProperty("ItemAsset").objectReferenceValue = Item;
            So.FindProperty("Amount").intValue = 1;
            So.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(Contents, Path);
            PrefabUtility.UnloadPrefabContents(Contents);
            return AssetDatabase.LoadAssetAtPath<GameObject>(Path);
        }

        private static void RegisterNetworkPrefab(GameObject Prefab)
        {
            NetworkPrefabsList List = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(NetworkPrefabsPath);
            if (List == null || Prefab == null)
            {
                return;
            }

            foreach (NetworkPrefab Entry in List.PrefabList)
            {
                if (Entry.Prefab == Prefab)
                {
                    return;
                }
            }

            List.Add(new NetworkPrefab { Prefab = Prefab });
            EditorUtility.SetDirty(List);
        }

        private static ItemProgressionData EnsureProgression()
        {
            ItemProgressionData Data = AssetDatabase.LoadAssetAtPath<ItemProgressionData>(ProgressionPath);
            if (Data == null)
            {
                Data = ScriptableObject.CreateInstance<ItemProgressionData>();
                AssetDatabase.CreateAsset(Data, ProgressionPath);
            }

            EnemyCombatData MiniBoss01 = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(MiniBoss01Path);
            SerializedObject So = new SerializedObject(Data);
            SerializedProperty Zones = So.FindProperty("Zones");
            Zones.arraySize = 5;
            SetZone(Zones.GetArrayElementAtIndex(0), "Z02", 1, EZoneEnterCondition.GameStart, null, 10, 2, 0.15f, 1, string.Empty);
            SetZone(Zones.GetArrayElementAtIndex(1), "Z03", 2, EZoneEnterCondition.PreviousZoneGuaranteeDone, null, 0, 2, 0.15f, 1, "BR01");
            SetZone(Zones.GetArrayElementAtIndex(2), "Z04", 3, EZoneEnterCondition.BossKilled, MiniBoss01, 10, 2, 0.15f, 1, string.Empty);
            SetZone(Zones.GetArrayElementAtIndex(3), "Z05", 4, EZoneEnterCondition.PreviousZoneGuaranteeDone, null, 0, 2, 0.15f, 1, "BR02");
            SetZone(Zones.GetArrayElementAtIndex(4), "Z06", 5, EZoneEnterCondition.BossKilled, null, 0, 0, 0f, 0, string.Empty);

            SerializedProperty Rates = So.FindProperty("StackRates");
            float[] RateValues = { 1f, 0.5f, 0.25f, 0f };
            Rates.arraySize = RateValues.Length;
            for (int I = 0; I < RateValues.Length; I++) Rates.GetArrayElementAtIndex(I).floatValue = RateValues[I];
            So.FindProperty("MaxEquipSlots").intValue = 5;

            List<FItemStatBound> Bounds = new List<FItemStatBound>
            {
                Min(EItemStatField.LightComboGrace, 0f), Min(EItemStatField.LightFinisherMultiplier, 0.1f), Max(EItemStatField.BackAttackArcDegrees, 180f),
                Min(EItemStatField.BackAttackMultiplier, 1f), Min(EItemStatField.WeakPointHitRadius, 0.05f), Min(EItemStatField.WeakPointDamageMultiplier, 1f),
                Min(EItemStatField.ParryWindow, 0f), Min(EItemStatField.CounterMultiplier, 1f), Min(EItemStatField.PreciseDodgeWindow, 0f),
                Min(EItemStatField.DodgeAttackMultiplier, 0.1f), Min(EItemStatField.MarkCooldown, 0f), Min(EItemStatField.MarkDuration, 3f),
                new FItemStatBound { Field = EItemStatField.GroggyDuration, bHasMin = true, Min = 0f, bHasMax = true, Max = 6f },
                Min(EItemStatField.GroggyStateMultiplier, 1f), Min(EItemStatField.ParryStaminaCost, 0f), Min(EItemStatField.DodgeStaminaCost, 0f),
                Min(EItemStatField.MaxHealth, 1f), Min(EItemStatField.MaxStamina, 1f), Min(EItemStatField.StaminaRegenDelay, 0f),
                Min(EItemStatField.StaminaRegenPerSecond, 1f), Min(EItemStatField.PotionHealBonus, 0f)
            };
            SerializedProperty BoundsProp = So.FindProperty("Bounds");
            BoundsProp.arraySize = Bounds.Count;
            for (int I = 0; I < Bounds.Count; I++)
            {
                SerializedProperty B = BoundsProp.GetArrayElementAtIndex(I);
                B.FindPropertyRelative("Field").enumValueIndex = (int)Bounds[I].Field;
                B.FindPropertyRelative("bHasMin").boolValue = Bounds[I].bHasMin;
                B.FindPropertyRelative("Min").floatValue = Bounds[I].Min;
                B.FindPropertyRelative("bHasMax").boolValue = Bounds[I].bHasMax;
                B.FindPropertyRelative("Max").floatValue = Bounds[I].Max;
            }

            SerializedProperty Rewards = So.FindProperty("BossRewards");
            Rewards.arraySize = 2;
            SetReward(Rewards.GetArrayElementAtIndex(0), "BR01", MiniBoss01, EBossRewardColorRule.DayStemElement);
            SetReward(Rewards.GetArrayElementAtIndex(1), "BR02", null, EBossRewardColorRule.RandomDistinct);
            So.FindProperty("StackHintEnemy").objectReferenceValue = MiniBoss01;
            So.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(Data);
            return Data;
        }

        private static FItemStatBound Min(EItemStatField Field, float Value) => new FItemStatBound { Field = Field, bHasMin = true, Min = Value };
        private static FItemStatBound Max(EItemStatField Field, float Value) => new FItemStatBound { Field = Field, bHasMax = true, Max = Value };

        private static void SetZone(SerializedProperty Zone, string Id, int Slots, EZoneEnterCondition When, EnemyCombatData Boss, int Guaranteed, int PerKill, float Chance, int PostItems, string RewardId)
        {
            Zone.FindPropertyRelative("ZoneId").stringValue = Id;
            Zone.FindPropertyRelative("EquipSlotCount").intValue = Slots;
            Zone.FindPropertyRelative("EnterWhen").enumValueIndex = (int)When;
            Zone.FindPropertyRelative("EnterBoss").objectReferenceValue = Boss;
            Zone.FindPropertyRelative("GuaranteedKillCount").intValue = Guaranteed;
            Zone.FindPropertyRelative("ItemsPerGuaranteedKill").intValue = PerKill;
            Zone.FindPropertyRelative("PostGuaranteeChance").floatValue = Chance;
            Zone.FindPropertyRelative("PostGuaranteeItems").intValue = PostItems;
            Zone.FindPropertyRelative("BossRewardId").stringValue = RewardId;
        }

        private static void SetReward(SerializedProperty Reward, string Id, EnemyCombatData Boss, EBossRewardColorRule ColorRule)
        {
            Reward.FindPropertyRelative("RewardId").stringValue = Id;
            Reward.FindPropertyRelative("BossEnemy").objectReferenceValue = Boss;
            Reward.FindPropertyRelative("PerPlayerCount").intValue = 1;
            Reward.FindPropertyRelative("ColorRule").enumValueIndex = (int)ColorRule;
            SerializedProperty Pool = Reward.FindPropertyRelative("TypePool");
            Pool.arraySize = 3;
            Pool.GetArrayElementAtIndex(0).enumValueIndex = (int)EItemType.Qi;
            Pool.GetArrayElementAtIndex(1).enumValueIndex = (int)EItemType.Judge;
            Pool.GetArrayElementAtIndex(2).enumValueIndex = (int)EItemType.Posture;
            Reward.FindPropertyRelative("Tier").enumValueIndex = (int)EItemTier.Superior;
        }

        private static void RegisterInCatalog(ItemCatalogData Catalog, List<ItemData> Created, ItemProgressionData Progression)
        {
            SerializedObject So = new SerializedObject(Catalog);
            SerializedProperty Entries = So.FindProperty("Entries");
            HashSet<Object> Existing = new HashSet<Object>();
            for (int I = 0; I < Entries.arraySize; I++) Existing.Add(Entries.GetArrayElementAtIndex(I).objectReferenceValue);
            foreach (ItemData Item in Created)
            {
                if (Existing.Contains(Item)) continue;
                Entries.arraySize++;
                Entries.GetArrayElementAtIndex(Entries.arraySize - 1).objectReferenceValue = Item;
            }

            So.FindProperty("ProgressionRules").objectReferenceValue = Progression;
            So.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(Catalog);
        }

        private static Sprite BuildIcon(FRow Row, Color Tint, SajuUiData SajuUi)
        {
            string Path = $"{IconFolder}/ICO_{Row.Ident}.png";
            // 아이콘은 이미지 생성본으로 교체됐으므로 메뉴를 다시 실행해도 덮어쓰지 않는다.
            Sprite Existing = AssetDatabase.LoadAssetAtPath<Sprite>(Path);
            if (Existing != null)
            {
                return Existing;
            }

            Color[] Pixels = new Color[IconSize * IconSize];
            Color Dark = Color.Lerp(Tint, Color.black, 0.55f);
            Color Light = Color.Lerp(Tint, Color.white, 0.55f);
            bool bPouch = Row.Type == EItemType.Vital;
            for (int Y = 0; Y < IconSize; Y++)
            {
                for (int X = 0; X < IconSize; X++)
                {
                    Vector2 P = new Vector2((X + 0.5f) / IconSize * 2f - 1f, (Y + 0.5f) / IconSize * 2f - 1f);
                    float Body = bPouch ? PouchSdf(P) : CharmSdf(P);
                    Color C = Color.clear;
                    C = Over(C, new Color(0f, 0f, 0f, 0.45f), Fill(Body - 0.06f, 0.03f) * (1f - Fill(Body, 0.02f)));
                    C = Over(C, Dark, Fill(Body, 0.015f));
                    C = Over(C, Tint, Fill(Body + 0.05f, 0.015f));
                    float Inside = Fill(Body + 0.05f, 0.015f);
                    float Mark = bPouch ? VitalMarkSdf(P, Row.VitalIndex) : TypeMarkSdf(P, Row.Type);
                    C = Over(C, Light, Fill(Mark - 0.03f, 0.015f) * Inside);
                    C = Over(C, Dark, Fill(Mark, 0.015f) * Inside);
                    if (!bPouch)
                    {
                        float Glyph = HanjaSdf((P - new Vector2(0f, -0.3f)) / 0.4f, Row.Element) * 0.4f;
                        C = Over(C, Light, Fill(Glyph - 0.03f, 0.015f) * Inside);
                        C = Over(C, Dark, Fill(Glyph, 0.015f) * Inside);
                    }

                    if (Row.Tier == EItemTier.Superior)
                    {
                        C = DrawSuperiorBorder(C, P, Body, Inside, SajuUi, Light);
                    }
                    Pixels[Y * IconSize + X] = C;
                }
            }

            Texture2D Tex = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
            Tex.SetPixels(Pixels);
            Tex.Apply();
            File.WriteAllBytes(Path, Tex.EncodeToPNG());
            Object.DestroyImmediate(Tex);
            AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceUpdate);
            TextureImporter Importer = (TextureImporter)AssetImporter.GetAtPath(Path);
            Importer.textureType = TextureImporterType.Sprite;
            Importer.spriteImportMode = SpriteImportMode.Single;
            Importer.alphaIsTransparency = true;
            Importer.mipmapEnabled = false;
            Importer.maxTextureSize = 128;
            Importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(Path);
        }

        private static float Fill(float Distance, float Soft) => Mathf.Clamp01(0.5f - Distance / Soft);

        private static Color Over(Color Dst, Color Src, float Amount)
        {
            float A = Src.a * Amount;
            float OutA = A + Dst.a * (1f - A);
            if (OutA <= 0f) return Color.clear;
            Color Rgb = (Src * A + Dst * Dst.a * (1f - A)) / OutA;
            Rgb.a = OutA;
            return Rgb;
        }

        private static float RoundRect(Vector2 P, Vector2 Half, float Radius)
        {
            Vector2 D = new Vector2(Mathf.Abs(P.x), Mathf.Abs(P.y)) - Half + Vector2.one * Radius;
            return new Vector2(Mathf.Max(D.x, 0f), Mathf.Max(D.y, 0f)).magnitude + Mathf.Min(Mathf.Max(D.x, D.y), 0f) - Radius;
        }

        private static float Circle(Vector2 P, Vector2 C, float R) => (P - C).magnitude - R;
        private static float Ring(Vector2 P, Vector2 C, float R, float Thick) => Mathf.Abs((P - C).magnitude - R) - Thick;

        private static float Segment(Vector2 P, Vector2 A, Vector2 B, float Thick)
        {
            Vector2 Pa = P - A;
            Vector2 Ba = B - A;
            float H = Mathf.Clamp01(Vector2.Dot(Pa, Ba) / Vector2.Dot(Ba, Ba));
            return (Pa - Ba * H).magnitude - Thick;
        }

        private static float CharmSdf(Vector2 P)
        {
            float Plaque = RoundRect(P - new Vector2(0f, -0.08f), new Vector2(0.56f, 0.78f), 0.16f);
            float Hole = Circle(P, new Vector2(0f, 0.55f), 0.07f);
            return Mathf.Max(Plaque, -Hole);
        }

        private static float PouchSdf(Vector2 P)
        {
            float Bag = Circle(new Vector2(P.x, P.y * 1.08f), new Vector2(0f, -0.22f), 0.66f);
            float Neck = RoundRect(P - new Vector2(0f, 0.45f), new Vector2(0.22f, 0.12f), 0.05f);
            float Frill = RoundRect(P - new Vector2(0f, 0.66f), new Vector2(0.36f, 0.12f), 0.08f);
            return Mathf.Min(Bag, Mathf.Min(Neck, Frill));
        }

        private static readonly Vector4[][] HanjaStrokes =
        {
            new Vector4[0],
            new[] { new Vector4(-0.85f, 0.35f, 0.85f, 0.35f), new Vector4(0f, 0.9f, 0f, -0.9f), new Vector4(0f, 0.3f, -0.8f, -0.6f), new Vector4(0f, 0.3f, 0.8f, -0.6f) },
            new[] { new Vector4(-0.65f, 0.45f, -0.45f, 0.1f), new Vector4(0.65f, 0.45f, 0.45f, 0.1f), new Vector4(0f, 0.9f, -0.05f, 0f), new Vector4(-0.05f, 0f, -0.8f, -0.85f), new Vector4(0.05f, 0.05f, 0.8f, -0.85f) },
            new[] { new Vector4(-0.6f, 0.25f, 0.6f, 0.25f), new Vector4(-0.9f, -0.75f, 0.9f, -0.75f), new Vector4(0f, 0.85f, 0f, -0.75f) },
            new[]
            {
                new Vector4(0f, 0.95f, -0.9f, 0.25f), new Vector4(0f, 0.95f, 0.9f, 0.25f), new Vector4(-0.45f, 0.15f, 0.45f, 0.15f), new Vector4(-0.55f, -0.25f, 0.55f, -0.25f),
                new Vector4(0f, 0.15f, 0f, -0.8f), new Vector4(-0.45f, -0.4f, -0.3f, -0.65f), new Vector4(0.45f, -0.4f, 0.3f, -0.65f), new Vector4(-0.85f, -0.85f, 0.85f, -0.85f)
            },
            new[]
            {
                new Vector4(0f, 0.95f, 0f, -0.85f), new Vector4(0f, -0.85f, -0.2f, -0.7f), new Vector4(-0.75f, 0.35f, -0.25f, 0.35f), new Vector4(-0.25f, 0.35f, -0.8f, -0.6f),
                new Vector4(0.75f, 0.55f, 0.15f, 0f), new Vector4(0.15f, 0f, 0.8f, -0.8f)
            }
        };

        private static float HanjaSdf(Vector2 P, EFiveElement Element)
        {
            Vector4[] Strokes = HanjaStrokes[(int)Element];
            float D = 10f;
            for (int I = 0; I < Strokes.Length; I++)
            {
                D = Mathf.Min(D, Segment(P, new Vector2(Strokes[I].x, Strokes[I].y), new Vector2(Strokes[I].z, Strokes[I].w), 0.1f));
            }

            return D;
        }

        private static float TypeMarkSdf(Vector2 P, EItemType Type)
        {
            Vector2 C = new Vector2(0f, 0.27f);
            switch (Type)
            {
                case EItemType.Qi:
                    return Mathf.Min(Ring(P, C, 0.16f, 0.035f), Circle(P, C, 0.06f));
                case EItemType.Judge:
                {
                    Vector2 D = P - C;
                    float Diamond = (Mathf.Abs(D.x) + Mathf.Abs(D.y)) - 0.2f;
                    return Mathf.Min(Mathf.Max(Diamond, -((Mathf.Abs(D.x) + Mathf.Abs(D.y)) - 0.12f)), Circle(P, C, 0.045f));
                }
                default:
                    return Mathf.Min(Mathf.Min(Segment(P, C + new Vector2(-0.18f, 0.1f), C + new Vector2(0f, -0.04f), 0.035f),
                            Segment(P, C + new Vector2(0.18f, 0.1f), C + new Vector2(0f, -0.04f), 0.035f)),
                        Mathf.Min(Segment(P, C + new Vector2(-0.18f, -0.04f), C + new Vector2(0f, -0.18f), 0.035f),
                            Segment(P, C + new Vector2(0.18f, -0.04f), C + new Vector2(0f, -0.18f), 0.035f)));
            }
        }

        private static float VitalMarkSdf(Vector2 P, int Index)
        {
            Vector2 C = new Vector2(0f, -0.22f);
            switch (Index)
            {
                case 0:
                {
                    Vector2 Q = P - C;
                    float Lobes = Mathf.Min(Circle(Q, new Vector2(-0.11f, 0.06f), 0.13f), Circle(Q, new Vector2(0.11f, 0.06f), 0.13f));
                    float Tip = Mathf.Max(Mathf.Abs(Q.x) * 0.9f + (Q.y * -0.75f) - 0.18f, -Q.y - 0.24f);
                    return Mathf.Min(Lobes, Mathf.Max(Tip, Q.y - 0.08f));
                }
                case 1:
                    return Mathf.Min(Segment(P, C + new Vector2(-0.22f, 0.1f), C + new Vector2(0.22f, 0.1f), 0.03f),
                        Mathf.Min(Segment(P, C + new Vector2(-0.16f, 0f), C + new Vector2(0.16f, 0f), 0.03f), Segment(P, C + new Vector2(-0.1f, -0.1f), C + new Vector2(0.1f, -0.1f), 0.03f)));
                case 2:
                    return Mathf.Min(Ring(P, C, 0.08f, 0.025f), Ring(P, C, 0.2f, 0.025f));
                case 3:
                {
                    float Arc = Mathf.Max(Ring(P, C + new Vector2(0f, -0.05f), 0.18f, 0.03f), -(P.y - C.y));
                    return Mathf.Min(Arc, Segment(P, C + new Vector2(-0.24f, 0.08f), C + new Vector2(0.1f, 0.08f), 0.03f));
                }
                case 4:
                {
                    Vector2 Q = P - C;
                    float Hex = Mathf.Max(Mathf.Abs(Q.y) * 1.15f, Mathf.Abs(Q.x) * 0.866f + Mathf.Abs(Q.y) * 0.575f) - 0.2f;
                    return Mathf.Max(Hex, -(Mathf.Max(Mathf.Abs(Q.y) * 1.15f, Mathf.Abs(Q.x) * 0.866f + Mathf.Abs(Q.y) * 0.575f) - 0.13f));
                }
                default:
                {
                    Vector2 Q = P - C;
                    float Bowl = Mathf.Max(Circle(Q, new Vector2(0f, 0.08f), 0.22f), Q.y - 0.06f);
                    return Mathf.Min(Bowl, Segment(P, C + new Vector2(-0.26f, 0.08f), C + new Vector2(0.26f, 0.08f), 0.025f));
                }
            }
        }
    }
}
