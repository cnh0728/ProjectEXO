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
    /// [2026-11-07 추가] DEC-051: 모든 공격이 쌓는 그로기 축적량(태세 게이지) 규칙과, 그로기 애니메이션이 bGroggy로 재생되는 AC_Enemy 구조 검증.
    /// </summary>
    public sealed class GroggyGaugeTests
    {
        private const string EnemyControllerPath = "Assets/Animation/Enemy/AC_Enemy.controller";

        private FCoopRuleConfig Config;
        private EnemyRuleState Boss;

        [SetUp]
        public void SetUp()
        {
            Config = new FCoopRuleConfig();
            Boss = new EnemyRuleState(100f, true);
        }

        [Test]
        public void ApplyGroggyDamage_Accumulates_UntilGaugeFull_ThenEntersGroggy()
        {
            Assert.That(CoopMarkRules.ApplyGroggyDamage(Boss, 40f, Config, 0f), Is.False);
            Assert.That(Boss.Posture, Is.EqualTo(60f));
            Assert.That(Boss.State, Is.EqualTo(EEnemyState.Normal));

            Assert.That(CoopMarkRules.ApplyGroggyDamage(Boss, 40f, Config, 1f), Is.False);
            Assert.That(Boss.Posture, Is.EqualTo(20f));

            Assert.That(CoopMarkRules.ApplyGroggyDamage(Boss, 40f, Config, 2f), Is.True, "축적량이 최대치에 닿으면 그로기");
            Assert.That(Boss.Posture, Is.EqualTo(0f));
            Assert.That(Boss.State, Is.EqualTo(EEnemyState.Groggy));
            Assert.That(Boss.GroggyUntil, Is.EqualTo(2f + Config.GroggyDuration));
        }

        [Test]
        public void ApplyGroggyDamage_WhileGroggy_IsIgnored()
        {
            CoopMarkRules.EnterGroggy(Boss, Config, 0f);
            Assert.That(CoopMarkRules.ApplyGroggyDamage(Boss, 50f, Config, 1f), Is.False);
            Assert.That(Boss.Posture, Is.EqualTo(100f), "그로기 중에는 다음 그로기를 위한 축적을 쌓지 않는다 (§2)");
        }

        [Test]
        public void ApplyGroggyDamage_EnemyWithoutPosture_IsIgnored()
        {
            EnemyRuleState Mob = new EnemyRuleState(0f, false);
            Assert.That(CoopMarkRules.ApplyGroggyDamage(Mob, 50f, Config, 0f), Is.False);
            Assert.That(Mob.State, Is.EqualTo(EEnemyState.Normal));
        }

        [TestCase(0f)]
        [TestCase(-5f)]
        public void ApplyGroggyDamage_NonPositiveAmount_DoesNothing(float Amount)
        {
            Assert.That(CoopMarkRules.ApplyGroggyDamage(Boss, Amount, Config, 0f), Is.False);
            Assert.That(Boss.Posture, Is.EqualTo(100f));
        }

        [Test]
        public void ApplyGroggyDamage_ClearsMark_OnGroggyEntry_AndRestoresOnExit()
        {
            MarkCooldownTracker Cooldowns = new MarkCooldownTracker();
            FQualifiedHit Q = new FQualifiedHit(1, EPlayerSkill.LightAttack, true, false);
            CoopMarkRules.ProcessHit(Boss, Cooldowns, in Q, Config, 0f);
            Assert.That(Boss.bHasMark, Is.True);

            Assert.That(CoopMarkRules.ApplyGroggyDamage(Boss, 100f, Config, 1f), Is.True);
            Assert.That(Boss.bHasMark, Is.False, "그로기 진입 시 표식 리셋 (§4.3)");

            FRuleTickEvents Events = CoopMarkRules.Tick(Boss, Config, 1f + Config.GroggyDuration);
            Assert.That(Events.bGroggyEnded, Is.True);
            Assert.That(Boss.Posture, Is.EqualTo(100f), "그로기 종료 시 게이지 완전 복구");
        }

        [Test]
        public void GroggyDamage_CoopCompletionAndSoloHits_ShareOneGauge()
        {
            MarkCooldownTracker Cooldowns = new MarkCooldownTracker();
            FQualifiedHit P1 = new FQualifiedHit(1, EPlayerSkill.LightAttack, true, false);
            FQualifiedHit P2 = new FQualifiedHit(2, EPlayerSkill.LightAttack, true, false);
            CoopMarkRules.ProcessHit(Boss, Cooldowns, in P1, Config, 0f);
            FMarkResult Coop = CoopMarkRules.ProcessHit(Boss, Cooldowns, in P2, Config, 1f);
            Assert.That(Coop.Outcome, Is.EqualTo(EMarkOutcome.CoopCompleted));
            Assert.That(Boss.Posture, Is.EqualTo(75f));

            CoopMarkRules.ApplyGroggyDamage(Boss, 10f, Config, 2f);
            Assert.That(Boss.Posture, Is.EqualTo(65f), "협동 감소와 단독 축적이 같은 게이지에 쌓인다");
        }

        [Test]
        public void GetStateMultiplier_Groggy_IsHigherThanNormal()
        {
            float Normal = CoopMarkRules.GetStateMultiplier(Boss, Config);
            CoopMarkRules.EnterGroggy(Boss, Config, 0f);
            float Groggy = CoopMarkRules.GetStateMultiplier(Boss, Config);
            Assert.That(Groggy, Is.GreaterThan(Normal), "그로기 중 추가 피해 (상태 배율)");
            Assert.That(DamageFormula.ComputeHpDamage(100f, 1f, 0f, Groggy), Is.EqualTo(100f * Config.StateMultiplierGroggy).Within(1e-4f));
        }

        [Test]
        public void MeleeConfig_GetLightImpact_ClampsToLastEntry_AndEmptyIsNone()
        {
            FMeleeWeaponConfig Melee = new FMeleeWeaponConfig
            {
                LightImpacts = new[] { new FHitImpact(0.3f, 5f), new FHitImpact(0.5f, 10f) }
            };
            Assert.That(Melee.GetLightImpact(1).Knockback, Is.EqualTo(0.3f));
            Assert.That(Melee.GetLightImpact(2).GroggyDamage, Is.EqualTo(10f));
            Assert.That(Melee.GetLightImpact(3).GroggyDamage, Is.EqualTo(10f), "배열보다 큰 타 번호는 마지막 값");

            Melee.LightImpacts = System.Array.Empty<FHitImpact>();
            Assert.That(Melee.GetLightImpact(1).Knockback, Is.EqualTo(0f));
            Assert.That(Melee.GetLightImpact(1).GroggyDamage, Is.EqualTo(0f));
        }

        [Test]
        public void RangedConfig_GetImpact_LerpsByChargeRatio()
        {
            FRangedWeaponConfig Ranged = new FRangedWeaponConfig
            {
                MinImpact = new FHitImpact(0f, 2f),
                MaxImpact = new FHitImpact(1f, 10f)
            };
            FHitImpact Half = Ranged.GetImpact(0.5f);
            Assert.That(Half.Knockback, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(Half.GroggyDamage, Is.EqualTo(6f).Within(1e-5f));
            Assert.That(Ranged.GetImpact(2f).Knockback, Is.EqualTo(1f), "비율은 0~1로 자른다");
        }

        [Test]
        public void WeaponDefinitions_ResolveHitImpact_MeleeAnswersLightAndHeavy_BowAnswersRangedOnly()
        {
            GameObject BowObject = new GameObject("Bow");
            GameObject SwordObject = new GameObject("Sword");
            RangedWeaponData BowData = ScriptableObject.CreateInstance<RangedWeaponData>();
            MeleeWeaponData SwordData = ScriptableObject.CreateInstance<MeleeWeaponData>();
            try
            {
                RangedWeaponDefinition Bow = BowObject.AddComponent<RangedWeaponDefinition>();
                SerializedObject BowSo = new SerializedObject(Bow);
                BowSo.FindProperty("Data").objectReferenceValue = BowData;
                BowSo.ApplyModifiedPropertiesWithoutUndo();

                MeleeWeaponDefinition Sword = SwordObject.AddComponent<MeleeWeaponDefinition>();
                SerializedObject SwordSo = new SerializedObject(Sword);
                SwordSo.FindProperty("Data").objectReferenceValue = SwordData;
                SwordSo.ApplyModifiedPropertiesWithoutUndo();

                Assert.That(Sword.TryResolveHitImpact(EPlayerSkill.LightAttack, 3, true, 0, out FHitImpact Light3), Is.True);
                Assert.That(Light3.Knockback, Is.EqualTo(SwordData.Config.GetLightImpact(3).Knockback));
                Assert.That(Sword.TryResolveHitImpact(EPlayerSkill.HeavyAttack, 0, true, 100, out FHitImpact Charged), Is.True);
                Assert.That(Charged.GroggyDamage, Is.EqualTo(SwordData.Config.HeavyChargedImpact.GroggyDamage));
                Assert.That(Sword.TryResolveHitImpact(EPlayerSkill.Counter, 0, true, 0, out FHitImpact _), Is.False, "반격·회피공격 충격은 플레이어 수치가 맡는다");

                Assert.That(Bow.TryResolveHitImpact(EPlayerSkill.Ranged, 0, false, 100, out FHitImpact Full), Is.True);
                Assert.That(Full.Knockback, Is.EqualTo(BowData.Config.MaxImpact.Knockback));
                Assert.That(Bow.TryResolveHitImpact(EPlayerSkill.Counter, 0, true, 0, out FHitImpact _), Is.False, "활은 반격 충격을 답하지 않는다 (2026-11-13 자동 반격 제거 — 강화 공격은 원래 공격 충격)");
            }
            finally
            {
                Object.DestroyImmediate(BowData);
                Object.DestroyImmediate(SwordData);
                Object.DestroyImmediate(BowObject);
                Object.DestroyImmediate(SwordObject);
            }
        }

        [Test]
        public void EnemyAnimator_HasGroggyLoopState_DrivenByGroggyBool()
        {
            AnimatorController Controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(EnemyControllerPath);
            Assert.IsNotNull(Controller, EnemyControllerPath);

            bool bHasParam = false;
            foreach (AnimatorControllerParameter Param in Controller.parameters)
            {
                if (Param.name == EnemyAnimatorDriver.GroggyParameter && Param.type == AnimatorControllerParameterType.Bool) bHasParam = true;
            }
            Assert.That(bHasParam, Is.True, "AC_Enemy에 bGroggy(Bool) 파라미터");

            AnimatorStateMachine Machine = Controller.layers[0].stateMachine;
            AnimatorState Groggy = null;
            foreach (ChildAnimatorState Child in Machine.states)
            {
                if (Child.state.name == "Groggy") Groggy = Child.state;
            }
            Assert.IsNotNull(Groggy, "AC_Enemy에 Groggy 상태");
            AnimationClip Clip = Groggy.motion as AnimationClip;
            Assert.IsNotNull(Clip, "Groggy 상태에 클립이 연결되어야 한다");
            Assert.That(Clip.isLooping, Is.True, "그로기가 풀릴 때까지 반복 재생되려면 루프 클립이어야 한다");

            bool bAnyStateToGroggy = false;
            foreach (AnimatorStateTransition Transition in Machine.anyStateTransitions)
            {
                if (Transition.destinationState != Groggy) continue;
                foreach (AnimatorCondition Condition in Transition.conditions)
                {
                    if (Condition.parameter == EnemyAnimatorDriver.GroggyParameter && Condition.mode == AnimatorConditionMode.If) bAnyStateToGroggy = true;
                }
            }
            Assert.That(bAnyStateToGroggy, Is.True, "Any State → Groggy (bGroggy = true)");

            bool bExitOnGroggyFalse = false;
            foreach (AnimatorStateTransition Transition in Groggy.transitions)
            {
                foreach (AnimatorCondition Condition in Transition.conditions)
                {
                    if (Condition.parameter == EnemyAnimatorDriver.GroggyParameter && Condition.mode == AnimatorConditionMode.IfNot) bExitOnGroggyFalse = true;
                }
            }
            Assert.That(bExitOnGroggyFalse, Is.True, "Groggy → 나가기 (bGroggy = false)");
        }
    }
}
