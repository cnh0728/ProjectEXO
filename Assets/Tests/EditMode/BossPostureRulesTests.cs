using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// [2026-11-16 추가] DEC-067 (미니보스 1 개발 3단계): 보스별 태세 감소 표와 단독 적중 축적 끄기 (몬스터 기획안 3-3·5-4).
    /// 미니보스 1 수치: 최대 태세 100, 연계 1회 감소 주스킬 0명 10 / 1명 20 / 2명 50.
    /// </summary>
    public sealed class BossPostureRulesTests
    {
        private const ulong P1 = 1;
        private const ulong P2 = 2;

        private FCoopRuleConfig Config;
        private EnemyRuleState Boss;
        private MarkCooldownTracker Cooldowns;

        [SetUp]
        public void SetUp()
        {
            Config = new FCoopRuleConfig { bUsePostureTable = true, bSoloHitsBuildGroggy = false };
            Boss = new EnemyRuleState(100f, true);
            Cooldowns = new MarkCooldownTracker();
        }

        private FMarkResult Hit(ulong Player, float Time, bool bPrimary = false)
        {
            FQualifiedHit Q = new FQualifiedHit(Player, EPlayerSkill.LightAttack, true, bPrimary);
            return CoopMarkRules.ProcessHit(Boss, Cooldowns, in Q, Config, Time);
        }

        [TestCase(false, false, 10f)]
        [TestCase(true, false, 20f)]
        [TestCase(false, true, 20f)]
        [TestCase(true, true, 50f)]
        public void PostureTable_PrimarySkillCount_PicksTableValue(bool bInitiator, bool bCompleter, float Expected)
        {
            Assert.AreEqual(Expected, PostureFormula.ComputePostureDamageFromTable(bInitiator, bCompleter, 10f, 20f, 50f));
        }

        [Test]
        public void PostureTable_NegativeValue_ClampsToZero()
        {
            Assert.AreEqual(0f, PostureFormula.ComputePostureDamageFromTable(false, false, -5f, 20f, 50f));
        }

        [TestCase(false, false, 90f)]
        [TestCase(true, false, 80f)]
        [TestCase(false, true, 80f)]
        [TestCase(true, true, 50f)]
        public void CoopCompleted_TableEnabled_ReducesPostureByTable(bool bInitiatorPrimary, bool bCompleterPrimary, float ExpectedPosture)
        {
            Hit(P1, 0f, bInitiatorPrimary);
            FMarkResult Result = Hit(P2, 1f, bCompleterPrimary);

            Assert.AreEqual(EMarkOutcome.CoopCompleted, Result.Outcome);
            Assert.AreEqual(100f - ExpectedPosture, Result.PostureDamage);
            Assert.AreEqual(ExpectedPosture, Boss.Posture);
        }

        [Test]
        public void CoopCompleted_BothPrimaryTwice_EntersGroggy()
        {
            // 기획 5-4: 주스킬 2명이면 2회에 그로기
            Hit(P1, 0f, true);
            Assert.IsFalse(Hit(P2, 1f, true).bEnteredGroggy);

            float Later = Config.MarkCooldown + 1f; // P1의 표식 쿨타임이 끝난 뒤
            Hit(P1, Later, true);
            FMarkResult Result = Hit(P2, Later + 1f, true);

            Assert.IsTrue(Result.bEnteredGroggy);
            Assert.AreEqual(EEnemyState.Groggy, Boss.State);
            Assert.AreEqual(0f, Boss.Posture);
        }

        [Test]
        public void CoopCompleted_TableDisabled_UsesExistingFormula()
        {
            Config = new FCoopRuleConfig(); // 기본값: 표 꺼짐 (기존 적)
            Hit(P1, 0f, true);
            FMarkResult Result = Hit(P2, 1f, true);

            Assert.AreEqual(37.5f, Result.PostureDamage, 0.0001f); // 25 × (1 + 0.25 + 0.25)
        }

        [Test]
        public void ApplyGroggyDamage_SoloBuildDisabled_DoesNotReducePosture()
        {
            Assert.IsFalse(CoopMarkRules.ApplyGroggyDamage(Boss, 100f, Config, 0f));
            Assert.AreEqual(100f, Boss.Posture);
            Assert.AreEqual(EEnemyState.Normal, Boss.State);
        }

        [Test]
        public void ApplyGroggyDamage_DefaultConfig_StillAccumulates()
        {
            // 기본값은 켜짐 — 기존 적(훈련 보스)의 DEC-051 동작이 바뀌지 않았는지 확인
            FCoopRuleConfig Default = new FCoopRuleConfig();
            Assert.IsTrue(Default.bSoloHitsBuildGroggy);
            Assert.IsFalse(Default.bUsePostureTable);
            Assert.IsFalse(CoopMarkRules.ApplyGroggyDamage(Boss, 40f, Default, 0f));
            Assert.AreEqual(60f, Boss.Posture);
        }

        [Test]
        public void SinglePlayer_SoloBuildDisabled_PostureNeverDrops()
        {
            // 기획 3-3 "한 명만 남았을 때": 연계를 할 수 없으므로 태세는 줄지 않는다
            for (int I = 0; I < 10; I++)
            {
                float Now = I * (Config.MarkCooldown + 1f);
                Hit(P1, Now, true);
                CoopMarkRules.ApplyGroggyDamage(Boss, 30f, Config, Now);
            }

            Assert.AreEqual(100f, Boss.Posture);
            Assert.AreEqual(EEnemyState.Normal, Boss.State);
        }
    }
}
