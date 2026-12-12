using System.IO;
using System.Text;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Flow;
using ProjectEXO.Networking.Hud;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace ProjectEXO.Tests.EditMode
{
    // UI 명세서 5장 다이얼로그 · 6장 사주 확인 (4B, DEC-166).
    public sealed class IntroFlowTests
    {
        private const string DataPath = "Assets/Data/UI/DA_IntroUi.asset";
        private const string SajuUiPath = "Assets/Data/UI/DA_SajuUi.asset";
        private const string MainMenuPath = "Assets/Scenes/LV_MainMenu.unity";
        private const string FontPath = "Assets/Art/UI/Fonts/KR_Serif SDF.asset";
        private static readonly Rect Screen1080 = new Rect(0f, 0f, 1920f, 1080f);

        private static IntroUiData LoadData()
        {
            IntroUiData Data = AssetDatabase.LoadAssetAtPath<IntroUiData>(DataPath);
            Assert.IsNotNull(Data, DataPath);
            return Data;
        }

        [Test]
        public void SharedLine_FurthestWins_AndSamePressCountsOnce()
        {
            byte[] Requested = { 2, 4 };
            Assert.AreEqual(4, IntroCutRules.ResolveSharedLine(Requested, 2, 0), "one press moves both screens");
            Assert.AreEqual(5, IntroCutRules.ResolveSharedLine(Requested, 2, 5));
            Assert.AreEqual(2, IntroCutRules.ResolveSharedLine(Requested, 1, 0), "a partner who left is no longer counted");
            Assert.AreEqual(IntroCutRules.NextLineRequest(3), IntroCutRules.NextLineRequest(3), "two players pressing on the same line advance it once");
            Assert.AreEqual(4, IntroCutRules.NextLineRequest(3));
        }

        [Test]
        public void Cut_LineCutsWaitForLines_SilentCutsRunTheirLength()
        {
            FIntroCutTiming Lines = new FIntroCutTiming { FirstLine = 2, LineCount = 2, Seconds = 13f };
            Assert.IsFalse(IntroCutRules.IsCutDone(Lines, 99f, 3, false), "cut holds on its last frame until the line moves on (기획안 9장)");
            Assert.IsTrue(IntroCutRules.IsCutDone(Lines, 0.1f, 4, false), "advancing early jumps to the next line's cut");
            FIntroCutTiming Silent = new FIntroCutTiming { Seconds = 3f };
            Assert.IsFalse(IntroCutRules.IsCutDone(Silent, 2.9f, 0, false));
            Assert.IsTrue(IntroCutRules.IsCutDone(Silent, 3f, 0, false));
        }

        [Test]
        public void Skip_NeedsEveryone_TogglesBack_AndKeepsClosingCut()
        {
            byte[] Skip = { 1, 0 };
            Assert.IsFalse(IntroCutRules.IsEveryoneSkipping(Skip, 2, 1), "one player alone does not skip");
            Skip[1] = IntroCutRules.ToggleSkip(Skip[1], 1);
            Assert.IsTrue(IntroCutRules.IsEveryoneSkipping(Skip, 2, 1));
            Assert.AreEqual(0, IntroCutRules.ToggleSkip(1, 1), "pressing again cancels");
            Assert.IsFalse(IntroCutRules.IsEveryoneSkipping(Skip, 2, 2), "scene A skips do not carry into scene D");
            Assert.IsFalse(IntroCutRules.IsEveryoneSkipping(Skip, 0, 1));

            Assert.IsTrue(IntroCutRules.IsCutDone(new FIntroCutTiming { FirstLine = 0, LineCount = 2 }, 0f, 0, true));
            Assert.IsFalse(IntroCutRules.IsCutDone(new FIntroCutTiming { Seconds = 3f, bPlayAfterSkip = true }, 1f, 0, true), "C09 still plays after a skip");
        }

        [Test]
        public void EveryoneAtLeast_IgnoresDisconnected_AndNeedsSomeone()
        {
            EIntroProgress[] Two = { EIntroProgress.DialogueDone, EIntroProgress.None };
            Assert.IsFalse(IntroFlowRules.IsEveryoneAtLeast(Two, 2, EIntroProgress.DialogueDone));
            Assert.IsTrue(IntroFlowRules.IsEveryoneAtLeast(Two, 1, EIntroProgress.DialogueDone), "a partner who left is no longer counted");
            Assert.IsFalse(IntroFlowRules.IsEveryoneAtLeast(Two, 0, EIntroProgress.DialogueDone));
            EIntroProgress[] Ready = { EIntroProgress.Ready, EIntroProgress.Ready };
            Assert.IsTrue(IntroFlowRules.IsEveryoneAtLeast(Ready, 2, EIntroProgress.DialogueDone), "ready implies dialogue done");
        }

        [Test]
        public void Next_WaitsForPartner_ThenMovesOn()
        {
            Assert.AreEqual(EIntroPhase.Dialogue, IntroFlowRules.Next(EIntroPhase.Dialogue, false, false, false, false, false));
            Assert.AreEqual(EIntroPhase.DialogueWaiting, IntroFlowRules.Next(EIntroPhase.Dialogue, true, false, false, false, false));
            Assert.AreEqual(EIntroPhase.SajuCheck, IntroFlowRules.Next(EIntroPhase.Dialogue, true, true, false, false, false));
            Assert.AreEqual(EIntroPhase.SajuCheck, IntroFlowRules.Next(EIntroPhase.DialogueWaiting, false, true, false, false, false));
            Assert.AreEqual(EIntroPhase.SajuCheck, IntroFlowRules.Next(EIntroPhase.SajuCheck, false, true, true, false, false), "ready needs my own press");
            Assert.AreEqual(EIntroPhase.ReadyWaiting, IntroFlowRules.Next(EIntroPhase.SajuCheck, true, true, false, false, false));
            Assert.AreEqual(EIntroPhase.Outro, IntroFlowRules.Next(EIntroPhase.ReadyWaiting, true, true, true, false, false));
            Assert.AreEqual(EIntroPhase.Outro, IntroFlowRules.Next(EIntroPhase.SajuCheck, true, true, true, false, false));
            Assert.AreEqual(EIntroPhase.Outro, IntroFlowRules.Next(EIntroPhase.Outro, false, true, true, false, false), "outro plays to its end");
            Assert.AreEqual(EIntroPhase.OutroWaiting, IntroFlowRules.Next(EIntroPhase.Outro, true, true, true, false, false));
            Assert.AreEqual(EIntroPhase.MindScene, IntroFlowRules.Next(EIntroPhase.OutroWaiting, false, true, true, true, false));
            Assert.AreEqual(EIntroPhase.MindScene, IntroFlowRules.Next(EIntroPhase.MindScene, false, true, true, true, false));
            Assert.AreEqual(EIntroPhase.MindWaiting, IntroFlowRules.Next(EIntroPhase.MindScene, true, true, true, true, false), "the first to finish waits on black");
            Assert.AreEqual(EIntroPhase.Done, IntroFlowRules.Next(EIntroPhase.MindWaiting, false, true, true, true, true));
            Assert.AreEqual(EIntroPhase.Done, IntroFlowRules.Next(EIntroPhase.MindScene, true, true, true, true, true));
        }

        [Test]
        public void Skip_ForContinuedRunOrLateJoin()
        {
            Assert.IsTrue(IntroFlowRules.ShouldPlayIntro(0, 0));
            Assert.IsFalse(IntroFlowRules.ShouldPlayIntro(2, 0), "continued from a later checkpoint");
            Assert.IsTrue(IntroFlowRules.ShouldSkipForLateJoin(new[] { EIntroProgress.Ready }, 1));
            Assert.IsFalse(IntroFlowRules.ShouldSkipForLateJoin(new[] { EIntroProgress.DialogueDone }, 1));
            Assert.IsFalse(IntroFlowRules.ShouldSkipForLateJoin(new EIntroProgress[1], 0));
        }

        [Test]
        public void BarRatio_DividesBySpecMax_AndClamps()
        {
            Assert.AreEqual(1.405f / 2.81f, IntroFlowRules.BarRatio(1.405f, 2.81f), 1e-5f);
            Assert.AreEqual(1f, IntroFlowRules.BarRatio(3.5f, 2.81f));
            Assert.AreEqual(0f, IntroFlowRules.BarRatio(-1f, 2.81f));
            Assert.AreEqual(0f, IntroFlowRules.FillProgress(0f, 0.4f));
            Assert.AreEqual(1f, IntroFlowRules.FillProgress(0.4f, 0.4f));
            Assert.Greater(IntroFlowRules.FillProgress(0.2f, 0.4f), 0.5f, "eased out");
        }

        [Test]
        public void Order_WoodToWater_AndHourDayMonthYear()
        {
            CollectionAssert.AreEqual(new[] { EFiveElement.Wood, EFiveElement.Fire, EFiveElement.Earth, EFiveElement.Metal, EFiveElement.Water }, IntroFlowRules.BarOrder);
            Assert.AreEqual(8, IntroFlowRules.CellOrder.Length);
            Assert.AreEqual(ESajuPosition.HourStem, IntroFlowRules.CellOrder[0]);
            Assert.AreEqual(ESajuPosition.DayStem, IntroFlowRules.CellOrder[IntroFlowRules.DayStemCellIndex], "일간은 윗줄 두 번째");
            Assert.AreEqual(ESajuPosition.YearStem, IntroFlowRules.CellOrder[3]);
            Assert.AreEqual(ESajuPosition.HourBranch, IntroFlowRules.CellOrder[4]);
            Assert.AreEqual(ESajuPosition.YearBranch, IntroFlowRules.CellOrder[7]);
        }

        [Test]
        public void ButtonGuard_BlocksEarlyPressAndTransition()
        {
            Assert.IsFalse(IntroFlowRules.CanPressButtons(10.2f, 10f, 0.3f, false));
            Assert.IsTrue(IntroFlowRules.CanPressButtons(10.3f, 10f, 0.3f, false));
            Assert.IsFalse(IntroFlowRules.CanPressButtons(20f, 10f, 0.3f, true));
        }

        [Test]
        public void Data_SpecLayoutAndTimes()
        {
            IntroUiData Data = LoadData();
            Assert.IsNotNull(Data.Dialogue, "Dialogue");
            foreach (FDialogueLine Line in Data.Dialogue.Lines)
            {
                Assert.IsFalse(string.IsNullOrEmpty(Line.Speaker), "명세 5-7: 모든 대사에 발화자가 있다");
                Assert.LessOrEqual(Line.Text.Split('\n').Length, 2, "명세 5-4: 최대 2줄");
            }

            Assert.IsNotNull(Data.BackgroundSprite, "BackgroundSprite");
            Assert.IsNotNull(Data.ShadeSprite, "ShadeSprite");
            Assert.IsNotNull(Data.CellSprite, "CellSprite");
            Assert.IsNotNull(Data.BarGlowSprite, "BarGlowSprite");
            Assert.Greater(Data.CellSprite.border.x, 0f, "cell frame must be 9-sliced");

            Assert.AreEqual(new Rect(0f, 617f, 1920f, 463f), Data.BackgroundRect);
            Assert.AreEqual(520f, Data.SpeakerRect.x, "speaker, divider and line share one left margin");
            Assert.AreEqual(728f, Data.SpeakerRect.y);
            Assert.AreEqual(new Rect(520f, 779f, 480f, Data.DividerRect.height), Data.DividerRect);
            Assert.AreEqual(new Rect(520f, 803f, 1100f, 140f), Data.TextRect);
            Assert.AreEqual(new Rect(1669f, 982f, 194f, 64f), Data.SkipHintRect);
            Assert.AreEqual(0.3f, Data.FadeInSeconds, 1e-4f);
            Assert.AreEqual(0.3f, Data.EndInputGuardSeconds, 1e-4f);

            Assert.AreEqual(new Vector2(588f, 856f), Data.PanelSize);
            Assert.AreEqual(new Vector2(1068f, 112f), Data.MyPanelPosition);
            Assert.AreEqual(new Vector2(264f, 112f), Data.PartnerPanelPosition);
            Assert.AreEqual(new Rect(0f, 0f, 370f, 67f), Data.TitleRect);
            Assert.AreEqual(new Rect(0f, 79f, 107f, 43f), Data.ElementRect);
            Assert.AreEqual(new Rect(143f, 79f, 227f, 43f), Data.SkillRect);
            Assert.AreEqual(new Vector2(120f, 112f), Data.CellSize);
            Assert.AreEqual(new Vector2(36f, 36f), Data.CellGap);
            Assert.AreEqual(Data.PanelSize.x, 4f * Data.CellSize.x + 3f * Data.CellGap.x, 1e-3f, "4 cells span the panel width");
            Assert.AreEqual(new Vector2(0f, 454f), Data.BarOrigin);
            Assert.AreEqual(63f, Data.BarRowStep);
            Assert.AreEqual(60f, Data.BarX);
            Assert.AreEqual(new Vector2(527f, 16f), Data.BarSize);
            Assert.AreEqual(0.4f, Data.BarFillSeconds, 1e-4f);
            Assert.AreEqual(new Vector2(0f, 794f), Data.SwitchButtonPosition);
            Assert.AreEqual(new Vector2(310f, 794f), Data.ReadyButtonPosition);
            Assert.AreEqual(0.8f, Data.SwitchSeconds, 1e-4f);
            Assert.AreEqual("내 사주", Data.MyTitle);
            Assert.AreEqual("상대 사주", Data.PartnerTitle);
            Assert.AreEqual("상대 사주 확인", Data.SwitchToPartnerLabel);
            Assert.AreEqual("내 사주 확인", Data.SwitchToMineLabel);
            Assert.AreEqual("준비하기", Data.ReadyLabel);

            foreach (Vector2 Position in new[] { Data.MyPanelPosition, Data.PartnerPanelPosition })
            {
                Rect Panel = new Rect(Position, Data.PanelSize);
                Assert.IsTrue(Screen1080.Contains(Panel.min) && Screen1080.Contains(Panel.max), $"{Panel} must stay on screen");
            }

            Assert.Less(Data.SortingOrder, 150, "below the death screen");
            Assert.Greater(Data.SortingOrder, 100, "above the flow canvas");
        }

        [Test]
        public void MainMenu_GameFlowView_ReferencesIntroAndSajuUi()
        {
            string Scene = File.ReadAllText(MainMenuPath);
            StringAssert.Contains($"IntroUi: {{fileID: 11400000, guid: {AssetDatabase.AssetPathToGUID(DataPath)}", Scene);
            StringAssert.Contains($"SajuUi: {{fileID: 11400000, guid: {AssetDatabase.AssetPathToGUID(SajuUiPath)}", Scene);
        }

        [Test]
        public void SerifFont_HasAllIntroText()
        {
            IntroUiData Data = LoadData();
            SajuUiData SajuUi = AssetDatabase.LoadAssetAtPath<SajuUiData>(SajuUiPath);
            Assert.IsNotNull(SajuUi, SajuUiPath);
            ScriptableObject FontAsset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(FontPath);
            Assert.IsNotNull(FontAsset, FontPath);
            Font Source = new SerializedObject(FontAsset).FindProperty("m_SourceFontFile").objectReferenceValue as Font;
            Assert.IsNotNull(Source);
            Assert.AreEqual(FontEngineError.Success, FontEngine.LoadFontFace(Source, 48));

            StringBuilder All = new StringBuilder();
            foreach (FDialogueLine Line in Data.Dialogue.Lines) All.Append(Line.Speaker).Append(Line.Text);
            All.Append(Data.SkipText).Append(Data.WaitingText).Append(Data.MyTitle).Append(Data.PartnerTitle).Append(Data.ElementLabel).Append(Data.SkillLabel)
                .Append(Data.SwitchToPartnerLabel).Append(Data.SwitchToMineLabel).Append(Data.ReadyLabel);
            foreach (string[] Set in new[] { SajuUi.ElementHanja, SajuUi.ElementSkillNames, SajuUi.StemHanja, SajuUi.StemHangul, SajuUi.BranchHanja, SajuUi.BranchHangul })
            {
                foreach (string S in Set) All.Append(S);
            }

            StringBuilder Missing = new StringBuilder();
            foreach (char Character in All.ToString())
            {
                if (char.IsWhiteSpace(Character)) continue;
                if (!FontEngine.TryGetGlyphIndex(Character, out uint Glyph) || Glyph == 0) Missing.Append(Character);
            }

            Assert.That(Missing.ToString(), Is.Empty, "본명조에 없는 글자");
        }

        // Canvas sizes the 1920×1080 scaler (match 0.5) gives on 16:9, 2.39:1 and 4:3 screens.
        [TestCase(1920f, 1080f)]
        [TestCase(2225f, 932f)]
        [TestCase(1663f, 1247f)]
        public void SkipHint_StaysInBottomRightCorner(float Width, float Height)
        {
            IntroUiData Data = AssetDatabase.LoadAssetAtPath<IntroUiData>(DataPath);
            GameObject Go = new GameObject("Root", typeof(RectTransform));
            try
            {
                RectTransform Root = (RectTransform)Go.transform;
                Root.sizeDelta = new Vector2(Width, Height);
                // The test assembly does not reference TextMeshPro, which the constructor signature needs.
                ((SkipHintWidget)System.Activator.CreateInstance(typeof(SkipHintWidget), Root, Data, null, null)).Show(false);

                Vector3[] Corners = new Vector3[4];
                ((RectTransform)Root.GetChild(0)).GetWorldCorners(Corners);
                Assert.AreEqual(1920f - Data.SkipHintRect.xMax, Root.rect.xMax - Corners[2].x, 0.1f, "오른쪽 여백");
                Assert.AreEqual(1080f - Data.SkipHintRect.yMax, Corners[0].y - Root.rect.yMin, 0.1f, "아래 여백");
            }
            finally
            {
                Object.DestroyImmediate(Go);
            }
        }

        [TestCase(1920f, 1080f)]
        [TestCase(2225f, 932f)]
        [TestCase(1663f, 1247f)]
        public void Dialogue_KeepsLeftPosition_AndStaysOnScreen(float Width, float Height)
        {
            IntroUiData Data = AssetDatabase.LoadAssetAtPath<IntroUiData>(DataPath);
            GameObject Go = new GameObject("Root", typeof(RectTransform));
            DialogueScreenView View = null;
            try
            {
                RectTransform Root = (RectTransform)Go.transform;
                Root.sizeDelta = new Vector2(Width, Height);
                View = (DialogueScreenView)System.Activator.CreateInstance(typeof(DialogueScreenView), Root, Data, null, null);

                Transform Box = Root.GetChild(0);
                AssertSpec(Root, Box.Find("Speaker"), Data.SpeakerRect);
                AssertSpec(Root, Box.Find("Divider"), Data.DividerRect);
                AssertSpec(Root, Box.Find("Line"), Data.TextRect);

                Vector3[] Corners = new Vector3[4];
                ((RectTransform)Box.Find("Background")).GetWorldCorners(Corners);
                Assert.AreEqual(Root.rect.xMin, Corners[0].x, 0.1f, "배경 왼쪽 끝");
                Assert.AreEqual(Root.rect.xMax, Corners[2].x, 0.1f, "배경 오른쪽 끝");
                Assert.AreEqual(Root.rect.yMin, Corners[0].y, 0.1f, "배경 바닥");
            }
            finally
            {
                View?.Dispose();
                Object.DestroyImmediate(Go);
            }
        }

        private static void AssertSpec(RectTransform Root, Transform Target, Rect Spec)
        {
            Vector3[] Corners = new Vector3[4];
            ((RectTransform)Target).GetWorldCorners(Corners);
            Assert.AreEqual(Spec.x, Corners[0].x - Root.rect.xMin, 0.1f, $"{Target.name} 왼쪽 위치");
            Assert.AreEqual(1080f - Spec.yMax, Corners[0].y - Root.rect.yMin, 0.1f, $"{Target.name} 아래 여백");
            Assert.LessOrEqual(Corners[2].x, Root.rect.xMax, $"{Target.name} 오른쪽 잘림");
        }
    }
}
