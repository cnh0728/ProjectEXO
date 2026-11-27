using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class ItemDropRulesTests
    {
        [Test]
        public void ResolveMobDropCount_GuaranteedKills_DropTwoEach()
        {
            for (int Kill = 0; Kill < 10; Kill++)
            {
                Assert.That(ItemDropRules.ResolveMobDropCount(Kill, 10, 2, 0.15f, 1, 0.99f), Is.EqualTo(2));
            }
        }

        [Test]
        public void ResolveMobDropCount_AfterGuarantee_UsesChance()
        {
            Assert.That(ItemDropRules.ResolveMobDropCount(10, 10, 2, 0.15f, 1, 0.14f), Is.EqualTo(1));
            Assert.That(ItemDropRules.ResolveMobDropCount(10, 10, 2, 0.15f, 1, 0.15f), Is.EqualTo(0));
            Assert.That(ItemDropRules.ResolveMobDropCount(0, 0, 2, 0.15f, 1, 0.5f), Is.EqualTo(0));
        }

        [Test]
        public void PickWeighted_EqualWeights_SplitsEvenly()
        {
            List<float> Weights = new List<float> { 1f, 1f, 1f, 1f };
            Assert.That(ItemDropRules.PickWeighted(Weights, W => W, 4f, 0f), Is.EqualTo(0));
            Assert.That(ItemDropRules.PickWeighted(Weights, W => W, 4f, 0.26f), Is.EqualTo(1));
            Assert.That(ItemDropRules.PickWeighted(Weights, W => W, 4f, 0.99f), Is.EqualTo(3));
            Assert.That(ItemDropRules.PickWeighted(new List<float>(), W => W, 0f, 0.5f), Is.EqualTo(-1));
        }
    }
}
