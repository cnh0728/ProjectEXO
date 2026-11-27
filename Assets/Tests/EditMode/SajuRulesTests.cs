using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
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
            FSajuChart Chart = SajuChartRules.Build(17, EEarthlyBranch.Sin, 41, EEarthlyBranch.Myo);
            FFiveElementValues Multipliers = SajuStatCalculator.Compute(Chart, FSajuPositionWeights.Default, FSajuChannelCoefficients.SkillDamageDefault);
            float Primary = Multipliers.Get(EFiveElement.Wood);
            float Weak = Multipliers.Get(EFiveElement.Water);
            Assert.That(Primary, Is.EqualTo(1.57f).Within(0.0001f));
            Assert.That(Weak, Is.EqualTo(0.82f).Within(0.0001f));

            Assert.That(DamageFormula.ComputeHpDamage(100f, 1.2f, Primary - 1f, 1f), Is.EqualTo(188.4f).Within(0.01f));
            Assert.That(DamageFormula.ComputeHpDamage(100f, 1.2f, Weak - 1f, 1f), Is.EqualTo(98.4f).Within(0.01f));
            Assert.That(DamageFormula.ComputeHpDamage(100f, 1.2f, 1f - 1f, 1f), Is.EqualTo(120f).Within(0.0001f));
        }

        private static FFiveElementValues Values(float Wood, float Fire, float Earth, float Metal, float Water)
        {
            return new FFiveElementValues { Wood = Wood, Fire = Fire, Earth = Earth, Metal = Metal, Water = Water };
        }

        [Test]
        public void ResolvePrimarySkill_DayIsHighest_KeepsDaySkill()
        {
            Assert.That(SajuRules.ResolvePrimarySkill(Values(1.57f, 1.1f, 0.9f, 1.2f, 0.82f), EFiveElement.Wood, 0.0001f), Is.EqualTo(EPlayerSkill.LightAttack));
        }

        [Test]
        public void ResolvePrimarySkill_OtherSkillHigher_SwitchesToHighest()
        {
            Assert.That(SajuRules.ResolvePrimarySkill(Values(1.2f, 1.1f, 0.9f, 1.35f, 0.82f), EFiveElement.Wood, 0.0001f), Is.EqualTo(EPlayerSkill.Counter));
        }

        [Test]
        public void ResolvePrimarySkill_TieWithDay_KeepsDaySkill()
        {
            Assert.That(SajuRules.ResolvePrimarySkill(Values(1.3f, 1.3f, 0.9f, 1.3f, 0.82f), EFiveElement.Metal, 0.0001f), Is.EqualTo(EPlayerSkill.Counter));
        }

        [Test]
        public void ResolvePrimarySkill_WithinTolerance_KeepsDaySkill_BeyondSwitches()
        {
            Assert.That(SajuRules.ResolvePrimarySkill(Values(1.30005f, 1f, 1f, 1.3f, 1f), EFiveElement.Metal, 0.0001f), Is.EqualTo(EPlayerSkill.Counter));
            Assert.That(SajuRules.ResolvePrimarySkill(Values(1.3002f, 1f, 1f, 1.3f, 1f), EFiveElement.Metal, 0.0001f), Is.EqualTo(EPlayerSkill.LightAttack));
        }

        [Test]
        public void ResolvePrimarySkill_TwoOthersTie_FirstElementOrderWins()
        {
            Assert.That(SajuRules.ResolvePrimarySkill(Values(1f, 1.4f, 1f, 1f, 1.4f), EFiveElement.Wood, 0.0001f), Is.EqualTo(EPlayerSkill.HeavyAttack));
        }

        [Test]
        public void ResolvePrimarySkill_NoDayElement_None()
        {
            Assert.That(SajuRules.ResolvePrimarySkill(Values(2f, 1f, 1f, 1f, 1f), EFiveElement.None, 0.0001f), Is.EqualTo(EPlayerSkill.None));
        }

        [Test]
        public void ResolvePrimarySkill_ChartWithoutQi_EqualsDaySkill()
        {
            FSajuChart Chart = SajuChartRules.Build(17, EEarthlyBranch.Sin, 41, EEarthlyBranch.Myo);
            FFiveElementValues Multipliers = SajuStatCalculator.Compute(Chart, FSajuPositionWeights.Default, FSajuChannelCoefficients.SkillDamageDefault);
            Assert.That(SajuRules.ResolvePrimarySkill(Multipliers, Chart.DayMasterElement, 0.0001f), Is.EqualTo(SajuRules.GetPrimarySkill(Chart.DayMasterElement)));
        }
    }
}
