using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class BossRulesTests
    {
        private sealed class Option : IBossAttackOption
        {
            public float MinRange { get; set; }
            public float MaxRange { get; set; }
            public float Weight { get; set; } = 1f;
            public bool bExcludedFromFirstAttack { get; set; }
            public int MinPhase { get; set; }
        }

        private const int Melee0 = 0, Melee1 = 1, Melee2 = 2, Melee3 = 3, Dash0 = 4, Dash1 = 5;
        private static readonly Option[] Attacks =
        {
            new Option { MinRange = 0f, MaxRange = 2.5f },
            new Option { MinRange = 0f, MaxRange = 2.5f },
            new Option { MinRange = 0f, MaxRange = 2.5f },
            new Option { MinRange = 0f, MaxRange = 2.5f },
            new Option { MinRange = 2.5f, MaxRange = 5f, bExcludedFromFirstAttack = true },
            new Option { MinRange = 2.5f, MaxRange = 5f, bExcludedFromFirstAttack = true },
        };

        private static readonly FBossRuleConfig Cfg = new FBossRuleConfig();

        [Test]
        public void SelectAttack_MeleeBand_PicksOnlyMeleeAttacks()
        {
            for (int I = 0; I < 20; I++)
            {
                int Index = BossRules.SelectAttack(Attacks, 2f, -1, false, 0, Cfg,I / 20f);
                Assert.That(Index, Is.InRange(Melee0, Melee3), $"난수 {I / 20f}");
            }
        }

        [Test]
        public void SelectAttack_DashBand_PicksOnlyDashAttacks()
        {
            for (int I = 0; I < 20; I++)
            {
                int Index = BossRules.SelectAttack(Attacks, 4f, -1, false, 0, Cfg,I / 20f);
                Assert.That(Index, Is.InRange(Dash0, Dash1), $"난수 {I / 20f}");
            }
        }

        [Test]
        public void SelectAttack_BeyondAllRanges_ReturnsNone()
        {
            Assert.AreEqual(-1, BossRules.SelectAttack(Attacks, 5.1f, -1, false, 0, Cfg,0.5f));
        }

        [Test]
        public void SelectAttack_EqualWeights_SplitsRandomEvenly()
        {
            Assert.AreEqual(Melee0, BossRules.SelectAttack(Attacks, 1f, -1, false, 0, Cfg,0.10f));
            Assert.AreEqual(Melee1, BossRules.SelectAttack(Attacks, 1f, -1, false, 0, Cfg,0.30f));
            Assert.AreEqual(Melee2, BossRules.SelectAttack(Attacks, 1f, -1, false, 0, Cfg,0.60f));
            Assert.AreEqual(Melee3, BossRules.SelectAttack(Attacks, 1f, -1, false, 0, Cfg,0.90f));
        }

        [Test]
        public void SelectAttack_LastAttack_WeightIsHalved()
        {
            Assert.AreEqual(Melee0, BossRules.SelectAttack(Attacks, 1f, Melee0, false, 0, Cfg,0.14f));
            Assert.AreEqual(Melee1, BossRules.SelectAttack(Attacks, 1f, Melee0, false, 0, Cfg,0.15f));
            Assert.AreEqual(Melee0, BossRules.SelectAttack(Attacks, 1f, -1, false, 0, Cfg,0.15f));
        }

        [Test]
        public void SelectAttack_FirstAttackInDashBand_ReturnsNone()
        {
            Assert.AreEqual(-1, BossRules.SelectAttack(Attacks, 4f, -1, true, 0, Cfg,0.5f));
            Assert.That(BossRules.SelectAttack(Attacks, 2f, -1, true, 0, Cfg,0.5f), Is.InRange(Melee0, Melee3));
        }

        [Test]
        public void SelectAttack_ZeroWeightOrEmpty_ReturnsNone()
        {
            Option[] Zero = { new Option { MinRange = 0f, MaxRange = 2.5f, Weight = 0f } };
            Assert.AreEqual(-1, BossRules.SelectAttack(Zero, 1f, -1, false, 0, Cfg,0.5f));
            Assert.AreEqual(-1, BossRules.SelectAttack(new Option[0], 1f, -1, false, 0, Cfg,0.5f));
            Assert.AreEqual(-1, BossRules.SelectAttack(null, 1f, -1, false, 0, Cfg,0.5f));
        }

        [Test]
        public void SelectAttack_RandomAtOrAboveOne_StillPicksCandidate()
        {
            Assert.AreEqual(Melee3, BossRules.SelectAttack(Attacks, 1f, -1, false, 0, Cfg,1f));
            Assert.AreEqual(Dash1, BossRules.SelectAttack(Attacks, 4f, -1, false, 0, Cfg,2f));
        }

        [Test]
        public void TickAttack_FirstAttack_WaitsUntilMeleeRangeThenAttacks()
        {
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(-1, BossRules.TickAttack(S, Cfg, Attacks, 4f, false, 0.5f, 0f, 0f));
            Assert.IsFalse(S.bFirstAttackDone);

            int Index = BossRules.TickAttack(S, Cfg, Attacks, 2f, false, 0.1f, 0f, 1f);
            Assert.AreEqual(Melee0, Index);
            Assert.IsTrue(S.bFirstAttackDone);
            Assert.AreEqual(Melee0, S.LastAttackIndex);
        }

        [Test]
        public void TickAttack_WhileAttackPlaying_DoesNotReselect()
        {
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(Melee0, BossRules.TickAttack(S, Cfg, Attacks, 2f, false, 0.1f, 0f, 0f));
            Assert.AreEqual(-1, BossRules.TickAttack(S, Cfg, Attacks, 2f, true, 0.1f, 0f, 0.5f));
            Assert.AreEqual(Melee0, S.LastAttackIndex);
        }

        [Test]
        public void TickAttack_AfterAttackEnds_WaitsRandomInterval()
        {
            BossRuleState S = new BossRuleState();
            BossRules.TickAttack(S, Cfg, Attacks, 2f, false, 0.1f, 0f, 0f);
            BossRules.TickAttack(S, Cfg, Attacks, 2f, true, 0.1f, 0f, 1f);

            Assert.AreEqual(-1, BossRules.TickAttack(S, Cfg, Attacks, 2f, false, 0.9f, 0.5f, 10f));
            Assert.AreEqual(10.95f, S.NextAttackTime, 0.0001f);
            Assert.AreEqual(-1, BossRules.TickAttack(S, Cfg, Attacks, 2f, false, 0.9f, 0.5f, 10.94f));
            Assert.AreEqual(Melee3, BossRules.TickAttack(S, Cfg, Attacks, 2f, false, 0.9f, 0.5f, 10.96f));
        }

        [Test]
        public void TickAttack_IntervalRandomRange_StaysWithinMinMax()
        {
            foreach (float Random in new[] { 0f, 1f })
            {
                BossRuleState S = new BossRuleState();
                BossRules.TickAttack(S, Cfg, Attacks, 2f, false, 0f, 0f, 0f);
                BossRules.TickAttack(S, Cfg, Attacks, 2f, true, 0f, 0f, 1f);
                BossRules.TickAttack(S, Cfg, Attacks, 2f, false, 0f, Random, 10f);
                Assert.AreEqual(10f + (Random == 0f ? Cfg.AttackIntervalMin : Cfg.AttackIntervalMax), S.NextAttackTime, 0.0001f);
            }
        }

        [Test]
        public void TickAttack_AfterFirstAttack_DashBecomesAvailable()
        {
            BossRuleState S = new BossRuleState();
            BossRules.TickAttack(S, Cfg, Attacks, 2f, false, 0f, 0f, 0f);
            BossRules.TickAttack(S, Cfg, Attacks, 2f, true, 0f, 0f, 1f);
            BossRules.TickAttack(S, Cfg, Attacks, 4f, false, 0f, 0f, 2f);
            Assert.AreEqual(Dash0, BossRules.TickAttack(S, Cfg, Attacks, 4f, false, 0f, 0f, 3f));
        }

        [Test]
        public void Reset_ClearsFirstAttackAndLastAttack()
        {
            BossRuleState S = new BossRuleState();
            BossRules.TickAttack(S, Cfg, Attacks, 2f, false, 0.9f, 0f, 5f);
            S.Reset();
            Assert.IsFalse(S.bFirstAttackDone);
            Assert.AreEqual(-1, S.LastAttackIndex);
            Assert.AreEqual(0f, S.NextAttackTime);
            Assert.AreEqual(-1, BossRules.TickAttack(S, Cfg, Attacks, 4f, false, 0.5f, 0f, 6f));
        }

        private const ulong P1 = 1, P2 = 2;

        private static FBossTargetCandidate[] Players(float Distance1, float Distance2, bool bStage1 = false, bool bStage2 = false)
        {
            return new[] { new FBossTargetCandidate(P1, Distance1, bStage1), new FBossTargetCandidate(P2, Distance2, bStage2) };
        }

        private static ulong Target(BossRuleState S, FBossTargetCandidate[] Alive)
        {
            Assert.IsTrue(BossRules.SelectTarget(S, Cfg, Alive, out ulong Id));
            return Id;
        }

        private static void CompleteAction(BossRuleState S, int Slot)
        {
            float Now = Slot * 10f;
            Assert.GreaterOrEqual(BossRules.TickAttack(S, Cfg, Attacks, 2f, false, 0f, 0f, Now), 0);
            BossRules.TickAttack(S, Cfg, Attacks, 2f, true, 0f, 0f, Now + 0.1f);
            BossRules.TickAttack(S, Cfg, Attacks, 2f, false, 0f, 0f, Now + 0.2f);
        }

        [Test]
        public void SelectTarget_FightStart_PicksNearest()
        {
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(P2, Target(S, Players(6f, 3f)));
            Assert.AreEqual(P2, S.BaseTargetId);
        }

        [Test]
        public void SelectTarget_BaseTarget_DoesNotFollowNearestEveryTick()
        {
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(P1, Target(S, Players(3f, 6f)));
            Assert.AreEqual(P1, Target(S, Players(8f, 2f)));
        }

        [Test]
        public void SelectTarget_AfterConfiguredActions_SwitchesToOtherPlayer()
        {
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(P1, Target(S, Players(3f, 6f)));

            CompleteAction(S, 1);
            CompleteAction(S, 2);
            Assert.AreEqual(P1, Target(S, Players(3f, 6f)), "2회까지는 유지");

            CompleteAction(S, 3);
            Assert.AreEqual(Cfg.TargetSwitchActionCount, S.ActionsSinceTargetSwitch);
            Assert.AreEqual(P2, Target(S, Players(3f, 6f)), "3회 마치면 전환");
            Assert.AreEqual(0, S.ActionsSinceTargetSwitch);
            Assert.AreEqual(P2, Target(S, Players(3f, 6f)), "같은 틱에 다시 불러도 같은 결과");
        }

        [Test]
        public void SelectTarget_OtherPlayerDown_KeepsTargetThenSwitchesWhenBack()
        {
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(P1, Target(S, Players(3f, 6f)));
            for (int I = 1; I <= 3; I++) CompleteAction(S, I);

            FBossTargetCandidate[] OnlyP1 = { new FBossTargetCandidate(P1, 3f) };
            Assert.AreEqual(P1, Target(S, OnlyP1), "다른 플레이어가 쓰러졌으면 바꾸지 않는다");
            Assert.AreEqual(P2, Target(S, Players(3f, 6f)), "돌아오면 전환");
        }

        [Test]
        public void SelectTarget_CurrentTargetDown_FallsBackToRemainingPlayer()
        {
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(P1, Target(S, Players(3f, 6f)));

            FBossTargetCandidate[] OnlyP2 = { new FBossTargetCandidate(P2, 6f) };
            Assert.AreEqual(P2, Target(S, OnlyP2));
            Assert.AreEqual(P2, S.BaseTargetId);
        }

        [Test]
        public void SelectTarget_SwitchCountZero_NeverSwitches()
        {
            FBossRuleConfig NoSwitch = new FBossRuleConfig { TargetSwitchActionCount = 0 };
            BossRuleState S = new BossRuleState();
            Assert.IsTrue(BossRules.SelectTarget(S, NoSwitch, Players(3f, 6f), out ulong First));
            for (int I = 1; I <= 5; I++) CompleteAction(S, I);
            Assert.IsTrue(BossRules.SelectTarget(S, NoSwitch, Players(3f, 6f), out ulong Later));
            Assert.AreEqual(P1, First);
            Assert.AreEqual(P1, Later);
        }

        [Test]
        public void SelectTarget_NoCandidates_ReturnsFalse()
        {
            BossRuleState S = new BossRuleState();
            Assert.IsFalse(BossRules.SelectTarget(S, Cfg, new FBossTargetCandidate[0], out _));
            Assert.IsFalse(BossRules.SelectTarget(S, Cfg, null, out _));
        }

        [Test]
        public void SelectTarget_OnePlayerOnStage_OverridesBaseTarget()
        {
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(P1, Target(S, Players(3f, 6f)));
            Assert.AreEqual(P2, Target(S, Players(3f, 6f, bStage2: true)), "꽃자리 위 1명이 무조건 우선");
            Assert.AreEqual(P1, S.BaseTargetId, "기본 타겟은 그대로");
            Assert.AreEqual(P1, Target(S, Players(3f, 6f)), "내려가면 기본 규칙");
        }

        [Test]
        public void SelectTarget_BothOnStage_UsesBaseRule()
        {
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(P2, Target(S, Players(6f, 3f, bStage1: true, bStage2: true)));
        }

        [Test]
        public void NotifyHit_FromBehind_TargetsAttackerForNextAttackOnly()
        {
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(P1, Target(S, Players(3f, 6f)));

            Assert.IsTrue(BossRules.NotifyHit(S, Cfg, P2, 0f, 1f, 0f, -1f));
            Assert.AreEqual(P2, Target(S, Players(3f, 6f)));
            Assert.AreEqual(P1, S.BaseTargetId, "기본 타겟은 그대로");

            CompleteAction(S, 1);
            Assert.IsFalse(S.bBackHitPending);
            Assert.AreEqual(P1, Target(S, Players(3f, 6f)));
        }

        [Test]
        public void NotifyHit_BackArcBoundary_Uses120Degrees()
        {
            BossRuleState S = new BossRuleState();
            Assert.IsTrue(BossRules.NotifyHit(S, Cfg, P2, 0f, 1f, 0.766f, -0.643f));
            S.Reset();
            Assert.IsFalse(BossRules.NotifyHit(S, Cfg, P2, 0f, 1f, 0.940f, -0.342f));
            Assert.IsFalse(BossRules.NotifyHit(S, Cfg, P2, 0f, 1f, 0f, 1f), "정면");
            Assert.IsFalse(S.bBackHitPending);
        }

        [Test]
        public void NotifyHit_WithStageTarget_StageWinsAndReservationIsDropped()
        {
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(P1, Target(S, Players(3f, 6f)));
            BossRules.NotifyHit(S, Cfg, P2, 0f, 1f, 0f, -1f);

            Assert.AreEqual(P1, Target(S, Players(3f, 6f, bStage1: true)), "무대 타겟이 있으면 등 뒤 피격은 적용하지 않는다");
            CompleteAction(S, 1);
            Assert.AreEqual(P1, Target(S, Players(3f, 6f)), "그 공격으로 예약이 소멸");
        }

        [Test]
        public void NotifyHit_AttackerDown_FallsBackToBaseTarget()
        {
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(P1, Target(S, Players(3f, 6f)));
            BossRules.NotifyHit(S, Cfg, P2, 0f, 1f, 0f, -1f);

            FBossTargetCandidate[] OnlyP1 = { new FBossTargetCandidate(P1, 3f) };
            Assert.AreEqual(P1, Target(S, OnlyP1));
        }

        [Test]
        public void Reset_ClearsTargetState()
        {
            BossRuleState S = new BossRuleState();
            Target(S, Players(3f, 6f));
            BossRules.NotifyHit(S, Cfg, P2, 0f, 1f, 0f, -1f);
            S.Reset();
            Assert.IsFalse(S.bHasBaseTarget);
            Assert.IsFalse(S.bBackHitPending);
            Assert.AreEqual(P2, Target(S, Players(6f, 3f)), "다시 가장 가까운 플레이어부터");
        }

        private const int P07 = 6, P08 = 7;
        private static readonly Option[] PhaseAttacks =
        {
            new Option { MinRange = 0f, MaxRange = 2.5f },
            new Option { MinRange = 0f, MaxRange = 2.5f },
            new Option { MinRange = 0f, MaxRange = 2.5f },
            new Option { MinRange = 0f, MaxRange = 2.5f },
            new Option { MinRange = 2.5f, MaxRange = 5f, bExcludedFromFirstAttack = true },
            new Option { MinRange = 2.5f, MaxRange = 5f, bExcludedFromFirstAttack = true },
            new Option { MinRange = 2.5f, MaxRange = 5f, bExcludedFromFirstAttack = true, MinPhase = 1 },
            new Option { MinRange = 0f, MaxRange = 2.5f, MinPhase = 1 },
        };

        private static FBossRuleConfig PhaseCfg()
        {
            return new FBossRuleConfig
            {
                Phases = new[] { new FBossPhaseConfig { HealthRatioThreshold = 0.6f, TransitionDuration = 2f, AttackPowerMultiplier = 1.3f, FirstAttackIndex = P07 } }
            };
        }

        private static BossRuleState InPhaseTwo(FBossRuleConfig C)
        {
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(EBossPhaseEvent.TransitionStarted, BossRules.TickPhase(S, C, 0.6f, false, false, 100f));
            Assert.AreEqual(EBossPhaseEvent.TransitionEnded, BossRules.TickPhase(S, C, 0.6f, false, false, 102f));
            return S;
        }

        [Test]
        public void TickPhase_AboveThreshold_DoesNothing()
        {
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(EBossPhaseEvent.None, BossRules.TickPhase(S, PhaseCfg(), 0.61f, false, false, 0f));
            Assert.AreEqual(0, S.Phase);
            Assert.AreEqual(1f, BossRules.GetAttackPowerMultiplier(S, PhaseCfg()));
        }

        [Test]
        public void TickPhase_AtThreshold_StartsTransitionThenEndsAfterDuration()
        {
            FBossRuleConfig C = PhaseCfg();
            BossRuleState S = new BossRuleState();

            Assert.AreEqual(EBossPhaseEvent.TransitionStarted, BossRules.TickPhase(S, C, 0.6f, false, false, 10f));
            Assert.AreEqual(1, S.Phase);
            Assert.IsTrue(S.bPhaseTransitioning);

            Assert.AreEqual(EBossPhaseEvent.None, BossRules.TickPhase(S, C, 0.6f, false, false, 11.9f));
            Assert.IsTrue(S.bPhaseTransitioning, "연출 2초 동안 무적");

            Assert.AreEqual(EBossPhaseEvent.TransitionEnded, BossRules.TickPhase(S, C, 0.6f, false, false, 12f));
            Assert.IsFalse(S.bPhaseTransitioning);
        }

        [Test]
        public void TickPhase_HappensOnlyOnce()
        {
            FBossRuleConfig C = PhaseCfg();
            BossRuleState S = InPhaseTwo(C);
            Assert.AreEqual(EBossPhaseEvent.None, BossRules.TickPhase(S, C, 0.1f, false, false, 200f));
            Assert.AreEqual(1, S.Phase);
        }

        [Test]
        public void TickPhase_WhileAttackPlaying_WaitsUntilAttackEnds()
        {
            FBossRuleConfig C = PhaseCfg();
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(EBossPhaseEvent.None, BossRules.TickPhase(S, C, 0.5f, true, false, 10f));
            Assert.AreEqual(0, S.Phase);
            Assert.AreEqual(EBossPhaseEvent.TransitionStarted, BossRules.TickPhase(S, C, 0.5f, false, false, 11f));
        }

        [Test]
        public void TickPhase_WhileGroggy_WaitsUntilGroggyEnds()
        {
            FBossRuleConfig C = PhaseCfg();
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(EBossPhaseEvent.None, BossRules.TickPhase(S, C, 0.5f, false, true, 10f));
            Assert.AreEqual(EBossPhaseEvent.TransitionStarted, BossRules.TickPhase(S, C, 0.5f, false, false, 14f));
        }

        [Test]
        public void TickPhase_Dead_DoesNotTransition()
        {
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(EBossPhaseEvent.None, BossRules.TickPhase(S, PhaseCfg(), 0f, false, false, 10f));
            Assert.AreEqual(0, S.Phase);
        }

        [Test]
        public void TickPhase_NoPhasesConfigured_DoesNothing()
        {
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(EBossPhaseEvent.None, BossRules.TickPhase(S, Cfg, 0.1f, false, false, 10f));
            Assert.AreEqual(1f, BossRules.GetAttackPowerMultiplier(S, Cfg));
        }

        [Test]
        public void GetAttackPowerMultiplier_PhaseTwo_Returns1Point3()
        {
            FBossRuleConfig C = PhaseCfg();
            BossRuleState S = InPhaseTwo(C);
            Assert.AreEqual(1.3f, BossRules.GetAttackPowerMultiplier(S, C));
            Assert.AreEqual(66.3f, 30f * BossRules.GetAttackPowerMultiplier(S, C) * 1.7f, 0.001f);
        }

        [Test]
        public void TickAttack_DuringTransition_DoesNotAttack()
        {
            FBossRuleConfig C = PhaseCfg();
            BossRuleState S = new BossRuleState();
            BossRules.TickPhase(S, C, 0.6f, false, false, 10f);
            Assert.AreEqual(-1, BossRules.TickAttack(S, C, PhaseAttacks, 2f, false, 0f, 0f, 11f));
        }

        [Test]
        public void TickAttack_AfterTransition_FirstAttackIsFixed()
        {
            FBossRuleConfig C = PhaseCfg();
            BossRuleState S = InPhaseTwo(C);
            Assert.IsTrue(S.bPhaseFirstAttackPending);

            Assert.AreEqual(P07, BossRules.TickAttack(S, C, PhaseAttacks, 4f, false, 0f, 0f, 103f));
            Assert.IsFalse(S.bPhaseFirstAttackPending);
        }

        [Test]
        public void TickAttack_AfterTransition_OutOfFixedAttackRange_WaitsInsteadOfOtherAttack()
        {
            FBossRuleConfig C = PhaseCfg();
            BossRuleState S = InPhaseTwo(C);
            Assert.AreEqual(-1, BossRules.TickAttack(S, C, PhaseAttacks, 1f, false, 0f, 0f, 103f));
            Assert.AreEqual(-1, BossRules.TickAttack(S, C, PhaseAttacks, 7f, false, 0f, 0f, 104f));
            Assert.IsTrue(S.bPhaseFirstAttackPending);
            Assert.AreEqual(P07, BossRules.TickAttack(S, C, PhaseAttacks, 3f, false, 0f, 0f, 104.5f));
        }

        [Test]
        public void TickAttack_FixedFirstAttack_WaitLimitExpires_FallsBackToNormalSelection()
        {
            FBossRuleConfig C = PhaseCfg();
            BossRuleState S = InPhaseTwo(C);
            Assert.AreEqual(105f, S.PhaseFirstAttackDeadline, 0.0001f);

            Assert.AreEqual(-1, BossRules.TickAttack(S, C, PhaseAttacks, 1f, false, 0f, 0f, 104.9f));
            Assert.AreEqual(Melee0, BossRules.TickAttack(S, C, PhaseAttacks, 1f, false, 0f, 0f, 105f));
            Assert.IsFalse(S.bPhaseFirstAttackPending);
        }

        [Test]
        public void TickAttack_FixedFirstAttack_NoWaitLimit_WaitsForever()
        {
            FBossRuleConfig C = PhaseCfg();
            C.Phases[0].FirstAttackMaxWait = 0f;
            BossRuleState S = InPhaseTwo(C);
            Assert.AreEqual(-1, BossRules.TickAttack(S, C, PhaseAttacks, 1f, false, 0f, 0f, 1000f));
            Assert.IsTrue(S.bPhaseFirstAttackPending);
        }

        private static BossRuleState AfterFirstAttack()
        {
            BossRuleState S = new BossRuleState();
            CompleteAction(S, 2);
            return S;
        }

        [Test]
        public void TickEntryLunge_EnteringRange_RollUnderChance_LungesIgnoringInterval()
        {
            BossRuleState S = AfterFirstAttack();
            Assert.AreEqual(-1, BossRules.TickEntryLunge(S, Cfg, Attacks, 7f, false, 0f, 0f), "5m 밖");
            Assert.Less(20.3f, S.NextAttackTime, "공격 사이 간격이 남아 있다");

            int Index = BossRules.TickEntryLunge(S, Cfg, Attacks, 4.9f, false, 0.69f, 0f);
            Assert.AreEqual(Dash0, Index, "70% 안 → 돌진");
            Assert.AreEqual(Dash0, S.LastAttackIndex);
        }

        [Test]
        public void TickEntryLunge_EnteringRange_RollOverChance_KeepsApproaching()
        {
            BossRuleState S = AfterFirstAttack();
            BossRules.TickEntryLunge(S, Cfg, Attacks, 7f, false, 0f, 0f);
            Assert.AreEqual(-1, BossRules.TickEntryLunge(S, Cfg, Attacks, 4.9f, false, 0.7f, 0f), "나머지 30% → 계속 접근");
            Assert.AreEqual(-1, BossRules.TickEntryLunge(S, Cfg, Attacks, 4.5f, false, 0f, 0f), "들어온 순간 한 번만 판정");
        }

        [Test]
        public void TickEntryLunge_AlreadyInsideRange_DoesNothing()
        {
            BossRuleState S = AfterFirstAttack();
            Assert.AreEqual(-1, BossRules.TickEntryLunge(S, Cfg, Attacks, 4f, false, 0f, 0f));
            Assert.AreEqual(-1, BossRules.TickEntryLunge(S, Cfg, Attacks, 3f, false, 0f, 0f));
        }

        [Test]
        public void TickEntryLunge_BeforeFirstAttack_DoesNotLunge()
        {
            BossRuleState S = new BossRuleState();
            BossRules.TickEntryLunge(S, Cfg, Attacks, 7f, false, 0f, 0f);
            Assert.AreEqual(-1, BossRules.TickEntryLunge(S, Cfg, Attacks, 4.9f, false, 0f, 0f));
        }

        [Test]
        public void TickEntryLunge_WhileAttackPlayingOrTransitioning_DoesNotLunge()
        {
            BossRuleState S = AfterFirstAttack();
            BossRules.TickEntryLunge(S, Cfg, Attacks, 7f, false, 0f, 0f);
            Assert.AreEqual(-1, BossRules.TickEntryLunge(S, Cfg, Attacks, 4.9f, true, 0f, 0f), "공격 재생 중");

            FBossRuleConfig C = PhaseCfg();
            BossRuleState T = AfterFirstAttack();
            BossRules.TickEntryLunge(T, C, PhaseAttacks, 7f, false, 0f, 0f);
            BossRules.TickPhase(T, C, 0.5f, false, false, 30f);
            Assert.AreEqual(-1, BossRules.TickEntryLunge(T, C, PhaseAttacks, 4.9f, false, 0f, 0f), "전환 연출 중");
        }

        [Test]
        public void TickEntryLunge_ChanceZero_IsDisabled()
        {
            FBossRuleConfig Off = new FBossRuleConfig { EntryLungeChance = 0f };
            BossRuleState S = AfterFirstAttack();
            BossRules.TickEntryLunge(S, Off, Attacks, 7f, false, 0f, 0f);
            Assert.AreEqual(-1, BossRules.TickEntryLunge(S, Off, Attacks, 4.9f, false, 0f, 0f));
        }

        [Test]
        public void TickEntryLunge_PhaseTwo_CanPickPhaseTwoDash()
        {
            FBossRuleConfig C = PhaseCfg();
            BossRuleState S = InPhaseTwo(C);
            Assert.AreEqual(P07, BossRules.TickAttack(S, C, PhaseAttacks, 4f, false, 0f, 0f, 103f));
            BossRules.TickEntryLunge(S, C, PhaseAttacks, 7f, false, 0f, 0f);
            Assert.AreEqual(P07, BossRules.TickEntryLunge(S, C, PhaseAttacks, 4.9f, false, 0f, 0.9f));
        }

        [Test]
        public void IsWaitingForEngage_WaitEnabled_UntilEngaged()
        {
            FBossRuleConfig Wait = new FBossRuleConfig { bWaitsForEngage = true };
            BossRuleState S = new BossRuleState();
            Assert.IsTrue(BossRules.IsWaitingForEngage(S, Wait));

            Assert.IsTrue(BossRules.Engage(S), "첫 진입에 전투 시작");
            Assert.IsFalse(BossRules.IsWaitingForEngage(S, Wait));
            Assert.IsFalse(BossRules.Engage(S), "두 번째 진입은 시작으로 세지 않는다 (동시 진입 = 1회)");
        }

        [Test]
        public void IsWaitingForEngage_WaitDisabled_NeverWaits()
        {
            Assert.IsFalse(Cfg.bWaitsForEngage);
            Assert.IsFalse(BossRules.IsWaitingForEngage(new BossRuleState(), Cfg));
        }

        [Test]
        public void Reset_ReturnsToWaitingForEngage()
        {
            FBossRuleConfig Wait = new FBossRuleConfig { bWaitsForEngage = true };
            BossRuleState S = new BossRuleState();
            BossRules.Engage(S);
            S.Reset();
            Assert.IsTrue(BossRules.IsWaitingForEngage(S, Wait));
        }

        private static ProjectEXO.Gameplay.BossArena MakeArena(UnityEngine.Vector3 Center, UnityEngine.Vector3 Size, float Margin, float YawDegrees = 0f)
        {
            UnityEngine.GameObject Go = new UnityEngine.GameObject("TestArena");
            Go.transform.SetPositionAndRotation(Center, UnityEngine.Quaternion.Euler(0f, YawDegrees, 0f));
            ProjectEXO.Gameplay.BossArena Arena = Go.AddComponent<ProjectEXO.Gameplay.BossArena>();
            SerializedObject So = new SerializedObject(Arena);
            So.FindProperty("Size").vector3Value = Size;
            So.FindProperty("BossEdgeMargin").floatValue = Margin;
            So.ApplyModifiedPropertiesWithoutUndo();
            return Arena;
        }

        [Test]
        public void BossArena_Contains_InsideEdgeAndOutside()
        {
            ProjectEXO.Gameplay.BossArena Arena = MakeArena(new UnityEngine.Vector3(10f, 2f, 20f), new UnityEngine.Vector3(8f, 4f, 6f), 0.5f);
            try
            {
                Assert.IsTrue(Arena.Contains(new UnityEngine.Vector3(10f, 2f, 20f)));
                Assert.IsTrue(Arena.Contains(new UnityEngine.Vector3(14f, 2f, 23f)), "가장자리 포함");
                Assert.IsFalse(Arena.Contains(new UnityEngine.Vector3(14.1f, 2f, 20f)));
                Assert.IsFalse(Arena.Contains(new UnityEngine.Vector3(10f, 2f, 23.1f)));
                Assert.IsFalse(Arena.Contains(new UnityEngine.Vector3(10f, 4.5f, 20f)), "다른 층(높이 밖)");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(Arena.gameObject);
            }
        }

        [Test]
        public void BossArena_ClampMotion_StopsAtEdgeMargin_KeepsVertical()
        {
            ProjectEXO.Gameplay.BossArena Arena = MakeArena(new UnityEngine.Vector3(10f, 2f, 20f), new UnityEngine.Vector3(8f, 4f, 6f), 0.5f);
            try
            {
                UnityEngine.Vector3 Position = new UnityEngine.Vector3(13f, 2f, 20f);
                UnityEngine.Vector3 Inside = Arena.ClampMotion(Position, new UnityEngine.Vector3(0.3f, -0.1f, 0.2f));
                Assert.AreEqual(0.3f, Inside.x, 0.0001f, "구역 안 이동은 그대로");
                Assert.AreEqual(0.2f, Inside.z, 0.0001f);
                Assert.AreEqual(-0.1f, Inside.y, 0.0001f);

                UnityEngine.Vector3 Past = Arena.ClampMotion(Position, new UnityEngine.Vector3(2f, -0.1f, 0f));
                Assert.AreEqual(0.5f, Past.x, 0.0001f, "13 → 13.5까지만");
                Assert.AreEqual(-0.1f, Past.y, 0.0001f, "높이 이동(중력)은 그대로");

                UnityEngine.Vector3 Outside = Arena.ClampMotion(new UnityEngine.Vector3(16f, 2f, 20f), UnityEngine.Vector3.zero);
                Assert.AreEqual(-2.5f, Outside.x, 0.0001f, "구역 밖에 있으면 안쪽으로 끌어온다");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(Arena.gameObject);
            }
        }

        [Test]
        public void BossArena_Rotated_UsesLocalAxes()
        {
            ProjectEXO.Gameplay.BossArena Arena = MakeArena(UnityEngine.Vector3.zero, new UnityEngine.Vector3(8f, 4f, 2f), 0f, 90f);
            try
            {
                Assert.IsTrue(Arena.Contains(new UnityEngine.Vector3(0f, 0f, 3.9f)));
                Assert.IsFalse(Arena.Contains(new UnityEngine.Vector3(3.9f, 0f, 0f)));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(Arena.gameObject);
            }
        }

        private static void SetArenaStageAndPlayerMargin(ProjectEXO.Gameplay.BossArena Arena, UnityEngine.Vector2 StageCenter, UnityEngine.Vector2 StageSize, float PlayerMargin)
        {
            SerializedObject So = new SerializedObject(Arena);
            So.FindProperty("StageCenter").vector2Value = StageCenter;
            So.FindProperty("StageSize").vector2Value = StageSize;
            So.FindProperty("PlayerEdgeMargin").floatValue = PlayerMargin;
            So.ApplyModifiedPropertiesWithoutUndo();
        }

        [Test]
        public void BossArena_ContainsStage_UsesOffsetAndSize_AndIsOffWhenSizeZero()
        {
            ProjectEXO.Gameplay.BossArena Arena = MakeArena(new UnityEngine.Vector3(10f, 2f, 20f), new UnityEngine.Vector3(8f, 4f, 6f), 0.5f);
            try
            {
                Assert.IsFalse(Arena.bHasStage);
                Assert.IsFalse(Arena.ContainsStage(new UnityEngine.Vector3(10f, 2f, 20f)), "크기 0 = 우선 영역 없음");

                SetArenaStageAndPlayerMargin(Arena, new UnityEngine.Vector2(1f, 0f), new UnityEngine.Vector2(2f, 2f), 0.3f);
                Assert.IsTrue(Arena.ContainsStage(new UnityEngine.Vector3(11f, 2f, 20f)));
                Assert.IsTrue(Arena.ContainsStage(new UnityEngine.Vector3(12f, 2f, 21f)), "가장자리 포함");
                Assert.IsFalse(Arena.ContainsStage(new UnityEngine.Vector3(9.9f, 2f, 20f)));
                Assert.IsFalse(Arena.ContainsStage(new UnityEngine.Vector3(11f, 2f, 21.1f)));
                Assert.IsFalse(Arena.ContainsStage(new UnityEngine.Vector3(11f, 4.5f, 20f)), "다른 층(높이 밖)");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(Arena.gameObject);
            }
        }

        [Test]
        public void BossArena_ClampPlayerMotion_OnlyWhenLocked_AndOnlyForPlayersInside()
        {
            ProjectEXO.Gameplay.BossArena Arena = MakeArena(new UnityEngine.Vector3(10f, 2f, 20f), new UnityEngine.Vector3(8f, 4f, 6f), 0.5f);
            try
            {
                SetArenaStageAndPlayerMargin(Arena, UnityEngine.Vector2.zero, UnityEngine.Vector2.zero, 0.3f);
                UnityEngine.Vector3 Inside = new UnityEngine.Vector3(13f, 2f, 20f);
                UnityEngine.Vector3 Out = new UnityEngine.Vector3(2f, -0.1f, 0f);

                Assert.AreEqual(2f, ProjectEXO.Gameplay.BossArena.ClampPlayerMotion(Inside, Out).x, 0.0001f, "잠기지 않았으면 그대로 (전투 전·처치 후)");

                Arena.SetPlayersLocked(true);
                Arena.SetPlayersLocked(true);
                UnityEngine.Vector3 Clamped = ProjectEXO.Gameplay.BossArena.ClampPlayerMotion(Inside, Out);
                Assert.AreEqual(0.7f, Clamped.x, 0.0001f, "13 → 13.7까지만");
                Assert.AreEqual(-0.1f, Clamped.y, 0.0001f, "높이 이동(중력·점프)은 그대로");
                Assert.AreEqual(-3f, ProjectEXO.Gameplay.BossArena.ClampPlayerMotion(Inside, new UnityEngine.Vector3(-3f, 0f, 0f)).x, 0.0001f, "구역 안 이동은 그대로");

                UnityEngine.Vector3 Entering = ProjectEXO.Gameplay.BossArena.ClampPlayerMotion(new UnityEngine.Vector3(15f, 2f, 20f), new UnityEngine.Vector3(-2f, 0f, 0f));
                Assert.AreEqual(-2f, Entering.x, 0.0001f);

                UnityEngine.Vector3 Band = new UnityEngine.Vector3(13.9f, 2f, 20f);
                Assert.AreEqual(0f, ProjectEXO.Gameplay.BossArena.ClampPlayerMotion(Band, UnityEngine.Vector3.zero).x, 0.0001f);
                Assert.AreEqual(0f, ProjectEXO.Gameplay.BossArena.ClampPlayerMotion(Band, new UnityEngine.Vector3(1f, 0f, 0f)).x, 0.0001f);
                Assert.AreEqual(-1f, ProjectEXO.Gameplay.BossArena.ClampPlayerMotion(Band, new UnityEngine.Vector3(-1f, 0f, 0f)).x, 0.0001f);

                Arena.SetPlayersLocked(false);
                Assert.AreEqual(2f, ProjectEXO.Gameplay.BossArena.ClampPlayerMotion(Inside, Out).x, 0.0001f, "풀리면 다시 자유");

                Arena.SetPlayersLocked(true);
                UnityEngine.Object.DestroyImmediate(Arena.gameObject);
                Assert.AreEqual(2f, ProjectEXO.Gameplay.BossArena.ClampPlayerMotion(Inside, Out).x, 0.0001f);
            }
            finally
            {
                if (Arena != null)
                {
                    UnityEngine.Object.DestroyImmediate(Arena.gameObject);
                }
            }
        }

        [Test]
        public void MiniBoss01Data_LocksPlayersInArena_AndDoesNotRespawnAfterKill()
        {
            FBossRuleConfig Boss = MiniBoss01Config().Boss;
            Assert.IsTrue(Boss.bLocksPlayersInArena, "기획안 5-1: 보이지 않는 벽 (들어오기만 가능)");
            Assert.IsTrue(Boss.bNoRespawnAfterKill, "기획안 3장: 보스 리스폰 없음");
            Assert.IsFalse(new FBossRuleConfig().bLocksPlayersInArena, "기본값은 기존 동작");
            Assert.IsFalse(new FBossRuleConfig().bNoRespawnAfterKill, "기본값은 기존 동작");
        }

        [Test]
        public void MiniBoss01Data_WaitsForEngage()
        {
            Assert.IsTrue(MiniBoss01Config().Boss.bWaitsForEngage, "미니보스 1은 전투 구역에 플레이어가 들어오기 전까지 대기한다 (기획안 5-1)");
        }

        [Test]
        public void EnemyState_PhaseChange_IsValueEight_AndExistingValuesUnchanged()
        {
            Assert.AreEqual(0, (int)EEnemyState.Normal);
            Assert.AreEqual(1, (int)EEnemyState.Groggy);
            Assert.AreEqual(2, (int)EEnemyState.Dead);
            Assert.AreEqual(7, (int)EEnemyState.Stunned);
            Assert.AreEqual(8, (int)EEnemyState.PhaseChange);
            Assert.AreEqual(9, (int)EEnemyState.PreFight);
        }

        [Test]
        public void MiniBoss01Data_EntryLungeAndFirstAttackWait()
        {
            FEnemyCombatConfig C = MiniBoss01Config();
            Assert.AreEqual(5f, C.Boss.EntryLungeRange);
            Assert.AreEqual(0.7f, C.Boss.EntryLungeChance);
            Assert.AreEqual(3f, C.Boss.Phases[0].FirstAttackMaxWait);
        }

        [Test]
        public void SelectAttack_PhaseOne_ExcludesPhaseTwoAttacks()
        {
            for (int I = 0; I < 20; I++)
            {
                Assert.AreNotEqual(P08, BossRules.SelectAttack(PhaseAttacks, 2f, -1, false, 0, Cfg, I / 20f));
                Assert.AreNotEqual(P07, BossRules.SelectAttack(PhaseAttacks, 4f, -1, false, 0, Cfg, I / 20f));
            }
        }

        [Test]
        public void SelectAttack_PhaseTwo_IncludesPhaseTwoAttacksWithSameWeight()
        {
            Assert.AreEqual(P08, BossRules.SelectAttack(PhaseAttacks, 2f, -1, false, 1, Cfg, 0.9f));
            Assert.AreEqual(P07, BossRules.SelectAttack(PhaseAttacks, 4f, -1, false, 1, Cfg, 0.9f));
        }

        [Test]
        public void Reset_ReturnsToPhaseOne()
        {
            FBossRuleConfig C = PhaseCfg();
            BossRuleState S = InPhaseTwo(C);
            S.Reset();
            Assert.AreEqual(0, S.Phase);
            Assert.IsFalse(S.bPhaseTransitioning);
            Assert.IsFalse(S.bPhaseFirstAttackPending);
            Assert.AreEqual(1f, BossRules.GetAttackPowerMultiplier(S, C));
        }

        private static FEnemyCombatConfig MiniBoss01Config()
        {
            EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_MiniBoss01.asset");
            Assert.IsNotNull(Data, "DA_Enemy_MiniBoss01 에셋이 없습니다.");
            return Data.Config;
        }

        [Test]
        public void MiniBoss01Data_MatchesDesignNumbers()
        {
            FEnemyCombatConfig C = MiniBoss01Config();
            Assert.IsTrue(C.bUsesBossRules);
            Assert.IsFalse(C.bUsesMobRules);
            Assert.IsTrue(C.bUsesPosture);
            Assert.AreEqual(10000f, C.MaxHealth);
            Assert.AreEqual(100f, C.MaxPosture);
            Assert.AreEqual(4.5f, C.MoveSpeed);
            Assert.AreEqual(2f, C.Boss.WalkSpeed);
            Assert.AreEqual(5f, C.Boss.WalkWithinRange);
            Assert.AreEqual(0.7f, C.Boss.AttackIntervalMin);
            Assert.AreEqual(1.2f, C.Boss.AttackIntervalMax);
            Assert.AreEqual(0.5f, C.Boss.RepeatWeightScale);
            Assert.AreEqual(120f, C.Boss.BackHitArcDegrees);
            Assert.AreEqual(4f, C.Rules.GroggyDuration);
            Assert.AreEqual(2f, C.Rules.StateMultiplierGroggy);
            Assert.AreEqual(0f, C.ParriedStaggerDuration, "반격에 막혀도 행동은 계속 (11/12 회의)");
            Assert.IsNotNull(C.UnparryableWarningSprite);
        }

        [Test]
        public void MiniBoss01Data_PostureIsCoopOnly_WithTable()
        {
            FCoopRuleConfig R = MiniBoss01Config().Rules;
            Assert.IsFalse(R.bSoloHitsBuildGroggy);
            Assert.IsTrue(R.bUsePostureTable);
            Assert.AreEqual(10f, R.PostureDamageNoPrimary);
            Assert.AreEqual(20f, R.PostureDamageOnePrimary);
            Assert.AreEqual(50f, R.PostureDamageTwoPrimary);
        }

        [Test]
        public void MiniBoss01Data_PhaseTwo_PointsAtPhaseTwoDash()
        {
            FEnemyCombatConfig C = MiniBoss01Config();
            Assert.AreEqual(1, C.Boss.Phases.Length);
            FBossPhaseConfig Phase = C.Boss.Phases[0];
            Assert.AreEqual(0.6f, Phase.HealthRatioThreshold);
            Assert.AreEqual(2f, Phase.TransitionDuration);
            Assert.AreEqual(1.3f, Phase.AttackPowerMultiplier);

            Assert.That(Phase.FirstAttackIndex, Is.InRange(0, C.Attacks.Length - 1), "전환 후 첫 공격 번호가 공격 목록 안이어야 합니다.");
            FEnemyAttackDefinition First = C.Attacks[Phase.FirstAttackIndex];
            Assert.AreEqual("MB1_P07", First.Name);
            Assert.AreEqual(1, First.MinPhase);
        }

        [TestCase(0, "MB1_P01", 0f, 2.5f, 24f, 3, true, true, false, 0, 0f)]
        [TestCase(1, "MB1_P02", 0f, 2.5f, 25.5f, 3, true, true, false, 0, 0f)]
        [TestCase(2, "MB1_P03", 2.5f, 5f, 51f, 1, false, false, true, 0, 2f)]
        [TestCase(3, "MB1_P04", 2.5f, 5f, 51f, 1, false, false, true, 0, 2f)]
        [TestCase(4, "MB1_P05", 0f, 2.5f, 28.5f, 1, true, true, false, 0, 1f)]
        [TestCase(5, "MB1_P06", 0f, 2.5f, 28.5f, 1, true, true, false, 0, 1f)]
        [TestCase(6, "MB1_P07", 2.5f, 5f, 51f, 1, false, false, true, 1, 2f)]
        [TestCase(7, "MB1_P08", 0f, 2.5f, 30.9f, 1, true, true, false, 1, 1f)]
        public void MiniBoss01Data_Attack_MatchesDesignTable(int Index, string Name, float MinRange, float MaxRange, float Damage, int Hits, bool bParryable, bool bGuardable, bool bExcludedFirst, int MinPhase, float Knockback)
        {
            FEnemyCombatConfig C = MiniBoss01Config();
            Assert.AreEqual(8, C.Attacks.Length);
            FEnemyAttackDefinition A = C.Attacks[Index];
            Assert.AreEqual(Name, A.Name);
            Assert.AreEqual(MinRange, A.MinRange);
            Assert.AreEqual(MaxRange, A.Range);
            Assert.AreEqual(Damage, A.Damage, 0.001f);
            Assert.AreEqual(Hits, A.Hits);
            Assert.AreEqual(bParryable, A.bParryable);
            Assert.AreEqual(bGuardable, A.bGuardable);
            Assert.AreEqual(bExcludedFirst, A.bExcludedFromFirstAttack);
            Assert.AreEqual(MinPhase, A.MinPhase);
            Assert.AreEqual(Knockback, A.Knockback);
            Assert.AreEqual(1f, A.Weight, "기본 가중치 모두 같음 (5-3)");
            Assert.Greater(A.Windup + A.Active + A.Recovery, 0f);
        }

        [Test]
        public void MiniBoss01Data_SelectAttack_UsesRealAttackList()
        {
            FEnemyCombatConfig C = MiniBoss01Config();
            Assert.AreEqual(-1, BossRules.SelectAttack(C.Attacks, 4f, -1, true, 0, C.Boss, 0.5f));
            for (int I = 0; I < 20; I++)
            {
                CollectionAssert.Contains(new[] { 0, 1, 4, 5 }, BossRules.SelectAttack(C.Attacks, 2f, -1, false, 0, C.Boss, I / 20f));
                CollectionAssert.Contains(new[] { 2, 3 }, BossRules.SelectAttack(C.Attacks, 4f, -1, false, 0, C.Boss, I / 20f));
                CollectionAssert.Contains(new[] { 2, 3, 6 }, BossRules.SelectAttack(C.Attacks, 4f, -1, false, 1, C.Boss, I / 20f));
            }
        }

        [Test]
        public void MiniBoss01Prefab_IsEnemyVariant_ReferencingMiniBossData()
        {
            UnityEngine.GameObject Prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Enemy_MiniBoss01.prefab");
            Assert.IsNotNull(Prefab, "PF_Enemy_MiniBoss01 프리팹이 없습니다.");
            Assert.AreEqual(PrefabAssetType.Variant, PrefabUtility.GetPrefabAssetType(Prefab));

            SerializedObject Brain = new SerializedObject(Prefab.GetComponent<ProjectEXO.Gameplay.EnemyBrain>());
            EnemyCombatData Data = Brain.FindProperty("Data").objectReferenceValue as EnemyCombatData;
            Assert.IsNotNull(Data, "EnemyBrain.Data");
            Assert.AreEqual("DA_Enemy_MiniBoss01", Data.name);
            Assert.IsTrue(Data.Config.bUsesBossRules);
        }

        [Test]
        public void MiniBoss01Prefab_BladeReachCoversMeleeBand()
        {
            UnityEngine.GameObject Prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Enemy_MiniBoss01.prefab");
            SerializedObject Trace = new SerializedObject(Prefab.GetComponentInChildren<ProjectEXO.Gameplay.WeaponTrace>(true));
            float Reach = Trace.FindProperty("BladeLength").floatValue + Trace.FindProperty("BladeRadius").floatValue;
            FEnemyCombatConfig C = MiniBoss01Config();

            float MeleeMax = 0f;
            foreach (FEnemyAttackDefinition A in C.Attacks)
            {
                if (A.LungeDistance <= 0f) MeleeMax = UnityEngine.Mathf.Max(MeleeMax, A.Range);
            }

            Assert.GreaterOrEqual(Reach + 0.3f, MeleeMax, "칼 궤적이 근접 사거리 상한(" + MeleeMax + "m)에 닿지 않습니다.");
            Assert.Greater(Reach, C.StopDistance, "멈추는 거리에서 칼 궤적이 닿지 않습니다.");

            UnityEngine.GameObject Base = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Enemy.prefab");
            SerializedObject BaseTrace = new SerializedObject(Base.GetComponentInChildren<ProjectEXO.Gameplay.WeaponTrace>(true));
            Assert.AreEqual(1.1f, BaseTrace.FindProperty("BladeLength").floatValue, "공용 PF_Enemy의 칼 길이는 바꾸지 않는다 (금군·훈련 보스 공용)");

            UnityEngine.Transform Origin = Trace.FindProperty("BladeBase").objectReferenceValue as UnityEngine.Transform;
            Assert.IsNotNull(Origin, "판정 기준점(BladeBase)");
            Assert.AreSame(Prefab.transform, Origin.parent, "판정 기준점은 루트 바로 아래 고정 마커여야 한다 — 모델 배율·동작에 따라 높이가 바뀌지 않게.");
            Assert.AreEqual(0f, Origin.localPosition.x, 0.001f, "판정 기준점은 몸 중심선 위에 있어야 한다.");
            Assert.AreEqual(0f, Origin.localPosition.z, 0.001f, "판정 기준점은 몸 중심선 위에 있어야 한다.");
            UnityEngine.CharacterController PlayerBody = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Player.prefab").GetComponent<UnityEngine.CharacterController>();
            Assert.That(Origin.localPosition.y, Is.InRange(PlayerBody.height * 0.3f, PlayerBody.height * 0.8f), "판정 높이는 플레이어 몸통 높이여야 한다 — 보스가 커져도 플레이어 머리 위로 지나가지 않게.");
            Assert.IsNull(Trace.FindProperty("BladeTip").objectReferenceValue, "칼끝 마커가 없어야 '기준점에서 정면으로 BladeLength' 판정이 된다.");
            Assert.AreEqual(1f, Trace.FindProperty("ForwardBias").floatValue, "판정 방향은 항상 보스 정면이어야 한다.");
        }

        [Test]
        public void MiniBoss01Data_LungeTraceLength_ReachesStopDistanceNearBodyFront()
        {
            UnityEngine.GameObject Prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Enemy_MiniBoss01.prefab");
            float BladeRadius = new SerializedObject(Prefab.GetComponentInChildren<ProjectEXO.Gameplay.WeaponTrace>(true)).FindProperty("BladeRadius").floatValue;
            float BodyFront = Prefab.GetComponentInChildren<ProjectEXO.Gameplay.Hurtbox>(true).GetComponent<UnityEngine.CapsuleCollider>().radius;
            UnityEngine.GameObject Player = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Player.prefab");
            float PlayerRadius = Player.GetComponentInChildren<ProjectEXO.Gameplay.Hurtbox>(true).GetComponent<UnityEngine.CapsuleCollider>().radius;
            FEnemyCombatConfig C = MiniBoss01Config();

            FEnemyAttackDefinition Charge = System.Array.Find(C.Attacks, A => A.Name == "MB1_P03");
            Assert.IsNotNull(Charge, "MB1_P03");
            Assert.Greater(Charge.TraceLength, 0f, "돌진 P03은 몸으로 부딪는 동작이라 판정 길이를 따로 줄여야 한다 — 프리팹 길이(근접 사거리)를 쓰면 몸보다 약 1.4m 앞에서 맞는다.");

            foreach (FEnemyAttackDefinition A in C.Attacks)
            {
                Assert.GreaterOrEqual(A.TraceLength, 0f, A.Name);
                if (A.TraceLength <= 0f || A.LungeDistance <= 0f)
                {
                    continue;
                }

                float Reach = A.TraceLength + BladeRadius;
                Assert.GreaterOrEqual(Reach + PlayerRadius, C.StopDistance + 0.1f, A.Name + ": 돌진은 멈추는 거리(" + C.StopDistance + "m)에서 멈추므로 판정이 거기까지 닿아야 가만히 선 플레이어도 맞는다.");
                Assert.LessOrEqual(Reach - BodyFront, 1.0f, A.Name + ": 판정 끝이 몸 앞면보다 1m 넘게 나가면 허공에서 맞아 보인다.");
            }
        }

        [Test]
        public void EnemyData_TraceLength_OnlyMiniBoss01OverridesPrefabLength()
        {
            foreach (string Guid in AssetDatabase.FindAssets("t:EnemyCombatData"))
            {
                EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(AssetDatabase.GUIDToAssetPath(Guid));
                if (Data == null || Data.name == "DA_Enemy_MiniBoss01")
                {
                    continue;
                }

                foreach (FEnemyAttackDefinition A in Data.Config.Attacks)
                {
                    Assert.AreEqual(0f, A.TraceLength, Data.name + "/" + A.Name + ": 공용 적 데이터는 프리팹 판정 길이를 그대로 쓴다 (금군·훈련 보스 동작 유지).");
                }
            }
        }

        private static float AuthoredModelHeight(UnityEngine.Animator Model)
        {
            UnityEngine.GameObject Source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(Model.gameObject);
            Assert.IsNotNull(Source, Model.name + ": 모델 원본(FBX)을 찾지 못했습니다.");
            float Top = 0f;
            foreach (UnityEngine.SkinnedMeshRenderer Renderer in Source.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true))
            {
                Top = UnityEngine.Mathf.Max(Top, Renderer.bounds.max.y);
            }

            return Top;
        }

        private static bool IsActiveInPrefab(UnityEngine.Transform Node, UnityEngine.Transform Root)
        {
            for (UnityEngine.Transform T = Node; T != null && T != Root; T = T.parent)
            {
                if (!T.gameObject.activeSelf) return false;
            }

            return true;
        }

        [Test]
        public void MiniBoss01Prefab_BodySize_MatchesBodyHeight()
        {
            UnityEngine.GameObject Prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Enemy_MiniBoss01.prefab");
            FEnemyCombatConfig C = MiniBoss01Config();
            float Height = C.BodyHeight;
            Assert.Greater(Height, 0f, "DA_Enemy_MiniBoss01.BodyHeight가 비었습니다.");
            Assert.AreEqual(UnityEngine.Vector3.one, Prefab.transform.localScale, "루트 배율은 1이어야 한다 — 크기는 모델 자식 배율로만 바꾼다.");

            UnityEngine.Animator Model = Prefab.GetComponent<ProjectEXO.Gameplay.EnemyAnimatorDriver>().Animator;
            Assert.IsNotNull(Model, "EnemyAnimatorDriver.TargetAnimator");
            Assert.IsTrue(IsActiveInPrefab(Model.transform, Prefab.transform), Model.name + ": 쓰는 모델이 꺼져 있습니다.");
            foreach (UnityEngine.Animator Other in Prefab.GetComponentsInChildren<UnityEngine.Animator>(true))
            {
                if (Other != Model) Assert.IsFalse(IsActiveInPrefab(Other.transform, Prefab.transform), Other.name + ": 쓰지 않는 모델은 꺼 둔다.");
            }

            UnityEngine.Vector3 Scale = Model.transform.localScale;
            Assert.AreEqual(Scale.x, Scale.y, 0.0001f, "모델 배율은 균등해야 한다.");
            Assert.AreEqual(Scale.x, Scale.z, 0.0001f, "모델 배율은 균등해야 한다.");
            Assert.AreEqual(Height, Model.transform.lossyScale.y * AuthoredModelHeight(Model), 0.01f, "모델 키가 BodyHeight와 다릅니다 — 메뉴 ProjectEXO/Enemy/몸 크기 맞추기를 실행하세요.");

            UnityEngine.CharacterController Body = Prefab.GetComponent<UnityEngine.CharacterController>();
            Assert.AreEqual(Height, Body.height, 0.01f, "이동 캡슐 높이 = BodyHeight");
            Assert.AreEqual(Height * 0.5f, Body.center.y, 0.01f, "이동 캡슐은 발바닥부터 머리까지");
            UnityEngine.CharacterController PlayerBody = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Player.prefab").GetComponent<UnityEngine.CharacterController>();
            Assert.Greater(Body.radius, PlayerBody.radius, "보스 이동 캡슐이 플레이어보다 가늘다.");

            UnityEngine.CapsuleCollider Hurt = Prefab.GetComponentInChildren<ProjectEXO.Gameplay.Hurtbox>(true).GetComponent<UnityEngine.CapsuleCollider>();
            Assert.AreEqual(Height, Hurt.height, 0.01f, "피격 캡슐 높이 = BodyHeight (머리까지 맞아야 한다)");
            Assert.AreEqual(Height * 0.5f, Hurt.center.y, 0.01f);
            Assert.GreaterOrEqual(Hurt.radius, Body.radius, "피격 캡슐이 이동 캡슐보다 작으면 몸 가장자리가 맞지 않는다.");

            float Aim = new SerializedObject(Prefab.GetComponent<ProjectEXO.Gameplay.LockOnTarget>()).FindProperty("AimHeight").floatValue;
            Assert.That(Aim, Is.InRange(Height * 0.4f, Height * 0.9f), "락온 높이는 몸통이어야 한다.");
            Assert.Greater(C.UnparryableWarningHeight, Height, "반격 불가 경고는 머리 위에 떠야 한다.");

            UnityEngine.CharacterController SharedBody = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Enemy.prefab").GetComponent<UnityEngine.CharacterController>();
            Assert.AreEqual(1.8f, SharedBody.height, 0.001f, "공용 PF_Enemy(금군·훈련 보스)의 이동 캡슐은 바꾸지 않는다.");
        }

        [Test]
        public void MiniBoss01Data_AttackClips_AreInEnemyController()
        {
            UnityEngine.GameObject Prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Enemy_MiniBoss01.prefab");
            UnityEngine.Animator Animator = Prefab.GetComponentInChildren<UnityEngine.Animator>(true);
            Assert.IsNotNull(Animator);
            UnityEngine.AnimationClip[] Clips = Animator.runtimeAnimatorController.animationClips;

            foreach (FEnemyAttackDefinition A in MiniBoss01Config().Attacks)
            {
                Assert.IsNotNull(A.Clip, A.Name + ": Clip 참조가 비었습니다.");
                CollectionAssert.Contains(Clips, A.Clip, A.Name + ": 클립이 프리팹의 애니메이터 컨트롤러에 없습니다.");
            }
        }

        [Test]
        public void MiniBoss01Data_AttackTriggers_PointAtStatePlayingTheSameClip()
        {
            UnityEngine.GameObject Prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Enemy_MiniBoss01.prefab");
            UnityEngine.Animator Animator = Prefab.GetComponentInChildren<UnityEngine.Animator>(true);
            UnityEditor.Animations.AnimatorController Controller = Animator.runtimeAnimatorController as UnityEditor.Animations.AnimatorController;
            Assert.IsNotNull(Controller, "미니보스 1 프리팹의 애니메이터 컨트롤러");
            Assert.IsTrue(Animator.avatar != null && Animator.avatar.isValid && Animator.avatar.isHuman, "미니보스 1 모델은 Humanoid 아바타여야 한다 (Killer Doll 클립 리타겟)");

            foreach (FEnemyAttackDefinition A in MiniBoss01Config().Attacks)
            {
                bool bHasTrigger = false;
                foreach (UnityEngine.AnimatorControllerParameter P in Controller.parameters)
                {
                    bHasTrigger |= P.name == A.AnimatorTrigger && P.type == UnityEngine.AnimatorControllerParameterType.Trigger;
                }

                Assert.IsTrue(bHasTrigger, A.Name + ": 트리거 '" + A.AnimatorTrigger + "'가 컨트롤러에 없습니다.");

                UnityEngine.Motion StateMotion = null;
                foreach (UnityEditor.Animations.ChildAnimatorState S in Controller.layers[0].stateMachine.states)
                {
                    if (S.state.name == A.AnimatorTrigger) StateMotion = S.state.motion;
                }

                Assert.AreSame(A.Clip, StateMotion, A.Name + ": 상태 '" + A.AnimatorTrigger + "'가 재생하는 클립이 데이터의 Clip과 다릅니다.");

                if (A.LungeDistance > 0f)
                {
                    AnimationClipSettings Settings = AnimationUtility.GetAnimationClipSettings(A.Clip);
                    Assert.IsFalse(Settings.loopTime, A.Name + ": 돌진 클립은 반복 재생이 꺼져 있어야 한다.");
                    Assert.IsFalse(Settings.loopBlendPositionXZ, A.Name + ": 돌진 이동은 코드(LungeDistance)가 하므로 클립의 수평 이동을 포즈에 굽지 않는다.");
                }
            }
        }

        [Test]
        public void MiniBoss01Controller_WalkBlendThreshold_MatchesWalkSpeedRatio()
        {
            UnityEngine.GameObject Prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Enemy_MiniBoss01.prefab");
            UnityEditor.Animations.AnimatorController Controller = Prefab.GetComponentInChildren<UnityEngine.Animator>(true).runtimeAnimatorController as UnityEditor.Animations.AnimatorController;
            Assert.IsNotNull(Controller);
            UnityEditor.Animations.BlendTree Tree = Controller.layers[0].stateMachine.defaultState.motion as UnityEditor.Animations.BlendTree;
            Assert.IsNotNull(Tree, "기본 상태는 이동 블렌드 트리여야 한다.");
            Assert.AreEqual(ProjectEXO.Gameplay.EnemyAnimatorDriver.SpeedParameter, Tree.blendParameter);

            UnityEditor.Animations.ChildMotion[] Children = Tree.children;
            Assert.AreEqual(3, Children.Length, "대기 · 걷기 · 추적");
            FEnemyCombatConfig C = MiniBoss01Config();
            Assert.AreEqual(0f, Children[0].threshold, 0.001f);
            Assert.AreEqual(C.Boss.WalkSpeed / C.MoveSpeed, Children[1].threshold, 0.001f, "걷기 블렌드 위치 = WalkSpeed ÷ MoveSpeed");
            Assert.AreEqual(1f, Children[2].threshold, 0.001f);
            foreach (UnityEditor.Animations.ChildMotion Child in Children)
            {
                UnityEngine.AnimationClip Clip = Child.motion as UnityEngine.AnimationClip;
                Assert.IsNotNull(Clip, "이동 블렌드에 빈 칸이 있습니다.");
                Assert.IsTrue(AnimationUtility.GetAnimationClipSettings(Clip).loopTime, Clip.name + ": 이동 클립은 반복 재생이 켜져 있어야 한다.");
            }
        }

        [Test]
        public void MiniBoss01Controller_WalkClipFootSpeed_MatchesWalkSpeed()
        {
            UnityEngine.GameObject Prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Enemy_MiniBoss01.prefab");
            UnityEngine.Animator PrefabAnimator = Prefab.GetComponentInChildren<UnityEngine.Animator>(true);
            UnityEditor.Animations.AnimatorController Controller = PrefabAnimator.runtimeAnimatorController as UnityEditor.Animations.AnimatorController;
            UnityEditor.Animations.BlendTree Tree = Controller.layers[0].stateMachine.defaultState.motion as UnityEditor.Animations.BlendTree;
            Assert.IsNotNull(Tree, "기본 상태는 이동 블렌드 트리여야 한다.");
            UnityEditor.Animations.ChildMotion Walk = Tree.children[1];
            UnityEngine.AnimationClip Clip = Walk.motion as UnityEngine.AnimationClip;
            Assert.IsNotNull(Clip, "걷기 칸이 비어 있습니다.");

            UnityEngine.GameObject Model = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(AssetDatabase.GetAssetPath(PrefabAnimator.avatar));
            Assert.IsNotNull(Model, "보스 아바타의 모델 파일을 찾지 못했습니다.");
            UnityEngine.GameObject Instance = UnityEngine.Object.Instantiate(Model);
            Instance.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
            try
            {
                Clip.SampleAnimation(Instance, 0f);
                UnityEngine.Vector3 Start = Instance.transform.position;
                Clip.SampleAnimation(Instance, Clip.length);
                UnityEngine.Vector3 Delta = Instance.transform.position - Start;

                FEnemyCombatConfig C = MiniBoss01Config();
                float ModelScale = PrefabAnimator.transform.lossyScale.z;
                float FootSpeed = Delta.z * ModelScale / Clip.length * Walk.timeScale;
                Assert.AreEqual(C.Boss.WalkSpeed, FootSpeed, C.Boss.WalkSpeed * 0.05f,
                    Clip.name + ": 걷기 클립의 발 속도(전진 " + Delta.z.ToString("F2") + "m ÷ " + Clip.length.ToString("F2") + "초 × 재생 속도 " + Walk.timeScale + ")가 WalkSpeed와 5% 넘게 다릅니다.");
                Assert.Less(UnityEngine.Mathf.Abs(Delta.x), Delta.z * 0.05f, Clip.name + ": 걷기 클립이 옆으로 이동합니다 — 보스는 정면으로 걷는다.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(Instance);
            }
        }

        [Test]
        public void MiniBoss01Controller_ChaseClipFootSpeed_MatchesMoveSpeed()
        {
            UnityEngine.GameObject Prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Enemy_MiniBoss01.prefab");
            UnityEngine.Animator PrefabAnimator = Prefab.GetComponentInChildren<UnityEngine.Animator>(true);
            UnityEditor.Animations.AnimatorController Controller = PrefabAnimator.runtimeAnimatorController as UnityEditor.Animations.AnimatorController;
            UnityEditor.Animations.BlendTree Tree = Controller.layers[0].stateMachine.defaultState.motion as UnityEditor.Animations.BlendTree;
            Assert.IsNotNull(Tree, "기본 상태는 이동 블렌드 트리여야 한다.");
            UnityEditor.Animations.ChildMotion Chase = Tree.children[Tree.children.Length - 1];
            Assert.AreEqual(1f, Chase.threshold, 1e-4f, "추적 칸은 블렌드 위치 1(= MoveSpeed)이어야 한다.");
            UnityEngine.AnimationClip Clip = Chase.motion as UnityEngine.AnimationClip;
            Assert.IsNotNull(Clip, "추적 칸이 비어 있습니다.");

            UnityEngine.GameObject Model = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(AssetDatabase.GetAssetPath(PrefabAnimator.avatar));
            Assert.IsNotNull(Model, "보스 아바타의 모델 파일을 찾지 못했습니다.");
            UnityEngine.GameObject Instance = UnityEngine.Object.Instantiate(Model);
            Instance.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
            try
            {
                Clip.SampleAnimation(Instance, 0f);
                UnityEngine.Vector3 Start = Instance.transform.position;
                Clip.SampleAnimation(Instance, Clip.length);
                UnityEngine.Vector3 Delta = Instance.transform.position - Start;

                FEnemyCombatConfig C = MiniBoss01Config();
                float ModelScale = PrefabAnimator.transform.lossyScale.z;
                float FootSpeed = Delta.z * ModelScale / Clip.length * Chase.timeScale;
                Assert.AreEqual(C.MoveSpeed, FootSpeed, C.MoveSpeed * 0.05f,
                    Clip.name + ": 추적 클립의 발 속도(전진 " + Delta.z.ToString("F2") + "m ÷ " + Clip.length.ToString("F2") + "초 × 재생 속도 " + Chase.timeScale + ")가 MoveSpeed와 5% 넘게 다릅니다.");
                Assert.Less(UnityEngine.Mathf.Abs(Delta.x), Delta.z * 0.05f, Clip.name + ": 추적 클립이 옆으로 이동합니다 — 보스는 정면으로 달린다.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(Instance);
            }
        }

        [Test]
        public void MiniBoss01Controller_LocomotionClips_HeadJitterBelowLimit()
        {
            const float FrameSeconds = 1f / 60f;
            const int WarmupFrames = 30, SampleFrames = 240, Window = 3;
            const float MaxHeadJitterDegrees = 8f;

            UnityEngine.GameObject Prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Enemy_MiniBoss01.prefab");
            UnityEngine.Animator PrefabAnimator = Prefab.GetComponentInChildren<UnityEngine.Animator>(true);
            UnityEditor.Animations.AnimatorController Controller = PrefabAnimator.runtimeAnimatorController as UnityEditor.Animations.AnimatorController;
            UnityEditor.Animations.BlendTree Tree = Controller.layers[0].stateMachine.defaultState.motion as UnityEditor.Animations.BlendTree;
            Assert.IsNotNull(Tree, "기본 상태는 이동 블렌드 트리여야 한다.");

            foreach (UnityEditor.Animations.ChildMotion Child in Tree.children)
            {
                UnityEngine.AnimationClip Clip = Child.motion as UnityEngine.AnimationClip;
                Assert.IsNotNull(Clip, "이동 블렌드 트리에 빈 칸이 있습니다.");

                UnityEngine.GameObject Instance = UnityEngine.Object.Instantiate(PrefabAnimator.gameObject);
                Instance.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
                UnityEngine.Playables.PlayableGraph Graph = UnityEngine.Playables.PlayableGraph.Create();
                try
                {
                    UnityEngine.Animator Animator = Instance.GetComponent<UnityEngine.Animator>();
                    Animator.runtimeAnimatorController = null;
                    Animator.applyRootMotion = false;
                    Graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
                    UnityEngine.Animations.AnimationPlayableOutput Output = UnityEngine.Animations.AnimationPlayableOutput.Create(Graph, "Locomotion", Animator);
                    UnityEngine.Animations.AnimationClipPlayable Playable = UnityEngine.Animations.AnimationClipPlayable.Create(Graph, Clip);
                    UnityEngine.Playables.PlayableExtensions.SetSpeed(Playable, (double)Child.timeScale);
                    UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(Output, Playable);
                    Graph.Play();

                    UnityEngine.Transform Head = Animator.GetBoneTransform(UnityEngine.HumanBodyBones.Head);
                    Assert.IsNotNull(Head, "보스 아바타에 Head 뼈가 없습니다.");
                    for (int I = 0; I < WarmupFrames; I++) Graph.Evaluate(FrameSeconds);
                    UnityEngine.Quaternion[] Rotations = new UnityEngine.Quaternion[SampleFrames];
                    for (int I = 0; I < SampleFrames; I++)
                    {
                        Graph.Evaluate(FrameSeconds);
                        Rotations[I] = UnityEngine.Quaternion.Inverse(Instance.transform.rotation) * Head.rotation;
                    }

                    double SquareSum = 0;
                    int Count = 0;
                    for (int I = Window; I < SampleFrames - Window; I++)
                    {
                        UnityEngine.Quaternion Smooth = UnityEngine.Quaternion.Slerp(Rotations[I - Window], Rotations[I + Window], 0.5f);
                        float Angle = UnityEngine.Quaternion.Angle(Smooth, Rotations[I]);
                        SquareSum += Angle * Angle;
                        Count++;
                    }

                    float Jitter = (float)System.Math.Sqrt(SquareSum / Count);
                    Assert.LessOrEqual(Jitter, MaxHeadJitterDegrees,
                        Clip.name + " ×" + Child.timeScale + ": 머리 떨림(0.1초 평균 대비 RMS) " + Jitter.ToString("F1") + "°가 상한 " + MaxHeadJitterDegrees + "°를 넘습니다 — 전투 중 상체가 진동해 보인다.");
                }
                finally
                {
                    Graph.Destroy();
                    UnityEngine.Object.DestroyImmediate(Instance);
                }
            }
        }

        [Test]
        public void MiniBoss01Prefab_ModelAndHansam_AreVisualOnly()
        {
            UnityEngine.GameObject Prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Enemy_MiniBoss01.prefab");
            UnityEngine.Animator Model = Prefab.GetComponent<ProjectEXO.Gameplay.EnemyAnimatorDriver>().Animator;
            UnityEditor.SerializedObject TraceObject = new UnityEditor.SerializedObject(Prefab.GetComponent<ProjectEXO.Gameplay.WeaponTrace>());

            int Hansam = 0;
            foreach (UnityEngine.SkinnedMeshRenderer Renderer in Model.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true))
            {
                if (!Renderer.name.StartsWith("SM_Hanbok_Hansam")) continue;
                Hansam++;
                Assert.IsNotNull(Renderer.sharedMesh, Renderer.name + ": 메시가 비어 있습니다.");
                Assert.IsNotNull(Renderer.sharedMaterial, Renderer.name + ": 머티리얼이 비어 있습니다.");
            }

            Assert.Greater(Hansam, 0, "새 모델에 한삼 메시(SM_Hanbok_Hansam_*)가 없습니다.");
            Assert.IsEmpty(Model.GetComponentsInChildren<UnityEngine.Collider>(true), Model.name + ": 모델은 모습용이라 충돌체를 두지 않는다 (충돌·피격은 루트 캡슐).");

            UnityEditor.SerializedProperty Property = TraceObject.GetIterator();
            while (Property.NextVisible(true))
            {
                if (Property.propertyType != UnityEditor.SerializedPropertyType.ObjectReference) continue;
                UnityEngine.Transform Referenced = Property.objectReferenceValue as UnityEngine.Transform;
                Assert.IsFalse(Referenced != null && Referenced.IsChildOf(Model.transform), "WeaponTrace." + Property.name + "가 모델 안을 가리킵니다 — 판정은 루트의 고정 마커 기준이어야 한다.");
            }
        }

        [Test]
        public void MiniBoss01Prefab_SpringChains_MatchTestPrefabOnActiveModel()
        {
            UnityEngine.GameObject Prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Enemy_MiniBoss01.prefab");
            UnityEngine.GameObject TestPrefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Art/Characters/MiniBoss_01/_Test/PF_MiniBoss01_SpringTest.prefab");
            Assert.IsNotNull(TestPrefab, "흔들림 테스트 프리팹이 없습니다.");
            UnityEngine.Animator Model = Prefab.GetComponent<ProjectEXO.Gameplay.EnemyAnimatorDriver>().Animator;
            Assert.IsTrue(Model.gameObject.activeSelf, "보스 모델이 꺼져 있습니다.");

            ProjectEXO.Gameplay.SpringChain[] Springs = Model.GetComponents<ProjectEXO.Gameplay.SpringChain>();
            ProjectEXO.Gameplay.SpringChain[] Sources = TestPrefab.GetComponents<ProjectEXO.Gameplay.SpringChain>();
            Assert.AreEqual(Sources.Length, Springs.Length, "보스 모델의 흔들림 수가 테스트 프리팹과 다릅니다 (머리·치마·한삼 왼쪽·오른쪽).");
            Assert.AreEqual(Springs.Length, Prefab.GetComponentsInChildren<ProjectEXO.Gameplay.SpringChain>(true).Length, "흔들림은 보스 모델 오브젝트에만 둔다.");

            for (int S = 0; S < Springs.Length; S++)
            {
                UnityEditor.SerializedObject Target = new UnityEditor.SerializedObject(Springs[S]);
                bool bHansam = Target.FindProperty("Data").objectReferenceValue.name.Contains("Hansam");
                Assert.AreEqual(!bHansam, Springs[S].enabled, "흔들림 " + S + ": 머리·치마는 켜고, 한삼은 계산용 천(ClothBoneFollower)으로 바꿔 끈다.");
                UnityEditor.SerializedObject Source = new UnityEditor.SerializedObject(Sources[S]);
                Assert.AreSame(Source.FindProperty("Data").objectReferenceValue, Target.FindProperty("Data").objectReferenceValue, "흔들림 " + S + " 데이터");
                Assert.AreSame(Model, Target.FindProperty("TargetAnimator").objectReferenceValue, "흔들림 " + S + " TargetAnimator는 보스 모델이어야 한다.");

                UnityEditor.SerializedProperty TargetChains = Target.FindProperty("Chains");
                UnityEditor.SerializedProperty SourceChains = Source.FindProperty("Chains");
                Assert.AreEqual(SourceChains.arraySize, TargetChains.arraySize, "흔들림 " + S + " 체인 수");
                for (int C = 0; C < TargetChains.arraySize; C++)
                {
                    UnityEditor.SerializedProperty TargetBones = TargetChains.GetArrayElementAtIndex(C).FindPropertyRelative("Bones");
                    UnityEditor.SerializedProperty SourceBones = SourceChains.GetArrayElementAtIndex(C).FindPropertyRelative("Bones");
                    Assert.AreEqual(SourceBones.arraySize, TargetBones.arraySize, "흔들림 " + S + " 체인 " + C + " 본 수");
                    Assert.AreEqual(SourceChains.GetArrayElementAtIndex(C).FindPropertyRelative("NoCollisionRootCount").intValue,
                        TargetChains.GetArrayElementAtIndex(C).FindPropertyRelative("NoCollisionRootCount").intValue, "흔들림 " + S + " 체인 " + C + " 뿌리 충돌 제외");
                    for (int B = 0; B < TargetBones.arraySize; B++)
                    {
                        UnityEngine.Transform Bone = TargetBones.GetArrayElementAtIndex(B).objectReferenceValue as UnityEngine.Transform;
                        UnityEngine.Transform SourceBone = SourceBones.GetArrayElementAtIndex(B).objectReferenceValue as UnityEngine.Transform;
                        Assert.IsNotNull(Bone, "흔들림 " + S + " 체인 " + C + " 본 " + B);
                        Assert.IsTrue(Bone.IsChildOf(Model.transform), Bone.name + ": 보스 모델 밖의 본");
                        Assert.AreEqual(SourceBone.name, Bone.name, "흔들림 " + S + " 체인 " + C + " 본 " + B);
                    }
                }
            }
        }

        [Test]
        public void MiniBoss01Prefab_HansamClothProxy_DrivesOriginalHansamBones()
        {
            UnityEngine.GameObject Prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Enemy_MiniBoss01.prefab");
            UnityEngine.SceneManagement.Scene Preview = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            try
            {
                UnityEngine.GameObject Instance = (UnityEngine.GameObject)PrefabUtility.InstantiatePrefab(Prefab, Preview);
                UnityEngine.Animator Model = Instance.GetComponent<ProjectEXO.Gameplay.EnemyAnimatorDriver>().Animator;
                ProjectEXO.Gameplay.ClothBoneFollower[] Followers = Model.GetComponentsInChildren<ProjectEXO.Gameplay.ClothBoneFollower>(true);
                Assert.AreEqual(1, Followers.Length, "한삼 계산용 천은 하나");
                ProjectEXO.Gameplay.ClothBoneFollower Follower = Followers[0];
                Assert.IsTrue(Follower.enabled && Follower.gameObject.activeSelf, "계산용 천이 꺼져 있습니다.");
                Assert.IsNotNull(Follower.Cloth, "ProxyCloth");
                Assert.AreSame(Follower.gameObject, Follower.Cloth.gameObject, "Cloth는 따라가기와 같은 오브젝트");

                UnityEngine.SkinnedMeshRenderer Proxy = Follower.GetComponent<UnityEngine.SkinnedMeshRenderer>();
                Assert.AreEqual("ProjectEXO/FX/Invisible", Proxy.sharedMaterial.shader.name, "계산용 천은 화면에 그리지 않는다.");
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, Proxy.shadowCastingMode, "계산용 천 그림자");

                UnityEngine.LODGroup Group = Model.GetComponent<UnityEngine.LODGroup>();
                int Hansam = 0;
                foreach (UnityEngine.SkinnedMeshRenderer Renderer in Model.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true))
                {
                    if (!Renderer.name.StartsWith("SM_Hanbok_Hansam")) continue;
                    Hansam++;
                    Assert.IsTrue(Renderer.gameObject.activeSelf, Renderer.name + ": 원본 한삼이 꺼져 있습니다.");
                    Assert.IsNull(Renderer.GetComponent<UnityEngine.Cloth>(), Renderer.name + ": 원본 한삼에는 Cloth를 달지 않는다.");
                    Assert.AreSame(PrefabUtility.GetCorrespondingObjectFromOriginalSource(Renderer).sharedMesh, Renderer.sharedMesh, Renderer.name + ": 원본 메시를 써야 한다.");
                    bool bInLod = false;
                    foreach (UnityEngine.LOD Lod in Group.GetLODs()) if (System.Array.IndexOf(Lod.renderers, Renderer) >= 0) bInLod = true;
                    Assert.IsTrue(bInLod, Renderer.name + ": LOD에 들어 있어야 한다.");
                }

                Assert.AreEqual(3, Hansam, "한삼 LOD 3단계");

                ProjectEXO.Gameplay.FSpringChainBones[] Chains = Follower.ChainBones;
                Assert.Greater(Chains.Length, 0, "뼈 줄");
                UnityEngine.ClothSkinningCoefficient[] Coefficients = Follower.Cloth.coefficients;
                Assert.AreEqual(ProjectEXO.Gameplay.ClothBoneFollower.PointCount(Chains), Coefficients.Length, "천 점 수 = 뼈 줄 점 수 (뼈가 바뀌면 계산용 천을 다시 만든다)");
                UnityEngine.Vector3[] Points = Proxy.sharedMesh.vertices;
                int Next = 0;
                foreach (ProjectEXO.Gameplay.FSpringChainBones Chain in Chains)
                {
                    for (int I = 0; I <= Chain.Bones.Length; I++)
                    {
                        if (I < Chain.Bones.Length)
                        {
                            Assert.IsNotNull(Chain.Bones[I], "뼈 빈칸");
                            Assert.IsTrue(Chain.Bones[I].IsChildOf(Model.transform), Chain.Bones[I].name + ": 모델 밖의 뼈");
                        }

                        UnityEngine.Vector3 Expected = ProjectEXO.Gameplay.ClothBoneFollower.TipPointOf(Chain.Bones, I);
                        float Gap = UnityEngine.Vector3.Distance(Expected, Proxy.transform.TransformPoint(Points[Next]));
                        Assert.Less(Gap, 0.01f, "계산용 천 점 " + Next + "이 뼈 위치와 어긋남 — 계산용 천을 다시 만든다.");
                        if (I == 0) Assert.AreEqual(0f, Coefficients[Next].maxDistance, "손목 점은 고정");
                        else Assert.Greater(Coefficients[Next].maxDistance, 0f, "손목 밖 점은 움직여야 한다");
                        Next++;
                    }
                }
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(Preview);
            }
        }

        [Test]
        public void MiniBoss01Prefab_SkinnedBounds_CoverWholeReach()
        {
            UnityEngine.GameObject Prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Enemy_MiniBoss01.prefab");
            UnityEngine.Animator Model = Prefab.GetComponent<ProjectEXO.Gameplay.EnemyAnimatorDriver>().Animator;
            int Count = 0;
            foreach (UnityEngine.SkinnedMeshRenderer Renderer in Model.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true))
            {
                if (!Renderer.gameObject.activeSelf || Renderer.updateWhenOffscreen) continue;
                UnityEngine.Transform Origin = Renderer.rootBone != null ? Renderer.rootBone : Renderer.transform;
                float Reach = 0f;
                foreach (UnityEngine.Transform Bone in Model.GetComponentsInChildren<UnityEngine.Transform>(true))
                    Reach = UnityEngine.Mathf.Max(Reach, Origin.InverseTransformPoint(Bone.position).magnitude);
                UnityEngine.Bounds Local = Renderer.localBounds;
                UnityEngine.Vector3 Min = Local.min, Max = Local.max;
                float Covered = UnityEngine.Mathf.Min(UnityEngine.Mathf.Min(-Min.x, Max.x), UnityEngine.Mathf.Min(UnityEngine.Mathf.Min(-Min.y, Max.y), UnityEngine.Mathf.Min(-Min.z, Max.z)));
                Assert.GreaterOrEqual(Covered, Reach, Renderer.name + ": 화면 판정 범위가 손·한삼이 닿는 거리보다 작아 근접 컷에서 잘린다 (ProjectEXO/Enemy/렌더러 화면 범위 맞추기).");
                Count++;
            }

            Assert.Greater(Count, 0);
        }

        [Test]
        public void MiniBoss01Data_MultiHitAttacks_HitWindowsMatchClipSwings()
        {
            EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_MiniBoss01.asset");
            UnityEngine.GameObject Prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Enemy_MiniBoss01.prefab");
            UnityEngine.SceneManagement.Scene Preview = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            int Checked = 0;
            try
            {
                UnityEngine.GameObject Instance = (UnityEngine.GameObject)PrefabUtility.InstantiatePrefab(Prefab, Preview);
                UnityEngine.Animator Model = Instance.GetComponent<ProjectEXO.Gameplay.EnemyAnimatorDriver>().Animator;
                UnityEngine.Transform[] Hands = { Model.GetBoneTransform(UnityEngine.HumanBodyBones.LeftHand), Model.GetBoneTransform(UnityEngine.HumanBodyBones.RightHand) };
                foreach (FEnemyAttackDefinition Attack in Data.Config.Attacks)
                {
                    if (Attack.Hits < 2 || Attack.Clip == null) continue;
                    UnityEngine.AnimationClip Clip = Attack.Clip;
                    float Speed = Clip.length / Attack.TotalDuration;
                    int Frames = UnityEngine.Mathf.CeilToInt(Clip.length * 60f);
                    float[] HandSpeed = new float[Frames];
                    UnityEngine.Vector3[] Previous = new UnityEngine.Vector3[2];
                    for (int F = 0; F < Frames; F++)
                    {
                        Clip.SampleAnimation(Model.gameObject, F / 60f);
                        for (int K = 0; K < 2; K++)
                        {
                            UnityEngine.Vector3 Local = Model.transform.InverseTransformPoint(Hands[K].position);
                            if (F > 0) HandSpeed[F] = UnityEngine.Mathf.Max(HandSpeed[F], (Local - Previous[K]).magnitude * 60f);
                            Previous[K] = Local;
                        }
                    }

                    float Max = 0f;
                    foreach (float S in HandSpeed) Max = UnityEngine.Mathf.Max(Max, S);
                    System.Collections.Generic.List<float> Peaks = new System.Collections.Generic.List<float>();
                    for (int F = 2; F < Frames - 2; F++)
                    {
                        float Here = HandSpeed[F - 1] + HandSpeed[F] + HandSpeed[F + 1];
                        if (Here >= Max * 0.45f * 3f && Here >= HandSpeed[F - 2] + HandSpeed[F - 1] + HandSpeed[F] && Here >= HandSpeed[F] + HandSpeed[F + 1] + HandSpeed[F + 2]) Peaks.Add(F / 60f);
                    }

                    for (int Hit = 0; Hit < Attack.Hits; Hit++)
                    {
                        float Center = (Attack.Windup + Attack.Active * 0.5f + Hit * (Attack.Active + Attack.HitInterval)) * Speed;
                        float Nearest = float.MaxValue;
                        foreach (float Peak in Peaks) Nearest = UnityEngine.Mathf.Min(Nearest, UnityEngine.Mathf.Abs(Peak - Center));
                        Assert.LessOrEqual(Nearest / Speed, 0.12f, Attack.Name + " " + (Hit + 1) + "타: 피해 순간(" + (Center / Speed).ToString("F2") + "초)에 클립의 휘두름이 없습니다 — 클립을 바꿨으면 준비·간격 시간을 휘두름에 맞춘다.");
                    }

                    Checked++;
                }
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(Preview);
            }

            Assert.Greater(Checked, 0, "여러 번 치는 공격이 없습니다.");
        }

        [Test]
        public void GameLevelScene_HasOneMiniBoss01()
        {
            string Scene = System.IO.File.ReadAllText("Assets/Scenes/LV_Game_Gyeongbokgung.unity");
            string Guid = AssetDatabase.AssetPathToGUID("Assets/Prefabs/PF_Enemy_MiniBoss01.prefab");
            Assert.IsNotEmpty(Guid);
            Assert.AreEqual(1, System.Text.RegularExpressions.Regex.Matches(Scene, "m_SourcePrefab: \\{fileID: \\d+, guid: " + Guid).Count, "미니보스 1 배치 수");
            StringAssert.Contains("value: MiniBoss01_Z03", Scene);

            string DevScene = System.IO.File.ReadAllText("Assets/Scenes/LV_DEV_Gyeongbokgung.unity");
            StringAssert.DoesNotContain(Guid, DevScene, "LV_DEV에는 게임플레이 오브젝트를 두지 않는다 (DEC-065)");

            string ArenaGuid = AssetDatabase.AssetPathToGUID("Assets/Scripts/Gameplay/Enemy/BossArena.cs");
            Assert.IsNotEmpty(ArenaGuid);
            Assert.AreEqual(1, System.Text.RegularExpressions.Regex.Matches(Scene, "m_Script: \\{fileID: \\d+, guid: " + ArenaGuid).Count, "전투 구역(BossArena) 수");
            StringAssert.Contains("m_Name: MiniBoss01_Arena", Scene);
            StringAssert.DoesNotContain(ArenaGuid, DevScene, "전투 구역도 LV_Game에만 둔다");

            System.Text.RegularExpressions.Match ArenaRef = System.Text.RegularExpressions.Regex.Match(Scene, "propertyPath: Arena\\s+value:\\s+objectReference: \\{fileID: (\\d+)\\}");
            Assert.IsTrue(ArenaRef.Success, "미니보스 1의 EnemyBrain.Arena가 씬 오브젝트에 연결돼 있지 않습니다.");
            Assert.AreNotEqual("0", ArenaRef.Groups[1].Value, "EnemyBrain.Arena가 비어 있습니다.");
            Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(Scene, "guid: " + Guid + ", type: 3\\}\\s+propertyPath: m_IsActive\\s+value: 0"),
                "미니보스 1이 씬에서 꺼져 있습니다 (전투 전 대기가 들어간 뒤에는 켜 둔다).");

            System.Text.RegularExpressions.Match Stage = System.Text.RegularExpressions.Regex.Match(Scene, "StageSize: \\{x: ([\\d.]+), y: ([\\d.]+)\\}");
            Assert.IsTrue(Stage.Success, "전투 구역에 StageSize가 없습니다.");
            Assert.Greater(float.Parse(Stage.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), 0f, "꽃자리 크기 x");
            Assert.Greater(float.Parse(Stage.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture), 0f, "꽃자리 크기 z");
            string StageVisualGuid = AssetDatabase.AssetPathToGUID("Assets/Scripts/Gameplay/Enemy/BossStageVisual.cs");
            Assert.IsNotEmpty(StageVisualGuid);
            Assert.AreEqual(1, System.Text.RegularExpressions.Regex.Matches(Scene, "m_Script: \\{fileID: \\d+, guid: " + StageVisualGuid).Count, "꽃자리 표시(BossStageVisual) 수");
            StringAssert.DoesNotContain("MiniBoss01_Stage_Temp", Scene, "이전 회색 판은 지웠다 — 표시는 BossStageVisual이 만든다");
            StringAssert.DoesNotContain(StageVisualGuid, DevScene, "꽃자리 표시도 LV_Game에만 둔다");
        }

        [Test]
        public void ExistingEnemyData_DoesNotUseBossRules()
        {
            foreach (string Path in new[] { "Assets/Data/Combat/DA_Enemy_TrainingBoss.asset", "Assets/Data/Combat/DA_Enemy_Mob01.asset" })
            {
                EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(Path);
                Assert.IsNotNull(Data, Path);
                Assert.IsFalse(Data.Config.bUsesBossRules, Path);
                Assert.IsFalse(Data.Config.bKnockbackImmune, Path);
                Assert.IsFalse(Data.Config.Boss.bLocksPlayersInArena, Path);
                Assert.IsFalse(Data.Config.Boss.bNoRespawnAfterKill, Path);
                Assert.IsTrue(Data.Config.Rules.bSoloHitsBuildGroggy, Path);
                Assert.IsFalse(Data.Config.Rules.bUsePostureTable, Path);
            }
        }
    }
}
