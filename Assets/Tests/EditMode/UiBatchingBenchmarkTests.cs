using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking;
using ProjectEXO.Networking.Hud;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.TestTools;

namespace ProjectEXO.Tests.EditMode
{
    [Category("Benchmark")]
    public sealed class UiBatchingBenchmarkTests
    {
        private const string InventoryCanvasPath = "Assets/Prefabs/UI/PF_InventoryCanvas.prefab";

        private const string InventoryProbeName = "__UiBatchProbe_Inventory";
        private const string HudProbeName = "__UiBatchProbe_Hud";
        private const int RenderWidth = 1920;
        private const int RenderHeight = 1080;
        private const int UiLayer = 5;
        private const int SettleFrames = 4;
        private const int MoveFrames = 60;
        private const string OutputFolder = "Temp/UiBatching";

        private struct FBatchReport
        {
            public bool bFound;
            public int TotalBatches;
            public int CanvasCount;
            public int Vertices;
            public string Detail;
        }

        [UnityTest]
        public IEnumerator InventoryCanvas_OpenWithSampleItems_ReportsBatchCount()
        {
            GameObject CanvasObject = Object.Instantiate(Load<GameObject>(InventoryCanvasPath));
            CanvasObject.name = InventoryProbeName;
            Camera ProbeCamera = CreateProbeCamera();
            FProfilerState Saved = BeginProfiler();
            try
            {
                PrepareInventory(CanvasObject.transform);
                Canvas Target = CanvasObject.GetComponent<Canvas>();
                AttachToCamera(Target, ProbeCamera);

                for (int I = 0; I < SettleFrames; I++)
                {
                    RenderOnce(ProbeCamera);
                    yield return null;
                }

                FBatchReport Report = ReadBatchReport(InventoryProbeName);
                SavePng(ProbeCamera, "Inventory");
                if (!Report.bFound)
                {
                    Assert.Inconclusive("Profiler UI 데이터에서 인벤토리 Canvas를 찾지 못했다 (측정 불가)");
                }

                Debug.Log($"[UiBatchingBenchmark] Inventory open: batches={Report.TotalBatches} canvases={Report.CanvasCount} verts={Report.Vertices} packer={EditorSettings.spritePackerMode}\n{Report.Detail}");
                Assert.That(Report.TotalBatches, Is.GreaterThan(0));
            }
            finally
            {
                EndProfiler(Saved);
                DestroyProbeCamera(ProbeCamera);
                Object.DestroyImmediate(CanvasObject);
            }
        }

