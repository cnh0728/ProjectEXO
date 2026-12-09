using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    // 최종보스 1 → 2페이즈 각성 연출: 상태 값으로만 켜지므로 컷·클립·지연 시점이 전환 시간과 어긋나면 잘리거나 빈 화면이 남는다 (DEC-184)
    public sealed class FinalBossPhaseAwakenTests
    {
        private const string DataPath = "Assets/Data/Combat/DA_Enemy_FinalBoss.asset";
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_FinalBoss.asset";
        private const string ControllerPath = "Assets/Animation/Enemy/AC_Enemy_FinalBoss.controller";
        private const string ClipPath = "Assets/Art/Animation/FinalBoss/A_FinalBoss_PhaseAwaken.anim";

        private static FBossPhaseConfig Phase => AssetDatabase.LoadAssetAtPath<EnemyCombatData>(DataPath).Config.Boss.Phases[0];

        private static BossPhaseCutSustain FindCut()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            BossPhaseCutSustain Cut = null;
            foreach (FEnemySustainCue Each in Feedback.Sustains)
            {
                if (Each.Sustain != EEnemySustain.PhaseChange || Each.Prefab == null || Each.Prefab.GetComponent<BossPhaseCutSustain>() == null) continue;
                Assert.IsTrue(Each.Anchor.bFollow && !Each.Anchor.bUseBone, "적 아래에 붙어야 몸을 찾는다");
                Assert.IsNull(Cut, "컷은 하나");
                Cut = Each.Prefab.GetComponent<BossPhaseCutSustain>();
            }

            Assert.IsNotNull(Cut, "페이즈 전환 컷 유지 연출");
            return Cut;
        }

        private static float LatestStart(GameObject Group)
        {
            float Latest = 0f;
            foreach (ParticleSystem Ps in Group.GetComponentsInChildren<ParticleSystem>(true)) Latest = Mathf.Max(Latest, Ps.main.startDelay.constantMax);
            foreach (DelayedAudioOnEnable Audio in Group.GetComponentsInChildren<DelayedAudioOnEnable>(true)) Latest = Mathf.Max(Latest, Audio.DelaySeconds);
            return Latest;
        }

        [Test]
        public void PhaseCut_MatchesTransitionLength_ShotsInOrder()
        {
            FBossPhaseCutConfig Cfg = FindCut().CutData.Config;
            Assert.AreEqual(Phase.TransitionDuration, Cfg.TotalSeconds, 0.001f);
            float Previous = -1f;
            foreach (FBossPhaseCutShot Shot in Cfg.Shots)
            {
                Assert.Greater(Shot.StartSeconds, Previous, "컷은 시작 시각 순서로");
                Assert.Less(Shot.StartSeconds, Cfg.TotalSeconds);
                Previous = Shot.StartSeconds;
            }

            Assert.IsTrue(Cfg.Shots[Cfg.Shots.Length - 1].bReturnToPlayer, "마지막 컷은 플레이어 시점 복귀");
        }

        [Test]
        public void PhaseCut_FirstTimeOnly_RetryBurstFitsShortTransition()
        {
            BossPhaseCutSustain Cut = FindCut();
            FBossPhaseConfig P = Phase;
            Assert.IsTrue(Cut.bCutsFirstTimeOnly, "재도전은 카메라 컷 없이");
            Assert.That(P.RetryTransitionDuration, Is.GreaterThan(0f).And.LessThan(P.TransitionDuration), "재도전 전환은 짧게");
            Assert.IsNotNull(Cut.FirstTimeOnlyGroup);
            Assert.IsNotNull(Cut.RetryOnlyGroup);
            Assert.IsTrue(Cut.FirstTimeOnlyGroup.activeSelf, "프리팹 기본 = 처음 전환 묶음");
            Assert.IsFalse(Cut.RetryOnlyGroup.activeSelf);
            Assert.Less(LatestStart(Cut.FirstTimeOnlyGroup), P.TransitionDuration, "처음 전환 이펙트·소리는 전환 안에서 시작");
            Assert.Less(LatestStart(Cut.RetryOnlyGroup), P.RetryTransitionDuration, "재도전 폭발은 짧은 전환 안에서 시작");
        }

        [Test]
        public void Animator_PlaysAwakenClipWhilePhaseChanging()
        {
            var Controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            var Clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
            Assert.IsNotNull(Clip, ClipPath);
            Assert.LessOrEqual(Clip.length, Phase.TransitionDuration + 0.01f, "클립은 전환 시간 안에서 끝난다");

            bool bHasParameter = false;
            foreach (AnimatorControllerParameter P in Controller.parameters) bHasParameter |= P.name == EnemyAnimatorDriver.PhaseChangeParameter && P.type == AnimatorControllerParameterType.Bool;
            Assert.IsTrue(bHasParameter, EnemyAnimatorDriver.PhaseChangeParameter);

            AnimatorStateMachine Machine = Controller.layers[0].stateMachine;
            bool bEnters = false;
            foreach (AnimatorStateTransition T in Machine.anyStateTransitions)
            {
                if (T.destinationState == null || T.destinationState.motion != Clip) continue;
                foreach (AnimatorCondition C in T.conditions) bEnters |= C.parameter == EnemyAnimatorDriver.PhaseChangeParameter && C.mode == AnimatorConditionMode.If;
                bool bLeaves = false;
                foreach (AnimatorStateTransition Out in T.destinationState.transitions)
                {
                    foreach (AnimatorCondition C in Out.conditions) bLeaves |= C.parameter == EnemyAnimatorDriver.PhaseChangeParameter && C.mode == AnimatorConditionMode.IfNot;
                }

                Assert.IsTrue(bLeaves, "전환이 끝나면 각성 상태를 빠져나간다");
            }

            Assert.IsTrue(bEnters, "전환 시작에 각성 클립으로");
        }

        [Test]
        public void PhaseTwoLook_EmbersAndEyeGlow_NoAuraNoColliders()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            bool bEye = false;
            int Count = 0;
            foreach (FEnemySustainCue Each in Feedback.Sustains)
            {
                if (Each.Sustain != EEnemySustain.PhaseTwoLook) continue;
                Assert.IsNotNull(Each.Prefab);
                Assert.IsTrue(Each.Anchor.bFollow, Each.Prefab.name);
                Assert.IsEmpty(Each.Prefab.GetComponentsInChildren<Collider>(true), Each.Prefab.name);
                // 개발자 요청: 2페이즈는 몸 주위 입자 기운 없이 눈빛·불씨만
                Assert.IsNull(Each.Prefab.transform.Find("Aura"), Each.Prefab.name);
                bEye |= Each.Anchor.bUseBone && Each.Anchor.Bone == HumanBodyBones.Head;
                Count++;
            }

            Assert.AreEqual(2, Count, "발밑 불씨 + 눈빛");
            Assert.IsTrue(bEye, "눈빛은 머리 뼈를 따라간다");
        }
    }
}
