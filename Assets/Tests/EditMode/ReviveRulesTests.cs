using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>[2026-11-01 추가] 사망·부활·전멸 규칙 (DEC-018). 임시 수치: 반경 3m, 4초, 부활 HP 50%, 전멸 후 3초, 물약 최대 리필·기본 회복 50.</summary>
    public sealed class ReviveRulesTests
    {
        private FReviveRuleConfig Config;

        [SetUp]
        public void SetUp()
        {
            Config = new FReviveRuleConfig();
        }

        [Test]
        public void ReviverInRange_ProgressAccumulates_AndCompletesAtDuration()
        {
            float Progress = 0f;
            for (int I = 0; I < 7; I++) Progress = ReviveRules.TickProgress(Progress, true, 0.5f, Config);
            Assert.That(Progress, Is.EqualTo(3.5f).Within(0.0001f));
            Assert.That(ReviveRules.IsComplete(Progress, Config), Is.False);
            Progress = ReviveRules.TickProgress(Progress, true, 0.5f, Config);
            Assert.That(ReviveRules.IsComplete(Progress, Config), Is.True);
            Assert.That(ReviveRules.GetProgressRatio(Progress, Config), Is.EqualTo(1f));
            Assert.That(ReviveRules.TickProgress(Progress, true, 1f, Config), Is.EqualTo(Config.ReviveDuration), "상한에서 멈춘다");
        }

        [Test]
        public void ReviverLeavesRange_ProgressResets()
        {
            float Progress = ReviveRules.TickProgress(0f, true, 2f, Config);
            Assert.That(Progress, Is.EqualTo(2f));
            Progress = ReviveRules.TickProgress(Progress, false, 0.1f, Config);
            Assert.That(Progress, Is.EqualTo(0f), "반경을 벗어나면 처음부터");
        }

        [Test]
        public void DrainMode_ProgressDecreasesInsteadOfReset()
        {
            Config.bResetProgressWhenOutOfRange = false;
            Config.ProgressDrainMultiplier = 2f;
            float Progress = ReviveRules.TickProgress(0f, true, 3f, Config);
            Progress = ReviveRules.TickProgress(Progress, false, 1f, Config);
            Assert.That(Progress, Is.EqualTo(1f));
            Progress = ReviveRules.TickProgress(Progress, false, 5f, Config);
            Assert.That(Progress, Is.EqualTo(0f));
        }

        [Test]
        public void ReviveRange_UsesSquaredDistance()
        {
            Assert.That(ReviveRules.IsInReviveRange(2.9f * 2.9f, Config), Is.True);
            Assert.That(ReviveRules.IsInReviveRange(3.1f * 3.1f, Config), Is.False);
        }

        [Test]
        public void RevivedHealth_IsHalfOfMax_AtLeastOne()
        {
            Assert.That(ReviveRules.ComputeRevivedHealth(100f, Config), Is.EqualTo(50f));
            Config.RevivedHealthRatio = 0f;
            Assert.That(ReviveRules.ComputeRevivedHealth(100f, Config), Is.EqualTo(1f));
        }

        [TestCase(0, 2, true)]
        [TestCase(1, 2, false)]
        [TestCase(2, 2, false)]
        [TestCase(0, 1, true)]
        [TestCase(0, 0, false)]
        public void PartyWipe_OnlyWhenEveryoneDead(int Alive, int Total, bool Expected)
        {
            Assert.That(PartyRules.IsPartyWiped(Alive, Total), Is.EqualTo(Expected));
        }

        [Test]
        public void WipeRespawnTime_AddsDelay()
        {
            Assert.That(PartyRules.ComputeRespawnTime(100.0, Config), Is.EqualTo(103.0));
        }

        [Test]
        public void Consumables_RefilledToCapacity_AndDefaultHealWhenUnset()
        {
            Assert.That(PartyRules.ResolveConsumableCount(1, 5, Config), Is.EqualTo(5));
            Assert.That(PartyRules.ResolveConsumableHeal(0f, Config), Is.EqualTo(50f));
            Assert.That(PartyRules.ResolveConsumableHeal(30f, Config), Is.EqualTo(30f), "주운 물약의 회복량은 유지");
            Config.bRefillConsumablesOnRevive = false;
            Assert.That(PartyRules.ResolveConsumableCount(1, 5, Config), Is.EqualTo(1));
        }
    }
}
