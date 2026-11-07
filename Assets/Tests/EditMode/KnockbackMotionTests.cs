using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>[2026-11-07 추가] DEC-051 넉백 이동 곡선. 적분하면 거리와 같고, 범위 밖에서는 0.</summary>
    public sealed class KnockbackMotionTests
    {
        [Test]
        public void ComputeSpeed_IntegratedOverDuration_EqualsDistance()
        {
            const float Distance = 0.3f;
            const float Duration = 0.2f;
            const int Steps = 2000;
            float Dt = Duration / Steps;
            float Moved = 0f;
            for (int I = 0; I < Steps; I++)
            {
                Moved += KnockbackMotion.ComputeSpeed(Distance, Duration, I * Dt) * Dt;
            }

            Assert.That(Moved, Is.EqualTo(Distance).Within(0.001f));
        }

        [Test]
        public void ComputeSpeed_StartsFastAndDecelerates()
        {
            float Early = KnockbackMotion.ComputeSpeed(1f, 0.2f, 0f);
            float Late = KnockbackMotion.ComputeSpeed(1f, 0.2f, 0.15f);
            Assert.That(Early, Is.EqualTo(10f).Within(1e-4f), "v(0) = 2 x D / T");
            Assert.That(Late, Is.LessThan(Early));
        }

        [TestCase(0f, 0.2f, 0.1f)]
        [TestCase(1f, 0f, 0f)]
        [TestCase(1f, 0.2f, 0.2f)]
        [TestCase(1f, 0.2f, -0.1f)]
        [TestCase(1f, 0.2f, 5f)]
        public void ComputeSpeed_OutsideRangeOrNoKnockback_ReturnsZero(float Distance, float Duration, float Elapsed)
        {
            Assert.That(KnockbackMotion.IsActive(Distance, Duration, Elapsed), Is.False);
            Assert.That(KnockbackMotion.ComputeSpeed(Distance, Duration, Elapsed), Is.EqualTo(0f));
        }
    }
}
