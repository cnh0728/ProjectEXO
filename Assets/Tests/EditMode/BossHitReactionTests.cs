using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class BossHitReactionTests
    {
        private const string DataPath = "Assets/Data/Combat/DA_Enemy_MiniBoss01.asset";
        private const string ControllerPath = "Assets/Animation/Enemy/AC_Enemy_MiniBoss01.controller";
        private const string PrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss01.prefab";
        private const string UpperLayerName = "UpperBodyHit";

        private static EBossHitReaction Hit(BossHitReactionState S, bool bHeavy, float Now, bool bCanReact = true, bool bNoReaction = false)
        {
            return BossHitReactionRules.Resolve(S, bCanReact, bNoReaction, bHeavy, 0.6f, 5f, Now);
        }

        [Test]
        public void Resolve_HeavyStartsStaggerThenResistFiveSecondsAfterIt()
        {
            BossHitReactionState S = new BossHitReactionState();
            Assert.AreEqual(EBossHitReaction.Heavy, Hit(S, true, 10f));
            Assert.AreEqual(10.6f, S.StaggerUntil, 0.0001f);
            Assert.AreEqual(15.6f, S.ResistUntil, 0.0001f, "저항은 경직이 끝난 뒤 5초");
            Assert.IsTrue(BossHitReactionRules.IsStaggered(S, 10.5f));
            Assert.IsFalse(BossHitReactionRules.IsStaggered(S, 10.6f));

            Assert.AreEqual(EBossHitReaction.Light, Hit(S, true, 13f), "저항 중 강공격은 들썩임만");
            Assert.AreEqual(EBossHitReaction.Light, Hit(S, true, 15.5f));
            Assert.AreEqual(15.6f, S.ResistUntil, 0.0001f, "저항 중 강공격은 저항을 늘리지 않는다");
            Assert.AreEqual(EBossHitReaction.Heavy, Hit(S, true, 15.7f));
        }

        [Test]
        public void Resolve_TwoHeavyHitsSameFrame_StaggerOnce()
        {
            BossHitReactionState S = new BossHitReactionState();
            Assert.AreEqual(EBossHitReaction.Heavy, Hit(S, true, 3f));
            Assert.AreEqual(EBossHitReaction.Light, Hit(S, true, 3f));
            Assert.AreEqual(8.6f, S.ResistUntil, 0.0001f);
        }

        [Test]
        public void Resolve_NonHeavyIsLight_IgnoredOrCannotReactIsNone()
        {
            BossHitReactionState S = new BossHitReactionState();
            Assert.AreEqual(EBossHitReaction.Light, Hit(S, false, 1f));
            Assert.AreEqual(EBossHitReaction.None, Hit(S, false, 1f, true, true), "원거리 공격은 반응 없음");
            Assert.AreEqual(EBossHitReaction.None, Hit(S, true, 1f, false), "그로기·페이즈 전환 중에는 반응 없음");
            Assert.AreEqual(float.NegativeInfinity, S.ResistUntil, "반응하지 않은 강공격은 저항을 시작하지 않는다");
            Assert.AreEqual(EBossHitReaction.Heavy, Hit(S, true, 1.1f));

            S.Reset();
            Assert.AreEqual(EBossHitReaction.Heavy, Hit(S, true, 1.2f), "리셋하면 저항이 지워진다");
        }

        [Test]
        public void DelayNextAttack_AttackIntervalStartsWhenStaggerEnds()
        {
            FBossRuleConfig Cfg = new FBossRuleConfig { AttackIntervalMin = 0.4f, AttackIntervalMax = 1f };
            BossRuleState Boss = new BossRuleState();
            BossHitReactionRules.DelayNextAttack(Boss, Cfg, 10.6f, 0f);
            Assert.AreEqual(11.0f, Boss.NextAttackTime, 0.0001f);
            BossHitReactionRules.DelayNextAttack(Boss, Cfg, 10.6f, 1f);
            Assert.AreEqual(11.6f, Boss.NextAttackTime, 0.0001f);
            BossHitReactionRules.DelayNextAttack(Boss, Cfg, 5f, 0f);
            Assert.AreEqual(11.6f, Boss.NextAttackTime, 0.0001f, "이미 더 늦게 잡힌 간격은 앞당기지 않는다");
        }

        [Test]
        public void MiniBoss01Data_HitReactionMatchesSpec()
        {
            FBossHitReactionConfig R = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(DataPath).Config.BossHitReaction;
            Assert.IsTrue(R.bEnabled);
            Assert.AreEqual(0.6f, R.HeavyStaggerSeconds, 0.0001f, "기획 5-3 강공격 경직 0.6초");
            Assert.AreEqual(5f, R.StaggerResistSeconds, 0.0001f, "기획 5-3 경직 저항 5초");
            Assert.IsTrue(R.IsHeavy(EPlayerSkill.HeavyAttack));
            Assert.IsFalse(R.IsHeavy(EPlayerSkill.LightAttack));
            Assert.IsFalse(R.IsHeavy(EPlayerSkill.DodgeAttack));
            Assert.IsFalse(R.IsHeavy(EPlayerSkill.Counter));
            Assert.IsTrue(R.IsIgnored(EPlayerSkill.Ranged));
            Assert.IsFalse(R.IsIgnored(EPlayerSkill.LightAttack));
        }

        [Test]
        public void MiniBoss01Controller_HitStatesMatchData()
        {
            FBossHitReactionConfig R = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(DataPath).Config.BossHitReaction;
            AnimatorController Controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);

            foreach (AnimationClip Clip in new[] { R.HeavyClip, R.LightClip })
            {
                Assert.IsNotNull(Clip);
                StringAssert.StartsWith("Assets/Art/Animation/", AssetDatabase.GetAssetPath(Clip), "외부 팩 클립은 고치지 않고 프로젝트 복제본을 쓴다 (DEC-074)");
                Assert.IsFalse(Clip.isLooping, Clip.name);
                Assert.IsFalse(AnimationUtility.GetAnimationClipSettings(Clip).loopBlendPositionXZ, Clip.name + ": 수평 이동을 포즈에 굽지 않는다");
            }

            AnimatorState Hit = FindState(Controller.layers[0].stateMachine, EnemyAnimatorDriver.HitTrigger);
            Assert.IsNotNull(Hit);
            Assert.AreSame(R.HeavyClip, Hit.motion, "베이스 레이어 Hit 상태 클립 = 데이터 HeavyClip");
            Assert.AreEqual(1, Hit.transitions.Length);
            AnimatorStateTransition Exit = Hit.transitions[0];
            Assert.IsTrue(Exit.hasExitTime && Exit.hasFixedDuration);
            Assert.AreEqual(R.HeavyStaggerSeconds, R.HeavyClip.length * Exit.exitTime + Exit.duration, 0.02f, "클립 + 빠져나오는 블렌드 = 경직 시간");

            AnimatorControllerLayer Upper = System.Array.Find(Controller.layers, L => L.name == UpperLayerName);
            Assert.IsNotNull(Upper, UpperLayerName);
            Assert.AreEqual(AnimatorLayerBlendingMode.Additive, Upper.blendingMode);
            Assert.AreEqual(1f, Upper.defaultWeight, 0.0001f);
            Assert.IsNotNull(Upper.avatarMask);
            Assert.IsTrue(Upper.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Body));
            Assert.IsTrue(Upper.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Head));
            Assert.IsTrue(Upper.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm));
            Assert.IsTrue(Upper.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm));
            Assert.IsFalse(Upper.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Root));
            Assert.IsFalse(Upper.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg));
            Assert.IsFalse(Upper.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg));

            AnimatorState Light = FindState(Upper.stateMachine, EnemyAnimatorDriver.HitLightTrigger);
            Assert.IsNotNull(Light);
            Assert.AreSame(R.LightClip, Light.motion);
            Assert.IsFalse(Light.speedParameterActive, "공격 배속(ActionSpeed)의 영향을 받지 않는다");
            Assert.AreEqual(0.3f, R.LightClip.length, 0.01f, "기획: StaggerBack02 앞 0.3초");
            Assert.IsTrue(System.Array.Exists(Upper.stateMachine.anyStateTransitions, T => T.destinationState == Light
                && System.Array.Exists(T.conditions, C => C.parameter == EnemyAnimatorDriver.HitLightTrigger)));
            Assert.IsTrue(System.Array.Exists(Controller.parameters, P => P.name == EnemyAnimatorDriver.HitLightTrigger && P.type == AnimatorControllerParameterType.Trigger));
        }

        [Test]
        public void MiniBoss01HeavyStagger_PushFollowsClipRootTravel()
        {
            FBossHitReactionConfig R = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(DataPath).Config.BossHitReaction;
            AnimationCurve RootZ = null;
            foreach (EditorCurveBinding Binding in AnimationUtility.GetCurveBindings(R.HeavyClip))
            {
                if (Binding.propertyName == "RootT.z") RootZ = AnimationUtility.GetEditorCurve(R.HeavyClip, Binding);
            }

            Assert.IsNotNull(RootZ, "RootT.z");
            float Start = RootZ.Evaluate(0f);
            float Travel = RootZ.Evaluate(R.HeavyClip.length) - Start;
            Assert.Less(Travel, -0.1f, "경직 클립은 뒤로 물러나는 동작");

            float Previous = 0f;
            for (float T = 0f; T <= R.HeavyStaggerSeconds; T += 0.025f)
            {
                float Expected = Mathf.Clamp01((RootZ.Evaluate(Mathf.Min(T, R.HeavyClip.length)) - Start) / Travel);
                float Progress = R.GetPushProgress(T);
                Assert.AreEqual(Expected, Progress, 0.05f, "t=" + T);
                Assert.GreaterOrEqual(Progress + 0.0001f, Previous, "되돌아가지 않음 t=" + T);
                Previous = Progress;
            }

            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Animator SourceAnimator = Prefab.GetComponentInChildren<Animator>(true);
            GameObject Copy = Object.Instantiate(SourceAnimator.gameObject);
            try
            {
                float WorldTravel = Mathf.Abs(Travel) * Copy.GetComponent<Animator>().humanScale * SourceAnimator.transform.lossyScale.x;
                Assert.AreEqual(WorldTravel, R.PushDistance, 0.05f, "밀리는 거리 = 클립 이동량 × 모델 크기 (모델이 바뀌면 다시 맞춘다)");
            }
            finally
            {
                Object.DestroyImmediate(Copy);
            }
        }

        private static AnimatorState FindState(AnimatorStateMachine Machine, string Name)
        {
            foreach (ChildAnimatorState Child in Machine.states)
            {
                if (Child.state.name == Name)
                {
                    return Child.state;
                }
            }

            return null;
        }
    }
}
