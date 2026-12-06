using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using ProjectEXO.Networking;
using ProjectEXO.Networking.Hud;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class QuickSlotTests
    {
        private const string QuickSlotPath = "Assets/Prefabs/UI/PF_UI_QuickSlot.prefab";
        private const string PotionPath = "Assets/Data/Items/DA_Item_Potion.asset";
        private const string AtlasPath = "Assets/Art/UI/Atlases/SA_UI_Inventory.spriteatlasv2";
        private const string BossPath = "Assets/Prefabs/PF_Enemy_MiniBoss01.prefab";
        private const string GameScenePath = "Assets/Scenes/LV_Game_Gyeongbokgung.unity";

        private static GameObject LoadQuickSlot()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(QuickSlotPath);
            Assert.That(Prefab, Is.Not.Null, QuickSlotPath);
            return Prefab;
        }

        private static T GetField<T>(QuickSlotView View, string Name) where T : Object
        {
            SerializedProperty Property = new SerializedObject(View).FindProperty(Name);
            Assert.That(Property, Is.Not.Null, Name);
            return Property.objectReferenceValue as T;
        }

        [Test]
        public void QuickSlotPrefab_References_UsePotionDataAndUseItemAction()
        {
            QuickSlotView View = LoadQuickSlot().GetComponent<QuickSlotView>();
            ItemData Potion = AssetDatabase.LoadAssetAtPath<ItemData>(PotionPath);
            Assert.That(View, Is.Not.Null);
            Assert.That(GetField<ItemData>(View, "Item"), Is.SameAs(Potion));
            Assert.That(GetField<Image>(View, "Icon").sprite, Is.SameAs(Potion.Icon), "퀵슬롯 아이콘은 인벤토리와 같은 DA_Item_Potion 아이콘이어야 한다");

            ScriptableObject UseAction = GetField<ScriptableObject>(View, "UseAction");
            Assert.That(UseAction, Is.Not.Null);
            Assert.That(UseAction.name, Is.EqualTo("Player/UseItem"));

            string[] Required = { "RootCanvas", "SlotButton", "KeyLabel", "CountLabel", "CountCanvas", "CheatIndicatorCanvas" };
            foreach (string Name in Required)
            {
                Assert.That(GetField<Object>(View, Name), Is.Not.Null, Name + " 참조가 비었다");
            }
        }

        [Test]
        public void QuickSlotPrefab_RaycastTargets_OnlySlotButtonGraphic()
        {
            GameObject Prefab = LoadQuickSlot();
            Button SlotButton = GetField<Button>(Prefab.GetComponent<QuickSlotView>(), "SlotButton");
            List<string> Raycastable = new List<string>();
            foreach (Graphic Item in Prefab.GetComponentsInChildren<Graphic>(true))
            {
                if (Item.raycastTarget) Raycastable.Add(Item.name);
            }

            Assert.That(Raycastable, Is.EqualTo(new[] { SlotButton.targetGraphic.name }), "Raycast Target은 클릭하는 슬롯 프레임에만 켠다");
        }

        [Test]
        public void QuickSlotPrefab_CountAndCheatIndicator_AreNestedCanvases()
        {
            GameObject Prefab = LoadQuickSlot();
            QuickSlotView View = Prefab.GetComponent<QuickSlotView>();
            Canvas Root = GetField<Canvas>(View, "RootCanvas");
            Canvas Count = GetField<Canvas>(View, "CountCanvas");
            Canvas Cheat = GetField<Canvas>(View, "CheatIndicatorCanvas");
            Component CountLabel = GetField<Component>(View, "CountLabel");

            Assert.That(Root.gameObject, Is.SameAs(Prefab));
            Assert.That(Count, Is.Not.SameAs(Root));
            Assert.That(Count.transform.IsChildOf(Root.transform), Is.True);
            Assert.That(CountLabel.GetComponentInParent<Canvas>(true), Is.SameAs(Count), "수량 글자는 하위 Canvas 안에 있어야 루트 Canvas를 다시 배칭하지 않는다");
            Assert.That(Cheat, Is.Not.SameAs(Root));
            Assert.That(Cheat.enabled, Is.False, "협동공격 표시는 기본 꺼짐");
        }

        [Test]
        public void QuickSlotPrefab_Sprites_AreInInventoryAtlas()
        {
            SpriteAtlas Atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AtlasPath);
            Assert.That(Atlas, Is.Not.Null, AtlasPath);
            foreach (Image Item in LoadQuickSlot().GetComponentsInChildren<Image>(true))
            {
                Assert.That(Item.sprite, Is.Not.Null, Item.name + " 스프라이트 없음 (흰 텍스처는 배치를 끊는다)");
                Assert.That(Atlas.CanBindTo(Item.sprite), Is.True, Item.name + "의 " + Item.sprite.name + "가 SA_UI_Inventory에 없다");
            }
        }

        [Test]
        public void QuickSlotView_ApplyZeroThenPositive_DimsBlocksAndRestores()
        {
            GameObject Instance = Object.Instantiate(LoadQuickSlot());
            try
            {
                QuickSlotView View = Instance.GetComponent<QuickSlotView>();
                Image Icon = GetField<Image>(View, "Icon");
                Button SlotButton = GetField<Button>(View, "SlotButton");
                Component CountLabel = GetField<Component>(View, "CountLabel");
                Color Usable = Icon.color;

                View.Apply(0, false);
                Assert.That(View.DisplayedCount, Is.EqualTo(0));
                Assert.That(SlotButton.interactable, Is.False);
                Assert.That(Icon.color.r, Is.LessThan(Usable.r), "수량 0이면 아이콘을 어둡게");

                View.Apply(3, true);
                Assert.That(View.DisplayedCount, Is.EqualTo(3));
                Assert.That(CountLabel.GetType().GetProperty("text").GetValue(CountLabel), Is.EqualTo("3"));
                Assert.That(SlotButton.interactable, Is.True);
                Assert.That(View.bDisplayedUsable, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(Instance);
            }
        }

        [Test]
        public void QuickSlotView_ShouldShow_HiddenDuringCinematicAndShownAfter()
        {
            Assert.That(CinematicScreen.bActive, Is.False);
            Assert.That(QuickSlotView.ShouldShow(true, CinematicScreen.bActive), Is.True);
            CinematicScreen.Begin(null);
            try
            {
                Assert.That(QuickSlotView.ShouldShow(true, CinematicScreen.bActive), Is.False, "시네마틱 중에는 숨긴다");
            }
            finally
            {
                CinematicScreen.End();
            }

            Assert.That(QuickSlotView.ShouldShow(true, CinematicScreen.bActive), Is.True, "시네마틱이 끝나면 다시 보인다");
            Assert.That(QuickSlotView.ShouldShow(false, false), Is.False, "인벤토리 준비 전에는 숨긴다");
        }

        [Test]
        public void MiniBoss01Prefab_HasAttackPauseCheat_WithPlaybackAndF3()
        {
            GameObject Boss = AssetDatabase.LoadAssetAtPath<GameObject>(BossPath);
            Assert.That(Boss, Is.Not.Null, BossPath);
            BossAttackPauseCheat Cheat = Boss.GetComponent<BossAttackPauseCheat>();
            Assert.That(Cheat, Is.Not.Null, "미니보스 1 루트에 BossAttackPauseCheat가 없다");
            SerializedObject So = new SerializedObject(Cheat);
            Assert.That(So.FindProperty("Playback").objectReferenceValue, Is.SameAs(Boss.GetComponent<EnemyAttackPlayback>()));
            Assert.That(So.FindProperty("Enemy").objectReferenceValue, Is.SameAs(Boss.GetComponent<NetworkEnemy>()));
            EnemyAnimatorDriver Driver = Boss.GetComponent<EnemyAnimatorDriver>();
            Assert.That(So.FindProperty("AnimatorDriver").objectReferenceValue, Is.SameAs(Driver));
            Assert.That(Driver.Animator, Is.Not.Null, "정지에 쓸 Animator가 없다");
            Assert.That(So.FindProperty("HitPlaySeconds").floatValue, Is.GreaterThan(0f));
            SerializedProperty KeyProperty = So.FindProperty("ToggleKey");
            Assert.That(KeyProperty.enumNames[KeyProperty.enumValueIndex], Is.EqualTo("F3"));
        }

        [Test]
        public void AttackPauseCheat_ShouldFreeze_OnlyWhenPausedNormalNoCutsceneAndAfterHitWindow()
        {
            Assert.That(BossAttackPauseCheat.ShouldFreeze(true, ProjectEXO.Combat.Core.EEnemyState.Normal, false, 10f, 9f), Is.True);
            Assert.That(BossAttackPauseCheat.ShouldFreeze(false, ProjectEXO.Combat.Core.EEnemyState.Normal, false, 10f, 9f), Is.False, "꺼져 있으면 움직인다");
            Assert.That(BossAttackPauseCheat.ShouldFreeze(true, ProjectEXO.Combat.Core.EEnemyState.Normal, false, 10f, 10.5f), Is.False, "맞은 직후에는 피격 동작을 재생한다");
            Assert.That(BossAttackPauseCheat.ShouldFreeze(true, ProjectEXO.Combat.Core.EEnemyState.Normal, true, 10f, 9f), Is.False, "컷씬 중에는 굳히지 않는다");
            Assert.That(BossAttackPauseCheat.ShouldFreeze(true, ProjectEXO.Combat.Core.EEnemyState.Dead, false, 10f, 9f), Is.False, "사망·막타 연출은 재생한다");
            Assert.That(BossAttackPauseCheat.ShouldFreeze(true, ProjectEXO.Combat.Core.EEnemyState.Groggy, false, 10f, 9f), Is.False, "그로기 동작은 재생한다");
        }

        [Test]
        public void GameScene_ContainsQuickSlotPrefabInstance()
        {
            string Guid = AssetDatabase.AssetPathToGUID(QuickSlotPath);
            Assert.That(System.IO.File.ReadAllText(GameScenePath), Does.Contain(Guid), "LV_Game_Gyeongbokgung에 PF_UI_QuickSlot 인스턴스가 없다");
        }

        [Test]
        public void Prefab_MatchesHudSpecLayout()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(QuickSlotPath);
            RectTransform Slot = (RectTransform)Prefab.transform.Find("Slot");
            Assert.IsNotNull(Slot);
            Assert.AreEqual(new Vector2(136f, 136f), Slot.sizeDelta, "E03 크기");
            Vector2 TopLeft = new Vector2(1920f + Slot.anchoredPosition.x - 136f, 1080f - Slot.anchoredPosition.y - 136f);
            Assert.AreEqual(new Vector2(1702f, 873f), TopLeft, "E03 위치 (Figma 왼쪽 위 기준)");

            RectTransform Key = null, Count = null;
            foreach (RectTransform Rect in Slot.GetComponentsInChildren<RectTransform>(true))
            {
                if (Rect.name == "KeyBadge") Key = Rect;
                if (Rect.name == "CountLabel") Count = Rect;
            }

            Assert.IsNotNull(Key);
            Assert.AreEqual(new Vector2(40f, 40f), Key.sizeDelta, "R 키 40×40");
            Assert.AreEqual(Vector2.one, Key.anchorMin, "R 키는 오른쪽 위");
            Assert.IsNotNull(Count);
            Assert.AreEqual(new Vector2(40f, 40f), Count.sizeDelta, "개수 40×40");
            Assert.AreEqual(new Vector2(1f, 0f), Count.anchorMin, "개수는 오른쪽 아래");
        }
    }
}
