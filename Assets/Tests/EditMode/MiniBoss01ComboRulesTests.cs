using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss01ComboRulesTests
    {
        private sealed class Option : IBossAttackOption, IBossComboOption
        {
            public float MinRange { get; set; }
            public float MaxRange { get; set; }
            public float Weight { get; set; } = 1f;
            public bool bExcludedFromFirstAttack { get; set; }
            public int MinPhase { get; set; }
            public float Cooldown { get; set; }
            public float Chance { get; set; } = 1f;
            public EBossActionKind Kind { get; set; }
            public bool bChainsToNext { get; set; }
            public float ApproachRange { get; set; }
            public float ApproachTimeout { get; set; }
            public IReadOnlyList<FBossBandWeight> BandWeights { get; set; }
            public IReadOnlyList<int> BlocksNext { get; set; }
            public int ComboStage { get; set; } = -1;
        }

        private const int P01 = 0, P02 = 1, P03 = 2, P04 = 3, P05 = 4, P06 = 5, P07 = 6, P08 = 7, M01 = 8, M02 = 9;
        private const float Near = 1f, Mid = 2.5f, Far = 6f;

        private static Option[] MakeAttacks()
        {
            return new[]
            {
                new Option { MinRange = 0f, MaxRange = 1.5f, ComboStage = 0 },
                new Option { MinRange = 0f, MaxRange = 1.5f, ComboStage = 0 },
                new Option { MinRange = 1.5f, MaxRange = 3f, ComboStage = 2, bExcludedFromFirstAttack = true },
                new Option { MinRange = 1.5f, MaxRange = 3f, ComboStage = 2, bExcludedFromFirstAttack = true },
                new Option { MinRange = 0f, MaxRange = 1.5f, ComboStage = 1 },
                new Option { MinRange = 0f, MaxRange = 1.5f, ComboStage = 1 },
                new Option { MinRange = 1.5f, MaxRange = 3f, ComboStage = 2, bExcludedFromFirstAttack = true, MinPhase = 1 },
                new Option { MinRange = 0f, MaxRange = 1.5f, ComboStage = 1, MinPhase = 1 },
                new Option { MinRange = 0f, MaxRange = 1f, Weight = 0f, Cooldown = 8f },
                new Option { MinRange = 3f, MaxRange = 1000f, Cooldown = 10f, Chance = 0.4f, bExcludedFromFirstAttack = true },
            };
        }

        private static FBossRuleConfig MakeConfig()
        {
            FBossRuleConfig C = new FBossRuleConfig
            {
                AttackIntervalMin = 0.5f,
                AttackIntervalMax = 0.5f,
                EntryLungeRange = 3f,
                EntryLungeChance = 1f,
                Phases = new[] { new FBossPhaseConfig { HealthRatioThreshold = 0.6f, TransitionDuration = 0f, FirstAttackIndex = -1 } }
            };
            C.Combo.bEnabled = true;
            C.Combo.LeapIndex = M02;
            C.Combo.RetreatIndex = M01;
            return C;
        }

        private Option[] Attacks;
        private FBossRuleConfig Cfg;
        private BossRuleState S;
        private MiniBoss01AttackRules Rules;
        private readonly Queue<float> Rolls = new Queue<float>();

        [SetUp]
        public void SetUp()
        {
            Attacks = MakeAttacks();
            Cfg = MakeConfig();
            S = new BossRuleState();
            Rolls.Clear();
            Rules = new MiniBoss01AttackRules { Random01 = () => Rolls.Count > 0 ? Rolls.Dequeue() : 0f };
        }

        private int Start(float Distance, float Now, float RandomAttack = 0f)
        {
            return Rules.TickAttack(S, Cfg, Attacks, Distance, false, RandomAttack, 0f, Now);
        }

        private int End(float Distance, float Now)
        {
            Rules.TickAttack(S, Cfg, Attacks, Distance, true, 0f, 0f, Now);
            return Rules.TickAttack(S, Cfg, Attacks, Distance, false, 0f, 0f, Now);
        }

        // 전투 첫 공격(연속 아님)을 끝내고 t=10에 다음 공격을 고를 수 있게 둔다.
        private void DoFirstAttack()
        {
            Assert.AreEqual(P01, Start(Near, 0f));
            Assert.IsFalse(S.bComboActive, "전투 첫 공격은 연속 행동이 아님");
            Assert.AreEqual(-1, End(Near, 1f));
        }

        private void EnterPhaseTwo(float Now)
        {
            Assert.AreEqual(EBossPhaseEvent.TransitionStarted, BossRules.TickPhase(S, Cfg, 0.5f, false, false, Now));
            Assert.AreEqual(EBossPhaseEvent.TransitionEnded, BossRules.TickPhase(S, Cfg, 0.5f, false, false, Now));
            Assert.AreEqual(1, S.Phase);
        }

        [Test]
        public void FirstAttack_IsSingleAction_WithInterval()
        {
            DoFirstAttack();
            Assert.AreEqual(1.5f, S.NextAttackTime, 0.0001f);
        }

        [Test]
        public void PhaseOne_ComboOfTwo_ChainsWithoutGap_ThenRests()
        {
            DoFirstAttack();
            Rolls.Enqueue(0.99f);
            int First = Start(Near, 10f, 0.5f);
            Assert.AreEqual(P05, First, "가중치(직전 P01 ×0.5) 0.5/1/1/1에서 1.75 → P05");
            Assert.IsTrue(S.bComboActive);
            Assert.AreEqual(2, S.ComboCount, "페이즈 1 연속 수 1~2");

            int Second = End(Near, 11f);
            Assert.AreEqual(P06, Second, "근거리 뒤에는 근거리만, 같은 행동 반복 금지");
            Assert.IsTrue(BossRules.IsActionInProgress(S), "연속 중에는 타겟·페이즈를 바꾸지 않는다");

            Assert.AreEqual(-1, End(Near, 12f));
            Assert.IsFalse(S.bComboActive);
            Assert.AreEqual(13f, S.NextAttackTime, 0.0001f, "2개 연속 뒤 쉬는 시간 1~1.5초");
        }

        [Test]
        public void PhaseOne_ComboOfOne_UsesAttackIntervalOnly()
        {
            DoFirstAttack();
            Rolls.Enqueue(0f);
            Start(Near, 10f);
            Assert.AreEqual(1, S.ComboCount);
            Assert.AreEqual(-1, End(Near, 11f));
            Assert.AreEqual(11.5f, S.NextAttackTime, 0.0001f, "1개짜리 연속은 쉬지 않고 공격 사이 간격만");
        }

        [Test]
        public void Combo_ComboStageUsedOnce_NeverReturnsToEarlierStage()
        {
            for (int Trial = 0; Trial < 10; Trial++)
            {
                SetUp();
                DoFirstAttack();
                Rolls.Enqueue(0.99f);
                Assert.AreEqual(P02, Start(Near, 10f, 0.2f), "연격으로 시작");
                Rolls.Enqueue(Trial / 10f);
                int Next = End(Near, 11f);
                CollectionAssert.Contains(new[] { P05, P06 }, Next, "연격은 한 연속에 1번만 → 다음은 근거리");
            }
        }

        [Test]
        public void Combo_TargetLeavesComboRange_StopsWithoutRest_AndRollsMidBand()
        {
            DoFirstAttack();
            Rolls.Enqueue(0.99f);
            Start(Near, 10f);
            Rolls.Enqueue(0.5f);
            Assert.AreEqual(-1, End(Mid, 11f));
            Assert.IsFalse(S.bComboActive, "N17 연속 중단");
            Assert.IsTrue(S.bApproaching, "중단 직후 쉬지 않고 1.5~3m 랜덤 → 계속 접근(가운데 1/3)");
        }

        [Test]
        public void Combo_TargetFar_StopsAndChasesOrLeaps()
        {
            DoFirstAttack();
            Rolls.Enqueue(0.99f);
            Start(Near, 10f);
            Rules.TickAttack(S, Cfg, Attacks, Near, true, 0f, 0f, 11f);
            Assert.AreEqual(M02, Rules.TickAttack(S, Cfg, Attacks, Far, false, 0f, 0f, 11f, 0.1f), "3m 초과: 도약 40% 안");
        }

        [TestCase(0.1f, true, false)]
        [TestCase(0.5f, false, true)]
        public void MidBand_ThreeWay_LungeOrApproach(float Roll, bool bLunge, bool bApproach)
        {
            DoFirstAttack();
            Rolls.Enqueue(Roll);
            int Index = Start(Mid, 10f);
            Assert.AreEqual(bLunge, Index == P03 || Index == P04, "돌진 " + Index);
            Assert.AreEqual(bApproach, S.bApproaching);
            Assert.IsFalse(S.bComboActive, "돌진은 연속 수에 세지 않음");
        }

        [Test]
        public void MidBand_ThreeWay_LeapWhenReady_ElseSplitsBetweenOthers()
        {
            DoFirstAttack();
            Rolls.Enqueue(0.9f);
            Assert.AreEqual(M02, Start(Mid, 10f), "도약 1/3 (확률 40%는 3m 초과에만)");
            End(Mid, 12f);

            Rolls.Enqueue(0.9f);
            Assert.AreEqual(-1, Start(Mid, 13f));
            Assert.IsTrue(S.bApproaching, "도약 쿨타임 중이면 돌진·계속 접근 각 50% → 0.9는 계속 접근");
        }

        [Test]
        public void MidBand_FirstAttack_ApproachOnly()
        {
            Rolls.Enqueue(0.1f);
            Assert.AreEqual(-1, Start(Mid, 0f));
            Assert.IsTrue(S.bApproaching);
            Assert.AreEqual(-1, Start(2f, 0.5f), "다가가는 동안 다시 고르지 않음");
            Assert.AreEqual(P01, Start(1.4f, 1f), "1.5m 안에 들어오면 근접 랜덤");
        }

        [Test]
        public void Approach_TargetBeyondMidRange_CancelsApproach()
        {
            DoFirstAttack();
            Rolls.Enqueue(0.5f);
            Start(Mid, 10f);
            Assert.IsTrue(S.bApproaching);
            Start(Far, 10.1f, 0f);
            Assert.IsFalse(S.bApproaching, "계속 접근 중 3m 밖 → 접근 중단, 추적");
        }

        [Test]
        public void Approach_Timeout_RerollsThreeWayAtCurrentDistance()
        {
            Cfg.Combo.ApproachTimeout = 1.2f;
            DoFirstAttack();
            Rolls.Enqueue(0.5f);
            Assert.AreEqual(-1, Start(Mid, 10f));
            Assert.IsTrue(S.bApproaching);
            Assert.AreEqual(-1, Start(Mid, 11f), "제한 시간 전에는 계속 다가간다");
            Rolls.Enqueue(0.1f);
            int Index = Start(Mid, 11.3f);
            CollectionAssert.Contains(new[] { P03, P04 }, Index, "1.2초 안에 못 붙으면 지금 거리에서 세 갈래를 다시 굴린다(돌진)");
        }

        [Test]
        public void EntryAtThreeMeters_UsesThreeWay()
        {
            DoFirstAttack();
            Rules.TickEntryLunge(S, Cfg, Attacks, 4f, false, 0f, 0f, 2f);
            Rolls.Enqueue(0.1f);
            int Index = Rules.TickEntryLunge(S, Cfg, Attacks, 2.9f, false, 0f, 0f, 2f);
            CollectionAssert.Contains(new[] { P03, P04 }, Index, "간격이 남아 있어도 3m 진입 → 세 갈래(돌진)");
        }

        [Test]
        public void EntryAtThreeMeters_SameTickAsMidBandApproach_DoesNotRollAgain()
        {
            DoFirstAttack();
            Rules.TickEntryLunge(S, Cfg, Attacks, 4f, false, 0f, 0f, 9.9f);
            Rolls.Enqueue(0.5f);
            Assert.AreEqual(-1, Start(2.9f, 10f));
            Assert.IsTrue(S.bApproaching);
            Rolls.Enqueue(0.1f);
            Assert.AreEqual(-1, Rules.TickEntryLunge(S, Cfg, Attacks, 2.9f, false, 0f, 0f, 10f), "같은 틱에 세 갈래를 두 번 굴리지 않는다");
            Assert.IsTrue(S.bApproaching);
        }

        [Test]
        public void PhaseTwo_LastSlot_FinisherChance40()
        {
            DoFirstAttack();
            EnterPhaseTwo(5f);
            Rolls.Enqueue(0f);
            Start(Near, 10f);
            Assert.AreEqual(2, S.ComboCount, "페이즈 2 연속 수 2~3");
            Rolls.Enqueue(0.39f);
            Rolls.Enqueue(0f);
            int Last = End(Near, 11f);
            CollectionAssert.Contains(new[] { P03, P04, P07 }, Last);
            Assert.IsTrue(S.bComboFinisher, "마지막 돌진은 타겟 앞에서 멈추지 않는다");

            Assert.AreEqual(-1, End(Near, 12f));
            Assert.IsFalse(S.bComboFinisher);
            Assert.AreEqual(13f, S.NextAttackTime, 0.0001f, "연속 끝 쉬는 시간");
        }

        [Test]
        public void PhaseTwo_LastSlot_RollOverChance_PicksNonLunge()
        {
            DoFirstAttack();
            EnterPhaseTwo(5f);
            Rolls.Enqueue(0f);
            Start(Near, 10f);
            Rolls.Enqueue(0.4f);
            int Last = End(Near, 11f);
            CollectionAssert.DoesNotContain(new[] { P03, P04, P07 }, Last);
            Assert.IsFalse(S.bComboFinisher);
        }

        [Test]
        public void PhaseOne_NeverUsesFinisher()
        {
            for (int Trial = 0; Trial < 10; Trial++)
            {
                SetUp();
                DoFirstAttack();
                Rolls.Enqueue(0.99f);
                Start(Near, 10f);
                Rolls.Enqueue(Trial / 10f);
                Rolls.Enqueue(Trial / 10f);
                int Next = End(Near, 11f);
                CollectionAssert.DoesNotContain(new[] { P03, P04, P07 }, Next);
            }
        }

        [Test]
        public void Retreat_AfterCurrentAction_EndsCombo_ThenReengagesImmediately()
        {
            DoFirstAttack();
            Rolls.Enqueue(0.99f);
            Start(Near, 10f);
            Assert.IsTrue(BossRules.RequestRetreat(S, Cfg, 10.2f));
            Assert.AreEqual(M01, End(Near, 11f), "하던 행동을 마친 뒤 물러나기");
            Assert.IsFalse(S.bComboActive);

            Rules.TickAttack(S, Cfg, Attacks, 3.2f, true, 0f, 0f, 12f);
            Rules.TickAttack(S, Cfg, Attacks, 3.2f, false, 0f, 0f, 12f, 0.9f);
            Assert.AreEqual(12f, S.NextAttackTime, 0.0001f, "물러난 뒤 쉬지 않고 바로 다시 붙음");
        }

        [Test]
        public void Retreat_OnCooldown_IsIgnored()
        {
            DoFirstAttack();
            Assert.IsTrue(BossRules.RequestRetreat(S, Cfg, 2f));
            Assert.AreEqual(M01, Start(Near, 2f));
            End(Near, 3f);
            Assert.IsFalse(BossRules.RequestRetreat(S, Cfg, 5f), "쿨타임 8초");
            Assert.IsTrue(BossRules.RequestRetreat(S, Cfg, 10f));
        }

        [Test]
        public void ComboBreak_FinishesCurrentAction_ThenUsesInterval()
        {
            DoFirstAttack();
            Rolls.Enqueue(0.99f);
            Start(Near, 10f);
            BossRules.RequestComboBreak(S);
            Assert.AreEqual(-1, End(Near, 11f));
            Assert.IsFalse(S.bComboActive);
            Assert.AreEqual(11.5f, S.NextAttackTime, 0.0001f);
        }

        [Test]
        public void InterruptAction_ClearsComboAndRetreat()
        {
            DoFirstAttack();
            Rolls.Enqueue(0.99f);
            Start(Near, 10f);
            BossRules.RequestRetreat(S, Cfg, 10f);
            BossRules.InterruptAction(S);
            Assert.IsFalse(S.bComboActive, "강공격 경직·그로기·사망 → 즉시 중단");
            Assert.IsFalse(S.bRetreatPending, "R05 > R06");
        }

        [Test]
        public void ComboDisabled_FallsBackToCommonRules()
        {
            Cfg.Combo.bEnabled = false;
            DoFirstAttack();
            Start(Near, 10f);
            Assert.IsFalse(S.bComboActive);
        }

        [Test]
        public void CountRetreatHit_PerPlayer_ResetsAfterTwoSeconds_AndOnOtherAttacks()
        {
            BossHitReactionState H = new BossHitReactionState();
            Assert.IsFalse(BossHitReactionRules.CountRetreatHit(H, 1, true, 2, 2f, 0f));
            Assert.IsFalse(BossHitReactionRules.CountRetreatHit(H, 2, true, 2, 2f, 0.1f), "두 플레이어가 1타씩 → 발동 안 함");
            Assert.IsTrue(BossHitReactionRules.CountRetreatHit(H, 1, true, 2, 2f, 0.5f));
            Assert.AreEqual(0, H.GetRetreatHitCount(1), "발동하면 그 플레이어의 수를 0으로");

            Assert.IsFalse(BossHitReactionRules.CountRetreatHit(H, 1, true, 2, 2f, 1f));
            Assert.IsFalse(BossHitReactionRules.CountRetreatHit(H, 1, true, 2, 2f, 3.5f), "2초 넘게 안 맞히면 0부터");
            Assert.IsFalse(BossHitReactionRules.CountRetreatHit(H, 1, false, 2, 2f, 3.6f), "일반공격이 아닌 공격 → 0");
            Assert.IsFalse(BossHitReactionRules.CountRetreatHit(H, 1, true, 2, 2f, 3.7f));
            Assert.IsFalse(BossHitReactionRules.CountRetreatHit(H, 1, true, 0, 2f, 3.8f), "0 = 끔");
        }

        [Test]
        public void MiniBoss01Data_ComboAndReactions_MatchDesign1202()
        {
            FEnemyCombatConfig C = AssetDatabase.LoadAssetAtPath<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_MiniBoss01.asset").Config;
            FBossComboConfig K = C.Boss.Combo;
            Assert.IsTrue(K.bEnabled);
            Assert.AreEqual(1.5f, K.ComboRange);
            Assert.AreEqual(3f, K.MidRangeMax);
            Assert.AreEqual(1, K.GetMinCount(0));
            Assert.AreEqual(2, K.GetMaxCount(0));
            Assert.AreEqual(2, K.GetMinCount(1));
            Assert.AreEqual(3, K.GetMaxCount(1));
            Assert.AreEqual(1f, K.RestMin);
            Assert.AreEqual(1.5f, K.RestMax);
            Assert.AreEqual(0.4f, K.FinisherChance, 0.0001f);
            Assert.AreEqual(1, K.FinisherMinPhase, "돌진은 페이즈 2 연속에만");
            Assert.AreEqual("MB1_M02", C.Attacks[K.LeapIndex].Name);
            Assert.AreEqual("MB1_M01", C.Attacks[K.RetreatIndex].Name);
            Assert.AreEqual(3f, C.Boss.WalkWithinRange);

            string[] Combo = { "MB1_P01", "MB1_P02" };
            string[] Close = { "MB1_P05", "MB1_P06", "MB1_P08" };
            string[] Lunge = { "MB1_P03", "MB1_P04", "MB1_P07" };
            foreach (FEnemyAttackDefinition A in C.Attacks)
            {
                int Expected = System.Array.IndexOf(Combo, A.Name) >= 0 ? 0 : System.Array.IndexOf(Close, A.Name) >= 0 ? 1 : System.Array.IndexOf(Lunge, A.Name) >= 0 ? 2 : -1;
                Assert.AreEqual(Expected, A.ComboStage, A.Name);
                Assert.AreEqual(Expected == 1, A.bTurnsDuringWindup, A.Name + ": 근거리만 예비 동작 동안 회전");
                if (Expected == 2)
                {
                    Assert.AreEqual(8f, A.LungeDistance, A.Name + ": 돌진 최대 8m");
                    Assert.AreEqual(3f, A.Range, A.Name);
                }
            }

            Assert.AreEqual(360f, C.RotationSpeedDegrees);
            FBossHitReactionConfig R = C.BossHitReaction;
            Assert.AreEqual(2, R.RetreatHitCount);
            Assert.AreEqual(2f, R.RetreatHitResetSeconds);
            Assert.IsTrue(R.IsRetreatSkill(EPlayerSkill.LightAttack));
            Assert.IsFalse(R.IsRetreatSkill(EPlayerSkill.HeavyAttack));
        }
    }
}
