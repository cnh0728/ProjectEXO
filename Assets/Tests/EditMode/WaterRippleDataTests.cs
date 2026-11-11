using System.Linq;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// [2026-11-10 추가] 상호작용 물결·발소리 데이터 ↔ 에셋 검증 (DEC-027): 시뮬레이션 안정 조건, 큐 항목, 프리팹 연결,
    /// 이동 블렌드 트리 클립마다 양발 Footstep 이벤트가 찍혀 있는지.
    /// </summary>
    public sealed class WaterRippleDataTests
    {
        private const string RipplePath = "Assets/Data/Environment/DA_WaterRipple.asset";
        private const string FootPath = "Assets/Data/Environment/DA_FootWater.asset";
        private const string CuesPath = "Assets/Data/Feedback/DA_PlayerFeedbackCues.asset";
        private const string PlayerControllerPath = "Assets/Animation/Player/AC_Player.controller";
        private const string BowOverridePath = "Assets/Animation/Player/AC_Player_Bow.overrideController";

        [Test]
        public void WaterRippleData_AssetExists_StableAtTargetTexelSize()
        {
            WaterRippleData Data = AssetDatabase.LoadAssetAtPath<WaterRippleData>(RipplePath);
            Assert.IsNotNull(Data, RipplePath);
            FWaterRippleConfig Cfg = Data.Settings;

            Assert.Greater(Cfg.Resolution, 0);
            Assert.Greater(Cfg.WaveSpeed, 0f);
            Assert.Greater(Cfg.StepSeconds, 0f);
            Assert.GreaterOrEqual(Cfg.MaxStepsPerFrame, 1);
            Assert.That(Cfg.Damping, Is.InRange(0.9f, 1f));
            // 목표 텍셀 0.1m (연못 102.8m / 1024) 에서 안정 조건(쿠랑 ≤ 0.5)을 지켜야 한다
            Assert.IsTrue(Cfg.TryGetStableCoefficients(0.1f, 0.1f, out float Kx, out float Kz), "WaveSpeed·StepSeconds가 0.1m 텍셀에서 불안정");
            Assert.That(Kx, Is.LessThanOrEqualTo(0.25f));
            Assert.That(Kz, Is.LessThanOrEqualTo(0.25f));

            // [2026-11-11 추가] 마른 바닥·무거운 충격 시험값
            Assert.Greater(Cfg.DryEdgeWidth, 0f);
            Assert.That(Cfg.DryGroundBrightness, Is.InRange(0f, 1f));
            Assert.Greater(Cfg.PreviewHeavyImpactDepth, 0.25f, "연못 깊이(0.2~0.25m)보다 깊게 눌러야 바닥이 보인다");
            Assert.Greater(Cfg.PreviewHeavyImpactRadius, 0f);

            // [2026-11-11 추가] 테셀레이션: 테셀레이터 상한 64 — 기본 Plane 대각선(15.3m)을 가까운 간격으로 다 쪼갤 수 있어야 한다
            Assert.That(Cfg.TessNearSpacing, Is.GreaterThan(0f).And.LessThanOrEqualTo(Cfg.TessFarSpacing));
            Assert.LessOrEqual(15.3f / Cfg.TessNearSpacing, 64f, "가까운 간격이 너무 작아 기본 Plane 칸을 다 못 쪼갠다");
            Assert.GreaterOrEqual(Cfg.TessNearDistance, 0f);
            Assert.Greater(Cfg.TessFalloffDistance, 0f);
            Assert.GreaterOrEqual(Cfg.DisplacementScale, 0f);
        }

        [Test]
        public void TryGetStableCoefficients_TooFast_ClampsAndReturnsFalse()
        {
            FWaterRippleConfig Cfg = new FWaterRippleConfig { WaveSpeed = 100f, StepSeconds = 1f / 60f };
            Assert.IsFalse(Cfg.TryGetStableCoefficients(0.1f, 0.1f, out float Kx, out float Kz));
            Assert.That(Kx, Is.EqualTo(0.25f).Within(1e-5f));
            Assert.That(Kz, Is.EqualTo(0.25f).Within(1e-5f));
        }

        [Test]
        public void FootWaterData_AssetExists_AndRangesAreSane()
        {
            FootWaterData Data = AssetDatabase.LoadAssetAtPath<FootWaterData>(FootPath);
            Assert.IsNotNull(Data, FootPath);
            FFootWaterConfig Cfg = Data.Settings;
            Assert.GreaterOrEqual(Cfg.SoleOffset, 0f);
            Assert.Greater(Cfg.MinStepInterval, 0f);
            Assert.Less(Cfg.MinStepInterval, 0.3f, "양발 공통 간격이 달리기 한 걸음(0.33s~)보다 크면 정상 발소리가 빠진다");
            Assert.Greater(Cfg.EntryMinDownSpeed, 0f);
            Assert.LessOrEqual(Cfg.EntryStrengthPerSpeed * Cfg.EntryMinDownSpeed, Cfg.EntryMaxStrength);
            Assert.Greater(Cfg.EntryRadius, 0f);
            Assert.Greater(Cfg.WadeRadius, 0f);
            Assert.Less(Cfg.BakePlantThreshold, Cfg.BakeLiftThreshold, "착지 임계 < 들림 임계여야 히스테리시스가 된다");

            // [2026-11-10 추가] 몸 접촉 탐침 (구르기)
            Assert.IsNotNull(Cfg.BodyProbes);
            Assert.That(Cfg.BodyProbes.Any(P => P.Bone == HumanBodyBones.Hips || P.Bone == HumanBodyBones.Spine || P.Bone == HumanBodyBones.Chest), "구르기 때 등·엉덩이 탐침");
            foreach (FBodyWaterProbe P in Cfg.BodyProbes)
            {
                Assert.Greater(P.Radius, 0f, P.Bone.ToString());
                Assert.GreaterOrEqual(P.StrengthScale, 0f, P.Bone.ToString());
            }

            Assert.Greater(Cfg.WakeSpacing, 0f);
            Assert.Greater(Cfg.WakeMinSpeed, 0f);
            Assert.LessOrEqual(Cfg.WakeMaxStrength, Cfg.EntryMaxStrength, "항적은 첨벙보다 약해야 한다");
            Assert.Greater(Cfg.BodyRadiusScale, 0f);

            // [2026-11-10 추가] 무거운 착지(점프): 걸음보다 세고 넓어야 하고, 점프 착지 속도(약 7.7 m/s)에서 켜져야 한다
            Assert.That(Cfg.HeavyEntryMinDownSpeed, Is.InRange(Cfg.EntryMinDownSpeed, 7f), "점프 착지 ≈ 7.7 m/s보다 낮아야 켜진다");
            Assert.Greater(Cfg.HeavyEntryMaxStrength, Cfg.EntryMaxStrength);
            Assert.Greater(Cfg.HeavyEntryRadius, Cfg.EntryRadius);
        }

        [Test]
        public void GetFootEntryImpulse_JumpLanding_StrongerAndWiderThanRunStep()
        {
            FFootWaterConfig Cfg = new FFootWaterConfig();
            Cfg.GetFootEntryImpulse(2f, out float StepStrength, out float StepRadius);
            Cfg.GetFootEntryImpulse(7.7f, out float JumpStrength, out float JumpRadius);
            Assert.That(StepRadius, Is.EqualTo(Cfg.EntryRadius));
            Assert.That(JumpRadius, Is.EqualTo(Cfg.HeavyEntryRadius));
            Assert.That(JumpStrength, Is.GreaterThan(Cfg.EntryMaxStrength), "점프는 걸음 상한을 넘어야 한다");
            Assert.That(JumpStrength, Is.GreaterThan(StepStrength * 2f));

            Cfg.HeavyEntryMinDownSpeed = 0f; // 끄면 걸음 수치(상한)로
            Cfg.GetFootEntryImpulse(7.7f, out float OffStrength, out float OffRadius);
            Assert.That(OffStrength, Is.EqualTo(Cfg.EntryMaxStrength));
            Assert.That(OffRadius, Is.EqualTo(Cfg.EntryRadius));
        }

        [Test]
        public void FeedbackCues_HaveFootAndWaterEntries()
        {
            FeedbackCueData Cues = AssetDatabase.LoadAssetAtPath<FeedbackCueData>(CuesPath);
            Assert.IsNotNull(Cues, CuesPath);
            foreach (EFeedbackCue Cue in new[] { EFeedbackCue.Footstep, EFeedbackCue.FootstepWater, EFeedbackCue.WaterSplash, EFeedbackCue.WaterWade })
            {
                Assert.IsTrue(Cues.TryGetEntry(Cue, out _), $"DA_PlayerFeedbackCues에 {Cue} 항목이 없다");
            }

            Assert.IsTrue(Cues.TryGetEntry(EFeedbackCue.WaterSplash, out FFeedbackCueEntry Splash) && Splash.bHasVfx, "WaterSplash 물보라 프리팹");
            Assert.IsTrue(Cues.TryGetEntry(EFeedbackCue.WaterWade, out FFeedbackCueEntry Wade) && Wade.bHasVfx, "WaterWade 물보라 프리팹");
        }

        [TestCase("Assets/Prefabs/PF_Player.prefab", true)]
        [TestCase("Assets/Prefabs/PF_Enemy.prefab", false)]
        public void CharacterPrefab_AnimatorHasFootWaterEmitter(string PrefabPath, bool bNeedsFeedback)
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(Prefab, PrefabPath);
            Animator Anim = Prefab.GetComponentInChildren<Animator>(true);
            Assert.IsNotNull(Anim);
            // 애니메이션 이벤트 Footstep은 Animator와 같은 오브젝트의 컴포넌트만 받는다 (없으면 매 걸음 에러)
            FootWaterEmitter Emitter = Anim.GetComponent<FootWaterEmitter>();
            Assert.IsNotNull(Emitter, $"{PrefabPath}의 {Anim.name}에 FootWaterEmitter가 없다");
            SerializedObject So = new SerializedObject(Emitter);
            Assert.IsNotNull(So.FindProperty("Data").objectReferenceValue, "Data(DA_FootWater)");
            if (bNeedsFeedback) Assert.IsNotNull(So.FindProperty("Feedback").objectReferenceValue, "Feedback(PlayerFeedbackPlayer)");
        }

        [Test]
        public void LocomotionClips_EachHasLeftAndRightFootstep()
        {
            AnimatorController Controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerControllerPath);
            Assert.IsNotNull(Controller, PlayerControllerPath);
            AnimatorState Locomotion = Controller.layers[0].stateMachine.states.Select(S => S.state).FirstOrDefault(S => S.name == "Locomotion");
            Assert.IsNotNull(Locomotion, "AC_Player Base Layer의 Locomotion 상태");
            BlendTree Tree = Locomotion.motion as BlendTree;
            Assert.IsNotNull(Tree, "Locomotion은 블렌드 트리");

            AnimatorOverrideController Bow = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(BowOverridePath);
            foreach (ChildMotion Child in Tree.children)
            {
                AnimationClip Clip = Child.motion as AnimationClip;
                if (Clip == null || Clip.name.Contains("Idle")) continue;
                AssertHasBothFeet(Clip);
                if (Bow != null && Bow[Clip] != null && Bow[Clip] != Clip) AssertHasBothFeet(Bow[Clip]);
            }
        }

        private static void AssertHasBothFeet(AnimationClip Clip)
        {
            AnimationEvent[] Events = AnimationUtility.GetAnimationEvents(Clip);
            Assert.IsTrue(Events.Any(E => E.functionName == "Footstep" && E.intParameter == 0), $"{Clip.name}: 왼발 Footstep 없음 (Tools/EXO/Bake Footstep Events)");
            Assert.IsTrue(Events.Any(E => E.functionName == "Footstep" && E.intParameter == 1), $"{Clip.name}: 오른발 Footstep 없음 (Tools/EXO/Bake Footstep Events)");
        }
    }
}
