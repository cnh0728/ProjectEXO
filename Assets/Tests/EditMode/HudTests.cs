using System.Text;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace ProjectEXO.Tests.EditMode
{
    // UI 명세서 8장 HUD (2단계).
    public sealed class HudTests
    {
        private const string DataPath = "Assets/Data/UI/DA_Hud.asset";
        private const string FontPath = "Assets/Art/UI/Fonts/KR_Serif SDF.asset";
        private const string GameScenePath = "Assets/Scenes/LV_Game_Gyeongbokgung.unity";

        private static HudData LoadData()
        {
            HudData Data = AssetDatabase.LoadAssetAtPath<HudData>(DataPath);
            Assert.IsNotNull(Data, DataPath);
            return Data;
        }

        [TestCase("회복약", "을")]
        [TestCase("부적", "을")]
        [TestCase("활", "을")]
        [TestCase("주머니", "를")]
        [TestCase("검", "을")]
        [TestCase("노리개", "를")]
        [TestCase("Bow", "을(를)")]
        [TestCase("", "을(를)")]
        public void KoreanParticle_PicksByFinalConsonant(string Word, string Expected)
        {
            Assert.AreEqual(Expected, KoreanParticle.Object(Word));
        }

        [Test]
        public void ToastQueue_KeepsThree_NewestAtBottom_DropsOldest()
        {
            HudToastQueue Queue = new HudToastQueue(3);
            Queue.Push("A", 0, 0f);
            Queue.Push("B", 0, 0.1f);
            Queue.Push("C", 0, 0.2f);
            Assert.AreEqual(3, Queue.Count);
            Queue.Push("D", 1, 0.3f);
            Assert.AreEqual(3, Queue.Count, "최대 3개");
            Assert.AreEqual("B", Queue[0].Text, "가장 오래된 A가 즉시 빠지고 나머지가 위로");
            Assert.AreEqual("D", Queue[2].Text, "새 알림은 아래");
            Assert.AreEqual(1, Queue[2].Kind);
        }

        [Test]
        public void ToastQueue_MergesSameText_AndRestartsTimer()
        {
            HudToastQueue Queue = new HudToastQueue(3);
            Queue.Push("가득", 0, 0f);
            Assert.IsFalse(Queue.Push("가득", 0, 2f), "같은 알림은 합친다");
            Assert.AreEqual(1, Queue.Count);
            Assert.IsFalse(Queue.Expire(4.5f, 3f), "합친 뒤 3초를 다시 센다 (2초 + 3초 = 5초까지)");
            Assert.IsTrue(Queue.Expire(5f, 3f));
            Assert.AreEqual(0, Queue.Count);
        }

        [Test]
        public void ToastQueue_FadesInAndOut()
        {
            HudToastQueue Queue = new HudToastQueue(3);
            Queue.Push("A", 0, 10f);
            FHudToast Toast = Queue[0];
            Assert.AreEqual(0f, HudToastQueue.Alpha(in Toast, 10f, 3f, 0.2f), 1e-4f);
            Assert.AreEqual(0.5f, HudToastQueue.Alpha(in Toast, 10.1f, 3f, 0.2f), 1e-4f, "0.2초 페이드 인 중간");
            Assert.AreEqual(1f, HudToastQueue.Alpha(in Toast, 11.5f, 3f, 0.2f), 1e-4f);
            Assert.AreEqual(0.5f, HudToastQueue.Alpha(in Toast, 12.9f, 3f, 0.2f), 1e-4f, "끝나기 0.2초 전부터 페이드 아웃");
        }

        [Test]
        public void GaugeLostSection_HoldsHalfSecond_ThenShrinksIn0_3s()
        {
            HudData Data = LoadData();
            BossGaugeDelayTracker Tracker = new BossGaugeDelayTracker();
            Tracker.Configure(Data.LostHoldSeconds, Data.LostDrainSeconds);
            Tracker.Reset(1f);
            Tracker.SetFill(0.6f, 0f);
            Tracker.Tick(0.49f);
            Assert.AreEqual(1f, Tracker.Delay, 1e-5f, "0.5초 동안 남긴다");
            Tracker.Tick(0.8f);
            Assert.AreEqual(0.6f, Tracker.Delay, 1e-5f, "0.3초 뒤 다 줄었다");
            Tracker.SetFill(0.9f, 1f);
            Assert.AreEqual(0.9f, Tracker.Fill, 1e-5f, "늘 때는 바로");
            Assert.AreEqual(0.9f, Tracker.Delay, 1e-5f);
        }

        [Test]
        public void Data_MatchesSpecNumbers()
        {
            HudData Data = LoadData();
            Assert.AreEqual(new Vector2(35f, 60f), Data.HealthPosition, "E01 위치");
            // 두께는 개발자 조정(DEC-163): 명세 36·20 → 24·14, 간격도 같은 비율로 24 → 16.
            Assert.AreEqual(new Vector2(620f, 24f), Data.HealthSize, "E01 크기");
            Assert.AreEqual(new Vector2(35f, 100f), Data.StaminaPosition, "E02 위치");
            Assert.AreEqual(new Vector2(620f, 14f), Data.StaminaSize, "E02 크기");
            Assert.AreEqual(0.3f, Data.DangerRatio, 1e-5f, "HP 30% 이하 위험");
            Assert.AreEqual(0.5f, Data.LostHoldSeconds, 1e-5f);
            Assert.AreEqual(0.3f, Data.LostDrainSeconds, 1e-5f);
            Assert.AreEqual(new Vector2(280f, 16f), Data.MobBarSize, "E08");
            Assert.Greater(Data.MobBarWorldWidth, 0f, "E08 월드 폭");
            // E07 모양은 개발자 지시로 DEC-083 초안(지름 56, 소유자 색, 글자)으로 되돌림(DEC-164). 위치는 명세대로 보스에 붙는다.
            Assert.AreEqual(56f, Data.LinkMarkSize, 1e-5f, "E07 초안 지름");
            Assert.IsFalse(string.IsNullOrEmpty(Data.LinkMineText), nameof(Data.LinkMineText));
            Assert.IsFalse(string.IsNullOrEmpty(Data.LinkPartnerText), nameof(Data.LinkPartnerText));
            Assert.AreNotEqual(Data.LinkMineColor, Data.LinkPartnerColor, "내 표식·동료 표식 색 구분");
            Assert.Greater(Data.LinkHighlightScale, 1f, "동료 표식 강조 고리는 원 바깥");
            Assert.AreEqual(new Vector2(1406f, 595f), Data.ToastPosition, "E09 첫 상자");
            Assert.AreEqual(430f, Data.ToastWidth, 1e-5f);
            Assert.AreEqual(68f, Data.ToastMinHeight, 1e-5f);
            Assert.AreEqual(new Vector2(28f, 16f), Data.ToastPadding);
            Assert.AreEqual(15f, Data.ToastGap, 1e-5f);
            Assert.AreEqual(3, Data.ToastMaxCount);
            Assert.AreEqual(2, Data.ToastMaxLines);
            Assert.AreEqual(3f, Data.ToastSeconds, 1e-5f);
            Assert.AreEqual(0.2f, Data.ToastFadeSeconds, 1e-5f);
            Assert.AreEqual("동료가 쓰러졌습니다.", Data.AllyDownText);
            Assert.AreEqual("인벤토리 슬롯이 꽉 찼습니다.", Data.InventoryFullText);
            Assert.AreEqual("회복약을 얻었습니다.", string.Format(Data.ItemPickupFormat, "회복약", KoreanParticle.Object("회복약")));
            Assert.AreEqual(new Vector2(151f, 80f), Data.PickupSize, "E10");
            Assert.AreEqual("E", Data.PickupKey);
            Assert.AreEqual("줍기", Data.PickupLabel);
        }

        [Test]
        public void Data_SpritesAreAssigned()
        {
            HudData Data = LoadData();
            Assert.IsNotNull(Data.GaugeSprite, nameof(Data.GaugeSprite));
            Assert.IsNotNull(Data.GaugeFrameSprite, nameof(Data.GaugeFrameSprite));
            Assert.Greater(Data.GaugeFrameSprite.border.sqrMagnitude, 0f, "게이지 테두리 9분할");
            Assert.IsNotNull(Data.ToastSprite, nameof(Data.ToastSprite));
            Assert.Greater(Data.ToastSprite.border.x, 0f, "알림 상자는 양 끝 붓 자국을 9분할로 지킨다");
        }

        [Test]
        public void PickupRadius_IsOneMeter_OnEveryItemPrefab()
        {
            foreach (string Guid in AssetDatabase.FindAssets("t:Prefab PF_Item_", new[] { "Assets/Prefabs/Items" }))
            {
                string Path = AssetDatabase.GUIDToAssetPath(Guid);
                GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
                Gameplay.WorldItem Item = Prefab != null ? Prefab.GetComponent<Gameplay.WorldItem>() : null;
                if (Item == null || Item.bAutoAbsorb) continue;
                Assert.AreEqual(1f, Item.InteractRadius, 1e-4f, $"{Path}: 줍기 범위 1m (UI 명세서 8-4 E10)");
            }
        }

        [Test]
        public void MobBar_ShownOnlyInCombat()
        {
            Assert.IsFalse(HudVisibilityRules.IsMobBarVisible(EEnemyState.Patrol));
            Assert.IsFalse(HudVisibilityRules.IsMobBarVisible(EEnemyState.Investigate));
            Assert.IsFalse(HudVisibilityRules.IsMobBarVisible(EEnemyState.Bowing));
            Assert.IsFalse(HudVisibilityRules.IsMobBarVisible(EEnemyState.Dead));
            Assert.IsTrue(HudVisibilityRules.IsMobBarVisible(EEnemyState.Normal));
            Assert.IsTrue(HudVisibilityRules.IsMobBarVisible(EEnemyState.Alert));
            Assert.IsTrue(HudVisibilityRules.IsMobBarVisible(EEnemyState.Stunned));
        }

        [Test]
        public void TextFont_HasEveryGlyphUsedByHud()
        {
            HudData Data = LoadData();
            ScriptableObject FontAsset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(FontPath);
            Assert.IsNotNull(FontAsset, FontPath);
            Font Source = new SerializedObject(FontAsset).FindProperty("m_SourceFontFile").objectReferenceValue as Font;
            Assert.IsNotNull(Source);
            Assert.AreEqual(FontEngineError.Success, FontEngine.LoadFontFace(Source, 48));

            StringBuilder All = new StringBuilder();
            All.Append(Data.AllyDownText).Append(Data.ItemPickupFormat).Append(Data.InventoryFullText).Append(Data.SlotIncreasedFormat)
                .Append(Data.PickupKey).Append(Data.PickupLabel).Append("을를()0123456789");
            foreach (string Guid in AssetDatabase.FindAssets("t:ItemData", new[] { "Assets/Data/Items" }))
            {
                ItemData Item = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(Guid));
                if (Item != null) All.Append(Item.DisplayName);
            }

            StringBuilder Missing = new StringBuilder();
            foreach (char Character in All.ToString())
            {
                if (char.IsWhiteSpace(Character) || Character == '{' || Character == '}') continue;
                if ((!FontEngine.TryGetGlyphIndex(Character, out uint Glyph) || Glyph == 0) && Missing.ToString().IndexOf(Character) < 0) Missing.Append(Character);
            }

            Assert.That(Missing.ToString(), Is.Empty, "본명조에 없는 글자 (알림·줍기 안내·아이템 이름)");
        }

        [Test]
        public void GameScene_WiresHudDataCommonAndFont()
        {
            string Text = System.IO.File.ReadAllText(GameScenePath);
            StringAssert.Contains($"Data: {{fileID: 11400000, guid: {AssetDatabase.AssetPathToGUID(DataPath)}, type: 2}}", Text, "DA_Hud 연결");
            StringAssert.Contains($"TextFont: {{fileID: 11400000, guid: {AssetDatabase.AssetPathToGUID(FontPath)}, type: 2}}", Text, "본명조 연결");
        }
    }
}
