using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class BossRewardRulesTests
    {
        private static readonly EItemType[] Pool = { EItemType.Qi, EItemType.Judge, EItemType.Posture };
        private const int Seeds = 200;

        [Test]
        public void DayStem_EachPlayerGetsOwnDayElement()
        {
            List<FBossRewardPick> Out = new List<FBossRewardPick>();
            for (int Seed = 0; Seed < Seeds; Seed++)
            {
                BossRewardRules.Pick(new[] { EFiveElement.Fire, EFiveElement.Water }, 1, true, Pool, new System.Random(Seed), Out);
                Assert.That(Out.Count, Is.EqualTo(2));
                Assert.That(Out[0].Element, Is.EqualTo(EFiveElement.Fire));
                Assert.That(Out[1].Element, Is.EqualTo(EFiveElement.Water));
                Assert.That(Pool, Does.Contain(Out[0].Type));
                Assert.That(Pool, Does.Contain(Out[1].Type));
            }
        }

        [Test]
        public void DayStem_SameDayElement_TypesDiffer()
        {
            List<FBossRewardPick> Out = new List<FBossRewardPick>();
            for (int Seed = 0; Seed < Seeds; Seed++)
            {
                BossRewardRules.Pick(new[] { EFiveElement.Metal, EFiveElement.Metal }, 1, true, Pool, new System.Random(Seed), Out);
                Assert.That(Out[0].Element, Is.EqualTo(EFiveElement.Metal));
                Assert.That(Out[1].Element, Is.EqualTo(EFiveElement.Metal));
                Assert.That(Out[0].Type, Is.Not.EqualTo(Out[1].Type), $"seed {Seed}");
            }
        }

        [Test]
        public void DayStem_MissingChart_FallsBackToRandomElement()
        {
            List<FBossRewardPick> Out = new List<FBossRewardPick>();
            BossRewardRules.Pick(new[] { EFiveElement.Wood, EFiveElement.None }, 1, true, Pool, new System.Random(3), Out);
            Assert.That(Out[1].Element, Is.Not.EqualTo(EFiveElement.None));
            Assert.That(Out[1].Element, Is.Not.EqualTo(EFiveElement.Wood));
        }

        [Test]
        public void RandomDistinct_TwoRewardsHaveDifferentElements()
        {
            List<FBossRewardPick> Out = new List<FBossRewardPick>();
            HashSet<EFiveElement> Seen = new HashSet<EFiveElement>();
            HashSet<EItemType> SeenTypes = new HashSet<EItemType>();
            for (int Seed = 0; Seed < Seeds; Seed++)
            {
                BossRewardRules.Pick(new[] { EFiveElement.Fire, EFiveElement.Fire }, 1, false, Pool, new System.Random(Seed), Out);
                Assert.That(Out.Count, Is.EqualTo(2));
                Assert.That(Out[0].Element, Is.Not.EqualTo(Out[1].Element), $"seed {Seed}");
                Assert.That(Out[0].Element, Is.InRange(EFiveElement.Wood, EFiveElement.Water));
                Seen.Add(Out[0].Element);
                SeenTypes.Add(Out[0].Type);
            }

            Assert.That(Seen.Count, Is.EqualTo(5), "색은 다섯 오행 모두 나올 수 있어야 한다");
            Assert.That(SeenTypes.Count, Is.EqualTo(3), "종류는 풀 전체에서 나온다");
        }

        [Test]
        public void PerPlayerCount_MultipliesRewards()
        {
            List<FBossRewardPick> Out = new List<FBossRewardPick>();
            BossRewardRules.Pick(new[] { EFiveElement.Earth, EFiveElement.Water }, 2, true, Pool, new System.Random(1), Out);
            Assert.That(Out.Count, Is.EqualTo(4));
            Assert.That(Out[0].Type, Is.Not.EqualTo(Out[1].Type));
        }

        [Test]
        public void EmptyPoolOrNoPlayers_NoRewards()
        {
            List<FBossRewardPick> Out = new List<FBossRewardPick>();
            BossRewardRules.Pick(new[] { EFiveElement.Earth }, 1, true, new EItemType[0], new System.Random(1), Out);
            Assert.That(Out, Is.Empty);
            BossRewardRules.Pick(new EFiveElement[0], 1, true, Pool, new System.Random(1), Out);
            Assert.That(Out, Is.Empty);
        }
    }
}
