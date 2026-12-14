using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace ProjectEXO.Tests.EditMode
{
    // 엔딩 기획안 컷·대사·그림·무대 데이터가 서로 맞는지 (DEC-205).
    public sealed class EndingCutDataTests
    {
        private static EndingCutData Load()
        {
            EndingCutData Cuts = AssetDatabase.LoadAssetAtPath<EndingCutData>("Assets/Data/UI/DA_EndingCuts.asset");
            Assert.IsNotNull(Cuts, "DA_EndingCuts");
            Assert.IsNotNull(Cuts.Dialogue, "DA_EndingDialogue");
            return Cuts;
        }

        [Test]
        public void Lines_WalkThroughImagesInOrder_AndHaveNoSpeaker()
        {
            EndingCutData Cuts = Load();
            FDialogueLine[] Lines = Cuts.Dialogue.Lines;
            int Previous = -1;
            HashSet<int> Seen = new HashSet<int>();
            for (int I = 0; I < Lines.Length; I++)
            {
                int Image = Cuts.ImageForLine(I);
                Assert.GreaterOrEqual(Image, 0, $"대사 {I + 1}의 컷 '{Lines[I].Cut}'이 그림에 없다");
                Assert.IsTrue(Image == Previous || Image == Previous + 1, $"대사 {I + 1}에서 그림 순서가 어긋난다");
                Assert.IsTrue(string.IsNullOrEmpty(Lines[I].Speaker), "엔딩은 나레이션만 쓴다");
                Previous = Image;
                Seen.Add(Image);
            }

            Assert.AreEqual(Cuts.Images.Length, Seen.Count, "대사가 없는 그림은 화면에 나오지 않는다");
            Assert.AreEqual(-1, Cuts.ImageForLine(Lines.Length), "마지막 대사를 넘기면 끝난다");
            Assert.Less(Lines.Length, byte.MaxValue, "대사 번호는 byte로 동기화한다");
        }

        [Test]
        public void LastLineOfImage_IsTheLineBeforeTheImageChanges()
        {
            EndingCutData Cuts = Load();
            int Count = 0;
            for (int I = 0; I < Cuts.Dialogue.Lines.Length; I++)
            {
                if (Cuts.IsLastLineOfImage(I)) Count++;
            }

            Assert.AreEqual(Cuts.Images.Length, Count);
            Assert.IsTrue(Cuts.IsLastLineOfImage(Cuts.Dialogue.Lines.Length - 1));
            Assert.IsFalse(Cuts.IsLastLineOfImage(Cuts.Dialogue.Lines.Length));
        }

        [Test]
        public void Images_AndSounds_AreConnected()
        {
            EndingCutData Cuts = Load();
            foreach (FEndingImage Each in Cuts.Images)
            {
                Assert.IsNotNull(Each.Image, Each.Id);
                Assert.AreEqual(16f / 9f, Each.Image.rect.width / Each.Image.rect.height, 0.02f, $"{Each.Id} 화면비");
                Assert.GreaterOrEqual(Each.EndScale, 1f, Each.Id);
            }

            Assert.IsNotNull(Cuts.TextShade, "밝은 그림 위에서 나레이션이 읽히려면 필요하다");
            Assert.IsNotNull(Cuts.Music, "BGM_Ending");
            Assert.IsNotNull(Cuts.ReturnSound, "SFX_Ending_Return");
            Assert.IsNotNull(Cuts.HallAmbience, "AMB_Ending_Hall");
        }

        [Test]
        public void Credits_OnePerCut_AndDrawInDeogonFont()
        {
            EndingCutData Cuts = Load();
            List<string> Ids = new List<string>();
            foreach (FEndingStageCut Cut in Cuts.SceneA) Ids.Add(Cut.Camera.Id);
            foreach (FEndingImage Each in Cuts.Images) Ids.Add(Each.Id);
            List<string> CreditIds = new List<string>();
            foreach (FEndingCredit Credit in Cuts.Credits) CreditIds.Add(Credit.Cut);
            CollectionAssert.AreEqual(Ids, CreditIds, "컷마다 크레딧 하나, 순서대로");

            const string FontPath = "Assets/Art/UI/Fonts/KR_Deogon SDF.asset";
            StringAssert.Contains($"CreditFont: {{fileID: 11400000, guid: {AssetDatabase.AssetPathToGUID(FontPath)}", System.IO.File.ReadAllText("Assets/Scenes/LV_MainMenu.unity"), "GameFlowView.CreditFont");
            Font Source = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(FontPath)).FindProperty("m_SourceFontFile").objectReferenceValue as Font;
            Assert.AreEqual(FontEngineError.Success, FontEngine.LoadFontFace(Source, 48));
            foreach (FEndingCredit Credit in Cuts.Credits)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(Credit.Name), Credit.Cut);
                foreach (char Character in Credit.Role + Credit.Name)
                {
                    if (char.IsWhiteSpace(Character)) continue;
                    Assert.IsTrue(FontEngine.TryGetGlyphIndex(Character, out uint Glyph) && Glyph != 0, $"{Credit.Cut}: 덕온공주체에 '{Character}' 글자가 없다");
                }
            }

            Assert.IsNotNull(Cuts.CreditStyle.Ink, "먹 바탕이 없으면 밝은 그림 위에서 글자가 묻힌다");
        }

        [Test]
        public void SceneA_FitsTheWhiteFade_AndBrothersDoNotOverlap()
        {
            EndingCutData Cuts = Load();
            Assert.AreEqual(5, Cuts.SceneA.Length, "C01~C05");
            foreach (FEndingStageCut Cut in Cuts.SceneA)
            {
                Assert.Greater(Cut.Camera.Seconds, 0f, Cut.Camera.Id);
                Assert.Greater((Cut.Camera.LookAt - Cut.Camera.Position).sqrMagnitude, 0.01f, Cut.Camera.Id);
                Assert.Less(Cut.ElderFrom.x, Cut.YoungerFrom.x, $"{Cut.Camera.Id}: 형이 화면 왼쪽");
                Assert.Less(Cut.ElderTo.x, Cut.YoungerTo.x, $"{Cut.Camera.Id}: 형이 화면 왼쪽");
            }

            Assert.GreaterOrEqual(Cuts.SceneA[4].Camera.Seconds, Cuts.WhiteInSeconds, "하얀 전환이 C05 안에서 끝난다");
        }

        [Test]
        public void Walk_IsUneven_ButNeverStopsOrRunsAway()
        {
            EndingCutData Cuts = Load();
            FEndingWalk Walk = Cuts.Walk;
            Assert.AreEqual(2, Walk.FootContacts.Length, "한 바퀴에 두 걸음");
            Assert.IsNotEmpty(Walk.Footsteps);
            foreach (AudioClip Clip in Walk.Footsteps) Assert.IsNotNull(Clip);
            foreach (FEndingStageCut Cut in Cuts.SceneA)
            {
                if (Cut.Pose != EEndingPose.Walk) continue;
                float Distance = (Cut.ElderTo - Cut.ElderFrom).magnitude;
                float Seconds = Cut.Camera.Seconds;
                float Even = Distance / Seconds;
                const float Frame = 0.05f;
                float Apart = 0f;
                for (float T = Frame; T <= Seconds; T += Frame)
                {
                    foreach (float Seed in new[] { Walk.ElderSeed, Walk.YoungerSeed })
                    {
                        float Speed = (Walk.GetTravel(Distance, Seconds, T, Seed) - Walk.GetTravel(Distance, Seconds, T - Frame, Seed)) / Frame;
                        Assert.That(Speed / Even, Is.InRange(0.75f, 1.25f), $"{T:F2}초 걷는 빠르기");
                    }

                    float Elder = Walk.GetCycle(Walk.GetTravel(Distance, Seconds, T, Walk.ElderSeed), Walk.ElderPhase);
                    float Younger = Walk.GetCycle(Walk.GetTravel(Distance, Seconds, T, Walk.YoungerSeed), Walk.YoungerPhase);
                    Apart = Mathf.Max(Apart, Mathf.Abs(Walk.GetTravel(Distance, Seconds, T, Walk.ElderSeed) - Walk.GetTravel(Distance, Seconds, T, Walk.YoungerSeed)));
                    float HalfStep = Mathf.Repeat(Elder - Younger, 0.5f);
                    Assert.That(HalfStep, Is.InRange(0.04f, 0.46f), $"{T:F2}초: 두 사람의 발이 동시에 닿는다");
                }

                Assert.Greater(Apart, 0.05f, "두 사람의 앞뒤 간격이 변해야 한다");
            }
        }

        [Test]
        public void WalkContacts_CountEachFootOnce()
        {
            FEndingWalk Walk = new FEndingWalk { StrideMeters = 1f, FootContacts = new[] { 0.28f, 0.78f } };
            Assert.AreEqual(0, Walk.CountContacts(0f, 0.2f));
            Assert.AreEqual(1, Walk.CountContacts(0.2f, 0.3f));
            Assert.AreEqual(2, Walk.CountContacts(0.9f, 1.9f));
            Assert.AreEqual(0, Walk.CountContacts(0.5f, 0.4f), "거꾸로 가면 소리가 없다");
        }

        [Test]
        public void Stage_IsFullyWired()
        {
            GameObject Prefab = Load().StagePrefab;
            Assert.IsNotNull(Prefab, "PF_Ending_Stage");
            SerializedObject So = new SerializedObject(Prefab.GetComponent<EndingStage>());
            foreach (string Name in new[] { "Elder", "Younger", "TouchLight", "MoodVolume", "MusicSource", "AmbienceSource", "SfxSource" })
                Assert.IsNotNull(So.FindProperty(Name).objectReferenceValue, Name);
            foreach (string Name in new[] { "ElderClothes", "YoungerClothes", "BrightenLights" })
            {
                SerializedProperty List = So.FindProperty(Name);
                Assert.Greater(List.arraySize, 0, Name);
                for (int I = 0; I < List.arraySize; I++) Assert.IsNotNull(List.GetArrayElementAtIndex(I).objectReferenceValue, Name);
            }

            foreach (Animator Body in Prefab.GetComponentsInChildren<Animator>(true))
            {
                Assert.IsNotNull(Body.runtimeAnimatorController, Body.name);
                Assert.AreEqual(3, Body.runtimeAnimatorController.animationClips.Length, "서기·걷기·손 뻗기");
                foreach (AnimationClip Clip in Body.runtimeAnimatorController.animationClips) Assert.IsNotNull(Clip);
            }

            Assert.AreEqual(0, Prefab.GetComponentsInChildren<Camera>(true).Length);
        }

        [Test]
        public void MainMenu_UsesEndingData()
        {
            string Guid = AssetDatabase.AssetPathToGUID("Assets/Data/UI/DA_EndingCuts.asset");
            StringAssert.Contains(Guid, System.IO.File.ReadAllText("Assets/Scenes/LV_MainMenu.unity"), "GameFlowView.EndingCuts가 비면 예전 엔딩 패널이 나온다");
        }
    }
}
