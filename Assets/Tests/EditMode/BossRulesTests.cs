using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>[2026-11-16 추가] 보스 공격 선택 규칙 (몬스터 기획안 5-3 미니보스 1 "행동 선택 규칙"). 미니보스 1 개발 1단계.</summary>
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

        // 미니보스 1 페이즈 1: 연격 P01·P02, 근거리 P05·P06 (2.5m 이내) / 돌진 P03·P04 (2.5~5m, 첫 공격 제외). 기본 가중치 모두 같음.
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
            // 근접 4종 가중치 1씩 → 난수 [0,0.25) [0.25,0.5) [0.5,0.75) [0.75,1)
            Assert.AreEqual(Melee0, BossRules.SelectAttack(Attacks, 1f, -1, false, 0, Cfg,0.10f));
            Assert.AreEqual(Melee1, BossRules.SelectAttack(Attacks, 1f, -1, false, 0, Cfg,0.30f));
            Assert.AreEqual(Melee2, BossRules.SelectAttack(Attacks, 1f, -1, false, 0, Cfg,0.60f));
            Assert.AreEqual(Melee3, BossRules.SelectAttack(Attacks, 1f, -1, false, 0, Cfg,0.90f));
        }

        [Test]
        public void SelectAttack_LastAttack_WeightIsHalved()
        {
            // 직전 = Melee0 → 가중치 0.5 / 1 / 1 / 1 (합 3.5). Melee0 구간은 [0, 1/7)
            Assert.AreEqual(Melee0, BossRules.SelectAttack(Attacks, 1f, Melee0, false, 0, Cfg,0.14f));
            Assert.AreEqual(Melee1, BossRules.SelectAttack(Attacks, 1f, Melee0, false, 0, Cfg,0.15f));
            // 직전 행동이 없을 때는 같은 난수가 Melee0
            Assert.AreEqual(Melee0, BossRules.SelectAttack(Attacks, 1f, -1, false, 0, Cfg,0.15f));
        }

        [Test]
        public void SelectAttack_FirstAttackInDashBand_ReturnsNone()
        {
            // 첫 공격은 돌진 제외 → 2.5m 밖이면 고르지 않고 다가간다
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

            // 공격이 10초에 끝남, 간격 난수 0.5 → 0.7 + 0.5 × 0.5 = 0.95초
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
            BossRules.TickAttack(S, Cfg, Attacks, 4f, false, 0f, 0f, 2f); // 공격 종료, 간격 0.7초 시작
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
            Assert.AreEqual(-1, BossRules.TickAttack(S, Cfg, Attacks, 4f, false, 0.5f, 0f, 6f)); // 다시 첫 공격 규칙
        }

        // ---- [2026-11-16 추가] 2단계: 타겟 규칙 (기획안 3-3 타겟 주기 전환, 5-3 타겟 규칙) ----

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

        /// <summary>행동 하나를 시작해서 끝낸다 (시작 → 재생 중 → 종료). Slot마다 10초씩 떨어뜨려 공격 사이 간격을 넘긴다.</summary>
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
            // 기본 타겟은 주기 전환 전까지 유지된다 (거리가 뒤바뀌어도)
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

            // 보스 정면 (0, 1), P2가 정확히 등 뒤
            Assert.IsTrue(BossRules.NotifyHit(S, Cfg, P2, 0f, 1f, 0f, -1f));
            Assert.AreEqual(P2, Target(S, Players(3f, 6f)));
            Assert.AreEqual(P1, S.BaseTargetId, "기본 타겟은 그대로");

            CompleteAction(S, 1); // 다음 공격을 시작하면 예약이 풀린다
            Assert.IsFalse(S.bBackHitPending);
            Assert.AreEqual(P1, Target(S, Players(3f, 6f)));
        }

        [Test]
        public void NotifyHit_BackArcBoundary_Uses120Degrees()
        {
            BossRuleState S = new BossRuleState();
            // 등 뒤 중심에서 50도 (범위 안) / 70도 (범위 밖). 120도 = 좌우 60도씩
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

        // ---- [2026-11-16 추가] 4단계: 페이즈 전환 (기획안 5-3 페이즈, N04·N07) ----

        // 미니보스 1 전체: 페이즈 1 공격 6종 + 페이즈 2 추가 P07(돌진, 2.5~5m)·P08(근거리, 2.5m 이내)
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

        // 미니보스 1: HP 60% 이하, 연출 2초, 공격력 ×1.3, 전환 후 첫 공격 P07
        private static FBossRuleConfig PhaseCfg()
        {
            return new FBossRuleConfig
            {
                Phases = new[] { new FBossPhaseConfig { HealthRatioThreshold = 0.6f, TransitionDuration = 2f, AttackPowerMultiplier = 1.3f, FirstAttackIndex = P07 } }
            };
        }

        /// <summary>HP 60%에서 전환을 시작하고 연출을 끝낸 페이즈 2 상태.</summary>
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
            // 기획 5-4: 공격력 30 × 1.3 = 39, 돌진 배율 1.7 → 66.3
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

            // 난수가 다른 돌진을 가리켜도 P07
            Assert.AreEqual(P07, BossRules.TickAttack(S, C, PhaseAttacks, 4f, false, 0f, 0f, 103f));
            Assert.IsFalse(S.bPhaseFirstAttackPending);
        }

        [Test]
        public void TickAttack_AfterTransition_OutOfFixedAttackRange_WaitsInsteadOfOtherAttack()
        {
            // 2.5~5m 밖이면 다른 공격을 쓰지 않고 거리를 맞출 때까지 기다린다 (N07)
            FBossRuleConfig C = PhaseCfg();
            BossRuleState S = InPhaseTwo(C);
            Assert.AreEqual(-1, BossRules.TickAttack(S, C, PhaseAttacks, 1f, false, 0f, 0f, 103f));
            Assert.AreEqual(-1, BossRules.TickAttack(S, C, PhaseAttacks, 7f, false, 0f, 0f, 104f));
            Assert.IsTrue(S.bPhaseFirstAttackPending);
            Assert.AreEqual(P07, BossRules.TickAttack(S, C, PhaseAttacks, 3f, false, 0f, 0f, 104.5f));
        }

        // ---- [2026-11-16 추가] 5-B단계: 전환 후 첫 공격 대기 제한, 진입 돌진 (N12) ----

        [Test]
        public void TickAttack_FixedFirstAttack_WaitLimitExpires_FallsBackToNormalSelection()
        {
            // 연출이 102초에 끝남 + 대기 제한 3초 → 105초부터는 고정을 풀고 평소대로 고른다 (붙어 있는 플레이어에게 공격을 못 하는 상황 방지)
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

        /// <summary>첫 공격을 마치고 공격 사이 간격이 아직 남아 있는 상태 (공격 종료 20.2초, 다음 공격 20.9초부터).</summary>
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
            // 기획 5-3 N12: 전투 첫 공격 전에는 돌진하지 않는다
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
            Assert.AreEqual(P07, BossRules.TickAttack(S, C, PhaseAttacks, 4f, false, 0f, 0f, 103f)); // 전환 후 첫 공격을 쓴 뒤
            BossRules.TickEntryLunge(S, C, PhaseAttacks, 7f, false, 0f, 0f);
            // 돌진 3종, 직전 P07 가중치 0.5 → 1 / 1 / 0.5 (합 2.5). 난수 0.9 → 2.25 → P07 구간
            Assert.AreEqual(P07, BossRules.TickEntryLunge(S, C, PhaseAttacks, 4.9f, false, 0f, 0.9f));
        }

        // ---- [2026-11-16 추가] 6-A단계: 전투 전 대기·전투 시작·전투 구역 (기획안 5-1, 5-3 N01, 3-2) ----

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
            // 기본값(끔): 훈련 보스처럼 처음부터 전투 상태
            Assert.IsFalse(Cfg.bWaitsForEngage);
            Assert.IsFalse(BossRules.IsWaitingForEngage(new BossRuleState(), Cfg));
        }

        [Test]
        public void Reset_ReturnsToWaitingForEngage()
        {
            // 재도전: 다시 전투 전 대기부터 (기획안 5-5)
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
            // 구역 x 6~14, 여유 0.5 → 보스는 x 6.5~13.5 안에만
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
            // 90도 돌리면 로컬 x(8m)가 월드 z 방향이 된다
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

        // ---- [2026-11-16 추가] 6-B단계: 꽃자리(우선 영역)·플레이어 벽·처치 후 리셋 없음 ----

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

                // 우선 영역: 중심 (11, 20), 크기 2 × 2 → x 10~12, z 19~21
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
            // 구역 x 6~14, z 17~23, 플레이어 여유 0.3 → 잠기면 안쪽 플레이어는 x 6.3~13.7
            ProjectEXO.Gameplay.BossArena Arena = MakeArena(new UnityEngine.Vector3(10f, 2f, 20f), new UnityEngine.Vector3(8f, 4f, 6f), 0.5f);
            try
            {
                SetArenaStageAndPlayerMargin(Arena, UnityEngine.Vector2.zero, UnityEngine.Vector2.zero, 0.3f);
                UnityEngine.Vector3 Inside = new UnityEngine.Vector3(13f, 2f, 20f);
                UnityEngine.Vector3 Out = new UnityEngine.Vector3(2f, -0.1f, 0f);

                Assert.AreEqual(2f, ProjectEXO.Gameplay.BossArena.ClampPlayerMotion(Inside, Out).x, 0.0001f, "잠기지 않았으면 그대로 (전투 전·처치 후)");

                Arena.SetPlayersLocked(true);
                Arena.SetPlayersLocked(true); // 두 번 불러도 한 번만 등록
                UnityEngine.Vector3 Clamped = ProjectEXO.Gameplay.BossArena.ClampPlayerMotion(Inside, Out);
                Assert.AreEqual(0.7f, Clamped.x, 0.0001f, "13 → 13.7까지만");
                Assert.AreEqual(-0.1f, Clamped.y, 0.0001f, "높이 이동(중력·점프)은 그대로");
                Assert.AreEqual(-3f, ProjectEXO.Gameplay.BossArena.ClampPlayerMotion(Inside, new UnityEngine.Vector3(-3f, 0f, 0f)).x, 0.0001f, "구역 안 이동은 그대로");

                // 밖에 있는 플레이어는 막지 않는다 — 들어오기만 가능
                UnityEngine.Vector3 Entering = ProjectEXO.Gameplay.BossArena.ClampPlayerMotion(new UnityEngine.Vector3(15f, 2f, 20f), new UnityEngine.Vector3(-2f, 0f, 0f));
                Assert.AreEqual(-2f, Entering.x, 0.0001f);

                // 막 들어와 가장자리 여유 띠(13.7~14)에 있는 플레이어: 안쪽으로 끌어오지 않고, 더 바깥으로만 못 간다
                UnityEngine.Vector3 Band = new UnityEngine.Vector3(13.9f, 2f, 20f);
                Assert.AreEqual(0f, ProjectEXO.Gameplay.BossArena.ClampPlayerMotion(Band, UnityEngine.Vector3.zero).x, 0.0001f);
                Assert.AreEqual(0f, ProjectEXO.Gameplay.BossArena.ClampPlayerMotion(Band, new UnityEngine.Vector3(1f, 0f, 0f)).x, 0.0001f);
                Assert.AreEqual(-1f, ProjectEXO.Gameplay.BossArena.ClampPlayerMotion(Band, new UnityEngine.Vector3(-1f, 0f, 0f)).x, 0.0001f);

                Arena.SetPlayersLocked(false);
                Assert.AreEqual(2f, ProjectEXO.Gameplay.BossArena.ClampPlayerMotion(Inside, Out).x, 0.0001f, "풀리면 다시 자유");

                // 잠긴 채 파괴돼도 잠금이 남지 않는다 (런타임의 OnDisable 해제는 EditMode에서 불리지 않아 Play 체크리스트로 확인)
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
            // 동기화되는 값이라 번호가 바뀌면 안 된다 (DEC-064 ⑫, DEC-066 ⑥)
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
            // 근접 5종(가중치 같음) → 마지막 1/5 구간이 P08 / 돌진 3종 → 마지막 1/3 구간이 P07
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

        // ---- [2026-11-16 추가] 5-A단계: 미니보스 1 데이터·프리팹 검증 (DEC-027: 데이터와 에셋의 어긋남을 테스트로 막는다) ----

        private static FEnemyCombatConfig MiniBoss01Config()
        {
            EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_MiniBoss01.asset");
            Assert.IsNotNull(Data, "DA_Enemy_MiniBoss01 에셋이 없습니다.");
            return Data.Config;
        }

        [Test]
        public void MiniBoss01Data_MatchesDesignNumbers()
        {
            // 몬스터 기획안 5-4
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
            // 예고 이미지: 기획 3-1은 "별도 예고 이펙트 없음"이지만 DEC-063(가드 불가 공격 = 임시 빌보드 예고, EnemyAttackDataTests)이 우선이라 훈련 보스와 같은 이미지를 쓴다. 개발자 결정 대기.
            Assert.IsNotNull(C.UnparryableWarningSprite);
        }

        [Test]
        public void MiniBoss01Data_PostureIsCoopOnly_WithTable()
        {
            // DEC-067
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

        // 행동 ID, 사용 거리 하한·상한, 피해(공격력 30 × 배율), 타수, 반격 가능, 가드 가능, 첫 공격 제외, 페이즈, 넉백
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
            // 실제 데이터로: 첫 공격은 돌진 제외, 페이즈 1에서는 P07·P08이 나오지 않는다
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

        // [2026-11-16 추가] 적중 문제 수정 (Play 2026-11-16: 돌진 16회 전부·연격 일부 타 미적중). 원인 = 칼 궤적이 오른손에서 정면 1.1m라
        // 닿는 거리(약 1.7~2.0m)가 멈추는 거리 1.8m의 경계였다. 미니보스 1 프리팹에서만 길이를 늘린다 (공용 PF_Enemy는 그대로).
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

            // 손이 몸 옆에 있어도(앞으로 0m) 닿게: 칼 길이 + 반지름 + 플레이어 피격 영역 여유 0.3m ≥ 근접 사거리 상한
            Assert.GreaterOrEqual(Reach + 0.3f, MeleeMax, "칼 궤적이 근접 사거리 상한(" + MeleeMax + "m)에 닿지 않습니다.");
            // 돌진·접근은 StopDistance 앞에서 멈춘다 — 그 거리에서는 여유 없이도 닿아야 한다
            Assert.Greater(Reach, C.StopDistance, "멈추는 거리에서 칼 궤적이 닿지 않습니다.");

            UnityEngine.GameObject Base = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Enemy.prefab");
            SerializedObject BaseTrace = new SerializedObject(Base.GetComponentInChildren<ProjectEXO.Gameplay.WeaponTrace>(true));
            Assert.AreEqual(1.1f, BaseTrace.FindProperty("BladeLength").floatValue, "공용 PF_Enemy의 칼 길이는 바꾸지 않는다 (금군·훈련 보스 공용)");

            // [2026-11-17 추가] 판정 기준점을 오른손 → 골반으로 옮김 (개발자 승인). Killer Doll 공격은 대부분 발차기라 손 높이가
            // 2.0m를 넘는 클립(AttackForward06)은 손 기준 판정이 플레이어 머리 위로 지나갔다 (Play 2026-11-17: P03 7회 전부 미적중).
            // 골반은 어떤 클립에서도 플레이어 피격 영역 높이 안에 있다. 뼈는 이름이 아니라 Humanoid 매핑으로 확인한다.
            UnityEngine.Animator Animator = Prefab.GetComponentInChildren<UnityEngine.Animator>(true);
            UnityEngine.Transform Hips = Animator.GetBoneTransform(UnityEngine.HumanBodyBones.Hips);
            Assert.IsNotNull(Hips, "미니보스 1 모델의 Humanoid 골반 뼈");
            Assert.AreSame(Hips, Trace.FindProperty("BladeBase").objectReferenceValue, "판정 기준점(BladeBase)은 Humanoid 골반 뼈여야 한다.");
            Assert.IsNull(Trace.FindProperty("BladeTip").objectReferenceValue, "칼끝 마커가 없어야 '기준점에서 정면으로 BladeLength' 판정이 된다.");
            Assert.AreEqual(1f, Trace.FindProperty("ForwardBias").floatValue, "판정 방향은 항상 보스 정면이어야 한다 (골반 뼈의 방향에 좌우되지 않게).");
        }

        [Test]
        public void MiniBoss01Data_AttackClips_AreInEnemyController()
        {
            // 클립 참조가 있어야 애니메이션이 공격 시간(준비 + 판정 + 빈틈)에 맞춰 재생된다 (EnemyAnimatorDriver.PlayAttack)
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

        // [2026-11-17 추가] 미니보스 1 전용 컨트롤러(AC_Enemy_MiniBoss01)에 돌진 클립 3종을 넣으면서, 데이터의 트리거 이름과 클립이
        // 컨트롤러의 같은 상태를 가리키는지 막는다 — 트리거만 맞고 클립이 다르면 재생 속도 보정(ActionSpeed)이 엉뚱한 길이로 계산된다.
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

        // [2026-11-17 추가] 걷기 클립(개발자 지정 KillerDoll_WalkForwardRight01)을 이동 블렌드에 넣으면서, 블렌드 위치가 데이터의 걷기 속도와
        // 어긋나지 않게 막는다 — Speed 파라미터는 "현재 속도 ÷ MoveSpeed"(EnemyBrain)이므로 걷기 위치는 WalkSpeed ÷ MoveSpeed여야 한다.
        // [2026-11-17 변경] 걷기 클립은 같은 날 KillerDoll_WalkForward01로 바뀌었다 (아래 MiniBoss01Controller_WalkClipFootSpeed_MatchesWalkSpeed).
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

        // [2026-11-17 추가] 걷기 미끄러짐: 걷기 클립을 KillerDoll_WalkForward01로 바꾸고 블렌드 칸의 재생 속도(개발자 승인 2.48배)로 발 속도를
        // 걷기 속도에 맞췄다. 클립·재생 속도·모델(Humanoid 배율)·WalkSpeed 중 하나만 바뀌어도 다시 미끄러지므로, 보스 모델에 클립을 샘플링해
        // "한 사이클 전진 거리 ÷ 길이 × 재생 속도 = WalkSpeed"이고 옆으로 새지 않는지(정면 걸음) 확인한다.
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

            // 프리팹이 쓰는 아바타의 모델 파일에 샘플링한다 — Humanoid 클립의 이동량은 모델 크기에 따라 달라진다 (곡선 값 × Humanoid 배율)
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
                // [2026-11-17 변경] 모델을 기본 휴머노이드로 되돌리고 프리팹에서 2.3m로 키웠다 — 프리팹 안의 모델 배율만큼 걸음도 커진다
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

        // [2026-11-17 추가] 모습용 임시 한삼 (개발자 지시 "기획에 맞게 길이 검사하고 모습용으로", "팔 포함 2.5m 정확히", Unity Cloth, 지름 0.40 → 같은 날 0.16m).
        // 양손 뼈 아래에 통 모양 천이 하나씩 있고, 어깨 → 손목 + 통 길이가 기획 "팔 포함 약 2.5m"와 같은지, 손을 덮는 부분은 고정돼 있는지,
        // 판정·충돌에 끼어들지 않는지(충돌체 없음, WeaponTrace가 한삼을 가리키지 않음) 확인한다. 모델·메시가 바뀌어 길이가 어긋나면 실패한다.
        [Test]
        public void MiniBoss01Prefab_TempHansam_ReachesDesignLengthAndIsVisualOnly()
        {
            const float DesignReachWithArm = 2.5f;   // 기획 5-2: 한삼 약 1.5m, 팔 포함 약 2.5m

            UnityEngine.GameObject Prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Enemy_MiniBoss01.prefab");
            UnityEngine.Animator Anim = Prefab.GetComponentInChildren<UnityEngine.Animator>(true);
            ProjectEXO.Gameplay.WeaponTrace Trace = Prefab.GetComponent<ProjectEXO.Gameplay.WeaponTrace>();
            UnityEditor.SerializedObject TraceObject = new UnityEditor.SerializedObject(Trace);

            UnityEngine.HumanBodyBones[][] Arms =
            {
                new[] { UnityEngine.HumanBodyBones.RightUpperArm, UnityEngine.HumanBodyBones.RightLowerArm, UnityEngine.HumanBodyBones.RightHand },
                new[] { UnityEngine.HumanBodyBones.LeftUpperArm, UnityEngine.HumanBodyBones.LeftLowerArm, UnityEngine.HumanBodyBones.LeftHand },
            };
            foreach (UnityEngine.HumanBodyBones[] Arm in Arms)
            {
                UnityEngine.Transform Shoulder = Anim.GetBoneTransform(Arm[0]);
                UnityEngine.Transform Elbow = Anim.GetBoneTransform(Arm[1]);
                UnityEngine.Transform Hand = Anim.GetBoneTransform(Arm[2]);
                UnityEngine.Cloth[] Cloths = Hand.GetComponentsInChildren<UnityEngine.Cloth>(true);
                Assert.AreEqual(1, Cloths.Length, Hand.name + ": 손 뼈 아래에 한삼(Cloth)이 하나 있어야 한다.");
                UnityEngine.Cloth Hansam = Cloths[0];
                UnityEngine.SkinnedMeshRenderer Renderer = Hansam.GetComponent<UnityEngine.SkinnedMeshRenderer>();
                Assert.IsNotNull(Renderer.sharedMesh, Hansam.name + ": 메시가 비어 있습니다.");
                Assert.IsNotNull(Renderer.sharedMaterial, Hansam.name + ": 머티리얼이 비어 있습니다.");

                float ArmLength = UnityEngine.Vector3.Distance(Shoulder.position, Elbow.position) + UnityEngine.Vector3.Distance(Elbow.position, Hand.position);
                float TubeLength = Renderer.sharedMesh.bounds.size.y * Hansam.transform.lossyScale.y;
                Assert.AreEqual(DesignReachWithArm, ArmLength + TubeLength, 0.02f, Hansam.name + ": 어깨 → 한삼 끝 길이가 기획(팔 포함 2.5m)과 다릅니다.");

                // 통은 팔이 뻗는 방향(팔꿈치 → 손목)으로 달려 있어야 한다
                UnityEngine.Vector3 ArmDirection = (Hand.position - Elbow.position).normalized;
                Assert.Greater(UnityEngine.Vector3.Dot(Hansam.transform.up, ArmDirection), 0.99f, Hansam.name + ": 한삼이 팔 방향으로 달려 있지 않습니다.");

                int Pinned = 0;
                foreach (UnityEngine.ClothSkinningCoefficient Coefficient in Hansam.coefficients)
                {
                    if (Coefficient.maxDistance == 0f) Pinned++;
                }
                Assert.Greater(Pinned, 0, Hansam.name + ": 고정된 정점이 없으면 한삼이 손에서 떨어진다.");
                Assert.Less(Pinned, Hansam.coefficients.Length, Hansam.name + ": 전부 고정이면 휘날리지 않는다.");

                Assert.IsEmpty(Hansam.GetComponentsInChildren<UnityEngine.Collider>(true), Hansam.name + ": 모습용이라 충돌체를 두지 않는다.");
                UnityEditor.SerializedProperty Property = TraceObject.GetIterator();
                while (Property.NextVisible(true))
                {
                    if (Property.propertyType != UnityEditor.SerializedPropertyType.ObjectReference) continue;
                    UnityEngine.Transform Referenced = Property.objectReferenceValue as UnityEngine.Transform;
                    Assert.IsFalse(Referenced != null && Referenced.IsChildOf(Hansam.transform), "WeaponTrace." + Property.name + "가 모습용 한삼을 가리킵니다 — 판정은 골반 기준 그대로여야 한다.");
                }
            }
        }

        // [2026-11-16 추가] 정식 레벨 배치 (개발자 지시 "미니보스 1은 경회루", 게임플레이 오브젝트는 LV_Game에만 — DEC-065). 씬을 열지 않고 파일로 확인한다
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

            // [2026-11-16 추가] 6-A단계: 전투 전 대기를 쓰는 보스는 전투 구역이 씬에 있고 연결돼 있어야 한다 — 없으면 시작하자마자 전투가 된다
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

            // [2026-11-16 추가] 6-B단계: 꽃자리(우선 영역)가 전투 구역에 설정돼 있어야 타겟 순위 1이 동작한다
            System.Text.RegularExpressions.Match Stage = System.Text.RegularExpressions.Regex.Match(Scene, "StageSize: \\{x: ([\\d.]+), y: ([\\d.]+)\\}");
            Assert.IsTrue(Stage.Success, "전투 구역에 StageSize가 없습니다.");
            Assert.Greater(float.Parse(Stage.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), 0f, "꽃자리 크기 x");
            Assert.Greater(float.Parse(Stage.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture), 0f, "꽃자리 크기 z");
            // [2026-11-16 추가] 개발자 지시: 꽃자리 위치를 볼 수 있게 임시 오브젝트를 둔다 (정식 에셋이 오면 교체). 판정은 StageSize가 하고 이 오브젝트는 표시용이다
            // [2026-11-18 변경] DEC-070 연출 2: 손으로 크기를 맞춘 회색 판(MiniBoss01_Stage_Temp) 대신, 판정 영역에서 모양을 만드는 BossStageVisual을 전투 구역에 붙인다
            string StageVisualGuid = AssetDatabase.AssetPathToGUID("Assets/Scripts/Gameplay/Enemy/BossStageVisual.cs");
            Assert.IsNotEmpty(StageVisualGuid);
            Assert.AreEqual(1, System.Text.RegularExpressions.Regex.Matches(Scene, "m_Script: \\{fileID: \\d+, guid: " + StageVisualGuid).Count, "꽃자리 표시(BossStageVisual) 수");
            StringAssert.DoesNotContain("MiniBoss01_Stage_Temp", Scene, "이전 회색 판은 지웠다 — 표시는 BossStageVisual이 만든다");
            StringAssert.DoesNotContain(StageVisualGuid, DevScene, "꽃자리 표시도 LV_Game에만 둔다");
        }

        [Test]
        public void ExistingEnemyData_DoesNotUseBossRules()
        {
            // 기존 적(훈련 보스·금군)은 보스 규칙·넉백 무시가 꺼져 있어 동작이 바뀌지 않는다
            foreach (string Path in new[] { "Assets/Data/Combat/DA_Enemy_TrainingBoss.asset", "Assets/Data/Combat/DA_Enemy_Mob01.asset" })
            {
                EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(Path);
                Assert.IsNotNull(Data, Path);
                Assert.IsFalse(Data.Config.bUsesBossRules, Path);
                Assert.IsFalse(Data.Config.bKnockbackImmune, Path);
                Assert.IsFalse(Data.Config.Boss.bLocksPlayersInArena, Path); // [2026-11-16 추가] 6-B단계
                Assert.IsFalse(Data.Config.Boss.bNoRespawnAfterKill, Path);
                Assert.IsTrue(Data.Config.Rules.bSoloHitsBuildGroggy, Path);
                Assert.IsFalse(Data.Config.Rules.bUsePostureTable, Path);
            }
        }
    }
}
