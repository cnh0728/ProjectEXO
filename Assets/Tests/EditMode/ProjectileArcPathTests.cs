using System;
using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class ProjectileArcPathTests
    {
        private const float Epsilon = 0.0001f;

        [Test]
        public void Arc_StartsAndReturnsToAimLine_WidestAtHalf()
        {
            Assert.AreEqual(0f, ProjectileArcPath.ArcLateral(0f, 8f, 1.5f), Epsilon);
            Assert.AreEqual(0f, ProjectileArcPath.ArcLateral(8f, 8f, 1.5f), Epsilon);
            Assert.AreEqual(1.5f, ProjectileArcPath.ArcLateral(4f, 8f, 1.5f), Epsilon);
        }

        [Test]
        public void Arc_PastConvergePoint_ContinuesToOtherSideWithoutJump()
        {
            float Before = ProjectileArcPath.ArcLateral(7.99f, 8f, 1.5f);
            float After = ProjectileArcPath.ArcLateral(8.01f, 8f, 1.5f);
            Assert.Greater(Before, 0f);
            Assert.Less(After, 0f);
            Assert.Less(Math.Abs(After - Before), 0.02f);
            Assert.Less(ProjectileArcPath.ArcLateral(16f, 8f, 1.5f), After);
        }

        [Test]
        public void SideSign_MirrorsPath()
        {
            FArcOffset Right = ProjectileArcPath.Evaluate(3f, 0.15f, 8f, 1f, 1.5f, 0.25f, 3f);
            FArcOffset Left = ProjectileArcPath.Evaluate(3f, 0.15f, 8f, -1f, 1.5f, 0.25f, 3f);
            Assert.AreEqual(Right.Lateral, -Left.Lateral, Epsilon);
            Assert.AreEqual(Right.Vertical, Left.Vertical, Epsilon);
        }

        [Test]
        public void Flutter_StaysWithinAmplitude_AndStartsAtOrigin()
        {
            FArcOffset Start = ProjectileArcPath.Evaluate(0f, 0f, 8f, 1f, 1.5f, 0.25f, 3f);
            Assert.AreEqual(0f, Start.Lateral, Epsilon);
            Assert.AreEqual(0f, Start.Vertical, Epsilon);

            for (int I = 0; I <= 200; I++)
            {
                float T = I * 0.005f;
                FArcOffset Offset = ProjectileArcPath.Evaluate(0f, T, 8f, 1f, 1.5f, 0.25f, 3f);
                Assert.LessOrEqual(Math.Abs(Offset.Vertical), 0.25f + Epsilon);
                Assert.LessOrEqual(Math.Abs(Offset.Lateral), 0.125f + Epsilon);
            }
        }

        [Test]
        public void Evaluate_IsDeterministic()
        {
            FArcOffset A = ProjectileArcPath.Evaluate(5.3f, 0.265f, 7f, -1f, 2f, 0.2f, 2.5f);
            FArcOffset B = ProjectileArcPath.Evaluate(5.3f, 0.265f, 7f, -1f, 2f, 0.2f, 2.5f);
            Assert.AreEqual(A.Lateral, B.Lateral);
            Assert.AreEqual(A.Vertical, B.Vertical);
        }

        private static float SpeedAt(float U, float Ratio, float Power)
        {
            const float Du = 0.001f;
            float From = Math.Max(0f, U - Du);
            float To = Math.Min(1f, U + Du);
            return (ProjectileArcPath.EasedDistance(20f, To, Ratio, Power) - ProjectileArcPath.EasedDistance(20f, From, Ratio, Power)) / (To - From);
        }

        [TestCase(0.4f, 2f)]
        [TestCase(0.1f, 3f)]
        public void EasedDistance_KeepsRange_StartsAtRatioAndEndsFaster(float Ratio, float Power)
        {
            Assert.AreEqual(0f, ProjectileArcPath.EasedDistance(20f, 0f, Ratio, Power), Epsilon);
            Assert.AreEqual(20f, ProjectileArcPath.EasedDistance(20f, 1f, Ratio, Power), Epsilon);
            Assert.AreEqual(20f, ProjectileArcPath.EasedDistance(20f, 1.5f, Ratio, Power), Epsilon);
            Assert.AreEqual(20f * Ratio, SpeedAt(0f, Ratio, Power), 0.1f);
            Assert.AreEqual(20f * (Ratio + (1f - Ratio) * Power), SpeedAt(1f, Ratio, Power), 0.2f);
        }

        [Test]
        public void EasedDistance_PowerThree_AccelerationGrows()
        {
            float Early = SpeedAt(0.3f, 0.1f, 3f) - SpeedAt(0.2f, 0.1f, 3f);
            float Late = SpeedAt(0.9f, 0.1f, 3f) - SpeedAt(0.8f, 0.1f, 3f);
            Assert.Greater(Late, Early * 2f);
        }

        [Test]
        public void EasedDistance_RatioOne_IsConstantSpeed()
        {
            for (int I = 0; I <= 10; I++)
            {
                Assert.AreEqual(20f * I / 10f, ProjectileArcPath.EasedDistance(20f, I / 10f, 1f, 3f), Epsilon);
            }
        }

        [Test]
        public void ConvergeDistance_UsesTarget_ClampsAndFallsBack()
        {
            Assert.AreEqual(6f, ProjectileArcPath.ResolveConvergeDistance(6f, 7f, 3f, 16f), Epsilon);
            Assert.AreEqual(3f, ProjectileArcPath.ResolveConvergeDistance(1f, 7f, 3f, 16f), Epsilon);
            Assert.AreEqual(16f, ProjectileArcPath.ResolveConvergeDistance(30f, 7f, 3f, 16f), Epsilon);
            Assert.AreEqual(7f, ProjectileArcPath.ResolveConvergeDistance(0f, 7f, 3f, 16f), Epsilon);
        }
    }
}
