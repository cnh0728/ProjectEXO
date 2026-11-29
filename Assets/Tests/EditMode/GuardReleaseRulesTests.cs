using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class GuardReleaseRulesTests
    {
        [Test]
        public void ResolveGuardedDamage_ForcedGuardBreak_NoDamageNoStamina()
        {
            float Hp = GuardReleaseRules.ResolveGuardedDamage(0.8f, 28.5f, 0f, 10f, 2f, out float Cost);
            Assert.AreEqual(0f, Hp);
            Assert.AreEqual(0f, Cost);
        }

        [Test]
        public void ResolveGuardedDamage_NormalAttack_SameAsParryRules()
        {
            float Expected = ParryRules.ResolveGuard(20f, 0f, 10f, 2f, out float ExpectedCost);
            float Hp = GuardReleaseRules.ResolveGuardedDamage(0f, 20f, 0f, 10f, 2f, out float Cost);
            Assert.AreEqual(Expected, Hp, 0.0001f);
            Assert.AreEqual(ExpectedCost, Cost, 0.0001f);
            Assert.Greater(Hp, 0f, "기력이 모자라면 기존처럼 HP 피해가 남는다");
        }

        [Test]
        public void IsForcedGuardBreak_OnlyWhenStunPositive()
        {
            Assert.IsTrue(GuardReleaseRules.IsForcedGuardBreak(0.8f));
            Assert.IsFalse(GuardReleaseRules.IsForcedGuardBreak(0f));
            Assert.IsFalse(GuardReleaseRules.IsForcedGuardBreak(-1f));
        }
    }
}
