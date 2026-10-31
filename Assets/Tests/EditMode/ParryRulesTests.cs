using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>[2026-10-31 추가] 패링·회피 판정 (Combat_Player.md §3, §11-9·10, DEC-003·DEC-013).</summary>
    public sealed class ParryRulesTests
    {
        private const float GrabDamage = 35f;

        [Test]
        public void UnparryableAttack_ParryAttempt_IsHit_DamageApplies()
        {
            EIncomingAttackResult Result = ParryRules.Resolve(false, false, true);
            Assert.That(Result, Is.EqualTo(EIncomingAttackResult.Hit), "패링 불가 공격은 패링이 성립하지 않는다");
            Assert.That(ParryRules.ResolveIncomingDamage(Result, GrabDamage), Is.EqualTo(GrabDamage), "피해 무효 없음 (방어력 없음, DEC-003)");
        }

        [Test]
        public void UnparryableAttack_Dodge_IsDodged_NoDamage()
        {
            EIncomingAttackResult Result = ParryRules.Resolve(false, true, false);
            Assert.That(Result, Is.EqualTo(EIncomingAttackResult.Dodged), "회피로 피할 수 없는 공격은 없다");
            Assert.That(ParryRules.ResolveIncomingDamage(Result, GrabDamage), Is.EqualTo(0f));
        }

        [Test]
        public void ParryableAttack_InWindow_IsParried_NoDamage()
        {
            EIncomingAttackResult Result = ParryRules.Resolve(true, false, true);
            Assert.That(Result, Is.EqualTo(EIncomingAttackResult.Parried));
            Assert.That(ParryRules.ResolveIncomingDamage(Result, 20f), Is.EqualTo(0f));
        }

        [Test]
        public void ParryableAttack_OutsideWindow_IsHit()
        {
            Assert.That(ParryRules.Resolve(true, false, false), Is.EqualTo(EIncomingAttackResult.Hit));
        }

        [Test]
        public void DodgeInvulnerability_TakesPriorityOverParryWindow()
        {
            Assert.That(ParryRules.Resolve(true, true, true), Is.EqualTo(EIncomingAttackResult.Dodged));
        }
    }
}
