using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>[2026-10-31 추가] 생년월일 → 일간 → 오행 → 주스킬 (Combat_Player.md §5.1, DEC-013 양력 임시식).</summary>
    public sealed class SajuRulesTests
    {
        [TestCase(2000, 1, 1, 2451545)]
        [TestCase(1900, 1, 1, 2415021)]
        [TestCase(2024, 2, 10, 2460351)]
        public void JulianDayNumber_KnownDates(int Year, int Month, int Day, int Expected)
        {
            Assert.That(SajuRules.ComputeJulianDayNumber(Year, Month, Day), Is.EqualTo(Expected));
        }

        [TestCase(2000, 1, 1, EHeavenlyStem.Mu, EFiveElement.Earth, EPlayerSkill.Ranged)]
        [TestCase(1900, 1, 1, EHeavenlyStem.Gap, EFiveElement.Wood, EPlayerSkill.LightAttack)]
        [TestCase(2024, 2, 10, EHeavenlyStem.Gap, EFiveElement.Wood, EPlayerSkill.LightAttack)]
        public void BirthDate_ToStemElementPrimarySkill(int Year, int Month, int Day, EHeavenlyStem Stem, EFiveElement Element, EPlayerSkill Primary)
        {
            Assert.That(SajuRules.ComputeDayStem(Year, Month, Day), Is.EqualTo(Stem));
            Assert.That(SajuRules.ComputeElement(Year, Month, Day), Is.EqualTo(Element));
            Assert.That(SajuRules.GetPrimarySkill(Element), Is.EqualTo(Primary));
        }

        [TestCase(EHeavenlyStem.Gap, EFiveElement.Wood)]
        [TestCase(EHeavenlyStem.Eul, EFiveElement.Wood)]
        [TestCase(EHeavenlyStem.Byeong, EFiveElement.Fire)]
        [TestCase(EHeavenlyStem.Jeong, EFiveElement.Fire)]
        [TestCase(EHeavenlyStem.Mu, EFiveElement.Earth)]
        [TestCase(EHeavenlyStem.Gi, EFiveElement.Earth)]
        [TestCase(EHeavenlyStem.Gyeong, EFiveElement.Metal)]
        [TestCase(EHeavenlyStem.Sin, EFiveElement.Metal)]
        [TestCase(EHeavenlyStem.Im, EFiveElement.Water)]
        [TestCase(EHeavenlyStem.Gye, EFiveElement.Water)]
        public void Stem_ToElement(EHeavenlyStem Stem, EFiveElement Expected)
        {
            Assert.That(SajuRules.GetElement(Stem), Is.EqualTo(Expected));
        }

        [TestCase(EFiveElement.Wood, EPlayerSkill.LightAttack)]
        [TestCase(EFiveElement.Fire, EPlayerSkill.HeavyAttack)]
        [TestCase(EFiveElement.Earth, EPlayerSkill.Ranged)]
        [TestCase(EFiveElement.Metal, EPlayerSkill.Counter)]
        [TestCase(EFiveElement.Water, EPlayerSkill.DodgeAttack)]
        [TestCase(EFiveElement.None, EPlayerSkill.None)]
        public void Element_ToPrimarySkill(EFiveElement Element, EPlayerSkill Expected)
        {
            Assert.That(SajuRules.GetPrimarySkill(Element), Is.EqualTo(Expected));
        }

        [Test]
        public void SkillDamageMultiplier_EntersHpFormulaAsSkillCorrection()
        {
            // [2026-11-11 변경] 주스킬 +20%·비주스킬 0% 규칙(GetSkillDamageBonus)이 명식의 스킬 5종 배율로 대체됐다 (DEC-059 ⑦).
            // 기획안 5-6 명식(己卯 / 乙巳 / 丙申 / 辛巳): 일반공격(주스킬) 1.570, 회피공격 0.820. 호스트는 "배율 − 1"을 보정 합으로 넣는다.
            FSajuChart Chart = SajuChartRules.Build(17, EEarthlyBranch.Sin, 41, EEarthlyBranch.Myo);
            FFiveElementValues Multipliers = SajuStatCalculator.Compute(Chart, FSajuPositionWeights.Default, FSajuChannelCoefficients.SkillDamageDefault);
            float Primary = Multipliers.Get(EFiveElement.Wood);
            float Weak = Multipliers.Get(EFiveElement.Water);
            Assert.That(Primary, Is.EqualTo(1.57f).Within(0.0001f));
            Assert.That(Weak, Is.EqualTo(0.82f).Within(0.0001f));

            // HP 피해 = 공격력 × 동작 배율 × 스킬 피해 보정 × 상태 배율: 100 × 1.2 × 1.57 = 188.4, 100 × 1.2 × 0.82 = 98.4 (1 미만 배율은 피해를 줄인다)
            Assert.That(DamageFormula.ComputeHpDamage(100f, 1.2f, Primary - 1f, 1f), Is.EqualTo(188.4f).Within(0.01f));
            Assert.That(DamageFormula.ComputeHpDamage(100f, 1.2f, Weak - 1f, 1f), Is.EqualTo(98.4f).Within(0.01f));
            // 명식이 없을 때의 배율 1은 보정 없음
            Assert.That(DamageFormula.ComputeHpDamage(100f, 1.2f, 1f - 1f, 1f), Is.EqualTo(120f).Within(0.0001f));
        }
    }
}
