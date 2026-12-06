using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class CharacterReadLightTests
    {
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss01.asset";
        private const string PrefabPath = "Assets/VFX/Enemy/PF_FX_Temp_CharacterReadLights.prefab";

        [Test]
        public void ComputeLightPosition_CameraBehind_PlacesLightBetweenTargetAndCameraAtHeight()
        {
            Vector3 At = CharacterReadLights.ComputeLightPosition(new Vector3(0f, 2f, 0f), 1.3f, new Vector3(0f, 6f, -5f), 1f);
            Assert.AreEqual(0f, At.x, 0.0001f);
            Assert.AreEqual(3.3f, At.y, 0.0001f, "높이는 대상 발밑 기준, 카메라 높이와 무관");
            Assert.AreEqual(-1f, At.z, 0.0001f, "카메라 쪽 수평 1m");
        }

        [Test]
        public void ComputeLightPosition_CameraDirectlyAbove_StaysOverTarget()
        {
            Vector3 At = CharacterReadLights.ComputeLightPosition(Vector3.zero, 1f, new Vector3(0f, 10f, 0f), 1f);
            Assert.AreEqual(new Vector3(0f, 1f, 0f), At);
        }

        [Test]
        public void CharacterReadLightData_MiniBoss01_LightsOnlyCharacterLayer()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(Prefab, PrefabPath);
            CharacterReadLights Lights = Prefab.GetComponent<CharacterReadLights>();
            Assert.IsNotNull(Lights);
            Assert.IsNotNull(Lights.LightData, "데이터 참조");
            FCharacterReadLightConfig Cfg = Lights.LightData.Config;
            Assert.GreaterOrEqual(Cfg.PlayerRenderingLayer, 1, "0(Default)은 배경까지 비춘다");
            Assert.GreaterOrEqual(Cfg.BossRenderingLayer, 1, "0(Default)은 배경까지 비춘다");
            Assert.IsFalse(string.IsNullOrEmpty(RenderingLayerMask.RenderingLayerToName(Cfg.PlayerRenderingLayer)), "레이어 이름이 프로젝트 설정에 있어야 한다");
            Assert.IsFalse(string.IsNullOrEmpty(RenderingLayerMask.RenderingLayerToName(Cfg.BossRenderingLayer)), "레이어 이름이 프로젝트 설정에 있어야 한다");
            Assert.Greater(Cfg.PlayerRange, 0f);
            Assert.Greater(Cfg.BossRange, 0f);
            Assert.Greater(Cfg.PlayerIntensity, 0f);
            Assert.Greater(Cfg.BossIntensity, 0f);
            Assert.AreEqual(0, Prefab.GetComponentsInChildren<Light>(true).Length, "조명은 실행 중에 대상 수만큼 만든다");
            Assert.AreEqual(0, Prefab.GetComponentsInChildren<Collider>(true).Length, "연출 프리팹에는 충돌체를 두지 않는다");
        }

        [Test]
        public void SetLightLayer_SetsUrpLightLayerSoBackgroundStaysUnlit()
        {
            GameObject Go = new GameObject("ReadLightTest");
            try
            {
                Light Lamp = Go.AddComponent<Light>();
                CharacterReadLights.SetLightLayer(Lamp, 1u << 2);
                Assert.AreEqual(4u, (uint)UnityEngine.Rendering.Universal.LightExtensions.GetUniversalAdditionalLightData(Lamp).renderingLayers.value, "URP가 실제로 읽는 값");
                Assert.AreEqual(4, Lamp.renderingLayerMask);
            }
            finally
            {
                Object.DestroyImmediate(Go);
            }
        }

        [Test]
        public void CharacterReadLightData_MiniBoss01_BossAndPlayerLightsSeparateAndReachFeet()
        {
            FCharacterReadLightConfig Cfg = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<CharacterReadLights>().LightData.Config;
            // 보스 조명을 카메라 쪽으로 멀리 두면 플레이어 바로 옆에 오므로 같은 레이어면 플레이어가 하얗게 뜬다
            Assert.AreNotEqual(Cfg.PlayerRenderingLayer, Cfg.BossRenderingLayer);
            float BossToFeet = Mathf.Sqrt(Cfg.BossHeight * Cfg.BossHeight + Cfg.BossTowardCamera * Cfg.BossTowardCamera);
            float PlayerToFeet = Mathf.Sqrt(Cfg.PlayerHeight * Cfg.PlayerHeight + Cfg.PlayerTowardCamera * Cfg.PlayerTowardCamera);
            Assert.Less(BossToFeet, Cfg.BossRange * 0.8f, "보스 발까지 빛이 닿아야 한다(상체만 비추지 않게)");
            Assert.Less(PlayerToFeet, Cfg.PlayerRange * 0.8f, "플레이어 발까지 빛이 닿아야 한다");
        }

        [Test]
        public void MiniBoss01Feedback_CharacterReadLights_FollowBossOnlyDuringFight()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(Feedback, FeedbackPath);

            int Lines = 0;
            foreach (FEnemySustainCue Line in Feedback.Sustains)
            {
                if (Line.Prefab != Prefab) continue;
                Lines++;
                Assert.IsTrue(Line.Anchor.bFollow, "보스 아래에 붙어야 보스를 찾는다");
                Assert.IsTrue(EnemyCueRules.IsSustainActive(Line.Sustain, EEnemyState.Normal, false));
                Assert.IsTrue(EnemyCueRules.IsSustainActive(Line.Sustain, EEnemyState.PhaseChange, false));
                Assert.IsFalse(EnemyCueRules.IsSustainActive(Line.Sustain, EEnemyState.PreFight, false), "전투 전에는 켜지 않는다");
                Assert.IsFalse(EnemyCueRules.IsSustainActive(Line.Sustain, EEnemyState.Intro, false), "컷씬 조명을 덮지 않는다");
            }

            Assert.AreEqual(1, Lines);
        }

        [Test]
        public void MiniBoss01Feedback_PhaseCut_UsesIntroFaceKeyLight()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            Assert.IsNotNull(Feedback, FeedbackPath);

            FEnemySustainCue Intro = null;
            FEnemySustainCue Phase = null;
            foreach (FEnemySustainCue Line in Feedback.Sustains)
            {
                if (Line.Prefab == null || Line.Prefab.GetComponentInChildren<Light>(true) == null || !Line.Anchor.bUseBone) continue;
                if (Line.Sustain == EEnemySustain.Intro) Intro = Line;
                if (Line.Sustain == EEnemySustain.PhaseChange) Phase = Line;
            }

            Assert.IsNotNull(Intro, "진입 컷씬 얼굴 조명 줄");
            Assert.IsNotNull(Phase, "페이즈 전환 컷에도 얼굴 조명 줄이 있어야 한다");
            Assert.AreSame(Intro.Prefab, Phase.Prefab, "진입 컷씬과 같은 조명");
            Assert.AreEqual(Intro.Anchor.Bone, Phase.Anchor.Bone);
            Assert.AreEqual(Intro.Anchor.Offset, Phase.Anchor.Offset);
            Assert.IsTrue(Phase.Anchor.bFollow, "보스 얼굴을 따라가야 한다");
            Assert.IsFalse(EnemyCueRules.IsSustainActive(Phase.Sustain, EEnemyState.Normal, false), "전투 중에는 꺼진다");
        }

        [Test]
        public void MiniBoss01PhaseCut_BossFaceShots_TrackHeadThroughCrouchAndRise()
        {
            FBossPhaseCutConfig Cfg = AssetDatabase.LoadAssetAtPath<BossPhaseCutData>("Assets/Data/Combat/DA_BossPhaseCut_MB1.asset").Config;
            foreach (int Index in new[] { 0, 1, 7 })
            {
                FBossPhaseCutShot Shot = Cfg.Shots[Index];
                Assert.AreEqual(EBossCutFocus.Boss, Shot.Focus, Shot.Note);
                Assert.AreEqual(HumanBodyBones.Head, Shot.Bone, Shot.Note);
                // Play에서 분노·착지 뒤 숙임으로 머리가 1.3m 내려가 고정 조준이면 얼굴이 화면 밖으로 나갔다
                Assert.IsTrue(Shot.bTrackFocus, Shot.Note);
            }
        }

        [Test]
        public void MiniBoss01Feedback_PhaseTwoMood_MatchesPreFightWithoutDimmingLights()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            Assert.IsNotNull(Feedback, FeedbackPath);

            StageMoodOverride Intro = null;
            StageMoodOverride Phase = null;
            FEnemySustainCue PhaseLine = null;
            int PhaseMoodLines = 0;
            foreach (FEnemySustainCue Line in Feedback.Sustains)
            {
                if (Line.Prefab == null || !Line.Prefab.TryGetComponent(out StageMoodOverride Mood)) continue;
                if (Line.Sustain == EEnemySustain.PreFight) Intro = Mood;
                if (Line.Sustain == EEnemySustain.PhaseChange || Line.Sustain == EEnemySustain.PhaseTwoLook)
                {
                    PhaseMoodLines++;
                    Phase = Mood;
                    PhaseLine = Line;
                }
            }

            Assert.IsNotNull(Intro, "전투 전 무대 분위기 줄");
            Assert.AreEqual(1, PhaseMoodLines, "전환·페이즈 2 분위기는 한 줄 — 둘이 겹치면 앰비언트 원래 값이 꼬인다");
            Assert.AreEqual(EEnemySustain.PhaseTwoLook, PhaseLine.Sustain);
            Assert.AreNotSame(Intro, Phase);
            Assert.AreSame(Intro.PostVolume.sharedProfile, Phase.PostVolume.sharedProfile, "전투 전과 같은 톤");
            Assert.AreEqual(0f, Phase.PostVolume.weight);

            StageMoodData Pre = Intro.MoodData;
            StageMoodData Data = Phase.MoodData;
            Assert.AreEqual(1f, Data.LightIntensityScale, "보스·캐릭터에 붙은 조명까지 줄이지 않는다(정자 조명은 이미 꺼짐)");
            Assert.AreEqual(Pre.AmbientScale, Data.AmbientScale);
            Assert.AreEqual(Pre.AmbientTint, Data.AmbientTint);
            Assert.AreEqual(Pre.bOverrideFog, Data.bOverrideFog);
            Assert.AreEqual(Pre.FogStartDistance, Data.FogStartDistance);
            Assert.AreEqual(Pre.FogEndDistance, Data.FogEndDistance);
            Assert.AreEqual(Pre.FogColor, Data.FogColor);
            Assert.AreEqual(Pre.FadeStartDistance, Data.FadeStartDistance, "연못에서 전투 전과 같은 세기");
            Assert.AreEqual(Pre.FadeFullDistance, Data.FadeFullDistance);
            Assert.IsTrue(Data.bUseHoldArea, "연못에서 카메라 방향에 따라 톤이 출렁이지 않게");
            Assert.AreEqual(Pre.bUseHoldArea, Data.bUseHoldArea);
            Assert.AreEqual(Pre.HoldAreaOffset, Data.HoldAreaOffset, "전투 전과 같은 연못 영역");
            Assert.AreEqual(Pre.HoldAreaSize, Data.HoldAreaSize);
            Assert.AreEqual(Pre.HoldAreaStrength, Data.HoldAreaStrength, "연못 같은 지점은 전투 전과 같은 세기");
            Assert.AreEqual(Pre.HoldAreaEdge, Data.HoldAreaEdge);
            Assert.AreEqual(0f, Data.FadeOutSeconds, "재도전 때 전투 전 분위기가 켜지기 전에 즉시 되돌려야 한다");

            Assert.IsTrue(PhaseLine.Anchor.bAtHome, "전투 전과 같은 자리(보스 처음 자리)");
            Assert.IsTrue(EnemyCueRules.IsSustainActive(PhaseLine.Sustain, EEnemyState.PhaseChange, false));
            Assert.IsTrue(EnemyCueRules.IsSustainActive(PhaseLine.Sustain, EEnemyState.Normal, true), "페이즈 2 전투");
            Assert.IsFalse(EnemyCueRules.IsSustainActive(PhaseLine.Sustain, EEnemyState.Normal, false), "페이즈 1 전투");
            Assert.IsFalse(EnemyCueRules.IsSustainActive(PhaseLine.Sustain, EEnemyState.PreFight, true), "전투 전 분위기와 겹치지 않는다");
        }

        [Test]
        public void MiniBoss01Feedback_PondAtmosphere_ReturnsInPhaseTwoAtSamePlace()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            string[] Names = { "PF_FX_Temp_Moonlight", "PF_FX_Temp_MoonAtmosphere", "PF_FX_Temp_StageFog", "PF_FX_Temp_MoonMist", "PF_FX_Temp_PondMist" };
            foreach (string Name in Names)
            {
                FEnemySustainCue Pre = null;
                FEnemySustainCue Two = null;
                foreach (FEnemySustainCue Line in Feedback.Sustains)
                {
                    if (Line.Prefab == null || Line.Prefab.name != Name) continue;
                    if (Line.Sustain == EEnemySustain.PreFight) Pre = Line;
                    if (Line.Sustain == EEnemySustain.PhaseTwoLook) Two = Line;
                }

                Assert.IsNotNull(Pre, Name + " 전투 전 줄");
                Assert.IsNotNull(Two, Name + " 페이즈 2 줄");
                Assert.IsFalse(Pre.Anchor.bFollow, Name);
                Assert.IsTrue(Two.Anchor.bAtHome, Name + ": 전투 전과 같은 자리에 놓여야 한다");
                Assert.AreEqual(Pre.Anchor.Offset, Two.Anchor.Offset, Name);
            }
        }

        [Test]
        public void ResolveAtHome_AppliesHomeRotationAndScaleToOffset()
        {
            Vector3 At = EnemyCueAnchorMath.ResolveAtHome(new Vector3(10f, 2f, 0f), Quaternion.Euler(0f, 90f, 0f), Vector3.one * 2f, new Vector3(0f, 1f, -32f));
            Assert.AreEqual(-54f, At.x, 0.001f, "뒤쪽 32m가 90도 돌아 -x로, 크기 2배");
            Assert.AreEqual(4f, At.y, 0.001f);
            Assert.AreEqual(0f, At.z, 0.001f);
        }
    }
}
