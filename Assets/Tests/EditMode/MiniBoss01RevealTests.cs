using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss01RevealTests
    {
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss01.asset";
        private const string MoonlightPath = "Assets/VFX/Enemy/PF_FX_Temp_Moonlight.prefab";
        private const string BloodPath = "Assets/VFX/Enemy/PF_FX_MB1_JointSnapBlood.prefab";

        private static EnemyFeedbackData Feedback => AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);

        [Test]
        public void WaveRadius_GrowsFromZoneToMax_EasingOut()
        {
            Assert.AreEqual(4.3f, ScreenColorZone.ComputeWaveRadius(4.3f, 60f, 0.6f, 0f), 1e-4f);
            Assert.AreEqual(60f, ScreenColorZone.ComputeWaveRadius(4.3f, 60f, 0.6f, 0.6f), 1e-4f);
            Assert.AreEqual(60f, ScreenColorZone.ComputeWaveRadius(4.3f, 60f, 0.6f, 5f), 1e-4f, "다 퍼진 뒤에는 최대 반경에 머문다");
            float Half = ScreenColorZone.ComputeWaveRadius(4.3f, 60f, 0.6f, 0.3f);
            Assert.Greater(Half, (4.3f + 60f) * 0.5f, "처음에 빠르고 끝에서 느려진다 (터져 나가는 느낌)");
            float Previous = 0f;
            for (int I = 0; I <= 12; I++)
            {
                float Radius = ScreenColorZone.ComputeWaveRadius(4.3f, 60f, 0.6f, I * 0.05f);
                Assert.GreaterOrEqual(Radius, Previous, "반경은 줄어들지 않는다");
                Previous = Radius;
            }

            Assert.AreEqual(60f, ScreenColorZone.ComputeWaveRadius(4.3f, 60f, 0f, 0f), 1e-4f, "시간 0이면 바로 최대");
            Assert.AreEqual((4.3f + 60f) * 0.5f, ScreenColorZone.ComputeWaveRadius(4.3f, 60f, 1.4f, 0.7f, 0f), 1e-3f, "곡선 0이면 같은 속도로 퍼진다");
            Assert.AreEqual(ScreenColorZone.ComputeWaveRadius(4.3f, 60f, 0.6f, 0.3f), ScreenColorZone.ComputeWaveRadius(4.3f, 60f, 0.6f, 0.3f, 1f), 1e-4f, "곡선 1은 이전 방식과 같다");
            Assert.AreEqual(1f, ScreenColorZone.ComputeRingFade(0.6f, 0f), 1e-4f);
            Assert.AreEqual(0f, ScreenColorZone.ComputeRingFade(0.6f, 0.6f), 1e-4f, "고리·일렁임은 다 퍼지면 사라진다");
            Assert.AreEqual(0f, ScreenColorZone.ComputeRingFade(0f, 0f), 1e-4f, "쇼크웨이브를 안 쓰면 고리도 없다");
        }

        [Test]
        public void MiniBoss01Feedback_HasNoColorZone()
        {
            foreach (FEnemySustainCue Sustain in Feedback.Sustains)
            {
                Assert.IsFalse(Sustain != null && Sustain.Prefab != null && Sustain.Prefab.GetComponentInChildren<ScreenColorZone>(true) != null,
                    "미니보스 1에는 흑백 연출을 쓰지 않는다 (개발자 결정 DEC-127).");
            }

            Assert.IsNull(AssetDatabase.LoadAssetAtPath<GameObject>(MoonlightPath).GetComponentInChildren<ScreenColorZone>(true), "달빛 프리팹에도 흑백 효과가 붙으면 안 된다.");
        }

        [Test]
        public void ColorZonePassPulse_PeaksWhenRingPassesCamera()
        {
            Assert.AreEqual(1f, ScreenColorZone.ComputePassPulse(0f, 0.15f), 1e-4f, "고리가 카메라를 지나는 순간 일렁임이 가장 크다");
            Assert.AreEqual(0f, ScreenColorZone.ComputePassPulse(0.15f, 0.15f), 1e-4f);
            Assert.AreEqual(0f, ScreenColorZone.ComputePassPulse(-1f, 0.15f), 1e-4f, "아직 지나가지 않았으면 일렁임 없음");
        }

        [Test]
        public void MiniBoss01AtmosphereLights_StayAboveHead()
        {
            FEnemyCombatConfig Config = AssetDatabase.LoadAssetAtPath<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_MiniBoss01.asset").Config;
            GameObject Atmosphere = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VFX/Enemy/PF_FX_Temp_MoonAtmosphere.prefab");
            foreach (Light Light in Atmosphere.GetComponentsInChildren<Light>(true))
            {
                if (Light.type == LightType.Directional) continue;
                Assert.GreaterOrEqual(Light.transform.localPosition.y, Config.BodyHeight, Light.name + ": 보스 옆 조명이 머리보다 낮으면 팔이 조명에 닿을 만큼 가까워져 하얗게 빛난다 — BodyHeight를 바꿨으면 조명 위치도 키 비율로 옮긴다.");
            }
        }

        [Test]
        public void MiniBoss01JointSnapBlood_AllMaterialsExemptFromGrayscale()
        {
            GameObject Blood = AssetDatabase.LoadAssetAtPath<GameObject>(BloodPath);
            int Total = 0;
            foreach (ParticleSystemRenderer Renderer in Blood.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                foreach (Material Material in Renderer.sharedMaterials)
                {
                    if (Material == null) continue;
                    Total++;
                    Assert.GreaterOrEqual(Material.FindPass("ColorZoneExempt"), 0, Material.name + ": 흑백 예외 패스가 없다 — 흑백 구역에서 피가 회색이 된다.");
                    StringAssert.StartsWith("M_FX_MB1_", Material.name, "아트 원본 머티리얼을 바꾸지 않고 보스용 사본을 쓴다.");
                }
            }

            Assert.Greater(Total, 0);
            foreach (ParticleSystemRenderer Renderer in AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/VFX/Blood/FX_Blood_SlashMed_01.prefab").GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                foreach (Material Material in Renderer.sharedMaterials)
                {
                    if (Material != null) Assert.Less(Material.FindPass("ColorZoneExempt"), 0, Material.name + ": 아트 원본 피는 그대로여야 한다.");
                }
            }
        }

        [Test]
        public void MiniBoss01FaceKeyLight_OnlyDuringIntro_NoShadows_FollowsHead()
        {
            FEnemySustainCue FaceLight = null;
            foreach (FEnemySustainCue Sustain in Feedback.Sustains)
            {
                if (Sustain != null && Sustain.Sustain == EEnemySustain.Intro && Sustain.Prefab != null && Sustain.Prefab.GetComponentInChildren<Light>(true) != null) FaceLight = Sustain;
            }

            Assert.IsNotNull(FaceLight, "컷씬 동안 켜지는 얼굴 조명 줄이 없다.");
            Assert.IsTrue(FaceLight.Anchor.bUseBone && FaceLight.Anchor.Bone == HumanBodyBones.Head && FaceLight.Anchor.bFollow, "얼굴 조명은 머리 뼈에 붙어 따라가야 한다.");
            Assert.Greater(FaceLight.Anchor.Offset.z, 0f, "얼굴 앞에 있어야 한다.");
            foreach (Light Light in FaceLight.Prefab.GetComponentsInChildren<Light>(true))
            {
                Assert.AreEqual(LightShadows.None, Light.shadows, "그림자를 만들지 않는다 (비용).");
                Assert.LessOrEqual(Light.range, 3f, "얼굴만 비추는 작은 조명이어야 한다.");
                Assert.Less(Vector3.Dot(Light.transform.forward, FaceLight.Prefab.transform.forward), -0.5f, "조명이 얼굴(뒤쪽)을 향해야 한다.");
                uint LightLayers = (uint)Light.renderingLayerMask;
                Assert.AreEqual(0u, LightLayers & 1u, "얼굴 조명은 기본 레이어(다른 모든 물체)를 비추지 않는다.");
                Assert.AreNotEqual(0u, LightLayers, "얼굴 조명 레이어가 비었다.");

                Animator BossBody = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PF_Enemy_MiniBoss01.prefab").GetComponent<EnemyAnimatorDriver>().Animator;
                string HeadBoneName = null;
                foreach (HumanBone Bone in BossBody.avatar.humanDescription.human) if (Bone.humanName == "Head") HeadBoneName = Bone.boneName;
                int Faces = 0;
                foreach (SkinnedMeshRenderer Renderer in BossBody.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (!System.Array.Exists(Renderer.bones, B => B != null && B.name == HeadBoneName)) continue;
                    Faces++;
                    Assert.AreNotEqual(0u, Renderer.renderingLayerMask & LightLayers, Renderer.name + ": 얼굴이 있는 머리 메시는 얼굴 조명을 받아야 한다.");
                }

                Assert.Greater(Faces, 0, "보스 모델에 머리 메시가 없다.");
            }

            FEnemyCueEntry Scream = null;
            foreach (FEnemyOneShotCue OneShot in Feedback.OneShots)
            {
                if (OneShot != null && OneShot.Entry != null && OneShot.Entry.bHasSound && OneShot.Cue == EEnemyCue.FightStart) Scream = OneShot.Entry;
                if (OneShot != null && OneShot.Entry != null && OneShot.Cue == EEnemyCue.IntroUnmask) Assert.IsFalse(OneShot.Entry.bHasSound, "비명은 컷씬 중(가면 벗기)이 아니라 전투 시작 순간에 난다.");
            }

            Assert.IsNotNull(Scream, "전투 시작 순간 비명 줄이 없다.");
            Assert.IsTrue(Scream.Anchor.bUseBone && Scream.Anchor.Bone == HumanBodyBones.Head, "비명은 머리에서 난다.");
            Assert.IsTrue(Scream.bHasSound, "비명 음원이 비었다.");
            foreach (AudioClip Clip in Scream.Clips)
            {
                Assert.IsNotNull(Clip, "비명 클립 칸이 비었다.");
                Assert.Greater(Clip.length, 0.5f, Clip.name + ": 비명이 너무 짧다.");
            }
        }
    }
}
