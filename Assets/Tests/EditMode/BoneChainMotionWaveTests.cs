using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class BoneChainMotionWaveTests
    {
        private const int LastBone = 7;

        private static BoneChainMotionData Make(float TimeLag, bool bLoop = true)
        {
            BoneChainMotionData D = ScriptableObject.CreateInstance<BoneChainMotionData>();
            D.Duration = 2f;
            D.bLoop = bLoop;
            D.Angle = AnimationCurve.Linear(0f, 0f, 2f, 900f);
            D.Bank = AnimationCurve.Constant(0f, 2f, 0f);
            D.Lift = AnimationCurve.Constant(0f, 2f, 0f);
            D.AngleLag = AnimationCurve.Constant(0f, 2f, 0f);
            D.Droop = AnimationCurve.Constant(0f, 2f, 0f);
            D.TimeLag = AnimationCurve.Constant(0f, 2f, TimeLag);
            return D;
        }

        private static Vector3 Direction(BoneChainMotionData D, float Time, int Bone, int Last = LastBone)
        {
            D.Evaluate(Time, Bone, out float X, out float Y, out float Z, -1f, Last);
            return new Vector3(X, Y, Z);
        }

        [Test]
        public void WaveAngles_ZeroAmplitude_IsZero_AndStaysWithinAmplitude()
        {
            BoneChainMotionRules.WaveAngles(0.37f, 3, 0f, 4f, 2f, out float Side, out float Up);
            Assert.AreEqual(0f, Side);
            Assert.AreEqual(0f, Up);

            for (float T = 0f; T < 3f; T += 0.013f)
            {
                BoneChainMotionRules.WaveAngles(T, 3, 8f, 4f, 2.5f, out Side, out Up);
                Assert.LessOrEqual(Mathf.Abs(Side), 8.001f);
                Assert.LessOrEqual(Mathf.Abs(Up), 8.001f);
            }
        }

        [Test]
        public void AddWave_KeepsUnitLength_AndTurnsByAngle()
        {
            float X = 0f, Y = 0f, Z = 1f;
            BoneChainMotionRules.AddWave(ref X, ref Y, ref Z, 10f, 0f);
            Assert.AreEqual(1f, Mathf.Sqrt(X * X + Y * Y + Z * Z), 1e-4f);
            Assert.AreEqual(10f, Vector3.Angle(Vector3.forward, new Vector3(X, Y, Z)), 1e-2f);
            Assert.AreEqual(0f, Y, 1e-5f, "옆 물결은 높이를 바꾸지 않는다.");

            float DX = 0f, DY = -1f, DZ = 0f;
            BoneChainMotionRules.AddWave(ref DX, ref DY, ref DZ, 10f, 5f);
            Assert.AreEqual(1f, Mathf.Sqrt(DX * DX + DY * DY + DZ * DZ), 1e-4f, "수직 아래로 늘어진 구간도 깨지지 않는다.");
        }

        [Test]
        public void Evaluate_DefaultFields_SameAsBeforeForEveryBone()
        {
            BoneChainMotionData D = Make(0.04f);
            try
            {
                for (int Bone = 0; Bone <= LastBone; Bone++)
                {
                    D.Evaluate(1.3f, Bone, out float X, out float Y, out float Z);
                    Assert.Less(Vector3.Angle(new Vector3(X, Y, Z), Direction(D, 1.3f, Bone)), 0.05f, "기본값(직선 분배·물결 0)이면 이전과 같은 자세다.");
                }
            }
            finally
            {
                Object.DestroyImmediate(D);
            }
        }

        [Test]
        public void Evaluate_Wave_LeavesRootAlone_BendsMiddle_WithinAmplitude()
        {
            BoneChainMotionData Plain = Make(0f);
            BoneChainMotionData Waved = Make(0f);
            Waved.WaveAmplitude = 8f;
            try
            {
                float Largest = 0f;
                for (float T = 0f; T < 2f; T += 0.017f)
                {
                    Assert.Less(Vector3.Angle(Direction(Plain, T, 0), Direction(Waved, T, 0)), 0.01f, "뿌리는 흔들리지 않는다 (몸 따라가기가 뿌리 방향을 쓴다).");
                    Largest = Mathf.Max(Largest, Vector3.Angle(Direction(Plain, T, 4), Direction(Waved, T, 4)));
                }

                Assert.Greater(Largest, 4f, "중간 구간은 물결친다.");
                Assert.Less(Largest, 8f * 1.42f, "옆·위를 합쳐도 최대각의 √2배를 넘지 않는다.");
            }
            finally
            {
                Object.DestroyImmediate(Plain);
                Object.DestroyImmediate(Waved);
            }
        }

        [Test]
        public void Evaluate_Wave_KeepsFlowingAfterNonLoopMotionEnds()
        {
            BoneChainMotionData D = Make(0f, false);
            D.WaveAmplitude = 8f;
            try
            {
                Assert.Greater(Vector3.Angle(Direction(D, 2.1f, 4), Direction(D, 2.25f, 4)), 0.5f);
            }
            finally
            {
                Object.DestroyImmediate(D);
            }
        }

        [Test]
        public void Evaluate_FrontLoadedLagProfile_BendsRootSide_KeepsTipStraight()
        {
            BoneChainMotionData Linear = Make(0.02f);
            BoneChainMotionData Front = Make(0.02f);
            Front.LagProfile = new AnimationCurve(new Keyframe(0f, 0f, 0f, 2f), new Keyframe(0.5f, 1f, 0f, 0f), new Keyframe(1f, 1f, 0f, 0f));
            try
            {
                Assert.Greater(Vector3.Angle(Direction(Linear, 1f, 5), Direction(Linear, 1f, 7)), 5f);
                Assert.Less(Vector3.Angle(Direction(Front, 1f, 5), Direction(Front, 1f, 7)), 0.5f, "지연이 앞에서 다 쌓이면 끝 구간은 말리지 않는다.");
                Assert.AreEqual(Vector3.Angle(Direction(Linear, 1f, 0), Direction(Linear, 1f, 7)), Vector3.Angle(Direction(Front, 1f, 0), Direction(Front, 1f, 7)), 0.5f, "뿌리~끝 전체 지연은 같다.");
            }
            finally
            {
                Object.DestroyImmediate(Linear);
                Object.DestroyImmediate(Front);
            }
        }

        [Test]
        public void ChainMotionAssets_ProfileAndWaveShape_StartAtRoot()
        {
            foreach (string Guid in AssetDatabase.FindAssets("t:BoneChainMotionData"))
            {
                BoneChainMotionData D = AssetDatabase.LoadAssetAtPath<BoneChainMotionData>(AssetDatabase.GUIDToAssetPath(Guid));
                Assert.AreEqual(0f, D.LagProfile.Evaluate(0f), 1e-3f, D.name + ": 뿌리의 지연은 0이어야 한다.");
                Assert.AreEqual(1f, D.LagProfile.Evaluate(1f), 1e-3f, D.name + ": 끝에서 지연이 전부 쌓여야 TimeLag 값의 뜻이 유지된다.");
                if (D.WaveAmplitude > 0f)
                {
                    Assert.AreEqual(0f, D.WaveShape.Evaluate(0f), 1e-3f, D.name + ": 뿌리는 물결치지 않아야 한다.");
                    Assert.Greater(D.WaveLength, 0f, D.name);
                }
            }
        }
    }
}
