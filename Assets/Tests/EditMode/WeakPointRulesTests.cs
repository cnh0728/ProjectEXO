using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class WeakPointRulesTests
    {
        [Test]
        public void PickNext_NoCandidates_ReturnsNone()
        {
            Assert.That(WeakPointRules.PickNext(0, WeakPointRules.None, 0.5f), Is.EqualTo(WeakPointRules.None));
        }

        [Test]
        public void PickNext_SingleCandidate_ReturnsItEvenIfPrevious()
        {
            Assert.That(WeakPointRules.PickNext(1, 0, 0.9f), Is.EqualTo(0));
        }

        [Test]
        public void PickNext_WithPrevious_NeverRepeatsAndCoversOthers()
        {
            const int Count = 5;
            const int Previous = 2;
            bool[] Seen = new bool[Count];
            for (int I = 0; I < 100; I++)
            {
                int Pick = WeakPointRules.PickNext(Count, Previous, I / 100f);
                Assert.That(Pick, Is.InRange(0, Count - 1));
                Assert.That(Pick, Is.Not.EqualTo(Previous));
                Seen[Pick] = true;
            }

            for (int I = 0; I < Count; I++)
            {
                Assert.That(Seen[I], Is.EqualTo(I != Previous), $"index {I}");
            }
        }

        [Test]
        public void PickNext_RollAtOrAboveOne_StaysInRange()
        {
            Assert.That(WeakPointRules.PickNext(4, WeakPointRules.None, 1f), Is.EqualTo(3));
            Assert.That(WeakPointRules.PickNext(4, 3, 1.5f), Is.EqualTo(2));
        }

        [Test]
        public void DistanceToSegment_PointBesideMiddle_IsPerpendicularDistance()
        {
            float D = WeakPointRules.DistanceToSegment(0.3f, 0.5f, 0f, 0f, 0f, 0f, 0f, 1f, 0f);
            Assert.That(D, Is.EqualTo(0.3f).Within(1e-5f));
        }

        [Test]
        public void DistanceToSegment_PointPastEnd_IsDistanceToEnd()
        {
            float D = WeakPointRules.DistanceToSegment(0f, 1.4f, 0f, 0f, 0f, 0f, 0f, 1f, 0f);
            Assert.That(D, Is.EqualTo(0.4f).Within(1e-5f));
        }

        [Test]
        public void DistanceToSegment_ZeroLength_IsSphereDistance()
        {
            float D = WeakPointRules.DistanceToSegment(0f, 0f, 0.25f, 0f, 0f, 0f, 0f, 0f, 0f);
            Assert.That(D, Is.EqualTo(0.25f).Within(1e-5f));
        }

        [Test]
        public void AdvanceCycle_OffThenOnEachCycle()
        {
            float Elapsed = 0f;
            int OnFrames = 0;
            bool bFirstOnAt20 = false;
            for (int Frame = 1; Frame <= 600; Frame++)
            {
                bool bOn = WeakPointRules.AdvanceCycle(ref Elapsed, 0.1f, true, 30f, 10f);
                float T = Frame * 0.1f;
                if (bOn)
                {
                    OnFrames++;
                    if (T < 20.5f && T > 19.9f) bFirstOnAt20 = true;
                    Assert.That(T % 30f, Is.GreaterThanOrEqualTo(19.9f).Or.LessThan(0.15f), $"t={T}");
                }
            }

            Assert.That(bFirstOnAt20, Is.True);
            Assert.That(OnFrames, Is.InRange(195, 205));
        }

        [Test]
        public void AdvanceCycle_NotRunning_PausesAndHides()
        {
            float Elapsed = 25f;
            Assert.That(WeakPointRules.AdvanceCycle(ref Elapsed, 3f, false, 30f, 10f), Is.False);
            Assert.That(Elapsed, Is.EqualTo(25f));
            Assert.That(WeakPointRules.AdvanceCycle(ref Elapsed, 0.1f, true, 30f, 10f), Is.True);
        }

        [Test]
        public void AdvanceCycle_ActiveCoversCycle_AlwaysOnWhileRunning()
        {
            float Elapsed = 0f;
            Assert.That(WeakPointRules.AdvanceCycle(ref Elapsed, 0.1f, true, 0f, 10f), Is.True);
            Assert.That(WeakPointRules.AdvanceCycle(ref Elapsed, 0.1f, true, 10f, 10f), Is.True);
        }

        [Test]
        public void IsShownInState_OnlyNormal()
        {
            Assert.That(WeakPointRules.IsShownInState(EEnemyState.Normal), Is.True);
            Assert.That(WeakPointRules.IsShownInState(EEnemyState.Groggy), Is.False);
            Assert.That(WeakPointRules.IsShownInState(EEnemyState.Dead), Is.False);
            Assert.That(WeakPointRules.IsShownInState(EEnemyState.PreFight), Is.False);
            Assert.That(WeakPointRules.IsShownInState(EEnemyState.PhaseChange), Is.False);
        }
    }
}
