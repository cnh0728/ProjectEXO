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
        public void SkillDamageBonus_OnlyForPrimarySkill()
        {
            Assert.That(SajuRules.GetSkillDamageBonus(EFiveElement.Metal, EPlayerSkill.Counter, 0.2f), Is.EqualTo(0.2f));
            Assert.That(SajuRules.GetSkillDamageBonus(EFiveElement.Metal, EPlayerSkill.LightAttack, 0.2f), Is.EqualTo(0f));
            Assert.That(SajuRules.GetSkillDamageBonus(EFiveElement.None, EPlayerSkill.None, 0.2f), Is.EqualTo(0f));
            // §7.1 검증 예: 금 특화 반격 100 × 1.2 × (1 + 0.2) = 144
            Assert.That(DamageFormula.ComputeHpDamage(100f, 1.2f, SajuRules.GetSkillDamageBonus(EFiveElement.Metal, EPlayerSkill.Counter, 0.2f), 1f), Is.EqualTo(144f).Within(0.0001f));
        }
    }
}
