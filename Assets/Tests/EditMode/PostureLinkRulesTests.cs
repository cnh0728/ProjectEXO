using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class PostureLinkRulesTests
    {
        private static readonly float[] Rates = { 1f, 0.5f, 0.25f, 0f };

        [TestCase(0f, 10)]
        [TestCase(0.25f, 8)]
        [TestCase(0.375f, 8)]
        [TestCase(0.4375f, 7)]
        public void CountLinksToGroggy_DesignTable64(float Bonus, int Expected)
        {
            Assert.That(PostureLinkRules.CountLinksToGroggy(100f, 10f, Bonus), Is.EqualTo(Expected));
        }

        [Test]
        public void CountLinksToGroggy_InvalidInput_Zero()
        {
            Assert.That(PostureLinkRules.CountLinksToGroggy(100f, 0f, 0.25f), Is.EqualTo(0));
            Assert.That(PostureLinkRules.CountLinksToGroggy(0f, 10f, 0.25f), Is.EqualTo(0));
        }

        [Test]
        public void IsAddedStackWasted_SecondPostureCharm_IsWasted_FirstAndThirdAreNot()
        {
            List<float> Equipped = new List<float>();
            Assert.That(PostureLinkRules.IsAddedStackWasted(100f, 10f, Equipped, 0.25f, Rates), Is.False, "1번째: 10 → 8회");
            Equipped.Add(0.25f);
            Assert.That(PostureLinkRules.IsAddedStackWasted(100f, 10f, Equipped, 0.25f, Rates), Is.True, "2번째: 8 → 8회");
            Equipped.Add(0.25f);
            Assert.That(PostureLinkRules.IsAddedStackWasted(100f, 10f, Equipped, 0.25f, Rates), Is.False, "3번째: 8 → 7회");
            Assert.That(Equipped.Count, Is.EqualTo(2), "목록을 되돌려 놓는다");
        }
    }
}
