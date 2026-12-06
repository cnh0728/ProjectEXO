using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    // 최종보스 1단계 규칙: 구간별 가중치·행동 쿨타임·물러나기·다가가기·연결 공격·페이즈별 간격·넋 소환·전원 진입.
    public sealed class BossActionRulesTests
    {
        private sealed class Option : IBossAttackOption
        {
            public float MinRange { get; set; }
            public float MaxRange { get; set; } = 100f;
            public float Weight { get; set; } = 1f;
            public bool bExcludedFromFirstAttack { get; set; }
            public int MinPhase { get; set; }
            public EBossActionKind Kind { get; set; }
            public float Cooldown { get; set; }
            public bool bChainsToNext { get; set; }
            public float ApproachRange { get; set; }
            public float ApproachTimeout { get; set; }
            public IReadOnlyList<FBossBandWeight> BandWeights { get; set; }
            public IReadOnlyList<int> BlocksNext { get; set; }
            public float Chance { get; set; } = 1f;
        }

        private static FBossRuleConfig MakeConfig()
        {
            return new FBossRuleConfig { AttackIntervalMin = 1f, AttackIntervalMax = 1f, RepeatWeightScale = 0.5f };
        }

        // 행동 하나를 재생했다가 끝낸다. 끝난 시각을 돌려준다.
        private static float PlayAndFinish(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, float Start, float Length = 1f)
        {
            BossRules.TickAttack(S, Cfg, Attacks, Distance, true, 0f, 0f, Start);
            BossRules.TickAttack(S, Cfg, Attacks, Distance, false, 0.99f, 0f, Start + Length);
            return Start + Length;
        }

        private static int TickFinal(FinalBossAttackRules R, BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Now, float RandomSummon, bool bAlone = false)
        {
            R.RandomSummon = RandomSummon;
            R.bAlone = bAlone;
            return R.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, Now);
        }

        [Test]
        public void GetDistanceWeight_BandWeights_UsesFirstMatchingBand()
        {
            Option Strike = new Option { BandWeights = new[] { new FBossBandWeight(0f, 2.5f, 12.5f), new FBossBandWeight(2.5f, 4f, 25f) } };
            Assert.AreEqual(12.5f, BossRules.GetDistanceWeight(Strike, 1f));
            Assert.AreEqual(12.5f, BossRules.GetDistanceWeight(Strike, 2.5f));
            Assert.AreEqual(25f, BossRules.GetDistanceWeight(Strike, 3f));
            Assert.AreEqual(0f, BossRules.GetDistanceWeight(Strike, 5f));
        }

        [Test]
        public void GetDistanceWeight_NoBands_UsesRangeAndWeight()
        {
            Option Plain = new Option { MinRange = 4f, MaxRange = 10f, Weight = 3f };
            Assert.AreEqual(3f, BossRules.GetDistanceWeight(Plain, 6f));
            Assert.AreEqual(0f, BossRules.GetDistanceWeight(Plain, 2f));
        }

        [Test]
        public void TickAttack_ActionOnCooldown_IsExcludedAndOthersShareWeight()
        {
            FBossRuleConfig Cfg = MakeConfig();
            Option[] Attacks = { new Option { Cooldown = 10f }, new Option() };
            BossRuleState S = new BossRuleState();

            Assert.AreEqual(0, BossRules.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, 0f));
            float End = PlayAndFinish(S, Cfg, Attacks, 1f, 0f);

            // 쿨타임 중에는 난수 0이어도 다른 행동
            Assert.AreEqual(1, BossRules.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, End + 1f));
            End = PlayAndFinish(S, Cfg, Attacks, 1f, End + 1f);

            Assert.AreEqual(0, BossRules.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, 10.5f));
        }

        [Test]
        public void TickAttack_LastActionWasRetreat_DoesNotRetreatAgain()
        {
            FBossRuleConfig Cfg = MakeConfig();
            Option[] Attacks = { new Option { Kind = EBossActionKind.Retreat }, new Option() };
            BossRuleState S = new BossRuleState();

            Assert.AreEqual(0, BossRules.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, 0f));
            float End = PlayAndFinish(S, Cfg, Attacks, 1f, 0f);

            // 난수 0은 가중치가 있으면 물러나기(0번)를 고른다
            Assert.AreEqual(1, BossRules.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, End + 1f));
        }

        [Test]
        public void TickAttack_RetreatBlocked_PicksOtherAction()
        {
            FBossRuleConfig Cfg = MakeConfig();
            Option[] Attacks = { new Option { Kind = EBossActionKind.Retreat }, new Option() };
            BossRuleState S = new BossRuleState();
            FinalBossAttackRules R = new FinalBossAttackRules { bRetreatBlocked = true };
            Assert.AreEqual(1, R.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, 0f));
        }

        [Test]
        public void FinalTickAttack_RightAfterApproach_DoesNotRetreat()
        {
            FBossRuleConfig Cfg = MakeConfig();
            Option[] Attacks =
            {
                new Option { Kind = EBossActionKind.Approach, MinRange = 2.5f, MaxRange = 4f, ApproachRange = 2.5f },
                new Option { Kind = EBossActionKind.Retreat, MinRange = 0f, MaxRange = 2.5f },
                new Option { MinRange = 0f, MaxRange = 2.5f },
            };
            BossRuleState S = new BossRuleState();
            FinalBossAttackRules R = new FinalBossAttackRules();

            Assert.AreEqual(-1, R.TickAttack(S, Cfg, Attacks, 3f, false, 0f, 0f, 0f));
            Assert.IsTrue(S.bApproaching);
            // 난수 0은 가중치가 있으면 물러나기(1번)를 고른다
            Assert.AreEqual(2, R.TickAttack(S, Cfg, Attacks, 2.4f, false, 0f, 0f, 0.5f));

            // 공격 다음 회차에는 다시 물러날 수 있다
            R.TickAttack(S, Cfg, Attacks, 2.4f, true, 0f, 0f, 0.6f);
            R.TickAttack(S, Cfg, Attacks, 2.4f, false, 0.99f, 0f, 1.6f);
            Assert.AreEqual(1, R.TickAttack(S, Cfg, Attacks, 2.4f, false, 0f, 0f, 2.6f));
        }

        [Test]
        public void TickAttack_Retreat_DoesNotCountAsFirstAttack()
        {
            FBossRuleConfig Cfg = MakeConfig();
            Option[] Attacks = { new Option { Kind = EBossActionKind.Retreat } };
            BossRuleState S = new BossRuleState();
            Assert.AreEqual(0, BossRules.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, 0f));
            Assert.IsFalse(S.bFirstAttackDone);
        }

        [Test]
        public void TickAttack_Approach_MovesUntilInRangeThenPicksWithoutInterval()
        {
            FBossRuleConfig Cfg = MakeConfig();
            Option[] Attacks =
            {
                new Option { Kind = EBossActionKind.Approach, MinRange = 2.5f, MaxRange = 4f, ApproachRange = 2.5f },
                new Option { MinRange = 0f, MaxRange = 2.5f },
            };
            BossRuleState S = new BossRuleState();

            Assert.AreEqual(-1, BossRules.TickAttack(S, Cfg, Attacks, 3f, false, 0f, 0f, 0f));
            Assert.IsTrue(S.bApproaching);
            Assert.AreEqual(0, S.LastAttackIndex);
            Assert.AreEqual(-1, BossRules.TickAttack(S, Cfg, Attacks, 2.8f, false, 0f, 0f, 5f));
            Assert.AreEqual(1, BossRules.TickAttack(S, Cfg, Attacks, 2.4f, false, 0f, 0f, 5.1f));
            Assert.IsFalse(S.bApproaching);
        }

        [Test]
        public void TickAttack_ApproachTimeout_GivesUpAndPicksAtCurrentDistance()
        {
            FBossRuleConfig Cfg = MakeConfig();
            Option[] Attacks =
            {
                new Option { Kind = EBossActionKind.Approach, MinRange = 2.5f, MaxRange = 4f, ApproachRange = 2.5f, ApproachTimeout = 3f },
                new Option { MinRange = 0f, MaxRange = 2.5f },
                new Option { MinRange = 2.5f, MaxRange = 4f },
            };
            BossRuleState S = new BossRuleState();

            Assert.AreEqual(-1, BossRules.TickAttack(S, Cfg, Attacks, 3f, false, 0f, 0f, 0f));
            Assert.IsTrue(S.bApproaching);
            Assert.AreEqual(-1, BossRules.TickAttack(S, Cfg, Attacks, 3f, false, 0.99f, 0f, 2.9f));
            Assert.AreEqual(2, BossRules.TickAttack(S, Cfg, Attacks, 3f, false, 0.99f, 0f, 3.1f));
            Assert.IsFalse(S.bApproaching);
        }

        [Test]
        public void TickAttack_ApproachTimeoutZero_KeepsApproaching()
        {
            FBossRuleConfig Cfg = MakeConfig();
            Option[] Attacks =
            {
                new Option { Kind = EBossActionKind.Approach, MinRange = 2.5f, MaxRange = 4f, ApproachRange = 2.5f },
                new Option { MinRange = 2.5f, MaxRange = 4f },
            };
            BossRuleState S = new BossRuleState();

            BossRules.TickAttack(S, Cfg, Attacks, 3f, false, 0f, 0f, 0f);
            Assert.AreEqual(-1, BossRules.TickAttack(S, Cfg, Attacks, 3f, false, 0.99f, 0f, 1000f));
            Assert.IsTrue(S.bApproaching);
        }

        [Test]
        public void TickAttack_ChainHeadEnds_PlaysNextWithoutIntervalAndKeepsHeadAsLast()
        {
            FBossRuleConfig Cfg = MakeConfig();
            Option[] Attacks = { new Option { bChainsToNext = true }, new Option { Weight = 0f }, new Option() };
            BossRuleState S = new BossRuleState();

            Assert.AreEqual(0, BossRules.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, 0f));
            BossRules.TickAttack(S, Cfg, Attacks, 1f, true, 0f, 0f, 0.5f);
            Assert.AreEqual(1, BossRules.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, 1f));
            Assert.AreEqual(0, S.LastAttackIndex);
            Assert.AreEqual(0, S.ActionsSinceTargetSwitch);
            Assert.IsTrue(S.bWasAttackPlaying);

            BossRules.TickAttack(S, Cfg, Attacks, 1f, true, 0f, 0f, 1.5f);
            Assert.AreEqual(-1, BossRules.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, 2f));
            Assert.AreEqual(1, S.ActionsSinceTargetSwitch);
            Assert.AreEqual(3f, S.NextAttackTime, 0.0001f);
        }

        [Test]
        public void InterruptAction_DuringChain_DropsTail()
        {
            FBossRuleConfig Cfg = MakeConfig();
            Option[] Attacks = { new Option { bChainsToNext = true }, new Option { Weight = 0f } };
            BossRuleState S = new BossRuleState();

            BossRules.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, 0f);
            BossRules.TickAttack(S, Cfg, Attacks, 1f, true, 0f, 0f, 0.5f);
            BossRules.InterruptAction(S);
            Assert.AreEqual(-1, BossRules.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, 1f));
            Assert.IsFalse(BossRules.IsActionInProgress(S));
        }

        [Test]
        public void TickPhase_ChainPending_WaitsUntilActionEnds()
        {
            FBossRuleConfig Cfg = MakeConfig();
            Cfg.Phases = new[] { new FBossPhaseConfig { HealthRatioThreshold = 0.6f, TransitionDuration = 2f } };
            Option[] Attacks = { new Option { bChainsToNext = true }, new Option { Weight = 0f } };
            BossRuleState S = new BossRuleState();

            BossRules.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, 0f);
            BossRules.TickAttack(S, Cfg, Attacks, 1f, true, 0f, 0f, 0.5f);

            // 두뇌는 TickPhase를 TickAttack보다 먼저 부른다: 앞부분이 끝난 틱(재생 아님)에도 넘기지 않아야 한다
            Assert.AreEqual(EBossPhaseEvent.None, BossRules.TickPhase(S, Cfg, 0.5f, false, false, 1f));
            Assert.AreEqual(1, BossRules.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, 1f));
            BossRules.TickAttack(S, Cfg, Attacks, 1f, true, 0f, 0f, 1.5f);
            BossRules.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, 2f);
            Assert.AreEqual(EBossPhaseEvent.TransitionStarted, BossRules.TickPhase(S, Cfg, 0.5f, false, false, 2f));
        }

        [Test]
        public void TickAttack_PhaseWithOwnInterval_UsesPhaseInterval()
        {
            FBossRuleConfig Cfg = MakeConfig();
            Cfg.Phases = new[] { new FBossPhaseConfig { HealthRatioThreshold = 0.6f, TransitionDuration = 0f, AttackIntervalMin = 0.5f, AttackIntervalMax = 0.5f } };
            Option[] Attacks = { new Option() };
            BossRuleState S = new BossRuleState();

            BossRules.TickPhase(S, Cfg, 0.5f, false, false, 0f);
            BossRules.TickPhase(S, Cfg, 0.5f, false, false, 0f);
            BossRules.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, 0f);
            PlayAndFinish(S, Cfg, Attacks, 1f, 0f);
            Assert.AreEqual(1.5f, S.NextAttackTime, 0.0001f);
        }

        [Test]
        public void TickAttack_SummonBeforeMinPhase_NeverRequested()
        {
            FBossRuleConfig Cfg = MakeConfig();
            Cfg.Summon = new FBossSummonConfig { MinPhase = 1, Chance = 1f, Cooldown = 15f };
            Option[] Attacks = { new Option() };
            BossRuleState S = new BossRuleState();
            FinalBossAttackRules R = new FinalBossAttackRules();

            TickFinal(R, S, Cfg, Attacks, 0f, 0f);
            Assert.IsFalse(R.ConsumeSummonRequest());
        }

        [Test]
        public void TickAttack_PhaseEntryForcedSummon_AfterFixedFirstAttackThenCooldown()
        {
            FBossRuleConfig Cfg = MakeConfig();
            Cfg.Phases = new[] { new FBossPhaseConfig { HealthRatioThreshold = 0.6f, TransitionDuration = 2f, FirstAttackIndex = 1 } };
            Cfg.Summon = new FBossSummonConfig { MinPhase = 1, Chance = 0.4f, Cooldown = 15f, bForceOnPhaseEntry = true };
            Option[] Attacks = { new Option(), new Option { Weight = 0f } };
            BossRuleState S = new BossRuleState();
            FinalBossAttackRules R = new FinalBossAttackRules();

            Assert.AreEqual(EBossPhaseEvent.TransitionStarted, BossRules.TickPhase(S, Cfg, 0.5f, false, false, 0f));
            Assert.AreEqual(EBossPhaseEvent.TransitionEnded, BossRules.TickPhase(S, Cfg, 0.5f, false, false, 2f));

            // 고정 첫 공격(꽃비)에서는 소환하지 않는다
            Assert.AreEqual(1, TickFinal(R, S, Cfg, Attacks, 2f, 0.99f));
            Assert.IsFalse(R.ConsumeSummonRequest());
            float End = PlayAndFinish(S, Cfg, Attacks, 1f, 2f);

            // 그다음 고르는 순간: 확률과 관계없이 소환
            Assert.AreEqual(0, TickFinal(R, S, Cfg, Attacks, End + 1f, 0.99f));
            Assert.IsTrue(R.ConsumeSummonRequest());
            Assert.AreEqual(End + 1f + 15f, R.SummonCooldownUntil, 0.0001f);
            End = PlayAndFinish(S, Cfg, Attacks, 1f, End + 1f);

            // 쿨타임 중에는 난수 0이어도 소환 없음
            TickFinal(R, S, Cfg, Attacks, End + 1f, 0f);
            Assert.IsFalse(R.ConsumeSummonRequest());
        }

        [Test]
        public void TickAttack_SummonChance_RollsAgainstChance()
        {
            FBossRuleConfig Cfg = MakeConfig();
            Cfg.Phases = new[] { new FBossPhaseConfig { HealthRatioThreshold = 0.6f, TransitionDuration = 0f } };
            Cfg.Summon = new FBossSummonConfig { MinPhase = 1, Chance = 0.4f, Cooldown = 15f };
            Option[] Attacks = { new Option() };

            BossRuleState Miss = new BossRuleState();
            FinalBossAttackRules RMiss = new FinalBossAttackRules();
            BossRules.TickPhase(Miss, Cfg, 0.5f, false, false, 0f);
            BossRules.TickPhase(Miss, Cfg, 0.5f, false, false, 0f);
            TickFinal(RMiss, Miss, Cfg, Attacks, 0f, 0.41f);
            Assert.IsFalse(RMiss.ConsumeSummonRequest());

            BossRuleState Hit = new BossRuleState();
            FinalBossAttackRules RHit = new FinalBossAttackRules();
            BossRules.TickPhase(Hit, Cfg, 0.5f, false, false, 0f);
            BossRules.TickPhase(Hit, Cfg, 0.5f, false, false, 0f);
            TickFinal(RHit, Hit, Cfg, Attacks, 0f, 0.39f);
            Assert.IsTrue(RHit.ConsumeSummonRequest());
        }

        [Test]
        public void TickAttack_SummonWhileAlone_BossSkipsItsAttackThisRound()
        {
            FBossRuleConfig Cfg = MakeConfig();
            Cfg.Phases = new[] { new FBossPhaseConfig { HealthRatioThreshold = 0.6f, TransitionDuration = 0f } };
            Cfg.Summon = new FBossSummonConfig { MinPhase = 1, Chance = 1f, Cooldown = 15f };
            Option[] Attacks = { new Option() };
            BossRuleState S = new BossRuleState();
            FinalBossAttackRules R = new FinalBossAttackRules();
            BossRules.TickPhase(S, Cfg, 0.5f, false, false, 0f);
            BossRules.TickPhase(S, Cfg, 0.5f, false, false, 0f);

            Assert.AreEqual(-1, TickFinal(R, S, Cfg, Attacks, 0f, 0f, true));
            Assert.IsTrue(R.ConsumeSummonRequest());
            Assert.AreEqual(1f, S.NextAttackTime, 0.0001f);
            Assert.AreEqual(0, TickFinal(R, S, Cfg, Attacks, 1f, 0f, true));
        }

        [Test]
        public void TickAttack_SummonWhileAlone_RestsUntilSpiritFinishes()
        {
            FBossRuleConfig Cfg = MakeConfig();
            Cfg.Phases = new[] { new FBossPhaseConfig { HealthRatioThreshold = 0.6f, TransitionDuration = 0f } };
            Cfg.Summon = new FBossSummonConfig { MinPhase = 1, Chance = 1f, Cooldown = 15f, AloneRestSeconds = 2.6f };
            Option[] Attacks = { new Option() };
            BossRuleState S = new BossRuleState();
            FinalBossAttackRules R = new FinalBossAttackRules();
            BossRules.TickPhase(S, Cfg, 0.5f, false, false, 0f);
            BossRules.TickPhase(S, Cfg, 0.5f, false, false, 0f);

            Assert.AreEqual(-1, TickFinal(R, S, Cfg, Attacks, 0f, 0f, true));
            Assert.AreEqual(2.6f, S.NextAttackTime, 0.0001f);
            Assert.AreEqual(-1, TickFinal(R, S, Cfg, Attacks, 2.5f, 0f, true));

            // 둘이면 쉬지 않고 바로 공격한다
            BossRuleState Two = new BossRuleState();
            FinalBossAttackRules RTwo = new FinalBossAttackRules();
            BossRules.TickPhase(Two, Cfg, 0.5f, false, false, 0f);
            BossRules.TickPhase(Two, Cfg, 0.5f, false, false, 0f);
            Assert.AreEqual(0, TickFinal(RTwo, Two, Cfg, Attacks, 0f, 0f));
        }

        [Test]
        public void TickAttack_SummonWithGesture_PlaysGestureInsteadOfAttack()
        {
            FBossRuleConfig Cfg = MakeConfig();
            Cfg.Phases = new[] { new FBossPhaseConfig { HealthRatioThreshold = 0.6f, TransitionDuration = 0f } };
            Cfg.Summon = new FBossSummonConfig { MinPhase = 1, Chance = 1f, Cooldown = 15f, GestureIndex = 1 };
            Option[] Attacks = { new Option(), new Option { Kind = EBossActionKind.Gesture, Weight = 0f } };
            BossRuleState S = new BossRuleState();
            FinalBossAttackRules R = new FinalBossAttackRules();
            BossRules.TickPhase(S, Cfg, 0.5f, false, false, 0f);
            BossRules.TickPhase(S, Cfg, 0.5f, false, false, 0f);

            Assert.AreEqual(1, TickFinal(R, S, Cfg, Attacks, 0f, 0f));
            Assert.IsTrue(R.ConsumeSummonRequest());

            // 부채질이 끝나면 보통 간격 뒤 일반 공격으로 돌아온다 (쿨타임 중이라 다시 소환하지 않음)
            R.TickAttack(S, Cfg, Attacks, 1f, true, 0f, 0f, 0.1f);
            R.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, 2f);
            Assert.AreEqual(3f, S.NextAttackTime, 0.0001f);
            Assert.AreEqual(0, TickFinal(R, S, Cfg, Attacks, 3f, 0f));
        }

        [Test]
        public void TickAttack_SummonWithGestureAlone_RestsUntilSpiritFinishes()
        {
            FBossRuleConfig Cfg = MakeConfig();
            Cfg.Phases = new[] { new FBossPhaseConfig { HealthRatioThreshold = 0.6f, TransitionDuration = 0f } };
            Cfg.Summon = new FBossSummonConfig { MinPhase = 1, Chance = 1f, Cooldown = 15f, AloneRestSeconds = 4f, GestureIndex = 1 };
            Option[] Attacks = { new Option(), new Option { Kind = EBossActionKind.Gesture, Weight = 0f } };
            BossRuleState S = new BossRuleState();
            FinalBossAttackRules R = new FinalBossAttackRules();
            BossRules.TickPhase(S, Cfg, 0.5f, false, false, 0f);
            BossRules.TickPhase(S, Cfg, 0.5f, false, false, 0f);

            Assert.AreEqual(1, TickFinal(R, S, Cfg, Attacks, 0f, 0f, true));
            R.bAlone = true;
            R.TickAttack(S, Cfg, Attacks, 1f, true, 0f, 0f, 0.1f);
            R.TickAttack(S, Cfg, Attacks, 1f, false, 0f, 0f, 2f);
            Assert.AreEqual(4f, S.NextAttackTime, 0.0001f);
        }

        [Test]
        public void IsEngageReady_AllPlayersRequired_NeedsEveryAlivePlayer()
        {
            FBossRuleConfig Cfg = new FBossRuleConfig { bEngageRequiresAllPlayers = true };
            Assert.IsFalse(BossRules.IsEngageReady(Cfg, 1, 2));
            Assert.IsTrue(BossRules.IsEngageReady(Cfg, 2, 2));
            Assert.IsTrue(BossRules.IsEngageReady(Cfg, 1, 1));
            Assert.IsFalse(BossRules.IsEngageReady(Cfg, 0, 0));

            FBossRuleConfig FirstPlayer = new FBossRuleConfig();
            Assert.IsTrue(BossRules.IsEngageReady(FirstPlayer, 1, 2));
        }

        [Test]
        public void ExistingBossData_NewFieldsStayOff()
        {
            EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_MiniBoss01.asset");
            Assert.IsNotNull(Data);
            Assert.IsFalse(Data.Config.Boss.bEngageRequiresAllPlayers);
            Assert.IsTrue(Data.Config.Boss.Summon == null || (Data.Config.Boss.Summon.Chance <= 0f && !Data.Config.Boss.Summon.bForceOnPhaseEntry));
            foreach (FEnemyAttackDefinition Attack in Data.Config.Attacks)
            {
                Assert.AreEqual(EBossActionKind.Attack, Attack.Kind, Attack.Name);
                Assert.AreEqual(0f, Attack.ApproachTimeout, Attack.Name);
                Assert.IsFalse(Attack.bChainsToNext, Attack.Name);
                Assert.IsTrue(Attack.BandWeights == null || Attack.BandWeights.Length == 0, Attack.Name);
            }
        }
        [Test]
        public void BossData_RuleSet_PicksBossOwnBrain()
        {
            Assert.AreEqual(EBossRuleSet.MiniBoss01, AssetDatabase.LoadAssetAtPath<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_MiniBoss01.asset").Config.Boss.RuleSet);
            Assert.AreEqual(EBossRuleSet.FinalBoss, AssetDatabase.LoadAssetAtPath<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_FinalBoss.asset").Config.Boss.RuleSet);
        }
    }
}
