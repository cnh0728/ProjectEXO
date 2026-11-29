using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class GuardReleaseRulesTests
    {
        [Test]
        public void ResolveGuardedDamage_ReleasesGuard_NoDamageNoStamina()
        {
            float Hp = GuardReleaseRules.ResolveGuardedDamage(true, 28.5f, 0f, 10f, 2f, out float Cost);
            Assert.AreEqual(0f, Hp);
            Assert.AreEqual(0f, Cost);
        }

        [Test]
        public void ResolveGuardedDamage_NormalAttack_SameAsParryRules()
        {
            float Expected = ParryRules.ResolveGuard(20f, 0f, 10f, 2f, out float ExpectedCost);
            float Hp = GuardReleaseRules.ResolveGuardedDamage(false, 20f, 0f, 10f, 2f, out float Cost);
            Assert.AreEqual(Expected, Hp, 0.0001f);
            Assert.AreEqual(ExpectedCost, Cost, 0.0001f);
            Assert.Greater(Hp, 0f, "기력이 모자라면 기존처럼 HP 피해가 남는다");
        }

        [Test]
        public void HeldGuard_LockedAfterRelease_UntilButtonLetGo()
        {
            bool bLocked = true;
            Assert.IsFalse(GuardReleaseRules.CanEnterHeldGuard(true, bLocked), "풀린 뒤 누르고만 있으면 다시 가드되지 않는다");

            bLocked = GuardReleaseRules.NextReleaseLock(true, bLocked);
            Assert.IsTrue(bLocked);

            bLocked = GuardReleaseRules.NextReleaseLock(false, bLocked);
            Assert.IsFalse(bLocked, "우클릭을 떼면 잠금이 풀린다");
            Assert.IsTrue(GuardReleaseRules.CanEnterHeldGuard(true, bLocked));
        }

        [Test]
        public void HeldGuard_NotLocked_BehavesAsBefore()
        {
            Assert.IsTrue(GuardReleaseRules.CanEnterHeldGuard(true, false));
            Assert.IsFalse(GuardReleaseRules.CanEnterHeldGuard(false, false));
            Assert.IsFalse(GuardReleaseRules.NextReleaseLock(true, false));
        }
    }
}
