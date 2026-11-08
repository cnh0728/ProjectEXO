using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// [2026-11-08 추가] 인벤토리 UI 프리팹 ↔ 코드 어긋남 검증 (DEC-027 방식, tests.md). 프리팹을 다시 만들거나 손으로 고친 뒤
    /// 직렬화 참조가 비면 Play 전에 여기서 잡는다. 선택 필드(아이콘 등)만 비워 둘 수 있다.
    /// 섹션 재구성 요구사항: 엽전·탭 오브젝트 없음, 섹션 3개·P1/P2 칩·우리 사주 탭(오브젝트 비활성화로 제거 가능) 존재.
    /// </summary>
    public sealed class InventoryUiPrefabTests
    {
        private const string CanvasPath = "Assets/Prefabs/UI/PF_InventoryCanvas.prefab";
        private const string SlotPath = "Assets/Prefabs/UI/PF_InventorySlot.prefab";
        private const string PotionRowPath = "Assets/Prefabs/UI/PF_InventoryPotionRow.prefab";
        private const string EquipCardPath = "Assets/Prefabs/UI/PF_InventoryEquipCard.prefab";

        private static GameObject Load(string Path)
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            Assert.That(Prefab, Is.Not.Null, $"{Path} 프리팹이 없습니다 (메뉴 ProjectEXO/UI/Build Inventory Prefabs)");
            return Prefab;
        }

        /// <summary>컴포넌트의 모든 ObjectReference 직렬화 필드 중 비어 있는 이름을 모은다 (m_Script 제외).</summary>
        private static List<string> FindNullReferences(Component Target, HashSet<string> Optional)
        {
            List<string> Missing = new List<string>();
            SerializedObject So = new SerializedObject(Target);
            SerializedProperty P = So.GetIterator();
            bool bEnterChildren = true;
            while (P.NextVisible(bEnterChildren))
            {
                bEnterChildren = true;
                if (P.propertyType != SerializedPropertyType.ObjectReference || P.name == "m_Script")
                {
                    continue;
                }

                if (P.objectReferenceValue == null && !Optional.Contains(P.name) && !Optional.Contains(P.propertyPath))
                {
                    Missing.Add(P.propertyPath);
                }
            }

            return Missing;
        }

        private static Transform FindDeep(Transform Root, string Name)
        {
            if (Root.name == Name) return Root;
            for (int I = 0; I < Root.childCount; I++)
            {
                Transform Found = FindDeep(Root.GetChild(I), Name);
                if (Found != null) return Found;
            }

            return null;
        }

        [Test]
        public void Canvas_InventoryView_HasNoMissingReferences()
        {
            InventoryView View = Load(CanvasPath).GetComponent<InventoryView>();
            Assert.That(View, Is.Not.Null, "루트에 InventoryView가 없습니다");
            List<string> Missing = FindNullReferences(View, new HashSet<string> { "ItemIconImage" });
            Assert.That(Missing, Is.Empty, "비어 있는 참조: " + string.Join(", ", Missing));
        }

        [Test]
        public void Canvas_HasSectionsChipsAndDetailTabs_AndNoCurrencyOrFilterTabs()
        {
            Transform Root = Load(CanvasPath).transform;
            foreach (string Required in new[] { "SectionStack", "PotionHeader", "PotionList", "EquipmentHeader", "EquipmentRow", "LootHeader", "SlotGrid", "LocalChip", "PartnerChip", "ItemTab", "SajuTab", "ItemInfoPage", "SajuPage", "Footer" })
            {
                Assert.That(FindDeep(Root, Required), Is.Not.Null, $"'{Required}' 오브젝트가 프리팹에 없습니다");
            }

            foreach (string Removed in new[] { "CurrencyText", "CurrencyIcon", "Tabs", "AllTab", "ConsumableTab", "EquipmentTab" })
            {
                Assert.That(FindDeep(Root, Removed), Is.Null, $"'{Removed}'은 제거 대상입니다 (엽전 표시·전체/소모품/장비 탭)");
            }
        }

        [Test]
        public void Canvas_SectionOrder_IsPotionEquipmentLoot()
        {
            Transform Stack = FindDeep(Load(CanvasPath).transform, "SectionStack");
            Assert.That(Stack, Is.Not.Null);
            int Potion = FindDeep(Stack, "PotionHeader").GetSiblingIndex();
            int Equip = FindDeep(Stack, "EquipmentHeader").GetSiblingIndex();
            int Loot = FindDeep(Stack, "LootHeader").GetSiblingIndex();
            Assert.That(Potion, Is.LessThan(Equip), "물약 섹션이 장비보다 위");
            Assert.That(Equip, Is.LessThan(Loot), "장비 섹션이 획득 아이템보다 위");
        }

        [Test]
        public void Canvas_SajuTab_IsSeparateObjectUnderTabRow()
        {
            // 검토 중인 선택 기능: SajuTab 오브젝트만 비활성화해도 ItemTab이 남아 레이아웃이 유지돼야 한다 → 같은 부모(레이아웃 그룹) 아래 형제여야 한다
            Transform Root = Load(CanvasPath).transform;
            Transform Saju = FindDeep(Root, "SajuTab");
            Transform Item = FindDeep(Root, "ItemTab");
            Assert.That(Saju.parent, Is.SameAs(Item.parent));
            Assert.That(Saju.parent.GetComponent<UnityEngine.UI.HorizontalOrVerticalLayoutGroup>(), Is.Not.Null, "탭 줄은 레이아웃 그룹이어야 남은 탭이 자리를 채운다");
        }

        /// <summary>[2026-11-08 추가] 획득 아이템 격자는 10칸 1행이고, 예시 내용(물약 1행·장비 2카드·슬롯 10칸)을 채워도 섹션 묶음이 왼쪽 패널 안에 들어간다.</summary>
        [Test]
        public void Canvas_SectionStack_FitsInsideSlotPanel_WithTenLootSlots()
        {
            GameObject Canvas = Object.Instantiate(Load(CanvasPath));
            try
            {
                SerializedObject ViewSo = new SerializedObject(Canvas.GetComponent<InventoryView>());
                int MinSlots = ViewSo.FindProperty("MinSlotCount").intValue;
                Assert.That(MinSlots, Is.EqualTo(10), "획득 아이템 칸 수 표시 기본값은 10 (PartyInventory.LootSlotCapacity와 같게)");

                Transform Root = Canvas.transform;
                FindDeep(Root, "InventoryPanel").gameObject.SetActive(true);
                Transform PotionList = FindDeep(Root, "PotionList");
                Transform EquipRow = FindDeep(Root, "EquipmentRow");
                Transform Grid = FindDeep(Root, "SlotGrid");
                Object.Instantiate(Load(PotionRowPath), PotionList);
                Object.Instantiate(Load(EquipCardPath), EquipRow);
                Object.Instantiate(Load(EquipCardPath), EquipRow);
                for (int I = 0; I < MinSlots; I++) Object.Instantiate(Load(SlotPath), Grid);

                RectTransform Stack = (RectTransform)FindDeep(Root, "SectionStack");
                RectTransform SlotPanel = (RectTransform)FindDeep(Root, "SlotPanel");
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(Stack);
                float Preferred = UnityEngine.UI.LayoutUtility.GetPreferredHeight(Stack);
                float Inner = SlotPanel.rect.height - 2f * Mathf.Abs(Stack.anchoredPosition.y);
                Assert.That(UnityEngine.UI.LayoutUtility.GetPreferredHeight((RectTransform)Grid), Is.EqualTo(Grid.GetComponent<UnityEngine.UI.GridLayoutGroup>().cellSize.y).Within(0.01f), "10칸은 한 줄");
                Assert.That(Preferred, Is.LessThanOrEqualTo(Inner), "섹션 묶음 " + Preferred + "px가 왼쪽 패널 안쪽 " + Inner + "px를 넘친다");
                Assert.That(Preferred, Is.LessThanOrEqualTo(Stack.rect.height), "섹션 묶음이 SectionStack 높이를 넘친다");
            }
            finally
            {
                Object.DestroyImmediate(Canvas);
            }
        }

        [Test]
        public void PotionRow_Widget_HasRowReferences()
        {
            InventoryItemCardWidget Widget = Load(PotionRowPath).GetComponent<InventoryItemCardWidget>();
            Assert.That(Widget, Is.Not.Null);
            List<string> Missing = FindNullReferences(Widget, new HashSet<string> { "LockIcon", "LocalBadge", "LocalBadgeText" });
            Assert.That(Missing, Is.Empty, "비어 있는 참조: " + string.Join(", ", Missing));
        }

        [Test]
        public void EquipCard_Widget_HasCardReferences()
        {
            InventoryItemCardWidget Widget = Load(EquipCardPath).GetComponent<InventoryItemCardWidget>();
            Assert.That(Widget, Is.Not.Null);
            List<string> Missing = FindNullReferences(Widget, new HashSet<string> { "DescriptionText", "GaugeRoot", "GaugeCellTemplate" });
            Assert.That(Missing, Is.Empty, "비어 있는 참조: " + string.Join(", ", Missing));
            Assert.That(FindDeep(Widget.transform, "LockIcon").gameObject.activeSelf, Is.False, "자물쇠는 기본 꺼짐 (동료 점유 시에만)");
        }

        [Test]
        public void Slot_Widget_HasNoMissingReferences()
        {
            InventorySlotWidget Widget = Load(SlotPath).GetComponent<InventorySlotWidget>();
            Assert.That(Widget, Is.Not.Null);
            List<string> Missing = FindNullReferences(Widget, new HashSet<string>());
            Assert.That(Missing, Is.Empty, "비어 있는 참조: " + string.Join(", ", Missing));
        }

        [Test]
        public void PotionAsset_HasShortDescriptionForRow()
        {
            ItemData Potion = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Data/Items/DA_Item_Potion.asset");
            Assert.That(Potion, Is.Not.Null);
            Assert.That(Potion.Config.ShortDescription, Is.Not.Empty, "물약 줄의 한 줄 설명은 에셋이 가진다 (예: 부활하면 최대치까지 다시 채워짐)");
        }
    }
}
