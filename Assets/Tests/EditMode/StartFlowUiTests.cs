using System.IO;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Flow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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

        [TestCase(1920f, 1080f)]
        [TestCase(2280f, 912f)]
        [TestCase(1663f, 1247f)]
        public void TitleAndLoading_AnyAspect_StayCentered(float Width, float Height)
        {
            GameObject Root = new GameObject("Root", typeof(RectTransform));
            try
            {
                RectTransform Panel = (RectTransform)Root.transform;
                Panel.sizeDelta = new Vector2(Width, Height);
                StartFlowUiData Data = LoadData();
                UiCommonData Common = AssetDatabase.LoadAssetAtPath<UiCommonData>("Assets/Data/UI/DA_UiCommon.asset");
                Assert.IsNotNull(Common);

                Button[] Buttons = new Button[3];
                for (int I = 0; I < Buttons.Length; I++)
                {
                    GameObject Go = new GameObject("Button" + I, typeof(RectTransform), typeof(Image), typeof(Button));
                    Go.transform.SetParent(Panel, false);
                    Buttons[I] = Go.GetComponent<Button>();
                }
                RectTransform Status = (RectTransform)new GameObject("Status", typeof(RectTransform)).transform;

                new TitleScreenView(Panel, Data, Common, Buttons, Status, null, 0f);
                // 테스트 어셈블리가 TextMeshPro를 참조하지 않아 생성자를 직접 부를 수 없다.
                System.Activator.CreateInstance(typeof(LoadingScreenView), Panel, Data, null);

                RectTransform Logo = (RectTransform)Panel.Find("TitleLogo");
                AssertCentered(Panel, Logo);
                Assert.AreEqual(0.5f, Logo.pivot.x, "preserveAspect는 남는 폭을 피벗 쪽으로 몰아 그린다");
                AssertCentered(Panel, Status);
                AssertCentered(Panel, (RectTransform)Panel.Find("StartFlowLoading/Progress/Label"));
                AssertCentered(Panel, (RectTransform)Panel.Find("StartFlowLoading/Progress/Track"));
                for (int I = 0; I < Buttons.Length; I++)
                {
                    RectTransform Rect = (RectTransform)Buttons[I].transform;
                    AssertCentered(Panel, Rect);
                    float SpecCenterY = Data.ButtonPositions[I].y + Common.ButtonSize.y * 0.5f;
                    Assert.AreEqual(540f - SpecCenterY, CenterIn(Panel, Rect).y, 0.01f, Rect.name);
                }
            }
            finally
            {
                Object.DestroyImmediate(Root);
            }
        }

        // 어긋나면 ProjectEXO/Flow/Apply Title Layout To Main Menu를 다시 실행한다.
        [Test]
        public void MainMenuScene_TitlePreview_MatchesRuntimeLayout()
        {
            Scene Menu = EditorSceneManager.OpenPreviewScene(MainMenuPath);
            try
            {
                GameFlowView View = null;
                foreach (GameObject Root in Menu.GetRootGameObjects())
                {
                    View = Root.GetComponentInChildren<GameFlowView>(true);
                    if (View != null) break;
                }
                Assert.IsNotNull(View);

                SerializedObject So = new SerializedObject(View);
                RectTransform Panel = (RectTransform)((GameObject)So.FindProperty("MainMenuPanel").objectReferenceValue).transform;
                UiCommonData Common = (UiCommonData)So.FindProperty("UiCommon").objectReferenceValue;
                Button[] Buttons =
                {
                    (Button)So.FindProperty("PlayButton").objectReferenceValue,
                    (Button)So.FindProperty("SettingsButton").objectReferenceValue,
                    (Button)So.FindProperty("QuitButton").objectReferenceValue
                };
                RectTransform Status = (RectTransform)((Component)So.FindProperty("MainStatusText").objectReferenceValue).transform;
                Component Nickname = (Component)So.FindProperty("NicknameInput").objectReferenceValue;
                Component Host = (Component)So.FindProperty("HostButton").objectReferenceValue;

                Assert.IsNull(Panel.Find("Column"), "옛 세로 배치가 씬에 남아 있다");
                Assert.AreEqual(Host.transform.parent, Nickname.transform.parent, "닉네임 칸은 로비에 있어야 한다");
                foreach (Button Target in Buttons)
                {
                    Assert.AreEqual(Common.ButtonSprite, ((Image)Target.targetGraphic).sprite, Target.name);
                    Assert.AreEqual(Common.ButtonNormalColor, Target.colors.normalColor, Target.name);
                }

                string Saved = Describe(Panel);
                new TitleScreenView(Panel, LoadData(), Common, Buttons, Status, null, 1000f);
                Assert.AreEqual(Saved, Describe(Panel), "씬에 저장된 시작 화면이 실행 때 배치와 다르다");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(Menu);
            }
        }

        private static string Describe(RectTransform Panel)
        {
            System.Text.StringBuilder Text = new System.Text.StringBuilder();
            foreach (Transform Child in Panel)
            {
                RectTransform Rect = (RectTransform)Child;
                Image Img = Rect.GetComponent<Image>();
                Text.Append(Rect.name).Append(Rect.anchorMin).Append(Rect.anchorMax).Append(Rect.pivot);
                // 배경 크기는 AspectRatioFitter가 창 크기에 맞춰 정하므로 비교하지 않는다.
                if (Rect.GetComponent<AspectRatioFitter>() == null) Text.Append(Rect.anchoredPosition).Append(Rect.sizeDelta);
                Text.Append(Img != null && Img.sprite != null ? Img.sprite.name : "-").Append('\n');
            }
            return Text.ToString();
        }

        private static Vector2 CenterIn(RectTransform Panel, RectTransform Rect)
        {
            return Panel.InverseTransformPoint(Rect.TransformPoint(Rect.rect.center));
        }

        private static void AssertCentered(RectTransform Panel, RectTransform Rect)
        {
            Assert.IsNotNull(Rect);
            Assert.AreEqual(0f, CenterIn(Panel, Rect).x, 0.01f, Rect.name);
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
