using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class BoneChainMotionSlackTests
    {
        private static BoneChainMotionData Make(float DegreesPerSecond, float SlackDroop)
        {
            BoneChainMotionData D = ScriptableObject.CreateInstance<BoneChainMotionData>();
            D.Duration = 2f;
            D.bLoop = true;
            D.Angle = AnimationCurve.Linear(0f, 0f, 2f, DegreesPerSecond * 2f);
            D.Bank = AnimationCurve.Constant(0f, 2f, 0f);
            D.Lift = AnimationCurve.Constant(0f, 2f, 0f);
            D.AngleLag = AnimationCurve.Constant(0f, 2f, 0f);
            D.Droop = AnimationCurve.Constant(0f, 2f, 0f);
            D.TimeLag = AnimationCurve.Constant(0f, 2f, 0f);
            D.SlackDroop = SlackDroop;
            D.TautSpeed = 200f;
            return D;
        }

        [Test]
        public void SlackFactor_StillIsOne_FastIsZero_OffWhenNoTautSpeed()
        {
            Assert.AreEqual(1f, BoneChainMotionRules.SlackFactor(0f, 200f), 1e-4f);
            Assert.AreEqual(0f, BoneChainMotionRules.SlackFactor(200f, 200f), 1e-4f);
            Assert.AreEqual(0f, BoneChainMotionRules.SlackFactor(900f, 200f), 1e-4f);
            Assert.AreEqual(0f, BoneChainMotionRules.SlackFactor(0f, 0f), 1e-4f);
        }

        [Test]
        public void SagTowardDown_TurnsByAngle_NeverPastStraightDown_KeepsUnitLength()
        {
            float X = 0f, Y = 0f, Z = 1f;
            BoneChainMotionRules.SagTowardDown(ref X, ref Y, ref Z, 30f);
            Assert.AreEqual(-0.5f, Y, 1e-3f);
            Assert.AreEqual(1f, Mathf.Sqrt(X * X + Y * Y + Z * Z), 1e-3f);

            BoneChainMotionRules.SagTowardDown(ref X, ref Y, ref Z, 500f);
            Assert.AreEqual(-1f, Y, 1e-3f);
            Assert.AreEqual(0f, Z, 1e-3f);
        }

        [Test]
        public void SagTowardDown_StopsAtFloor_AndLeavesLowerDirectionsAlone()
        {
            float X = 0f, Y = 0f, Z = 1f;
            BoneChainMotionRules.SagTowardDown(ref X, ref Y, ref Z, 80f, -0.5f);
            Assert.AreEqual(-0.5f, Y, 1e-3f, "처짐은 한계 기울기에서 멈춘다.");

            float LowY = -0.8f, LowZ = 0.6f, LowX = 0f;
            BoneChainMotionRules.SagTowardDown(ref LowX, ref LowY, ref LowZ, 30f, -0.5f);
            Assert.AreEqual(-0.8f, LowY, 1e-4f, "곡선이 이미 한계보다 낮으면 건드리지 않는다.");
        }

        [Test]
        public void Evaluate_SlowRopeHangs_FastRopeStaysStraight()
        {
            BoneChainMotionData Slow = Make(20f, 5f);
            BoneChainMotionData Fast = Make(600f, 5f);
            BoneChainMotionData Off = Make(20f, 0f);
            try
            {
                Slow.Evaluate(1f, 7, out _, out float SlowY, out _);
                Fast.Evaluate(1f, 7, out _, out float FastY, out _);
                Off.Evaluate(1f, 7, out _, out float OffY, out _);
                Assert.Less(SlowY, -0.4f, "느린 끈은 끝이 아래로 늘어진다.");
                Assert.AreEqual(0f, FastY, 1e-3f, "빠른 끈은 곡선 방향 그대로다.");
                Assert.AreEqual(0f, OffY, 1e-3f, "값이 0이면 이전과 같다.");

                Slow.Evaluate(1f, 0, out _, out float RootY, out _);
                Assert.Greater(RootY, SlowY, "뿌리보다 끝이 더 처진다.");
            }
            finally
            {
                Object.DestroyImmediate(Slow);
                Object.DestroyImmediate(Fast);
                Object.DestroyImmediate(Off);
            }
        }

        [Test]
        public void SagFloor_KeepsTipAboveClearance()
        {
            BoneChainMotionData D = Make(0f, 20f);
            try
            {
                D.SlackClearance = 0.3f;
                float Floor = D.SagFloor(3.3f, 4.5f);
                Assert.AreEqual(-(3.3f - 0.3f) / 4.5f, Floor, 1e-4f);
                for (int Bone = 0; Bone < 9; Bone++)
                {
                    D.Evaluate(1f, Bone, out _, out float Y, out _, Floor);
                    Assert.GreaterOrEqual(Y, Floor - 1e-3f);
                }
            }
            finally
            {
                Object.DestroyImmediate(D);
            }
        }
    }
}
