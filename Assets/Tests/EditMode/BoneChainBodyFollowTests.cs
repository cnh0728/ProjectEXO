using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class BoneChainBodyFollowTests
    {
        private const string PrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss02.prefab";

        [Test]
        public void Compute_ZeroConfig_LeavesBodyAlone()
        {
            FChainBodyPose Pose = ChainBodyFollowRules.Compute(1f, 0f, 0f, default);
            Assert.AreEqual(0f, Pose.HeadX + Pose.HeadZ + Pose.HeadTurn + Pose.SpineX + Pose.SpineZ, 1e-5f);
        }

        [Test]
        public void Compute_RopeToTheRight_TiltsAndTurnsHeadRight()
        {
            FChainBodyPose Pose = ChainBodyFollowRules.Compute(1f, 0f, 0f, new FChainBodyFollow { HeadTilt = 20f, HeadTurn = 15f, SpineLean = 10f });
            Assert.AreEqual(20f, Pose.HeadX, 1e-3f);
            Assert.AreEqual(0f, Pose.HeadZ, 1e-3f);
            Assert.AreEqual(15f, Pose.HeadTurn, 1e-3f);
            Assert.AreEqual(10f, Pose.SpineX, 1e-3f);
        }

        [Test]
        public void Compute_Lead90_PutsHeadAheadOfRopeClockwise()
        {
            // 끈이 정면(+Z)일 때 시계 방향으로 90° 앞선 곳은 오른쪽(+X)
            FChainBodyPose Pose = ChainBodyFollowRules.Compute(0f, 0f, 1f, new FChainBodyFollow { HeadTilt = 10f, HeadLead = 90f });
            Assert.AreEqual(10f, Pose.HeadX, 1e-3f);
            Assert.AreEqual(0f, Pose.HeadZ, 1e-3f);
        }

        [Test]
        public void Compute_LowRope_LeansMore()
        {
            FChainBodyFollow Follow = new FChainBodyFollow { SpineLean = 10f, SpineLeanLow = 20f };
            float Level = ChainBodyFollowRules.Compute(1f, 0f, 0f, Follow).SpineX;
            float Low = ChainBodyFollowRules.Compute(0.8f, -0.6f, 0f, Follow).SpineX;
            Assert.AreEqual(10f, Level, 1e-3f);
            Assert.AreEqual(22f, Low, 1e-3f);
        }

        [Test]
        public void Compute_StraightDownRope_DoesNotProduceNaN()
        {
            FChainBodyPose Pose = ChainBodyFollowRules.Compute(0f, -1f, 0f, new FChainBodyFollow { HeadTilt = 20f, SpineLean = 10f, SpineLeanLow = 10f });
            Assert.AreEqual(0f, Pose.HeadX + Pose.HeadZ + Pose.SpineX + Pose.SpineZ, 1e-5f);
        }

        [Test]
        public void MiniBoss02Prefab_BodyFollow_IsWiredToRopeAndBones()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            BoneChainMotion Rope = Prefab.GetComponentInChildren<BoneChainMotion>(true);
            Assert.IsNotNull(Rope);
            BoneChainBodyFollow Follow = new SerializedObject(Rope).FindProperty("BodyFollow").objectReferenceValue as BoneChainBodyFollow;
            Assert.IsNotNull(Follow, "BoneChainMotion.BodyFollow가 비어 있다.");
            Assert.Greater(Follow.SpineCount, 0);
            Assert.Greater(Follow.HeadCount, 0);
            foreach (string Field in new[] { "SpineBones", "HeadBones" })
            {
                SerializedProperty Bones = new SerializedObject(Follow).FindProperty(Field);
                for (int I = 0; I < Bones.arraySize; I++)
                {
                    Assert.IsNotNull(Bones.GetArrayElementAtIndex(I).objectReferenceValue, Field + "[" + I + "]");
                }
            }
        }

        [Test]
        public void MiniBoss02Follow_TiltsStayWithinNeckAndSpineLimits()
        {
            foreach (string Guid in AssetDatabase.FindAssets("DA_ChainMotion_MB2 t:BoneChainMotionData"))
            {
                BoneChainMotionData Data = AssetDatabase.LoadAssetAtPath<BoneChainMotionData>(AssetDatabase.GUIDToAssetPath(Guid));
                Assert.LessOrEqual(Data.Follow.HeadTilt, 30f, Data.name);
                Assert.LessOrEqual(Mathf.Abs(Data.Follow.HeadTurn), 40f, Data.name);
                Assert.LessOrEqual(Data.Follow.SpineLean + Data.Follow.SpineLeanLow, 35f, Data.name);
            }
        }
    }
}