        // The view builds itself in Awake, which EditMode Instantiate skips; items stay empty because no session is running.
        private static void PrepareInventory(Transform Root)
        {
            InventoryView View = Root.GetComponent<InventoryView>();
            MethodInfo Awake = typeof(InventoryView).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(Awake, Is.Not.Null, "InventoryView.Awake를 찾지 못했다");
            Awake.Invoke(View, null);
            Transform Screen = FindDeep(Root, "InventoryScreen");
            Assert.That(Screen, Is.Not.Null, "InventoryScreen이 만들어지지 않았다 (DA_InventoryUi 연결 확인)");
            Screen.gameObject.SetActive(true);
            Screen.GetComponent<CanvasGroup>().alpha = 1f;
            ShowSampleBars(View);
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)Root);
        }

        // Rows cover plain, primary + gain, loss, near-empty and near-full bars.
        private static void ShowSampleBars(InventoryView View)
        {
            const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
            ShowSampleBars(typeof(InventoryView).GetField("Summary", Private).GetValue(View));
        }

        private static void ShowSampleBars(object Summary)
        {
            const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(SajuSummaryWidget).GetProperty("PrimaryElement").GetSetMethod(true).Invoke(Summary, new object[] { ProjectEXO.Combat.Core.EFiveElement.Fire });
            MethodInfo SetBar = typeof(SajuSummaryWidget).GetMethod("SetBar", Private);
            Assert.That(SetBar, Is.Not.Null, "SajuSummaryWidget.SetBar를 찾지 못했다");
            float[] Base = { 0.95f, 1.75f, 1.45f, 0.35f, 2.75f };
            float[] Total = { 0.95f, 2.25f, 1f, 0.35f, 2.75f };
            for (int I = 0; I < Base.Length; I++) SetBar.Invoke(Summary, new object[] { I, Base[I], Total[I], 2.81f, "0.00" });
            ((SajuSummaryWidget)Summary).Tick(0f);
        }

        [UnityTest]
        public IEnumerator StatusScreen_WithSampleGauges_ReportsBatchCount()
        {
            const string ProbeName = "__UiBatchProbe_Status";
            const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
            GameMenuData Data = Load<GameMenuData>("Assets/Data/UI/DA_GameMenu.asset");
            GameObject CanvasObject = new GameObject(ProbeName, typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
            UnityEngine.UI.CanvasScaler Scaler = CanvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
            Scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            Scaler.referenceResolution = Data.ReferenceResolution;
            Camera ProbeCamera = CreateProbeCamera();
            FProfilerState Saved = BeginProfiler();
            try
            {
                StatusView View = (StatusView)System.Activator.CreateInstance(typeof(StatusView), CanvasObject.transform, Data, Load<ProjectEXO.Networking.Flow.SajuUiData>("Assets/Data/UI/DA_SajuUi.asset"), Load<ScriptableObject>("Assets/Art/UI/Fonts/KR_Serif SDF.asset"));
                View.SetOpen(true);
                foreach (string Side in new[] { "Mine", "Partner" })
                {
                    object Panel = typeof(StatusView).GetField(Side, Private).GetValue(View);
                    System.Type PanelType = Panel.GetType();
                    ShowSampleBars(PanelType.GetField("Summary", Private).GetValue(Panel));
                    MethodInfo SetGauge = PanelType.GetMethod("SetGauge", Private);
                    Assert.That(SetGauge, Is.Not.Null, "StatusPanel.SetGauge를 찾지 못했다");
                    SetGauge.Invoke(Panel, new[] { PanelType.GetField("HealthFill", Private).GetValue(Panel), PanelType.GetField("HealthValue", Private).GetValue(Panel), Data.HealthBarSize.x, 72f, 100f });
                    SetGauge.Invoke(Panel, new[] { PanelType.GetField("StaminaFill", Private).GetValue(Panel), PanelType.GetField("StaminaValue", Private).GetValue(Panel), Data.StaminaBarSize.x, Side == "Mine" ? 100f : 0f, 100f });
                    ((Behaviour)PanelType.GetField("EmptyText", Private).GetValue(Panel)).enabled = false;
                }

                AttachToCamera(CanvasObject.GetComponent<Canvas>(), ProbeCamera);
                for (int I = 0; I < SettleFrames; I++)
                {
                    RenderOnce(ProbeCamera);
                    yield return null;
                }

                FBatchReport Report = ReadBatchReport(ProbeName);
                SavePng(ProbeCamera, "Status");
                if (!Report.bFound) Assert.Inconclusive("Profiler UI 데이터에서 스테이터스 Canvas를 찾지 못했다 (측정 불가)");
                Debug.Log($"[UiBatchingBenchmark] Status open: batches={Report.TotalBatches} verts={Report.Vertices}\n{Report.Detail}");
                Assert.That(Report.TotalBatches, Is.GreaterThan(0));
            }
            finally
            {
                EndProfiler(Saved);
                DestroyProbeCamera(ProbeCamera);
                Object.DestroyImmediate(CanvasObject);
            }
        }

        [UnityTest]
        public IEnumerator CombatHud_WithMovingNameplate_ReportsBatchCountAndBuildTime()
        {
            GameObject HudObject = new GameObject("__UiBatchProbe_HudOwner");
            Camera ProbeCamera = CreateProbeCamera();
            FProfilerState Saved = BeginProfiler();
            try
            {
                CombatHud Hud = HudObject.AddComponent<CombatHud>();
                SerializedObject HudFields = new SerializedObject(Hud);
                HudFields.FindProperty("Data").objectReferenceValue = Load<HudData>("Assets/Data/UI/DA_Hud.asset");
                HudFields.FindProperty("UiCommon").objectReferenceValue = Load<UiCommonData>("Assets/Data/UI/DA_UiCommon.asset");
                HudFields.FindProperty("TextFont").objectReferenceValue = Load<ScriptableObject>("Assets/Art/UI/Fonts/KR_Serif SDF.asset");
                HudFields.FindProperty("SkipHintSource").objectReferenceValue = Load<IntroUiData>("Assets/Data/UI/DA_IntroUi.asset");
                HudFields.ApplyModifiedPropertiesWithoutUndo();
                MethodInfo Build = typeof(CombatHud).GetMethod("Build", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(Build, Is.Not.Null, "CombatHud.Build를 찾지 못했다");
                Build.Invoke(Hud, null);

                Canvas Target = HudObject.GetComponentInChildren<Canvas>(true);
                Target.gameObject.name = HudProbeName;
                AttachToCamera(Target, ProbeCamera);

                List<RectTransform> Movers = PrepareHud(Target.transform);
                Assert.That(Movers.Count, Is.EqualTo(1), "이름표를 켜지 못했다 (TMP 리소스 확인)");

                for (int I = 0; I < SettleFrames; I++)
                {
                    RenderOnce(ProbeCamera);
                    yield return null;
                }

                int FirstMoveFrame = ProfilerDriver.lastFrameIndex + 1;
                for (int Frame = 0; Frame < MoveFrames; Frame++)
                {
                    for (int I = 0; I < Movers.Count; I++)
                    {
                        Movers[I].anchoredPosition = new Vector2(-600f + I * 300f + Mathf.Sin(Frame * 0.2f + I) * 40f, 120f + Mathf.Cos(Frame * 0.15f + I) * 30f);
                    }

                    RenderOnce(ProbeCamera);
                    yield return null;
                }

                yield return null;
                int LastMoveFrame = ProfilerDriver.lastFrameIndex;
                FBatchReport Report = ReadBatchReport(HudProbeName);
                float BuildMs = AverageMarkerMs("Canvas.BuildBatch", FirstMoveFrame, LastMoveFrame, out int Frames);
                SavePng(ProbeCamera, "Hud");
                if (!Report.bFound)
                {
                    Assert.Inconclusive("Profiler UI 데이터에서 HUD Canvas를 찾지 못했다 (측정 불가)");
                }

                Debug.Log($"[UiBatchingBenchmark] CombatHud (nameplate, moving; enemy bars are world-space): batches={Report.TotalBatches} canvases={Report.CanvasCount} verts={Report.Vertices} " +
                          $"Canvas.BuildBatch avg={BuildMs:F4} ms over {Frames} frames\n{Report.Detail}");
                Assert.That(Report.TotalBatches, Is.GreaterThan(0));
            }
            finally
            {
                EndProfiler(Saved);
                DestroyProbeCamera(ProbeCamera);
                Object.DestroyImmediate(HudObject);
            }
        }

        private const string MenuScenePath = "Assets/Scenes/LV_MainMenu.unity";
        private const string SajuPanelName = "SajuPanel";
        private const string SajuProbeName = "__UiBatchProbe_Saju";

        [UnityTest]
        public IEnumerator SajuPanel_InputAndResultPages_ReportBatchCount()
        {
            UnityEngine.SceneManagement.Scene MenuScene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(MenuScenePath);
            bool bOpenedHere = !MenuScene.isLoaded;
            if (bOpenedHere)
            {
                if (!System.IO.File.Exists(MenuScenePath)) Assert.Ignore($"{MenuScenePath}가 없다.");
                MenuScene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(MenuScenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
            }

            GameObject ProbeObject = null;
            Camera ProbeCamera = CreateProbeCamera();
            FProfilerState Saved = BeginProfiler();
            try
            {
                Transform Source = null;
                foreach (GameObject Root in MenuScene.GetRootGameObjects())
                {
                    Source = FindDeep(Root.transform, SajuPanelName);
                    if (Source != null) break;
                }

                if (Source == null) Assert.Ignore("LV_MainMenu에 SajuPanel이 없다 (ProjectEXO/Flow/Add Saju Panel To Main Menu 미실행).");

                ProbeObject = new GameObject(SajuProbeName, typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
                UnityEngine.UI.CanvasScaler Scaler = ProbeObject.GetComponent<UnityEngine.UI.CanvasScaler>();
                Scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                Scaler.referenceResolution = new Vector2(RenderWidth, RenderHeight);
                Scaler.matchWidthOrHeight = 0.5f;
                GameObject Panel = Object.Instantiate(Source.gameObject, ProbeObject.transform, false);
                Panel.name = SajuPanelName;
                Panel.SetActive(true);
                AttachToCamera(ProbeObject.GetComponent<Canvas>(), ProbeCamera);

                Component View = Panel.GetComponent("SajuSetupView");
                Assert.That(View, Is.Not.Null, "SajuPanel에 SajuSetupView가 없다");
                BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
                View.GetType().GetMethod("Bind", Flags).Invoke(View, null);
                CanvasGroup Group = Panel.GetComponent<CanvasGroup>();
                if (Group != null) Group.alpha = 1f;

                View.GetType().GetMethod("ShowInput", Flags).Invoke(View, null);
                for (int I = 0; I < SettleFrames; I++)
                {
                    RenderOnce(ProbeCamera);
                    yield return null;
                }

                FBatchReport InputReport = ReadBatchReport(SajuProbeName);
                SavePng(ProbeCamera, "SajuInput");

                ProjectEXO.Combat.Core.FSajuChart Chart = ProjectEXO.Combat.Core.SajuChartRules.Build(17, ProjectEXO.Combat.Core.EEarthlyBranch.Sin, 41, ProjectEXO.Combat.Core.EEarthlyBranch.Myo);
                View.GetType().GetMethod("ShowResult", Flags).Invoke(View, new object[] { ProjectEXO.Combat.Core.SajuChartRules.Pack(Chart, true) });
                for (int I = 0; I < SettleFrames; I++)
                {
                    RenderOnce(ProbeCamera);
                    yield return null;
                }

                FBatchReport ResultReport = ReadBatchReport(SajuProbeName);
                SavePng(ProbeCamera, "SajuResult");

                if (!InputReport.bFound || !ResultReport.bFound)
                {
                    Assert.Inconclusive("Profiler UI 데이터에서 명식 창 Canvas를 찾지 못했다 (측정 불가)");
                }

                Debug.Log($"[UiBatchingBenchmark] SajuPanel input: batches={InputReport.TotalBatches} verts={InputReport.Vertices} packer={EditorSettings.spritePackerMode}\n{InputReport.Detail}");
                Debug.Log($"[UiBatchingBenchmark] SajuPanel result: batches={ResultReport.TotalBatches} verts={ResultReport.Vertices} packer={EditorSettings.spritePackerMode}\n{ResultReport.Detail}");
                Assert.That(ResultReport.TotalBatches, Is.GreaterThan(0));
            }
            finally
            {
                EndProfiler(Saved);
                DestroyProbeCamera(ProbeCamera);
                if (ProbeObject != null) Object.DestroyImmediate(ProbeObject);
                if (bOpenedHere) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(MenuScene, true);
            }
        }

        private static List<RectTransform> PrepareHud(Transform CanvasRoot)
        {
            List<RectTransform> Movers = new List<RectTransform>();
            Transform Nameplate = FindDeep(CanvasRoot, "PartnerNameplate");
            if (Nameplate != null)
            {
                Nameplate.gameObject.SetActive(true);
                foreach (UnityEngine.UI.Graphic Label in Nameplate.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                {
                    SetTextIfEmpty(Label, "Player2");
                }

                Movers.Add((RectTransform)Nameplate);
            }

            foreach (UnityEngine.UI.Graphic Graphic in CanvasRoot.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
            {
                SetTextIfEmpty(Graphic, "Player1 100/100");
            }

            return Movers;
        }

        private static void SetTextIfEmpty(UnityEngine.UI.Graphic Target, string Value)
        {
            PropertyInfo TextProperty = Target.GetType().GetProperty("text", BindingFlags.Instance | BindingFlags.Public);
            if (TextProperty == null || TextProperty.PropertyType != typeof(string) || !TextProperty.CanWrite)
            {
                return;
            }

            if (string.IsNullOrEmpty((string)TextProperty.GetValue(Target)))
            {
                TextProperty.SetValue(Target, Value);
            }
        }

        private const string BossBarPrefabPath = "Assets/Prefabs/UI/PF_UI_BossHealthBar.prefab";
        private const string BossBarDataPath = "Assets/Data/UI/DA_BossHealthBar_{0}.asset";
        private const string BossBarProbeName = "__UiBatchProbe_BossBar";

        [UnityTest]
        public IEnumerator BossHealthBar_VisibleAfterHit_ReportsBatchCountAndIdleState([Values("MiniBoss01", "MiniBoss02")] string Boss)
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossBarPrefabPath);
            BossHealthBarData Data = AssetDatabase.LoadAssetAtPath<BossHealthBarData>(string.Format(BossBarDataPath, Boss));
            Assert.That(Prefab, Is.Not.Null, BossBarPrefabPath);
            Assert.That(Data, Is.Not.Null, BossBarDataPath);

            GameObject Instance = (GameObject)PrefabUtility.InstantiatePrefab(Prefab);
            Camera ProbeCamera = CreateProbeCamera();
            FProfilerState Saved = BeginProfiler();
            try
            {
                Instance.name = BossBarProbeName;
                Canvas Target = Instance.GetComponent<Canvas>();
                AttachToCamera(Target, ProbeCamera);
                BossHealthBar Bar = Instance.GetComponent<BossHealthBar>();
                MethodInfo Tick = typeof(BossHealthBar).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(Tick, Is.Not.Null);

                Bar.Init(Data, 1000f);
                Bar.ShowAppear(1000f);
                Bar.SetHealth(700f);
                Bar.SetPosture(60f, 100f, false);

                BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(BossHealthBar).GetField("AppearStart", Private).SetValue(Bar, float.NegativeInfinity);
                typeof(BossHealthBar).GetField("HitTime", Private).SetValue(Bar, float.NegativeInfinity);
                ((ProjectEXO.Combat.Core.BossGaugeDelayTracker)typeof(BossHealthBar).GetField("Tracker", Private).GetValue(Bar)).Reset(0.7f);
                ((ProjectEXO.Combat.Core.BossGaugeDelayTracker)typeof(BossHealthBar).GetField("PostureTracker", Private).GetValue(Bar)).Reset(0.6f);
                typeof(BossHealthBar).GetMethod("ResetBell", Private).Invoke(Bar, null);

                int TickFrames = 0;
                for (int I = 0; I < SettleFrames; I++)
                {
                    if (Bar.enabled)
                    {
                        Tick.Invoke(Bar, null);
                        TickFrames++;
                    }

                    RenderOnce(ProbeCamera);
                    yield return null;
                }

                for (int I = 0; I < SettleFrames; I++)
                {
                    if (Bar.enabled) Tick.Invoke(Bar, null);
                    RenderOnce(ProbeCamera);
                    yield return null;
                }

                yield return null;
                FBatchReport Report = ReadBatchReport(BossBarProbeName);
                SavePng(ProbeCamera, "BossBar_" + Boss);
                if (!Report.bFound)
                {
                    Assert.Inconclusive("Profiler UI 데이터에서 보스 체력바 Canvas를 찾지 못했다 (측정 불가)");
                }

                int ActiveGraphics = 0;
                int TransparentGraphics = 0;
                foreach (UnityEngine.UI.Graphic Graphic in Instance.GetComponentsInChildren<UnityEngine.UI.Graphic>(false))
                {
                    if (!Graphic.enabled) continue;
                    ActiveGraphics++;
                    if (Graphic.color.a <= 0f) TransparentGraphics++;
                }

                Debug.Log($"[UiBatchingBenchmark] BossHealthBar {Boss} (HP 70%, posture 60%, idle after hit): batches={Report.TotalBatches} canvases={Report.CanvasCount} verts={Report.Vertices} " +
                          $"activeGraphics={ActiveGraphics} transparentGraphics={TransparentGraphics} idleUpdateEnabled={Bar.enabled} tickFrames={TickFrames} fill={Bar.FillRatio:F2} delay={Bar.DelayRatio:F2}\n{Report.Detail}");
                Assert.That(Report.TotalBatches, Is.GreaterThan(0));
            }
            finally
            {
                EndProfiler(Saved);
                DestroyProbeCamera(ProbeCamera);
                Object.DestroyImmediate(Instance);
            }
        }

        private const string DeathProbeName = "__UiBatchProbe_DeathScreen";

        // DEC-161 사망·전멸 화면 (전: 없음 — 디버그 IMGUI 글자만 있었다).
        [UnityTest]
        public IEnumerator DeathScreens_DeathWipeDefeat_ReportsBatchCount()
        {
            DeathScreenData Data = Load<DeathScreenData>("Assets/Data/UI/DA_DeathScreen.asset");
            UiCommonData Common = Load<UiCommonData>("Assets/Data/UI/DA_UiCommon.asset");
            // 테스트 어셈블리는 TMP를 참조하지 않아 글꼴은 ScriptableObject로 읽어 생성자에 넘긴다.
            ScriptableObject Title = Load<ScriptableObject>("Assets/Art/UI/Fonts/KR_Deogon SDF.asset");
            ScriptableObject Text = Load<ScriptableObject>("Assets/Art/UI/Fonts/KR_Serif SDF.asset");
            GameObject Root = new GameObject("__DeathProbeRoot");
            Camera ProbeCamera = CreateProbeCamera();
            FProfilerState Saved = BeginProfiler();
            try
            {
                DeathScreenView View = (DeathScreenView)typeof(DeathScreenView).GetConstructors()[0].Invoke(new object[] { Root.transform, new Vector2(1920f, 1080f), Data, Common, Title, Text, null });
                View.SetKillerName("꽃자리 여령");
                Canvas Target = Root.GetComponentInChildren<Canvas>(true);
                Target.gameObject.name = DeathProbeName;
                AttachToCamera(Target, ProbeCamera);

                string[] Labels = { "DeathScreen", "WipeScreen", "BossDefeat" };
                FDeathScreenFrame[] Frames =
                {
                    new FDeathScreenFrame { Screen = ProjectEXO.Combat.Core.EDeathScreen.Death, OverlayAlpha = 1f, bButtonVisible = true },
                    new FDeathScreenFrame { Screen = ProjectEXO.Combat.Core.EDeathScreen.Wipe, OverlayAlpha = 1f, bButtonVisible = true, bPartnerReady = true },
                    new FDeathScreenFrame { DefeatAlpha = 1f },
                };
                StringBuilder Summary = new StringBuilder();
                for (int F = 0; F < Frames.Length; F++)
                {
                    View.Apply(in Frames[F]);
                    for (int I = 0; I < SettleFrames; I++)
                    {
                        RenderOnce(ProbeCamera);
                        yield return null;
                    }

                    FBatchReport Report = ReadBatchReport(DeathProbeName);
                    SavePng(ProbeCamera, Labels[F]);
                    if (!Report.bFound) Assert.Inconclusive("Profiler UI 데이터에서 사망 화면 Canvas를 찾지 못했다 (측정 불가)");
                    Summary.Append($"{Labels[F]}: batches={Report.TotalBatches} verts={Report.Vertices} | ");
                    Assert.That(Report.TotalBatches, Is.GreaterThan(0));
                }

                Debug.Log($"[UiBatchingBenchmark] {Summary}");
            }
            finally
            {
                EndProfiler(Saved);
                DestroyProbeCamera(ProbeCamera);
                Object.DestroyImmediate(Root);
            }
        }

        private const string QuickSlotPrefabPath = "Assets/Prefabs/UI/PF_UI_QuickSlot.prefab";
        private const string QuickSlotProbeName = "__UiBatchProbe_QuickSlot";

        [UnityTest]
        public IEnumerator QuickSlot_CountShownWithAndWithoutCheatIndicator_ReportsBatchCount()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(QuickSlotPrefabPath);
            Assert.That(Prefab, Is.Not.Null, QuickSlotPrefabPath);
            GameObject Instance = (GameObject)PrefabUtility.InstantiatePrefab(Prefab);
            Camera ProbeCamera = CreateProbeCamera();
            FProfilerState Saved = BeginProfiler();
            try
            {
                Instance.name = QuickSlotProbeName;
                Canvas Target = Instance.GetComponent<Canvas>();
                AttachToCamera(Target, ProbeCamera);
                QuickSlotView View = Instance.GetComponent<QuickSlotView>();
                View.Apply(3, true);
                Canvas Cheat = (Canvas)new SerializedObject(View).FindProperty("CheatIndicatorCanvas").objectReferenceValue;

                Cheat.enabled = false;
                for (int I = 0; I < SettleFrames; I++)
                {
                    RenderOnce(ProbeCamera);
                    yield return null;
                }

                FBatchReport Off = ReadBatchReport(QuickSlotProbeName);
                SavePng(ProbeCamera, "QuickSlot");

                Cheat.enabled = true;
                for (int I = 0; I < SettleFrames; I++)
                {
                    RenderOnce(ProbeCamera);
                    yield return null;
                }

                FBatchReport On = ReadBatchReport(QuickSlotProbeName);
                SavePng(ProbeCamera, "QuickSlotCheatOn");
                if (!Off.bFound || !On.bFound)
                {
                    Assert.Inconclusive("Profiler UI 데이터에서 퀵슬롯 Canvas를 찾지 못했다 (측정 불가)");
                }

                Debug.Log($"[UiBatchingBenchmark] QuickSlot (count 3, cheat off): batches={Off.TotalBatches} canvases={Off.CanvasCount} verts={Off.Vertices}\n{Off.Detail}");
                Debug.Log($"[UiBatchingBenchmark] QuickSlot (count 3, cheat on): batches={On.TotalBatches} canvases={On.CanvasCount} verts={On.Vertices}\n{On.Detail}");
                Assert.That(Off.TotalBatches, Is.GreaterThan(0));
            }
            finally
            {
                EndProfiler(Saved);
                DestroyProbeCamera(ProbeCamera);
                Object.DestroyImmediate(Instance);
            }
        }

        private static Camera CreateProbeCamera()
        {
            GameObject CameraObject = new GameObject("__UiBatchProbe_Camera");
            CameraObject.transform.position = new Vector3(0f, -10000f, 0f);
            Camera Result = CameraObject.AddComponent<Camera>();
            Result.enabled = false;
            Result.clearFlags = CameraClearFlags.SolidColor;
            Result.backgroundColor = new Color(0.2f, 0.25f, 0.2f, 1f);
            Result.cullingMask = 1 << UiLayer;
            Result.targetTexture = new RenderTexture(RenderWidth, RenderHeight, 24);
            return Result;
        }

        private static void DestroyProbeCamera(Camera ProbeCamera)
        {
            if (ProbeCamera == null) return;
            RenderTexture Texture = ProbeCamera.targetTexture;
            ProbeCamera.targetTexture = null;
            if (Texture != null)
            {
                Texture.Release();
                Object.DestroyImmediate(Texture);
            }

            Object.DestroyImmediate(ProbeCamera.gameObject);
        }

        private static void AttachToCamera(Canvas Target, Camera ProbeCamera)
        {
            Target.renderMode = RenderMode.ScreenSpaceCamera;
            Target.worldCamera = ProbeCamera;
            Target.planeDistance = 10f;
            foreach (Transform Child in Target.GetComponentsInChildren<Transform>(true))
            {
                Child.gameObject.layer = UiLayer;
            }
        }

        private static void RenderOnce(Camera ProbeCamera)
        {
            Canvas.ForceUpdateCanvases();
            ProbeCamera.Render();
        }

        private static void SavePng(Camera ProbeCamera, string Label)
        {
            RenderOnce(ProbeCamera);
            RenderTexture Previous = RenderTexture.active;
            RenderTexture.active = ProbeCamera.targetTexture;
            Texture2D Image = new Texture2D(RenderWidth, RenderHeight, TextureFormat.RGB24, false);
            Image.ReadPixels(new Rect(0, 0, RenderWidth, RenderHeight), 0, 0);
            Image.Apply();
            RenderTexture.active = Previous;
            System.IO.Directory.CreateDirectory(OutputFolder);
            string Path = $"{OutputFolder}/{Label}_{EditorSettings.spritePackerMode}.png";
            System.IO.File.WriteAllBytes(Path, Image.EncodeToPNG());
            Object.DestroyImmediate(Image);
            Debug.Log($"[UiBatchingBenchmark] saved {Path}");
        }

        private struct FProfilerState
        {
            public bool bEnabled;
            public bool bProfileEditor;
            public bool bUi;
            public bool bUiDetails;
        }

        private static FProfilerState BeginProfiler()
        {
            FProfilerState Saved = new FProfilerState
            {
                bEnabled = ProfilerDriver.enabled,
                bProfileEditor = ProfilerDriver.profileEditor,
                bUi = ProfilerDriver.IsAreaEnabled(UnityEngine.Profiling.ProfilerArea.UI),
                bUiDetails = ProfilerDriver.IsAreaEnabled(UnityEngine.Profiling.ProfilerArea.UIDetails),
            };
            ProfilerDriver.profileEditor = true;
            ProfilerDriver.SetAreaEnabled(UnityEngine.Profiling.ProfilerArea.UI, true);
            ProfilerDriver.SetAreaEnabled(UnityEngine.Profiling.ProfilerArea.UIDetails, true);
            ProfilerDriver.enabled = true;
            return Saved;
        }

        private static void EndProfiler(FProfilerState Saved)
        {
            ProfilerDriver.enabled = Saved.bEnabled;
            ProfilerDriver.profileEditor = Saved.bProfileEditor;
            ProfilerDriver.SetAreaEnabled(UnityEngine.Profiling.ProfilerArea.UI, Saved.bUi);
            ProfilerDriver.SetAreaEnabled(UnityEngine.Profiling.ProfilerArea.UIDetails, Saved.bUiDetails);
        }

        private static FBatchReport ReadBatchReport(string RootName)
        {
            MethodInfo NameByOffset = typeof(ProfilerProperty).GetMethod("GetUISystemProfilerNameByOffset", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (NameByOffset == null)
            {
                return default;
            }

            int Last = ProfilerDriver.lastFrameIndex;
            int First = Mathf.Max(ProfilerDriver.firstFrameIndex, Last - 120);
            for (int Frame = Last; Frame >= First; Frame--)
            {
                ProfilerProperty Property = new ProfilerProperty();
                try
                {
                    Property.SetRoot(Frame, HierarchyFrameDataView.columnDontSort, 0);
                    UISystemProfilerInfo[] Infos = Property.GetUISystemProfilerInfo();
                    if (Infos == null || Infos.Length == 0)
                    {
                        continue;
                    }

                    FBatchReport Report = Collect(Infos, Property, NameByOffset, RootName);
                    if (Report.bFound && Report.TotalBatches > 0)
                    {
                        Report.Detail = $"frame {Frame}\n" + Report.Detail;
                        return Report;
                    }
                }
                finally
                {
                    Property.Cleanup();
                }
            }

            return default;
        }

        private static FBatchReport Collect(UISystemProfilerInfo[] Infos, ProfilerProperty Property, MethodInfo NameByOffset, string RootName)
        {
            HashSet<int> Owned = new HashSet<int>();
            FBatchReport Report = default;
            StringBuilder Detail = new StringBuilder();
            Dictionary<string, int> Reasons = new Dictionary<string, int>();
            bool bInOwnedCanvas = false;
            for (int I = 0; I < Infos.Length; I++)
            {
                UISystemProfilerInfo Info = Infos[I];
                if (!Info.isBatch)
                {
                    string Name = (string)NameByOffset.Invoke(Property, new object[] { Info.objectNameOffset });
                    bool bRoot = Name == RootName;
                    bInOwnedCanvas = bRoot || Owned.Contains(Info.parentId);
                    if (!bInOwnedCanvas)
                    {
                        continue;
                    }

                    Owned.Add(Info.objectInstanceId);
                    Report.bFound = true;
                    Report.CanvasCount++;
                    if (bRoot)
                    {
                        Report.TotalBatches = Info.totalBatchCount;
                        Report.Vertices = Info.totalVertexCount;
                    }

                    Detail.AppendLine($"  canvas '{Name}' batches={Info.batchCount} (incl. nested {Info.totalBatchCount}) verts={Info.vertexCount}");
                    continue;
                }

                if (!bInOwnedCanvas)
                {
                    continue;
                }

                string Reason = Info.batchBreakingReason.ToString();
                Reasons.TryGetValue(Reason, out int Count);
                Reasons[Reason] = Count + 1;
            }

            foreach (KeyValuePair<string, int> Pair in Reasons)
            {
                Detail.AppendLine($"  break reason {Pair.Key}: {Pair.Value}");
            }

            Report.Detail = Detail.ToString();
            return Report;
        }

        private static float AverageMarkerMs(string MarkerName, int FirstFrame, int LastFrame, out int Frames)
        {
            Frames = 0;
            double Sum = 0;
            FirstFrame = Mathf.Max(FirstFrame, ProfilerDriver.firstFrameIndex);
            for (int Frame = FirstFrame; Frame <= LastFrame; Frame++)
            {
                using (RawFrameDataView View = ProfilerDriver.GetRawFrameDataView(Frame, 0))
                {
                    if (View == null || !View.valid)
                    {
                        continue;
                    }

                    Frames++;
                    int MarkerId = View.GetMarkerId(MarkerName);
                    if (MarkerId == FrameDataView.invalidMarkerId)
                    {
                        continue;
                    }

                    for (int Sample = 0; Sample < View.sampleCount; Sample++)
                    {
                        if (View.GetSampleMarkerId(Sample) == MarkerId)
                        {
                            Sum += View.GetSampleTimeMs(Sample);
                        }
                    }
                }
            }

            return Frames > 0 ? (float)(Sum / Frames) : 0f;
        }

        private static T Load<T>(string Path) where T : Object
        {
            T Asset = AssetDatabase.LoadAssetAtPath<T>(Path);
            Assert.That(Asset, Is.Not.Null, $"{Path} 에셋이 없습니다");
            return Asset;
        }

        private static object GetPrivateField(object Target, string Name)
        {
            FieldInfo Field = Target.GetType().GetField(Name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(Field, Is.Not.Null, $"{Target.GetType().Name}.{Name} 필드를 찾지 못했다");
            return Field.GetValue(Target);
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
    }
}
