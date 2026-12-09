using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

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
            Assert.Greater(Last.Seconds, Cuts.WhiteFadeSeconds * 0.99f, "하얀 번짐이 컷 안에서 끝난다");
            foreach (FIntroCut Cut in Cuts.SceneA) Assert.Greater((Cut.LookAt - Cut.Position).sqrMagnitude, 0.01f, Cut.Id);
            foreach (FIntroCut Cut in Cuts.SceneD) Assert.Greater((Cut.LookAt - Cut.Position).sqrMagnitude, 0.01f, Cut.Id);
            Assert.IsNotNull(Cuts.Ambience, "AMB_Chimjeon");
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
            Assert.AreEqual(0, Cuts.StagePrefab.GetComponentsInChildren<Camera>(true).Length, "세트 카메라가 화면을 가로채면 안 된다");
            Assert.AreEqual(0, Cuts.StagePrefab.GetComponentsInChildren<AudioListener>(true).Length);
            foreach (Light L in Cuts.StagePrefab.GetComponentsInChildren<Light>(true)) Assert.AreNotEqual(LightType.Directional, L.type, $"{L.name}: 레벨 해와 겹친다");
        }
    }
}
