using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class ItemStatRulesTests
    {
        private const float Tolerance = 1e-4f;
        private static readonly float[] Rates = { 1f, 0.5f, 0.25f, 0f };

        private static FItemModifierSet Item(FItemModifier Effect, FItemModifier? Cost = null, EItemTier Tier = EItemTier.Normal, EFiveElement Element = EFiveElement.None)
        {
            return new FItemModifierSet(new[] { Effect }, Cost.HasValue ? new[] { Cost.Value } : new FItemModifier[0], Tier, Element);
        }

        private static FItemModifierSet BlueStance() => Item(
            new FItemModifier(EItemStatField.MarkCooldown, -1.5f, EItemCondition.OwnMark),
            new FItemModifier(EItemStatField.MarkDuration, -0.5f, EItemCondition.OwnMark), EItemTier.Normal, EFiveElement.Wood);

        private static FItemModifierSet BlueJudge(EItemTier Tier = EItemTier.Normal) => Item(
            new FItemModifier(EItemStatField.LightComboGrace, 0.2f, EItemCondition.WeaponMelee),
            Tier == EItemTier.Normal ? new FItemModifier(EItemStatField.LightFinisherMultiplier, -0.1f, EItemCondition.WeaponMelee) : (FItemModifier?)null,
            Tier, EFiveElement.Wood);

        private static ItemStatSheet Build(EWeaponType Weapon, params FItemModifierSet[] Items)
        {
            ItemStatSheet Sheet = new ItemStatSheet();
            ItemStatRules.Build(Sheet, Items, Weapon, Rates);
            return Sheet;
        }

        [Test]
        public void SingleItem_AppliesFullEffectAndCost()
        {
            ItemStatSheet Sheet = Build(EWeaponType.Melee, BlueStance());
            Assert.AreEqual(-1.5f, Sheet.GetOwnMark(EItemStatField.MarkCooldown), Tolerance);
            Assert.AreEqual(-0.5f, Sheet.GetOwnMark(EItemStatField.MarkDuration), Tolerance);
            Assert.AreEqual(0f, Sheet.Get(EItemStatField.MarkCooldown), Tolerance);
            Assert.AreEqual(1f, Sheet.GetItemRate(0), Tolerance);
        }

        [Test]
        public void SameItemFourTimes_DiminishesTo175Percent_AndCostsFollow()
        {
            ItemStatSheet Sheet = Build(EWeaponType.Melee, BlueStance(), BlueStance(), BlueStance(), BlueStance());
            Assert.AreEqual(-1.5f * 1.75f, Sheet.GetOwnMark(EItemStatField.MarkCooldown), Tolerance);
            Assert.AreEqual(-0.5f * 1.75f, Sheet.GetOwnMark(EItemStatField.MarkDuration), Tolerance);
            Assert.AreEqual(0f, Sheet.GetItemRate(3), Tolerance);
        }

        [Test]
        public void SuperiorCountsFirstOnTie_NormalCostAtHalf()
        {
            ItemStatSheet Sheet = Build(EWeaponType.Melee, BlueJudge(), BlueJudge(EItemTier.Superior));
            Assert.AreEqual(0.5f, Sheet.GetItemRate(0), Tolerance);
            Assert.AreEqual(1f, Sheet.GetItemRate(1), Tolerance);
            Assert.AreEqual(0.3f, Sheet.Get(EItemStatField.LightComboGrace), Tolerance);
            Assert.AreEqual(-0.05f, Sheet.Get(EItemStatField.LightFinisherMultiplier), Tolerance);
        }

        [Test]
        public void MeleeItemWithBow_TurnsOffEffectAndCost()
        {
            ItemStatSheet Sheet = Build(EWeaponType.Ranged, BlueJudge());
            Assert.IsFalse(Sheet.IsItemActive(0));
            Assert.AreEqual(0f, Sheet.Get(EItemStatField.LightComboGrace), Tolerance);
            Assert.AreEqual(0f, Sheet.Get(EItemStatField.LightFinisherMultiplier), Tolerance);
        }

        [Test]
        public void InactiveItem_DoesNotTakeAStackRank()
        {
            FItemModifierSet MeleeWindow = Item(new FItemModifier(EItemStatField.ParryWindow, 0.05f, EItemCondition.WeaponMelee));
            FItemModifierSet AlwaysWindow = Item(new FItemModifier(EItemStatField.ParryWindow, 0.05f));
            ItemStatSheet Sheet = Build(EWeaponType.Ranged, MeleeWindow, AlwaysWindow);
            Assert.AreEqual(1f, Sheet.GetItemRate(1), Tolerance);
        }

        [Test]
        public void QiOfDifferentColors_DoNotDiminishEachOther()
        {
            FItemModifierSet Wood = Item(new FItemModifier(EItemStatField.SajuQi, 1f), null, EItemTier.Normal, EFiveElement.Wood);
            FItemModifierSet Fire = Item(new FItemModifier(EItemStatField.SajuQi, 1f), null, EItemTier.Normal, EFiveElement.Fire);
            ItemStatSheet Sheet = Build(EWeaponType.Melee, Wood, Fire, Wood);
            Assert.AreEqual(1.5f, Sheet.QiLetters.Wood, Tolerance);
            Assert.AreEqual(1f, Sheet.QiLetters.Fire, Tolerance);
        }

        [Test]
        public void SuperiorQiPlusTwoNormal_Is225()
        {
            FItemModifierSet Normal = Item(new FItemModifier(EItemStatField.SajuQi, 1f), null, EItemTier.Normal, EFiveElement.Earth);
            FItemModifierSet Superior = Item(new FItemModifier(EItemStatField.SajuQi, 1.5f), null, EItemTier.Superior, EFiveElement.Earth);
            ItemStatSheet Sheet = Build(EWeaponType.Ranged, Normal, Superior, Normal);
            Assert.AreEqual(2.25f, Sheet.QiLetters.Earth, Tolerance);
        }

        [Test]
        public void NoPrimaryLink_KeepsRawValuesForCombinedStacking()
        {
            FItemModifierSet WhiteStance = Item(new FItemModifier(EItemStatField.NoPrimaryPostureBonus, 0.25f, EItemCondition.NoPrimaryLink, EPlayerSkill.Counter),
                new FItemModifier(EItemStatField.ParryStaminaCost, 3f));
            ItemStatSheet A = Build(EWeaponType.Melee, WhiteStance, WhiteStance);
            ItemStatSheet B = Build(EWeaponType.Melee, WhiteStance);

            List<float> Values = new List<float>();
            A.CollectNoPrimary(EPlayerSkill.Counter, Values);
            B.CollectNoPrimary(EPlayerSkill.Counter, Values);
            Assert.AreEqual(0.4375f, ItemStatRules.StackSum(Values, Rates), Tolerance);
            Assert.AreEqual(4.5f, A.Get(EItemStatField.ParryStaminaCost), Tolerance);

            Values.Clear();
            A.CollectNoPrimary(EPlayerSkill.DodgeAttack, Values);
            Assert.AreEqual(0, Values.Count);
        }

        [Test]
        public void Clamp_UsesDataBounds()
        {
            FItemStatBound[] Bounds = { new FItemStatBound { Field = EItemStatField.MarkDuration, bHasMin = true, Min = 3f } };
            Assert.AreEqual(3f, ItemStatRules.Clamp(EItemStatField.MarkDuration, 2f, Bounds), Tolerance);
            Assert.AreEqual(5f, ItemStatRules.Clamp(EItemStatField.MarkDuration, 5f, Bounds), Tolerance);
            Assert.AreEqual(-1f, ItemStatRules.Clamp(EItemStatField.MaxHealth, -1f, Bounds), Tolerance);
        }

        [Test]
        public void VirtualLetter_FollowsSajuRules()
        {
            FSajuChannelCoefficients Coefficients = FSajuChannelCoefficients.SkillDamageDefault;
            Coefficients.MinValue = -100f;
            System.Random Random = new System.Random(7);
            for (int Seed = 0; Seed < 40; Seed++)
            {
                FSajuChart Chart = SajuChartRules.Generate(Random);
                EFiveElement DayMaster = Chart.DayMasterElement;
                FFiveElementValues Base = SajuStatCalculator.Compute(Chart, FSajuPositionWeights.Default, Coefficients);
                for (int E = (int)EFiveElement.Wood; E <= (int)EFiveElement.Water; E++)
                {
                    EFiveElement Qi = (EFiveElement)E;
                    FFiveElementValues Letters = default;
                    Letters.Add(Qi, 1f);
                    FFiveElementValues With = SajuStatCalculator.Compute(Chart, FSajuPositionWeights.Default, Coefficients, Letters);
                    EFiveElement Overcome = SajuStatCalculator.GetOvercome(Qi);

                    float ExpectedSelf = 0.13f + (SajuStatCalculator.IsSupporting(Qi, DayMaster) && Qi == DayMaster ? 0.02f : 0f)
                                         + (Qi != DayMaster && !IsPresent(Chart, Qi) ? 0.05f : 0f);
                    Assert.AreEqual(ExpectedSelf, With.Get(Qi) - Base.Get(Qi), Tolerance, $"seed {Seed} qi {Qi}");

                    if (Overcome != DayMaster && Overcome != Qi)
                    {
                        Assert.AreEqual(-0.08f, With.Get(Overcome) - Base.Get(Overcome), Tolerance, $"seed {Seed} overcome {Overcome}");
                    }

                    if (Qi != DayMaster && Overcome != DayMaster)
                    {
                        float ExpectedDay = SajuStatCalculator.IsSupporting(Qi, DayMaster) ? 0.02f : 0f;
                        Assert.AreEqual(ExpectedDay, With.Get(DayMaster) - Base.Get(DayMaster), Tolerance, $"seed {Seed} day {DayMaster}");
                    }
                }
            }
        }

        [Test]
        public void NoVirtualLetters_MatchesOriginalCompute()
        {
            System.Random Random = new System.Random(3);
            for (int I = 0; I < 20; I++)
            {
                FSajuChart Chart = SajuChartRules.Generate(Random);
                FFiveElementValues A = SajuStatCalculator.Compute(Chart, FSajuPositionWeights.Default, FSajuChannelCoefficients.SkillDamageDefault);
                FFiveElementValues B = SajuStatCalculator.Compute(Chart, FSajuPositionWeights.Default, FSajuChannelCoefficients.SkillDamageDefault, default);
                Assert.AreEqual(A.Wood, B.Wood, Tolerance);
                Assert.AreEqual(A.Water, B.Water, Tolerance);
            }
        }

        [Test]
        public void MarkTuning_NoPrimaryBonusAndGroggyDurationAndMarkDuration()
        {
            FCoopRuleConfig Config = new FCoopRuleConfig
            {
                bUsePostureTable = true, PostureDamageNoPrimary = 10f, PostureDamageOnePrimary = 20f, PostureDamageTwoPrimary = 50f,
                GroggyDuration = 4f, MarkDuration = 6f, MarkCooldown = 8f
            };
            EnemyRuleState Enemy = new EnemyRuleState(12f, true);
            MarkCooldownTracker Cooldowns = new MarkCooldownTracker();

            FMarkTuning Initiator = FMarkTuning.From(Config);
            Initiator.MarkDuration = 5.5f;
            Initiator.MarkCooldown = 6.5f;
            FMarkResult Placed = CoopMarkRules.ProcessHit(Enemy, Cooldowns, new FQualifiedHit(1, EPlayerSkill.Counter, true, false), Config, Initiator, 0f);
            Assert.AreEqual(EMarkOutcome.MarkPlaced, Placed.Outcome);
            Assert.AreEqual(5.5f, Enemy.MarkDuration, Tolerance);
            Assert.AreEqual(EPlayerSkill.Counter, Enemy.MarkSkill);
            Assert.IsFalse(CoopMarkRules.IsMarkActive(Enemy, Config, 5.6f));
            Assert.IsTrue(Cooldowns.IsOnCooldown(1, 6.4f));
            Assert.IsFalse(Cooldowns.IsOnCooldown(1, 6.6f));

            FMarkTuning Completer = FMarkTuning.From(Config);
            Completer.GroggyDuration = 5f;
            Completer.NoPrimaryPostureBonus = 0.25f;
            FMarkResult Done = CoopMarkRules.ProcessHit(Enemy, Cooldowns, new FQualifiedHit(2, EPlayerSkill.DodgeAttack, true, false), Config, Completer, 1f);
            Assert.AreEqual(EMarkOutcome.CoopCompleted, Done.Outcome);
            Assert.AreEqual(12.5f, Done.PostureDamage, Tolerance);
            Assert.IsTrue(Done.bEnteredGroggy);
            Assert.AreEqual(6f, Enemy.GroggyUntil, Tolerance);
            Assert.IsTrue(Enemy.bHasGroggyCompleter);
            Assert.AreEqual(2UL, Enemy.GroggyCompleterId);
        }

        [Test]
        public void MarkTuning_NoPrimaryBonusNeverReachesOnePrimary()
        {
            FCoopRuleConfig Config = new FCoopRuleConfig { bUsePostureTable = true, PostureDamageNoPrimary = 10f, PostureDamageOnePrimary = 20f, PostureDamageTwoPrimary = 50f };
            EnemyRuleState Enemy = new EnemyRuleState(100f, true);
            MarkCooldownTracker Cooldowns = new MarkCooldownTracker();
            CoopMarkRules.ProcessHit(Enemy, Cooldowns, new FQualifiedHit(1, EPlayerSkill.Counter, true, false), Config, 0f);
            FMarkTuning Completer = FMarkTuning.From(Config);
            Completer.NoPrimaryPostureBonus = 3f;
            FMarkResult Done = CoopMarkRules.ProcessHit(Enemy, Cooldowns, new FQualifiedHit(2, EPlayerSkill.Counter, true, false), Config, Completer, 1f);
            Assert.AreEqual(20f, Done.PostureDamage, Tolerance);
        }

        private static bool IsPresent(in FSajuChart Chart, EFiveElement Element)
        {
            for (int P = 0; P <= (int)ESajuPosition.HourBranch; P++)
            {
                if ((ESajuPosition)P != ESajuPosition.DayStem && Chart.GetElementAt((ESajuPosition)P) == Element)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
