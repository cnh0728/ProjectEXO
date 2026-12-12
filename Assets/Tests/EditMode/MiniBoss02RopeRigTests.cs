using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss02RopeRigTests
    {
        private const string TestPrefabPath = "Assets/Prefabs/PF_MiniBoss02_RopeTest.prefab";
        private const string IdleMotionPath = "Assets/Data/Combat/DA_ChainMotion_MB2_Idle.asset";
        private const string SpinMotionPath = "Assets/Data/Combat/DA_ChainMotion_MB2_TestSpin.asset";
        private const float RopeLength = 3f;

        private readonly List<GameObject> Spawned = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            for (int I = 0; I < Spawned.Count; I++)
            {
                if (Spawned[I] != null) Object.DestroyImmediate(Spawned[I]);
            }

            Spawned.Clear();
        }

        [TestCase(0.5f, 4f, true, 0.5f)]
        [TestCase(4.5f, 4f, true, 0.5f)]
        [TestCase(-0.5f, 4f, true, 3.5f)]
        [TestCase(5f, 4f, false, 4f)]
        [TestCase(-1f, 4f, false, 0f)]
        [TestCase(3f, 0f, true, 3f)]
        public void WrapTime_LoopAndClamp(float Time, float Duration, bool bLoop, float Expected)
        {
            Assert.AreEqual(Expected, BoneChainMotionRules.WrapTime(Time, Duration, bLoop), 1e-4f);
        }

        [Test]
        public void SegmentDirection_AlwaysUnitLength()
        {
            for (int Angle = -720; Angle <= 720; Angle += 37)
            {
                for (int Bank = -80; Bank <= 80; Bank += 20)
                {
                    for (int Bone = 0; Bone < 8; Bone++)
                    {
                        BoneChainMotionRules.SegmentDirection(Angle, Bank, 15f, 6f, 1.5f, Bone, out float X, out float Y, out float Z);
                        Assert.AreEqual(1f, Mathf.Sqrt(X * X + Y * Y + Z * Z), 1e-4f);
                    }
                }
            }
        }

        [Test]
        public void SegmentDirection_ZeroAngle_PointsForward_PositiveAngle_TurnsRight()
        {
            BoneChainMotionRules.SegmentDirection(0f, 0f, 0f, 0f, 0f, 0, out float X0, out float Y0, out float Z0);
            Assert.AreEqual(0f, X0, 1e-5f);
            Assert.AreEqual(0f, Y0, 1e-5f);
            Assert.AreEqual(1f, Z0, 1e-5f);

            BoneChainMotionRules.SegmentDirection(90f, 0f, 0f, 0f, 0f, 0, out float X1, out _, out float Z1);
            Assert.AreEqual(1f, X1, 1e-5f);
            Assert.AreEqual(0f, Z1, 1e-5f);

            BoneChainMotionRules.SegmentDirection(90f, 30f, 0f, 0f, 0f, 0, out _, out float YBank, out _);
            Assert.Less(YBank, 0f, "+ 기울기는 오른쪽이 아래");

            BoneChainMotionRules.SegmentDirection(0f, 0f, 20f, 0f, 0f, 0, out _, out float YLift, out _);
            Assert.Greater(YLift, 0f);
        }

        [TestCase(-0.1f, 0.3f, 0f)]
        [TestCase(0.15f, 0.3f, 0.5f)]
        [TestCase(1f, 0.3f, 1f)]
        [TestCase(0f, 0f, 1f)]
        public void BlendAlpha_ClampedRatio(float Since, float Blend, float Expected)
        {
            Assert.AreEqual(Expected, BoneChainMotionRules.BlendAlpha(Since, Blend), 1e-5f);
        }

        [TestCase(IdleMotionPath)]
        [TestCase(SpinMotionPath)]
        public void MotionData_HasCurvesAndDuration(string Path)
        {
            BoneChainMotionData Motion = AssetDatabase.LoadAssetAtPath<BoneChainMotionData>(Path);
            Assert.IsNotNull(Motion, Path);
            Assert.Greater(Motion.Duration, 0f);
            Assert.Greater(Motion.Angle.length, 0);
            Assert.Greater(Motion.Bank.length, 0);
            Assert.Greater(Motion.Lift.length, 0);
            Assert.Greater(Motion.AngleLag.length, 0);
            Assert.Greater(Motion.Droop.length, 0);
        }

        [Test]
        public void TestPrefab_ChainAndMotion_ShareBonesAndLengthIsThreeMeters()
        {
            GameObject Instance = SpawnTestPrefab();
            EnemyStrikeChain Chain = Instance.GetComponentInChildren<EnemyStrikeChain>();
            BoneChainMotion Motion = Instance.GetComponentInChildren<BoneChainMotion>();
            Assert.IsNotNull(Chain);
            Assert.IsNotNull(Motion);
            Assert.AreEqual(Chain.BoneCount, Motion.BoneCount);
            Assert.GreaterOrEqual(Chain.BoneCount, 2);

            for (float Now = 0f; Now < 8f; Now += 0.7f)
            {
                Motion.Apply(Now);
                float Length = 0f;
                for (int I = 1; I < Chain.BoneCount; I++)
                {
                    Assert.IsNotNull(Chain.GetBone(I));
                    Length += Vector3.Distance(Chain.GetBone(I - 1).position, Chain.GetBone(I).position);
                }

                Assert.AreEqual(RopeLength, Length, 0.01f, $"Now={Now}");
            }
        }

        [Test]
        public void TestPrefab_SameMotionTime_SamePose()
        {
            GameObject Instance = SpawnTestPrefab();
            EnemyStrikeChain Chain = Instance.GetComponentInChildren<EnemyStrikeChain>();
            BoneChainMotion Motion = Instance.GetComponentInChildren<BoneChainMotion>();
            BoneChainMotionData Idle = AssetDatabase.LoadAssetAtPath<BoneChainMotionData>(IdleMotionPath);

            Motion.Apply(10f);
            Motion.Apply(11.3f);
            Vector3 First = Chain.GetBone(Chain.BoneCount - 1).position;
            Motion.Apply(11.3f + Idle.Duration);
            Vector3 NextLoop = Chain.GetBone(Chain.BoneCount - 1).position;
            Motion.Apply(11.3f);
            Vector3 Second = Chain.GetBone(Chain.BoneCount - 1).position;

            Assert.Less(Vector3.Distance(First, Second), 1e-3f);
            // 물결은 반복 길이와 주기가 달라 다음 바퀴의 같은 시각이 물결 폭만큼만 다르다 (이음매 없이 흐르게 하려는 것)
            Assert.Less(Vector3.Distance(First, NextLoop), 0.05f);
        }

        [Test]
        public void TestPrefab_ClothRootsAreNotStrikeChainBones()
        {
            GameObject Instance = SpawnTestPrefab();
            EnemyStrikeChain Chain = Instance.GetComponentInChildren<EnemyStrikeChain>();
            HashSet<Transform> StrikeBones = new HashSet<Transform>();
            for (int I = 0; I < Chain.BoneCount; I++) StrikeBones.Add(Chain.GetBone(I));

            int ClothCount = 0;
            foreach (Component Item in Instance.GetComponentsInChildren<Component>(true))
            {
                if (Item == null || Item.GetType().Name != "MagicaCloth") continue;
                ClothCount++;
                SerializedProperty Roots = new SerializedObject(Item).FindProperty("serializeData.rootBones");
                Assert.IsNotNull(Roots, "MagicaCloth rootBones 경로");
                Assert.Greater(Roots.arraySize, 0);
                for (int I = 0; I < Roots.arraySize; I++)
                {
                    Transform Root = Roots.GetArrayElementAtIndex(I).objectReferenceValue as Transform;
                    Assert.IsNotNull(Root);
                    Assert.IsFalse(StrikeBones.Contains(Root), "판정 본을 천 시뮬레이션이 움직이면 피어마다 판정 위치가 달라진다");
                }
            }

            Assert.AreEqual(1, ClothCount);
        }

        private GameObject SpawnTestPrefab()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TestPrefabPath);
            Assert.IsNotNull(Prefab, TestPrefabPath);
            GameObject Instance = (GameObject)PrefabUtility.InstantiatePrefab(Prefab);
            Spawned.Add(Instance);
            return Instance;
        }
    }
}
