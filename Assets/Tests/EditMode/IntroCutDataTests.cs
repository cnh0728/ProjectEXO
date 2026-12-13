using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectEXO.Tests.EditMode
{
    // 인트로 기획안 컷·대사·침전 세트 데이터가 서로 맞는지 (DEC-183).
    public sealed class IntroCutDataTests
    {
        private const string UiPath = "Assets/Data/UI/DA_IntroUi.asset";

        private static IntroCutData LoadCuts()
        {
            IntroUiData Ui = AssetDatabase.LoadAssetAtPath<IntroUiData>(UiPath);
            Assert.IsNotNull(Ui, UiPath);
            Assert.IsNotNull(Ui.Cuts, "DA_IntroUi.Cuts");
            Assert.IsNotNull(Ui.Dialogue, "DA_IntroUi.Dialogue");
            return Ui.Cuts;
        }

        [Test]
        public void Lines_PointAtExistingCuts_AndSameCutLinesAreTogether()
        {
            IntroCutData Cuts = LoadCuts();
            FDialogueLine[] Lines = AssetDatabase.LoadAssetAtPath<IntroUiData>(UiPath).Dialogue.Lines;
            Assert.Greater(Lines.Length, 0, "인트로 대사가 비었다");
            HashSet<string> Ids = new HashSet<string>();
            foreach (FIntroCut Cut in Cuts.SceneA) Assert.IsTrue(Ids.Add(Cut.Id), $"컷 ID 중복: {Cut.Id}");
            foreach (FIntroCut Cut in Cuts.SceneD) Assert.IsTrue(Ids.Add(Cut.Id), $"컷 ID 중복: {Cut.Id}");

            HashSet<string> Closed = new HashSet<string>();
            for (int I = 0; I < Lines.Length; I++)
            {
                Assert.IsTrue(Ids.Contains(Lines[I].Cut), $"대사 {I + 1}의 컷 '{Lines[I].Cut}'이 DA_IntroCuts에 없다");
                if (I > 0 && Lines[I - 1].Cut != Lines[I].Cut) Closed.Add(Lines[I - 1].Cut);
                Assert.IsFalse(Closed.Contains(Lines[I].Cut), $"컷 {Lines[I].Cut}의 대사가 떨어져 있다");
            }

            Assert.Less(Lines.Length, byte.MaxValue, "대사 번호는 byte로 동기화한다");
        }

        [Test]
        public void Scenes_EndWithClosingCut_AndCamerasStayInsideTheRoom()
        {
            IntroCutData Cuts = LoadCuts();
            Assert.Greater(Cuts.SceneA.Length, 0);
            Assert.Greater(Cuts.SceneD.Length, 0);
            FIntroCut Last = Cuts.SceneD[Cuts.SceneD.Length - 1];
            Assert.IsTrue(Last.bPlayAfterSkip && Last.bCandlesOut, "C09는 스킵 뒤에도 재생되고 촛불을 끈다");
            Assert.Greater(Last.Seconds, Cuts.WhiteFadeSeconds * 0.99f, "검은 페이드가 컷 안에서 끝난다");
            foreach (FIntroCut Cut in Cuts.SceneA) Assert.Greater((Cut.LookAt - Cut.Position).sqrMagnitude, 0.01f, Cut.Id);
            foreach (FIntroCut Cut in Cuts.SceneD) Assert.Greater((Cut.LookAt - Cut.Position).sqrMagnitude, 0.01f, Cut.Id);
            Assert.AreEqual(Color.black, Cuts.FadeColor, "페이드는 모두 검은색");
            Assert.IsNotNull(Cuts.Ambience, "AMB_Crickets_Distant");
            Assert.IsNotNull(Cuts.CandleSound, "AMB_CandleFlame");
            Assert.IsNotNull(Cuts.EnterMindSound, "SFX_EnterMind");
        }

        [Test]
        public void Stage_HasBothStandInsCandlesAndNoCameraOrSun()
        {
            IntroCutData Cuts = LoadCuts();
            Assert.IsNotNull(Cuts.StagePrefab, "StagePrefab");
            IntroStage Stage = Cuts.StagePrefab.GetComponent<IntroStage>();
            Assert.IsNotNull(Stage, "세트 루트에 IntroStage");
            foreach (bool bElder in new[] { true, false })
            {
                Assert.IsNotNull(Stage.GetBody(bElder), bElder ? "형 대역" : "아우 대역");
                Assert.IsNotNull(Stage.GetHead(bElder), bElder ? "형 머리" : "아우 머리");
            }

            SerializedObject So = new SerializedObject(Stage);
            Assert.Greater(So.FindProperty("Candles").arraySize, 0, "촛불 조명");
            Assert.IsNotNull(So.FindProperty("Mood").objectReferenceValue, "밤 분위기");
            Assert.IsNotNull(So.FindProperty("AmbienceSource").objectReferenceValue, "풀벌레");
            Assert.IsNotNull(So.FindProperty("CandleSource").objectReferenceValue, "촛불");
            Assert.AreEqual(0, Cuts.StagePrefab.GetComponentsInChildren<Camera>(true).Length, "세트 카메라가 화면을 가로채면 안 된다");
            Assert.AreEqual(0, Cuts.StagePrefab.GetComponentsInChildren<AudioListener>(true).Length);
            foreach (Light L in Cuts.StagePrefab.GetComponentsInChildren<Light>(true)) Assert.AreNotEqual(LightType.Directional, L.type, $"{L.name}: 레벨 해와 겹친다");
        }

        [Test]
        public void Gaze_TurnsHeadsOnly_ToSpeakerAndBackToFront()
        {
            IntroCutData Cuts = LoadCuts();
            GameObject Instance = Object.Instantiate(Cuts.StagePrefab);
            try
            {
                IntroGaze Gaze = Instance.GetComponent<IntroGaze>();
                Assert.IsNotNull(Gaze, "세트 루트에 IntroGaze");
                SerializedObject So = new SerializedObject(Gaze);
                Transform Speaker = (Transform)So.FindProperty("SpeakerHead").objectReferenceValue;
                Assert.IsNotNull(Speaker, "SpeakerHead");
                Assert.IsNotNull(So.FindProperty("RestTarget").objectReferenceValue, "RestTarget");
                SerializedProperty Listeners = So.FindProperty("Listeners");
                Assert.AreEqual(2, Listeners.arraySize, "형·아우");

                Transform[] Heads = new Transform[2];
                Transform[] Bodies = new Transform[2];
                Vector3[] Faces = new Vector3[2];
                Quaternion[] BodyRotations = new Quaternion[2];
                for (int I = 0; I < 2; I++)
                {
                    SerializedProperty Listener = Listeners.GetArrayElementAtIndex(I);
                    Assert.IsNotNull(Listener.FindPropertyRelative("Neck").objectReferenceValue, $"Listeners[{I}].Neck");
                    Heads[I] = (Transform)Listener.FindPropertyRelative("Head").objectReferenceValue;
                    Bodies[I] = (Transform)Listener.FindPropertyRelative("Body").objectReferenceValue;
                    Faces[I] = Quaternion.Inverse(Heads[I].rotation) * Bodies[I].forward;
                    BodyRotations[I] = Bodies[I].rotation;
                }

                Gaze.Begin(Cuts.Gaze);
                Gaze.Apply(0f);
                for (int I = 0; I < 2; I++) Assert.Greater(Vector3.Angle(Heads[I].rotation * Faces[I], Bodies[I].forward), 20f, "대사 전에는 왕을 본다");

                Gaze.Look(EIntroGaze.Speaker, 1f);
                Gaze.Apply(1f + Cuts.Gaze.TurnSeconds);
                for (int I = 0; I < 2; I++)
                {
                    Assert.Less(Vector3.Angle(Heads[I].rotation * Faces[I], Speaker.position - Heads[I].position), 1f, $"인물 {I}이 상궁을 본다");
                    Assert.Less(Quaternion.Angle(BodyRotations[I], Bodies[I].rotation), 0.01f, "몸은 돌지 않는다");
                }

                Gaze.Look(EIntroGaze.Front, 5f);
                Gaze.Apply(5f + Cuts.Gaze.TurnSeconds);
                for (int I = 0; I < 2; I++) Assert.Less(Vector3.Angle(Heads[I].rotation * Faces[I], Bodies[I].forward), 1f, "사주 확인 얼굴 컷은 정면");
            }
            finally
            {
                Object.DestroyImmediate(Instance);
            }
        }

        [Test]
        public void Nod_DipsThenReturns_AndSomeLineAsksForIt()
        {
            IntroCutData Cuts = LoadCuts();
            FIntroGazeConfig Config = Cuts.Gaze;
            Assert.AreEqual(0f, IntroGaze.NodDegreesAt(float.NegativeInfinity, Config), "끄덕임 요청 전");
            Assert.AreEqual(0f, IntroGaze.NodDegreesAt(0f, Config));
            Assert.AreEqual(Config.NodDegrees, IntroGaze.NodDegreesAt(Config.NodSeconds * 0.5f, Config), 0.01f);
            Assert.AreEqual(0f, IntroGaze.NodDegreesAt(Config.NodSeconds * Config.NodCount, Config));
            FDialogueLine[] Lines = AssetDatabase.LoadAssetAtPath<IntroUiData>(UiPath).Dialogue.Lines;
            Assert.IsTrue(System.Array.Exists(Lines, Line => Line.bNod), "부탁 대사에 bNod가 없다");
        }

        [Test]
        public void SceneE_HasThreeCutsAndSounds()
        {
            IntroCutData Cuts = LoadCuts();
            Assert.AreEqual(3, Cuts.SceneE.Length, "C10~C12");
            foreach (FIntroCut Cut in Cuts.SceneE)
            {
                Assert.Greater(Cut.Seconds, 0f, Cut.Id);
                Assert.Greater((Cut.LookAt - Cut.Position).sqrMagnitude, 0.01f, Cut.Id);
            }

            Assert.IsNotNull(Cuts.GutSound, "AMB_Gut_Distant");
            Assert.IsNotNull(Cuts.BellSound, "무당 방울");
        }

        [Test]
        public void MindStage_InGameScene_HidesBossAndUsesOnlyColdLight()
        {
            const string ScenePath = "Assets/Scenes/LV_Game_Gyeongbokgung.unity";
            Scene Game = SceneManager.GetSceneByPath(ScenePath);
            bool bOpened = !Game.isLoaded;
            if (bOpened) Game = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                IntroMindStage Stage = null;
                foreach (GameObject Each in Game.GetRootGameObjects())
                {
                    if (Stage == null) Stage = Each.GetComponentInChildren<IntroMindStage>(true);
                }

                Assert.IsNotNull(Stage, "게임 씬에 PF_Intro_Mind가 없다");
                SerializedObject So = new SerializedObject(Stage);
                foreach (string Field in new[] { "Content", "Mood", "GutSource", "SfxSource" })
                {
                    Assert.IsNotNull(So.FindProperty(Field).objectReferenceValue, Field);
                }

                GameObject Content = (GameObject)So.FindProperty("Content").objectReferenceValue;
                Assert.IsFalse(Content.activeSelf, "평소에는 꺼져 있어야 보스 전투 조명이 그대로다");
                SerializedProperty Roots = So.FindProperty("HideRoots");
                Assert.Greater(Roots.arraySize, 0);
                for (int I = 0; I < Roots.arraySize; I++) Assert.IsNotNull(Roots.GetArrayElementAtIndex(I).objectReferenceValue, $"HideRoots[{I}]");
                foreach (Light L in Stage.GetComponentsInChildren<Light>(true)) Assert.Greater(L.color.b, L.color.r, $"{L.name}: 장면 E는 붉은 조명을 쓰지 않는다");
            }
            finally
            {
                if (bOpened) EditorSceneManager.CloseScene(Game, true);
            }
        }
    }
}
