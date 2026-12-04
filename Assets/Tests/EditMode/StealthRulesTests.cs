using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class StealthRulesTests
    {
        private static FMobRuleConfig Cfg()
        {
            return new FMobRuleConfig { DetectFovDegrees = 120f };
        }

        private static FMobSenses Senses(bool bDetected = false, bool bArrived = false)
        {
            return new FMobSenses(bDetected, 100f, 100f, false, 0f, 0f, bArrived);
        }

        [Test]
        public void Classify_FrontWithinRange_NeedsLineOfSight()
        {
            Assert.AreEqual(EStealthSight.NeedsLineOfSight, StealthRules.Classify(Cfg(), 8f, 30f, false, 0f));
        }

        [Test]
        public void Classify_OutsideRange_NotDetected()
        {
            Assert.AreEqual(EStealthSight.NotDetected, StealthRules.Classify(Cfg(), 10.5f, 0f, false, 3f));
        }

        [Test]
        public void Classify_OutsideFov_NotDetected()
        {
            Assert.AreEqual(EStealthSight.NotDetected, StealthRules.Classify(Cfg(), 6f, 61f, false, 0f));
        }

        [Test]
        public void Classify_StandingMovingBehindWithin4m_Detected()
        {
            Assert.AreEqual(EStealthSight.Detected, StealthRules.Classify(Cfg(), 3.9f, 180f, false, 2f));
        }

        [Test]
        public void Classify_CrouchWalkingBehindWithin4m_NotDetected()
        {
            Assert.AreEqual(EStealthSight.NotDetected, StealthRules.Classify(Cfg(), 1f, 180f, true, 2f));
        }

        [Test]
        public void Classify_StandingStillBehindWithin4m_NotDetected()
        {
            Assert.AreEqual(EStealthSight.NotDetected, StealthRules.Classify(Cfg(), 1f, 180f, false, 0f));
        }

        [Test]
        public void Classify_CrouchingInFront_StillNeedsLineOfSight()
        {
            Assert.AreEqual(EStealthSight.NeedsLineOfSight, StealthRules.Classify(Cfg(), 5f, 10f, true, 0f));
        }

        [Test]
        public void ArrivalOffset_TwoMobs_AreSpacingApart()
        {
            StealthRules.ArrivalOffset(0, 2, 2f, 0f, out float X0, out float Z0);
            StealthRules.ArrivalOffset(1, 2, 2f, 0f, out float X1, out float Z1);
            float Dx = X1 - X0;
            float Dz = Z1 - Z0;
            Assert.AreEqual(2f, System.Math.Sqrt(Dx * Dx + Dz * Dz), 0.001f);
        }

        [Test]
        public void ArrivalOffset_ThreeMobs_NeighboursAreSpacingApart()
        {
            StealthRules.ArrivalOffset(0, 3, 2f, 0.4f, out float X0, out float Z0);
            StealthRules.ArrivalOffset(1, 3, 2f, 0.4f, out float X1, out float Z1);
            float Dx = X1 - X0;
            float Dz = Z1 - Z0;
            Assert.AreEqual(2f, System.Math.Sqrt(Dx * Dx + Dz * Dz), 0.001f);
        }

        [Test]
        public void ArrivalOffset_SingleMob_IsCentre()
        {
            StealthRules.ArrivalOffset(0, 1, 2f, 1f, out float X, out float Z);
            Assert.AreEqual(0f, X);
            Assert.AreEqual(0f, Z);
        }

        [Test]
        public void HearSound_Patrol_TurnsMovesLooksThenPatrols()
        {
            FMobRuleConfig C = Cfg();
            MobRuleState S = new MobRuleState();
            Assert.IsTrue(MobRules.HearSound(S, C, 0f));
            Assert.AreEqual(EEnemyState.Investigate, S.State);
            Assert.AreEqual(EMobAction.Hold, MobRules.Tick(S, C, null, Senses(), 0.5f).Action);
            Assert.AreEqual(EMobAction.Investigate, MobRules.Tick(S, C, null, Senses(), 1.0f).Action);
            Assert.AreEqual(EMobInvestigatePhase.Move, S.InvestigatePhase);
            Assert.AreEqual(EMobAction.Investigate, MobRules.Tick(S, C, null, Senses(), 5f).Action);
            Assert.AreEqual(EMobAction.Hold, MobRules.Tick(S, C, null, Senses(bArrived: true), 6f).Action);
            Assert.AreEqual(EMobInvestigatePhase.LookAround, S.InvestigatePhase);
            Assert.AreEqual(EMobAction.Hold, MobRules.Tick(S, C, null, Senses(), 8.9f).Action);
            Assert.AreEqual(EMobAction.Patrol, MobRules.Tick(S, C, null, Senses(), 9f).Action);
            Assert.AreEqual(EEnemyState.Patrol, S.State);
            Assert.IsFalse(S.bEngaged);
        }

        [Test]
        public void HearSound_WhileInvestigating_SkipsTurn()
        {
            FMobRuleConfig C = Cfg();
            MobRuleState S = new MobRuleState();
            MobRules.HearSound(S, C, 0f);
            Assert.IsTrue(MobRules.HearSound(S, C, 0.2f));
            Assert.AreEqual(EMobInvestigatePhase.Move, S.InvestigatePhase);
            Assert.AreEqual(EMobAction.Investigate, MobRules.Tick(S, C, null, Senses(), 0.3f).Action);
        }

        [Test]
        public void HearSound_InCombatOrBowing_Ignored()
        {
            FMobRuleConfig C = Cfg();
            MobRuleState Combat = new MobRuleState();
            MobRules.Tick(Combat, C, null, Senses(true), 0f);
            Assert.IsFalse(MobRules.HearSound(Combat, C, 0.1f));

            MobRuleState Bowing = new MobRuleState();
            MobRules.TryStartBow(Bowing, C, 0f);
            Assert.IsFalse(MobRules.HearSound(Bowing, C, 0.1f));
        }

        [Test]
        public void Tick_InvestigatingAndDetects_Alerts()
        {
            FMobRuleConfig C = Cfg();
            MobRuleState S = new MobRuleState();
            MobRules.HearSound(S, C, 0f);
            MobRules.Tick(S, C, null, Senses(true), 0.5f);
            Assert.AreEqual(EEnemyState.Alert, S.State);
            Assert.IsTrue(S.bEngaged);
        }

        [Test]
        public void Bow_WhileInvestigating_ResumesInvestigateAfterBow()
        {
            FMobRuleConfig C = Cfg();
            MobRuleState S = new MobRuleState();
            MobRules.HearSound(S, C, 0f);
            Assert.IsTrue(MobRules.TryStartBow(S, C, 0.5f));
            Assert.AreEqual(EEnemyState.Bowing, S.State);
            Assert.AreEqual(EMobAction.Investigate, MobRules.Tick(S, C, null, Senses(), 0.5f + C.BowDuration).Action);
            Assert.AreEqual(EEnemyState.Investigate, S.State);
        }

        [Test]
        public void Hit_WhileInvestigating_EntersCombat()
        {
            FMobRuleConfig C = Cfg();
            MobRuleState S = new MobRuleState();
            MobRules.HearSound(S, C, 0f);
            MobRules.OnHit(S, C, new FMobHit(EPlayerSkill.HeavyAttack, 1f, false), 0.5f);
            Assert.IsTrue(S.bEngaged);
            Assert.AreNotEqual(EEnemyState.Investigate, S.State);
        }

        [Test]
        public void Mob01Data_UsesStealthPlanValues()
        {
            EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_Mob01.asset");
            Assert.IsNotNull(Data);
            FMobRuleConfig M = Data.Config.Mob;
            Assert.AreEqual(120f, M.DetectFovDegrees);
            Assert.AreEqual(4f, M.ProximityDetectRange);
            Assert.AreEqual(15f, M.BellHearRange);
            Assert.AreEqual(2f, M.InvestigateSpeed);
            Assert.Less(M.CrouchSightHeight, 1.2f, "앉은 판정 높이가 낮은 엄폐물(1.2m)보다 낮아야 한다");
        }

        [Test]
        public void Mob01LookAroundState_SpeedMatchesLookSeconds()
        {
            EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_Mob01.asset");
            AnimatorController Controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animation/Enemy/AC_Enemy.controller");
            Assert.IsNotNull(Data);
            Assert.IsNotNull(Controller);
            AnimatorState Look = null;
            foreach (ChildAnimatorState Child in Controller.layers[0].stateMachine.states)
            {
                if (Child.state.name == "InvestigateLook")
                {
                    Look = Child.state;
                }
            }

            Assert.IsNotNull(Look, "AC_Enemy에 InvestigateLook 상태가 없다");
            AnimationClip Clip = Look.motion as AnimationClip;
            Assert.IsNotNull(Clip);
            float PlayedSeconds = Clip.length / Look.speed;
            Assert.AreEqual(Data.Config.Mob.InvestigateLookSeconds, PlayedSeconds, Data.Config.Mob.InvestigateLookSeconds * 0.05f,
                "InvestigateLookSeconds를 바꾸면 AC_Enemy InvestigateLook 상태 속도 = 클립 길이 / 둘러보기 시간으로 맞춘다");
        }
    }
}
