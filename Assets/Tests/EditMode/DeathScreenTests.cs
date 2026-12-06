using System.Text;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using ProjectEXO.Networking.Hud;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace ProjectEXO.Tests.EditMode
{
    // UI 명세서 12 사망 · 13 전멸 · 14 보스 격파 (3단계, DEC-161).
    public sealed class DeathScreenTests
    {
        private const string DataPath = "Assets/Data/UI/DA_DeathScreen.asset";
        private const string HudPath = "Assets/Data/UI/DA_Hud.asset";
        private const string TitleFontPath = "Assets/Art/UI/Fonts/KR_Deogon SDF.asset";
        private const string TextFontPath = "Assets/Art/UI/Fonts/KR_Serif SDF.asset";

        private static DeathScreenData LoadData()
        {
            DeathScreenData Data = AssetDatabase.LoadAssetAtPath<DeathScreenData>(DataPath);
            Assert.IsNotNull(Data, DataPath);
            return Data;
        }

        [TestCase(0, 2, true)]
        [TestCase(1, 2, false)]
        [TestCase(2, 2, false)]
        [TestCase(0, 1, true)]
        [TestCase(0, 0, false)]
        public void PartyWipe_OnlyWhenEveryoneDead(int Alive, int Total, bool Expected)
        {
            Assert.AreEqual(Expected, PartyDeathRules.IsPartyWiped(Alive, Total));
        }

        [Test]
        public void WipeReady_NeedsEverySlot_FirstClickOnlyCounts()
        {
            byte Required = (byte)(PartyDeathRules.SlotBit(0) | PartyDeathRules.SlotBit(1));
            byte Mask = PartyDeathRules.MarkReady(0, 1);
            Assert.IsTrue(PartyDeathRules.IsReady(Mask, 1));
            Assert.IsFalse(PartyDeathRules.IsReady(Mask, 0));
            Assert.IsFalse(PartyDeathRules.AreAllReady(Mask, Required), "한 명만 눌렀다");
            Assert.AreEqual(Mask, PartyDeathRules.MarkReady(Mask, 1), "같은 사람이 다시 눌러도 그대로");
            Mask = PartyDeathRules.MarkReady(Mask, 0);
            Assert.IsTrue(PartyDeathRules.AreAllReady(Mask, Required));
            Assert.IsTrue(PartyDeathRules.AreAllReady(PartyDeathRules.MarkReady(0, 1), PartyDeathRules.SlotBit(1)), "동료가 나가면 남은 한 명만으로");
            Assert.IsFalse(PartyDeathRules.AreAllReady(0xFF, 0), "플레이어 없음");
        }

        [Test]
        public void WipeReady_IgnoredBeforeWipeScreenShows()
        {
            Assert.IsFalse(PartyDeathRules.CanAcceptReady(10.0, -1.0), "전멸 아님");
            Assert.IsFalse(PartyDeathRules.CanAcceptReady(10.0, 11.0), "쓰러지는 중");
            Assert.IsTrue(PartyDeathRules.CanAcceptReady(11.0, 11.0));
        }

        [Test]
        public void ResolveScreen_FollowsSpecStates()
        {
            const float Fall = 2f;
            Assert.AreEqual(EDeathScreen.None, PartyDeathRules.ResolveScreen(false, 0f, Fall, false, false, false), "살아 있음");
            Assert.AreEqual(EDeathScreen.None, PartyDeathRules.ResolveScreen(true, 1.9f, Fall, false, false, false), "쓰러지는 동작 중");
            Assert.AreEqual(EDeathScreen.Death, PartyDeathRules.ResolveScreen(true, 2f, Fall, false, false, false), "잠식");
            Assert.AreEqual(EDeathScreen.Spectate, PartyDeathRules.ResolveScreen(true, 5f, Fall, false, false, true), "동료 시점");
            Assert.AreEqual(EDeathScreen.None, PartyDeathRules.ResolveScreen(true, 0.5f, Fall, true, false, false), "거의 동시: 사망 화면을 건너뛴다");
            Assert.AreEqual(EDeathScreen.WipePending, PartyDeathRules.ResolveScreen(true, 8f, Fall, true, false, true), "관전 중 동료가 쓰러짐: 관전을 끝내고 기다림");
            Assert.AreEqual(EDeathScreen.Wipe, PartyDeathRules.ResolveScreen(true, 0.5f, Fall, true, true, false), "전멸");
        }

        [Test]
        public void StaminaSync_SendsOnTwoPercent_AndAtEnds()
        {
            Assert.AreEqual(0, StaminaSyncRules.Quantize(-1f));
            Assert.AreEqual(255, StaminaSyncRules.Quantize(1.2f));
            Assert.AreEqual(128, StaminaSyncRules.Quantize(0.5f));
            Assert.IsFalse(StaminaSyncRules.ShouldSend(128, 133, 0.02f), "5/255 = 1.96%");
            Assert.IsTrue(StaminaSyncRules.ShouldSend(128, 134, 0.02f), "6/255 = 2.35%");
            Assert.IsTrue(StaminaSyncRules.ShouldSend(253, 255, 0.02f), "가득 참은 바로");
            Assert.IsTrue(StaminaSyncRules.ShouldSend(2, 0, 0.02f), "비었음은 바로");
            Assert.IsFalse(StaminaSyncRules.ShouldSend(77, 77, 0.02f));
        }

        [Test]
        public void DefeatFade_HalfSecondInOut_GoneAtThreeSeconds()
        {
            DeathScreenData Data = LoadData();
            Assert.AreEqual(0f, ScreenFade.Alpha(0f, Data.DefeatSeconds, Data.DefeatFadeSeconds), 1e-5f);
            Assert.AreEqual(0.5f, ScreenFade.Alpha(0.25f, Data.DefeatSeconds, Data.DefeatFadeSeconds), 1e-5f);
            Assert.AreEqual(1f, ScreenFade.Alpha(1.5f, Data.DefeatSeconds, Data.DefeatFadeSeconds), 1e-5f);
            Assert.AreEqual(0.5f, ScreenFade.Alpha(2.75f, Data.DefeatSeconds, Data.DefeatFadeSeconds), 1e-5f);
            Assert.AreEqual(0f, ScreenFade.Alpha(3f, Data.DefeatSeconds, Data.DefeatFadeSeconds), 1e-5f);
            Assert.AreEqual(0.25f, ScreenFade.Toward(0f, 1f, 0.25f, 1f), 1e-5f, "덮개 1초 동안 어두워짐");
        }

        [Test]
        public void Data_MatchesSpecNumbers()
        {
            DeathScreenData Data = LoadData();
            Assert.AreEqual(0.6f, Data.OverlayColor.a, 1e-4f, "덮개 60%");
            Assert.AreEqual(1f, Data.OverlayFadeSeconds, 1e-5f);
            Assert.AreEqual("잠식", Data.DeathTitle);
            Assert.AreEqual(new Vector2(849f, 351f), Data.DeathTitlePosition);
            Assert.AreEqual("전멸", Data.WipeTitle);
            Assert.AreEqual(new Vector2(850f, 351f), Data.WipeTitlePosition);
            Assert.AreEqual(new Vector2(221f, 145f), Data.TitleSize);
            Assert.AreEqual("꽃자리 여령에게 정신이 잠식당했습니다.", string.Format(Data.KillerFormat, "꽃자리 여령"));
            Assert.AreEqual(new Vector2(697f, 529f), Data.KillerPosition);
            Assert.AreEqual(new Vector2(525f, 44f), Data.KillerSize);
            Assert.AreEqual(new Vector2(821f, 746f), Data.ButtonPosition);
            Assert.AreEqual(1f, Data.ButtonDelaySeconds, 1e-5f);
            Assert.AreEqual("동료 시점 확인하기", Data.SpectateLabel);
            Assert.AreEqual("부활하기", Data.ReviveLabel);
            Assert.AreEqual("동료를 기다리는 중", Data.WaitingLabel);
            Assert.AreEqual("동료가 준비했습니다", Data.PartnerReadyText);
            Assert.AreEqual("동료 시점", Data.SpectateText);
            Assert.AreEqual("퇴마 성공", Data.DefeatText);
            Assert.AreEqual(new Vector2(724f, 411f), Data.DefeatPosition);
            Assert.AreEqual(new Vector2(472f, 145f), Data.DefeatSize);
            Assert.AreEqual(Color.white, Data.DefeatColor);
            Assert.AreEqual(3f, Data.DefeatSeconds, 1e-5f);
            Assert.AreEqual(0.5f, Data.DefeatFadeSeconds, 1e-5f);
            Assert.AreSame(Data, AssetDatabase.LoadAssetAtPath<HudData>(HudPath).DeathScreen, "DA_Hud 연결");
        }

        [Test]
        public void BossDisplayName_MatchesBossBarName()
        {
            int Count = 0;
            foreach (string Guid in AssetDatabase.FindAssets("t:Prefab PF_Enemy_", new[] { "Assets/Prefabs" }))
            {
                GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(Guid));
                BossHealthBarSource Bar = Prefab != null ? Prefab.GetComponent<BossHealthBarSource>() : null;
                if (Bar == null) continue;
                EnemyBrain Brain = Prefab.GetComponent<EnemyBrain>();
                Assert.IsNotNull(Brain, Prefab.name);
                EnemyCombatData Enemy = new SerializedObject(Brain).FindProperty("Data").objectReferenceValue as EnemyCombatData;
                Assert.IsNotNull(Enemy, Prefab.name);
                Assert.IsNotNull(Bar.BarData, Prefab.name);
                Assert.IsNotEmpty(Enemy.Config.DisplayName, $"{Enemy.name} 표시 이름");
                Assert.AreEqual(Bar.BarData.DisplayName, Enemy.Config.DisplayName, $"{Prefab.name}: 사망 화면 적 이름 = 보스 바 이름 (12-4)");
                Count++;
            }

            Assert.AreEqual(3, Count, "미니보스 1·2·최종보스");
            Assert.AreEqual("금군", AssetDatabase.LoadAssetAtPath<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_Mob01.asset").Config.DisplayName);
        }

        [Test]
        public void Fonts_HaveEveryGlyphUsedByDeathScreens()
        {
            DeathScreenData Data = LoadData();
            string Titles = Data.DeathTitle + Data.WipeTitle + Data.DefeatText;
            StringBuilder Texts = new StringBuilder();
            Texts.Append(Data.KillerFormat).Append(Data.UnknownKillerName).Append(Data.SpectateLabel).Append(Data.ReviveLabel)
                .Append(Data.WaitingLabel).Append(Data.PartnerReadyText).Append(Data.SpectateText);
            foreach (string Guid in AssetDatabase.FindAssets("t:EnemyCombatData", new[] { "Assets/Data" }))
            {
                EnemyCombatData Enemy = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(AssetDatabase.GUIDToAssetPath(Guid));
                if (Enemy != null) Texts.Append(Enemy.Config.DisplayName);
            }

            Assert.That(MissingGlyphs(TitleFontPath, Titles), Is.Empty, "덕온공주체에 없는 글자 (잠식·전멸·퇴마 성공)");
            Assert.That(MissingGlyphs(TextFontPath, Texts.ToString()), Is.Empty, "본명조에 없는 글자 (적 이름 문구·버튼)");
        }

        private static string MissingGlyphs(string FontPath, string Text)
        {
            ScriptableObject FontAsset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(FontPath);
            Assert.IsNotNull(FontAsset, FontPath);
            Font Source = new SerializedObject(FontAsset).FindProperty("m_SourceFontFile").objectReferenceValue as Font;
            Assert.IsNotNull(Source, FontPath);
            Assert.AreEqual(FontEngineError.Success, FontEngine.LoadFontFace(Source, 48));
            StringBuilder Missing = new StringBuilder();
            foreach (char Character in Text)
            {
                if (char.IsWhiteSpace(Character) || Character == '{' || Character == '}') continue;
                if ((!FontEngine.TryGetGlyphIndex(Character, out uint Glyph) || Glyph == 0) && Missing.ToString().IndexOf(Character) < 0) Missing.Append(Character);
            }

            return Missing.ToString();
        }

        [TestCase("Assets/Scenes/LV_Game_Gyeongbokgung.unity")]
        [TestCase("Assets/Scenes/LV_NetSpike.unity")]
        public void Scene_WiresTitleFont(string ScenePath)
        {
            string Text = System.IO.File.ReadAllText(ScenePath);
            StringAssert.Contains($"TitleFont: {{fileID: 11400000, guid: {AssetDatabase.AssetPathToGUID(TitleFontPath)}, type: 2}}", Text, "덕온공주체 연결");
        }

        [Test]
        public void MiniBoss01Finisher_NoLongerShowsOldBanner()
        {
            ScriptableObject Finisher = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Combat/DA_BossFinisher_MiniBoss01.asset");
            Assert.IsNotNull(Finisher);
            Assert.IsNull(new SerializedObject(Finisher).FindProperty("Banner").objectReferenceValue, "컷신 뒤에는 퇴마 성공 화면만 뜬다 (14장)");
        }

        [Test]
        public void RespawnRules_HaveFallAndRestartTimes()
        {
            RespawnRuleData Rules = AssetDatabase.LoadAssetAtPath<RespawnRuleData>("Assets/Data/Combat/DA_RespawnRules.asset");
            Assert.IsNotNull(Rules);
            Assert.Greater(Rules.Config.FallSeconds, 0f);
            Assert.GreaterOrEqual(Rules.Config.RestartFadeSeconds, 0f);
            Assert.IsTrue(Rules.Config.bRefillConsumablesOnRevive, "재도전 때 물약 5개 (13-5)");
        }

        [Test]
        public void DeathScreenFlag_ClosingDeathScreen_KeepsTutorialModalOpen()
        {
            try
            {
                LocalUiFocus.SetModalOpen(true);
                LocalUiFocus.SetDeathScreenOpen(true);
                LocalUiFocus.SetDeathScreenOpen(false);
                Assert.IsTrue(LocalUiFocus.bModalOpen, "사망 화면이 닫혀도 튜토리얼 창 표시는 남아야 한다");
                Assert.IsTrue(LocalUiFocus.bAnyPanelOpen);
            }
            finally
            {
                LocalUiFocus.SetDeathScreenOpen(false);
                LocalUiFocus.SetModalOpen(false);
            }
        }

        [Test]
        public void DeathScreenFlag_ClosingTutorialModal_KeepsDeathScreenOpen()
        {
            try
            {
                LocalUiFocus.SetModalOpen(true);
                LocalUiFocus.SetDeathScreenOpen(true);
                LocalUiFocus.SetModalOpen(false);
                Assert.IsTrue(LocalUiFocus.bDeathScreenOpen, "튜토리얼 확인이 사망 화면 표시를 끄면 커서가 잠긴다");
                Assert.IsTrue(LocalUiFocus.bAnyPanelOpen);
                LocalUiFocus.SetDeathScreenOpen(false);
                Assert.IsFalse(LocalUiFocus.bAnyPanelOpen);
            }
            finally
            {
                LocalUiFocus.SetDeathScreenOpen(false);
                LocalUiFocus.SetModalOpen(false);
            }
        }
    }
}
