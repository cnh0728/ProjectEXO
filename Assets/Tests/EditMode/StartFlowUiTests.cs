using System.IO;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    // UI 명세서 4장 시작 화면 · 7장 로딩 화면 (4A).
    public sealed class StartFlowUiTests
    {
        private const string DataPath = "Assets/Data/UI/DA_StartFlowUi.asset";
        private const string MainMenuPath = "Assets/Scenes/LV_MainMenu.unity";
        private static readonly Rect Screen1080 = new Rect(0f, 0f, 1920f, 1080f);

        private static StartFlowUiData LoadData()
        {
            StartFlowUiData Data = AssetDatabase.LoadAssetAtPath<StartFlowUiData>(DataPath);
            Assert.IsNotNull(Data, DataPath);
            return Data;
        }

        [Test]
        public void Data_HasArt_AndSpecLayout()
        {
            StartFlowUiData Data = LoadData();
            Assert.IsNotNull(Data.TitleBackground, "TitleBackground");
            Assert.IsNotNull(Data.LoadingBackground, "LoadingBackground");
            Assert.IsNotNull(Data.Logo, "Logo");

            Assert.AreEqual(3, Data.ButtonPositions.Length);
            Assert.AreEqual(new Vector2(821f, 639f), Data.ButtonPositions[0]);
            Assert.AreEqual(new Vector2(821f, 725f), Data.ButtonPositions[1]);
            Assert.AreEqual(new Vector2(821f, 811f), Data.ButtonPositions[2]);
            Assert.AreEqual(new Rect(560f, 755f, 800f, 21f), Data.LoadingTextRect);
            Assert.AreEqual(new Rect(560f, 788f, 800f, 11f), Data.ProgressRect);
            Assert.AreEqual(1f, Data.LogoFadeInSeconds, 1e-4f);
            Assert.AreEqual(0.3f, Data.PlayFadeOutSeconds, 1e-4f);
            Assert.AreEqual(3, Data.DotCount);

            foreach (Rect R in new[] { Data.LogoRect, Data.LoadingTextRect, Data.ProgressRect, Data.StatusRect })
            {
                Assert.IsTrue(Screen1080.Contains(R.min) && Screen1080.Contains(R.max), $"{R} must stay on the 1920×1080 screen");
            }

            Assert.Greater(Data.LoadingSortingOrder, 150, "must draw above the death/restart canvas");
            Assert.Greater(Data.LevelWeight + Data.ArtWeight + Data.SpawnWeight, 0f);
        }

        [Test]
        public void MainMenu_GameFlowView_ReferencesData()
        {
            string Guid = AssetDatabase.AssetPathToGUID(DataPath);
            Assert.IsFalse(string.IsNullOrEmpty(Guid));
            StringAssert.Contains($"StartFlowUi: {{fileID: 11400000, guid: {Guid}", File.ReadAllText(MainMenuPath));
        }

        [Test]
        public void Combine_WeightsEachStage()
        {
            Assert.AreEqual(0f, LoadingProgressRules.Combine(0f, 0f, false, 0.5f, 0.4f, 0.1f), 1e-5f);
            Assert.AreEqual(0.25f, LoadingProgressRules.Combine(0.5f, 0f, false, 0.5f, 0.4f, 0.1f), 1e-5f);
            Assert.AreEqual(0.9f, LoadingProgressRules.Combine(1f, 1f, false, 0.5f, 0.4f, 0.1f), 1e-5f);
            Assert.AreEqual(1f, LoadingProgressRules.Combine(1f, 1f, true, 0.5f, 0.4f, 0.1f), 1e-5f);
            Assert.AreEqual(1f, LoadingProgressRules.Combine(2f, 3f, true, 0.5f, 0.4f, 0.1f), 1e-5f);
            Assert.AreEqual(1f, LoadingProgressRules.Combine(0f, 0f, true, 0f, 0f, 0f), 1e-5f);
        }

        [Test]
        public void Bar_NeverShrinks_AndEasesOverFillTime()
        {
            FLoadingBar Bar = default;
            LoadingProgressRules.Reset(ref Bar, 0f, 10f);
            LoadingProgressRules.SetTarget(ref Bar, 0.5f, 10f);
            Assert.AreEqual(0.25f, LoadingProgressRules.Tick(ref Bar, 10.1f, 0.2f), 1e-5f);
            Assert.AreEqual(0.5f, LoadingProgressRules.Tick(ref Bar, 10.3f, 0.2f), 1e-5f);

            LoadingProgressRules.SetTarget(ref Bar, 0.3f, 10.4f);
            Assert.AreEqual(0.5f, LoadingProgressRules.Tick(ref Bar, 10.5f, 0.2f), 1e-5f, "a lower target must not pull the bar back");

            LoadingProgressRules.SetTarget(ref Bar, 1f, 11f);
            Assert.AreEqual(0.75f, LoadingProgressRules.Tick(ref Bar, 11.1f, 0.2f), 1e-5f);
            Assert.AreEqual(1f, LoadingProgressRules.Tick(ref Bar, 20f, 0.2f), 1e-5f);
            Assert.AreEqual(1f, LoadingProgressRules.Tick(ref Bar, 5f, 0.2f), 1e-5f, "a clock step back must not shrink the bar");
        }

        [TestCase(0f, 0)]
        [TestCase(0.39f, 0)]
        [TestCase(0.4f, 1)]
        [TestCase(0.8f, 2)]
        [TestCase(1.2f, 3)]
        [TestCase(1.6f, 0)]
        [TestCase(2.0f, 1)]
        public void Dots_GrowThenReset(float Elapsed, int Expected)
        {
            Assert.AreEqual(Expected, LoadingProgressRules.VisibleDots(Elapsed, 0.4f, 3));
        }

        [TestCase(1920, 1080, true)]
        [TestCase(2560, 1440, true)]
        [TestCase(1366, 768, true)]
        [TestCase(1280, 720, true)]
        [TestCase(1920, 1200, false)]
        [TestCase(2560, 1080, false)]
        [TestCase(1024, 768, false)]
        [TestCase(0, 0, false)]
        public void SixteenByNine_Filter(int Width, int Height, bool bExpected)
        {
            Assert.AreEqual(bExpected, DisplayRules.IsSixteenByNine(Width, Height));
        }
    }
}
