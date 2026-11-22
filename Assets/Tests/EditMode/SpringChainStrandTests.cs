using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class SpringChainStrandTests
    {
        private const string HairDataPath = "Assets/Data/Feedback/DA_HairSpring_MiniBoss01.asset";
        private const string BossPrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss01.prefab";

        [Test]
        public void StrandStiffness_ScaleOne_IsConstant()
        {
            for (int I = 0; I <= 10; I++)
            {
                Assert.AreEqual(0.05f, SpringChainSolver.GetStrandStiffness(0.05f, 1f, 0f, 1f, I / 10f), 1e-6f);
            }
        }

        [Test]
        public void StrandStiffness_FallsFromRootToTip_Geometrically()
        {
            Assert.AreEqual(0.01f, SpringChainSolver.GetStrandStiffness(0.01f, 0.01f, 0f, 1f, 0f), 1e-6f, "가닥 뿌리 = 뿌리 강성");
            Assert.AreEqual(0.001f, SpringChainSolver.GetStrandStiffness(0.01f, 0.01f, 0f, 1f, 0.5f), 1e-6f, "가운데 = 뿌리 × 배율^0.5");
            Assert.AreEqual(0.0001f, SpringChainSolver.GetStrandStiffness(0.01f, 0.01f, 0f, 1f, 1f), 1e-7f, "끝 = 뿌리 × 배율");
            Assert.AreEqual(0f, SpringChainSolver.GetStrandStiffness(0.01f, 0f, 0f, 1f, 0.2f), 1e-7f, "배율 0이면 뿌리 밖은 자유");
        }

        [Test]
        public void StrandStiffness_ChildChain_ContinuesWithoutStep()
        {
            float ParentTip = SpringChainSolver.GetStrandStiffness(0.01f, 0.005f, 0f, 6f / 9f, 1f);
            float ChildRoot = SpringChainSolver.GetStrandStiffness(0.01f, 0.005f, 6f / 9f, 1f, 0f);
            Assert.AreEqual(ParentTip, ChildRoot, 1e-7f, "땋은 머리 끝과 댕기 뿌리 강성이 같아야 한다");
            Assert.Less(SpringChainSolver.GetStrandStiffness(0.01f, 0.005f, 6f / 9f, 1f, 1f), ChildRoot, "댕기 끝이 더 자유롭다");
        }

        [Test]
        public void ShiftParticles_MovesPositionAndPrevious_WithoutAddingVelocity()
        {
            Vector3[] Pos = { Vector3.zero, new Vector3(0f, -1f, 0f), new Vector3(0.1f, -2f, 0f) };
            Vector3[] Prev = { Vector3.zero, new Vector3(0f, -0.9f, 0f), new Vector3(0.1f, -2f, 0f) };
            Vector3 VelocityBefore = Pos[1] - Prev[1];
            SpringChainSolver.ShiftParticles(Pos, Prev, 3, new Vector3(0f, -0.5f, 0f));
            Assert.AreEqual(Vector3.zero, Pos[0], "뿌리는 옮기지 않는다 (애니메이션 위치를 따른다)");
            Assert.AreEqual(-1.5f, Pos[1].y, 1e-6f);
            Assert.AreEqual(-2.5f, Pos[2].y, 1e-6f);
            Assert.AreEqual(VelocityBefore, Pos[1] - Prev[1], "속도는 그대로");
        }

        [Test]
        public void MiniBoss01Hair_FollowsRootMotion_OtherSpringsDoNot()
        {
            SpringChainData Hair = AssetDatabase.LoadAssetAtPath<SpringChainData>(HairDataPath);
            Assert.That(Hair.Config.RootFollow, Is.InRange(0.3f, 0.95f), "쓰러질 때 머리카락이 뒤에 남아 수직으로 들리지 않게");
            foreach (string Path in new[] { "Assets/Data/Feedback/DA_SkirtSpring_MiniBoss01.asset", "Assets/Data/Feedback/DA_HansamSpring_MiniBoss01.asset" })
            {
                SpringChainData Other = AssetDatabase.LoadAssetAtPath<SpringChainData>(Path);
                Assert.IsNotNull(Other, Path);
                Assert.AreEqual(0f, Other.Config.RootFollow, $"{Path}: 치마·한삼은 기존 동작 유지");
            }
        }

        [Test]
        public void MiniBoss01Hair_CollidesWithShouldersAndSegments()
        {
            SpringChainData Hair = AssetDatabase.LoadAssetAtPath<SpringChainData>(HairDataPath);
            Assert.IsTrue(Hair.Config.bCollideSegments, "마디 사이 선분도 몸을 뚫지 않게");
            bool bLeft = false, bRight = false;
            foreach (FSpringCollisionCapsule Capsule in Hair.Config.Capsules)
            {
                bLeft |= Capsule.StartBone == HumanBodyBones.LeftShoulder;
                bRight |= Capsule.StartBone == HumanBodyBones.RightShoulder;
            }

            Assert.IsTrue(bLeft && bRight, "머리카락이 어깨 너머로 넘어올 때 어깨를 뚫지 않게");
        }

        [Test]
        public void MiniBoss01Hair_RootStiff_TipLoose_StrandsContinuous()
        {
            SpringChainData Hair = AssetDatabase.LoadAssetAtPath<SpringChainData>(HairDataPath);
            Assert.IsNotNull(Hair, HairDataPath);
            Assert.LessOrEqual(Hair.Config.Stiffness, 0.002f, "뿌리 강성이 크면 사망·꺾임 때 원래 방향(위·뒤)으로 솟는다");
            Assert.LessOrEqual(Hair.Config.TipStiffnessScale, 0.1f, "댕기머리 끝은 중력·관성에 맡긴다 (빳빳하게 서지 않게)");
            Assert.Less(Hair.Config.Damping, 0.12f, "흔들림이 바로 멎지 않게 (찰랑거림)");
            Assert.That(Hair.Config.MaxParticleSpeed, Is.InRange(1f, 12f), "컷씬 관절 꺾임 때 채찍질 방지 속도 상한");

            GameObject Boss = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
            SpringChain HairChain = null;
            foreach (SpringChain Candidate in Boss.GetComponentsInChildren<SpringChain>(true))
            {
                if (new SerializedObject(Candidate).FindProperty("Data").objectReferenceValue == Hair) HairChain = Candidate;
            }

            Assert.IsNotNull(HairChain, "보스 프리팹의 머리 흔들림");
            SerializedProperty Chains = new SerializedObject(HairChain).FindProperty("Chains");
            Assert.GreaterOrEqual(Chains.GetArrayElementAtIndex(0).FindPropertyRelative("NoCollisionRootCount").intValue, 1,
                "땋은 머리 뿌리 마디는 머리 캡슐 안에서 시작한다 — 충돌을 빼지 않으면 위로 밀려 솟는다");
            int TotalBones = 0;
            for (int C = 0; C < Chains.arraySize; C++) TotalBones += Chains.GetArrayElementAtIndex(C).FindPropertyRelative("Bones").arraySize;

            float Expected = 0f;
            for (int C = 0; C < Chains.arraySize; C++)
            {
                SerializedProperty Chain = Chains.GetArrayElementAtIndex(C);
                float Start = Chain.FindPropertyRelative("StrandStart").floatValue;
                float End = Chain.FindPropertyRelative("StrandEnd").floatValue;
                Assert.AreEqual(Expected, Start, 1e-3f, $"체인 {C} 시작 = 앞 체인 끝");
                Expected += Chain.FindPropertyRelative("Bones").arraySize / (float)TotalBones;
                Assert.AreEqual(Expected, End, 1e-3f, $"체인 {C} 끝 = 뼈 수 비율");
            }
        }
    }
}
