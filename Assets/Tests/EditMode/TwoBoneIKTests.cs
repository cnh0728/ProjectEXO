using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class TwoBoneIKTests
    {
        private static readonly Vector3 Shoulder = Vector3.zero;
        private static readonly Vector3 Elbow = new Vector3(0.3f, 0f, 0f);
        private static readonly Vector3 Wrist = new Vector3(0.6f, 0f, 0f);

        [Test]
        public void SolvePositions_ReachableTarget_EndOnTargetAndLengthsKept()
        {
            Vector3 Target = new Vector3(0.3f, 0.3f, 0.1f);
            TwoBoneIK.SolvePositions(Shoulder, Elbow, Wrist, Target, new Vector3(0f, -1f, 0f), out Vector3 NewElbow, out Vector3 NewWrist);
            Assert.That((NewWrist - Target).magnitude, Is.LessThan(0.001f));
            Assert.That((NewElbow - Shoulder).magnitude, Is.EqualTo(0.3f).Within(0.001f));
            Assert.That((NewWrist - NewElbow).magnitude, Is.EqualTo(0.3f).Within(0.001f));
            Assert.That(NewElbow.y, Is.LessThan(0.15f), "팔꿈치는 굽힘 방향(pole) 쪽으로 간다");
        }

        [Test]
        public void SolvePositions_UnreachableTarget_ArmStraightTowardTarget()
        {
            Vector3 Target = new Vector3(0f, 2f, 0f);
            TwoBoneIK.SolvePositions(Shoulder, Elbow, Wrist, Target, new Vector3(1f, 0f, 0f), out Vector3 NewElbow, out Vector3 NewWrist);
            Assert.That(Vector3.Angle(NewWrist - Shoulder, Target - Shoulder), Is.LessThan(0.5f));
            Assert.That((NewWrist - Shoulder).magnitude, Is.EqualTo(0.6f).Within(0.001f), "닿지 않으면 팔을 편다");
        }

        [Test]
        public void ParryAxis_PointsTowardBoneRaisedByElevation()
        {
            Vector3 Grip = new Vector3(0f, 1.3f, 0.4f);
            Vector3 Shoulder = new Vector3(0f, 1.35f, -0.15f);

            Vector3 Axis = BowRig.ParryAxis(Grip, Shoulder, 45f);
            Assert.That(Axis.magnitude, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(Vector3.Angle(Vector3.up, Axis), Is.EqualTo(45f).Within(0.01f));
            Assert.That(Vector3.Angle(Vector3.back, Vector3.ProjectOnPlane(Axis, Vector3.up)), Is.LessThan(0.01f), "수평 방향 = 손잡이 → 어깨");
            Assert.That(Vector3.Angle(Vector3.up, BowRig.ParryAxis(Grip, Shoulder, 90f)), Is.LessThan(0.01f));
        }

        [Test]
        public void EvaluateDrawTarget_GrabThenPull()
        {
            Vector3 Nock = new Vector3(0f, 1f, 0.5f);
            Vector3 Anchor = new Vector3(0.1f, 1.5f, -0.1f);
            AnimationCurve Linear = AnimationCurve.Linear(0f, 0f, 1f, 1f);

            Vector3 AtStart = BowRig.EvaluateDrawTarget(0f, 0.4f, Nock, Anchor, Linear, out float WeightStart);
            Assert.That((AtStart - Nock).magnitude, Is.LessThan(1e-5f));
            Assert.That(WeightStart, Is.EqualTo(0f).Within(1e-5f), "충전 시작 = 클립 손 그대로");

            Vector3 AtGrab = BowRig.EvaluateDrawTarget(0.4f, 0.4f, Nock, Anchor, Linear, out float WeightGrab);
            Assert.That((AtGrab - Nock).magnitude, Is.LessThan(1e-5f), "잡는 순간 = 일자 시위의 오늬 점");
            Assert.That(WeightGrab, Is.EqualTo(1f).Within(1e-5f));

            Vector3 AtHalfPull = BowRig.EvaluateDrawTarget(0.7f, 0.4f, Nock, Anchor, Linear, out _);
            Assert.That((AtHalfPull - Vector3.Lerp(Nock, Anchor, 0.5f)).magnitude, Is.LessThan(1e-4f));

            Vector3 AtFull = BowRig.EvaluateDrawTarget(1f, 0.4f, Nock, Anchor, Linear, out _);
            Assert.That((AtFull - Anchor).magnitude, Is.LessThan(1e-5f), "완충 = 고정점");
        }

        [Test]
        public void ChargeAnimation_PoseCompleteRatio_ReachesEndEarly()
        {
            FChargeAnimation Charge = new FChargeAnimation { StartNormalizedTime = 0f, EndNormalizedTime = 0.3f, PoseCompleteRatio = 0.4f };
            Assert.That(Charge.Evaluate(0.2f), Is.EqualTo(0.15f).Within(1e-4f));
            Assert.That(Charge.Evaluate(0.4f), Is.EqualTo(0.3f).Within(1e-4f));
            Assert.That(Charge.Evaluate(0.9f), Is.EqualTo(0.3f).Within(1e-4f), "완료 뒤에는 끝 자세에 멈춘다");
        }
    }
}
