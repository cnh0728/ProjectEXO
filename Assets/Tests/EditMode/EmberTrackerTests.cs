using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>[2026-10-31 추가] 원거리 불씨·발화 (Combat_Player.md §3 원거리, §4.2, §7.1 "보너스 이중 적용 없음", §9).</summary>
    public sealed class EmberTrackerTests
    {
        private const ulong P1 = 1;
        private FCoopRuleConfig Config;
        private EmberTracker Tracker;

        [SetUp]
        public void SetUp()
        {
            Config = new FCoopRuleConfig();
            Tracker = new EmberTracker();
        }

        [Test]
        public void ThreeHitsWithinWindow_Ignite_OnlyThirdIsMarkCondition()
        {
            Assert.That(Tracker.RegisterRangedHit(P1, 100f, 0f, 0f, Config), Is.EqualTo(EEmberOutcome.EmberAdded));
            Assert.That(Tracker.RegisterRangedHit(P1, 100f, 0f, 1f, Config), Is.EqualTo(EEmberOutcome.EmberAdded));
            Assert.That(Tracker.bIsIgnited, Is.False);
            Assert.That(Tracker.RegisterRangedHit(P1, 100f, 0f, 2f, Config), Is.EqualTo(EEmberOutcome.Ignited));
            Assert.That(Tracker.bIsIgnited, Is.True);
            Assert.That(Tracker.IgnitedUntil, Is.EqualTo(2f + Config.IgnitionDuration));
        }

        [Test]
        public void EmberWindowExpired_CountRestarts()
        {
            Tracker.RegisterRangedHit(P1, 100f, 0f, 0f, Config);
            Tracker.RegisterRangedHit(P1, 100f, 0f, 1f, Config);
            Tracker.RegisterRangedHit(P1, 100f, 0f, 1f + Config.EmberWindow + 0.1f, Config); // 창 밖 → 1부터
            Assert.That(Tracker.bIsIgnited, Is.False);
            Assert.That(Tracker.GetEmberCount(P1, 7.2f, Config), Is.EqualTo(1));
        }

        [Test]
        public void HitWhileIgnited_RefreshesDuration_IsMarkCondition()
        {
            Tracker.RegisterRangedHit(P1, 100f, 0f, 0f, Config);
            Tracker.RegisterRangedHit(P1, 100f, 0f, 0.5f, Config);
            Tracker.RegisterRangedHit(P1, 100f, 0f, 1f, Config); // 발화 (6초까지)

            Assert.That(Tracker.RegisterRangedHit(P1, 100f, 0f, 3f, Config), Is.EqualTo(EEmberOutcome.Refreshed));
            Assert.That(Tracker.IgnitedUntil, Is.EqualTo(3f + Config.IgnitionDuration));
        }

        [Test]
        public void Ticks_ArriveAtInterval_AndStopAtExpiry()
        {
            Tracker.RegisterRangedHit(P1, 100f, 0f, 0f, Config);
            Tracker.RegisterRangedHit(P1, 100f, 0f, 0f, Config);
            Tracker.RegisterRangedHit(P1, 100f, 0f, 0f, Config); // 발화 t=0, 5초, 1초 틱

            Assert.That(Tracker.Tick(0.5f, Config), Is.EqualTo(0));
            Assert.That(Tracker.Tick(1.0f, Config), Is.EqualTo(1));
            Assert.That(Tracker.Tick(3.0f, Config), Is.EqualTo(2));
            Assert.That(Tracker.Tick(10f, Config), Is.EqualTo(2), "5초까지의 틱(4·5초)만 들어오고 이후 꺼진다");
            Assert.That(Tracker.bIsIgnited, Is.False);
            Assert.That(Tracker.Tick(11f, Config), Is.EqualTo(0));
        }

        [Test]
        public void IgnitionTickDamage_AppliesBonusOnce_NotOnTopOfDirectHit()
        {
            const float AttackPower = 100f;
            const float Bonus = 0.2f; // 토 특화 원거리
            // 직접 타격: 100 × 0.6 × 1.2 = 72 (보정 1회)
            float Direct = DamageFormula.ComputeHpDamage(AttackPower, 0.6f, Bonus, 1f);
            Assert.That(Direct, Is.EqualTo(72f).Within(0.0001f));

            Tracker.RegisterRangedHit(P1, AttackPower, Bonus, 0f, Config);
            Tracker.RegisterRangedHit(P1, AttackPower, Bonus, 0f, Config);
            Tracker.RegisterRangedHit(P1, AttackPower, Bonus, 0f, Config);

            // 발화 틱: 100 × 0.2 × 1.2 = 24 (보정 1회). 보정된 직접 타격(72)에 다시 곱하면 86.4가 되므로 그 값이 아니어야 한다.
            float Tick = Tracker.ComputeTickDamage(Config, 1f);
            Assert.That(Tick, Is.EqualTo(24f).Within(0.0001f));
            Assert.That(Tick, Is.Not.EqualTo(Direct * Config.IgnitionTickMultiplier * (1f + Bonus)).Within(0.0001f));
        }
    }
}
