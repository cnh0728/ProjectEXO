using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>Combat_Player.md §7.1 HP 피해 계산식. §11 제안 테스트 항목 중 "반격 예시"를 고정한다.</summary>
    public sealed class DamageFormulaTests
    {
        [Test]
        public void ComputeHpDamage_CounterExample_AttackPower100Multiplier1p2Bonus20Percent_Returns144()
        {
            float Damage = DamageFormula.ComputeHpDamage(100f, 1.2f, 0.2f, 1f);
            Assert.That(Damage, Is.EqualTo(144f).Within(0.001f));
        }

        [Test]
        public void ComputeHpDamage_NoBonus_ReturnsAttackTimesMultiplier()
        {
            Assert.That(DamageFormula.ComputeHpDamage(100f, 1.2f, 0f, 1f), Is.EqualTo(120f).Within(0.001f));
        }

        [Test]
        public void ComputeHpDamage_GroggyStateMultiplier_ScalesDamage()
        {
            Assert.That(DamageFormula.ComputeHpDamage(100f, 1f, 0f, 1.5f), Is.EqualTo(150f).Within(0.001f));
        }

        [TestCase(0f, 1f, 0f, 1f)]
        [TestCase(100f, 0f, 0f, 1f)]
        [TestCase(100f, 1f, 0f, 0f)]
        public void ComputeHpDamage_NonPositiveFactor_ReturnsZero(float AttackPower, float Multiplier, float Bonus, float StateMultiplier)
        {
            Assert.That(DamageFormula.ComputeHpDamage(AttackPower, Multiplier, Bonus, StateMultiplier), Is.EqualTo(0f));
        }

        [Test]
        public void ComputeHpDamage_BonusBelowMinusOne_ClampsToZeroNotNegative()
        {
            Assert.That(DamageFormula.ComputeHpDamage(100f, 1f, -1.5f, 1f), Is.EqualTo(0f));
        }

        [Test]
        public void ComputeIncomingDamage_NoDefense_ReturnsEnemyAttackDamage()
        {
            Assert.That(DamageFormula.ComputeIncomingDamage(35f), Is.EqualTo(35f));
            Assert.That(DamageFormula.ComputeIncomingDamage(-5f), Is.EqualTo(0f));
        }

        // [2026-11-13 추가] 백어택 판정: 적 정면 +Z, 등 뒤 90도.
        [Test]
        public void IsBackAttack_BehindInsideArc_True_FrontSideOverlapOrZeroArc_False()
        {
            Assert.That(DamageFormula.IsBackAttack(0f, 1f, 0f, -2f, 90f), Is.True);   // 정확히 뒤
            Assert.That(DamageFormula.IsBackAttack(0f, 1f, 0.9f, -1f, 90f), Is.True); // 뒤 약 42도
            Assert.That(DamageFormula.IsBackAttack(0f, 1f, 1f, -0.9f, 90f), Is.False); // 뒤 약 48도 → 범위 밖
            Assert.That(DamageFormula.IsBackAttack(0f, 1f, 2f, 0f, 90f), Is.False);   // 옆
            Assert.That(DamageFormula.IsBackAttack(0f, 1f, 0f, 2f, 90f), Is.False);   // 앞
            Assert.That(DamageFormula.IsBackAttack(0f, 1f, 0f, 0f, 90f), Is.False);   // 겹침
            Assert.That(DamageFormula.IsBackAttack(0f, 1f, 0f, -2f, 0f), Is.False);   // 범위 0 = 끔
        }
    }
}
