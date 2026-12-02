using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class BoneChainMotionTimeLagTests
    {
        private static BoneChainMotionData Make(float TimeLag)
        {
            BoneChainMotionData D = ScriptableObject.CreateInstance<BoneChainMotionData>();
            D.Duration = 2f;
            D.bLoop = true;
            D.Angle = AnimationCurve.Linear(0f, 0f, 2f, 720f);
            D.Bank = AnimationCurve.Linear(0f, -30f, 2f, 30f);
            D.Lift = AnimationCurve.Constant(0f, 2f, 10f);
            D.AngleLag = AnimationCurve.Constant(0f, 2f, 4f);
            D.Droop = AnimationCurve.Constant(0f, 2f, 1f);
            D.TimeLag = AnimationCurve.Constant(0f, 2f, TimeLag);
            return D;
        }

        [Test]
        public void Evaluate_ZeroTimeLag_MatchesSameTimePose()
        {
            BoneChainMotionData D = Make(0f);
            try
            {
                for (int Bone = 0; Bone < 9; Bone++)
                {
                    D.Evaluate(0.73f, Bone, out float X, out float Y, out float Z);
                    BoneChainMotionRules.SegmentDirection(D.Angle.Evaluate(0.73f), D.Bank.Evaluate(0.73f), D.Lift.Evaluate(0.73f), 4f, 1f, Bone, out float EX, out float EY, out float EZ);
                    Assert.AreEqual(EX, X, 1e-5f);
                    Assert.AreEqual(EY, Y, 1e-5f);
                    Assert.AreEqual(EZ, Z, 1e-5f);
                }
            }
            finally
            {
                Object.DestroyImmediate(D);
            }
        }

        [Test]
        public void Evaluate_TimeLag_BoneFollowsEarlierPose()
        {
            BoneChainMotionData Lagged = Make(0.04f);
            BoneChainMotionData Plain = Make(0f);
            try
            {
                const int Bone = 6;
                Lagged.Evaluate(1.3f, Bone, out float X, out float Y, out float Z);
                Plain.Evaluate(1.3f - 0.04f * Bone, Bone, out float EX, out float EY, out float EZ);
                Assert.AreEqual(EX, X, 1e-4f);
                Assert.AreEqual(EY, Y, 1e-4f);
                Assert.AreEqual(EZ, Z, 1e-4f);

                Lagged.Evaluate(1.3f, 0, out float RX, out float RY, out float RZ);
                Plain.Evaluate(1.3f, 0, out float PX, out float PY, out float PZ);
                Assert.AreEqual(PX, RX, 1e-5f, "뿌리 본은 지연이 없다");
                Assert.AreEqual(PY, RY, 1e-5f);
                Assert.AreEqual(PZ, RZ, 1e-5f);
            }
            finally
            {
                Object.DestroyImmediate(Lagged);
                Object.DestroyImmediate(Plain);
            }
        }
    }
}
