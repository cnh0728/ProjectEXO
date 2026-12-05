using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss02HitTraceTests
    {
        private const string PrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss02.prefab";

        [Test]
        public void MiniBoss02Prefab_SogoTrace_FollowsSocketsWithSweepAndNoAssist()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            SerializedObject Trace = new SerializedObject(Prefab.GetComponentInChildren<WeaponTrace>(true));
            Animator Model = Prefab.GetComponent<EnemyAnimatorDriver>().Animator;
            AssertSocket(Trace, "BladeBase", Model, HumanBodyBones.RightHand);
            AssertSocket(Trace, "BladeTip", Model, HumanBodyBones.RightHand);
            AssertSocket(Trace, "OffHandBladeBase", Model, HumanBodyBones.LeftHand);
            AssertSocket(Trace, "OffHandBladeTip", Model, HumanBodyBones.LeftHand);
            Assert.Greater(Trace.FindProperty("BladeRadius").floatValue, 0f);
            Assert.Greater(Trace.FindProperty("MaxSweepStep").floatValue, 0f, "소고·채는 한 프레임에 1m 넘게 움직여 프레임 사이 쓸기가 필요하다.");
            Assert.AreEqual(0f, Trace.FindProperty("ForwardAssistLength").floatValue, "채 손잡이에서 정면으로 뻗는 보조 막대는 안 닿았는데 맞게 만든다.");

            SerializedObject BaseTrace = new SerializedObject(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PF_Enemy.prefab").GetComponentInChildren<WeaponTrace>(true));
            Assert.AreEqual(1.1f, BaseTrace.FindProperty("ForwardAssistLength").floatValue, "공용 PF_Enemy 판정은 그대로 (금군·훈련 보스 공용)");
            Assert.AreEqual(0f, BaseTrace.FindProperty("MaxSweepStep").floatValue, "공용 PF_Enemy 판정은 그대로");
        }

        [Test]
        public void MiniBoss02Prefab_StrikeChains_RopeSweepsOuterSegmentsAndFeetSweep()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            int Ropes = 0, Feet = 0;
            foreach (EnemyStrikeChain Chain in Prefab.GetComponentsInChildren<EnemyStrikeChain>(true))
            {
                Assert.Greater(Chain.SweepStep, 0f, Chain.name + ": 빠르게 도는 끈·발은 프레임 사이 쓸기가 필요하다.");
                if (Chain.BoneCount > 1)
                {
                    int From = new SerializedObject(Chain).FindProperty("SweepFromSegment").intValue;
                    Assert.Greater(From, 0, Chain.name + ": 뿌리 쪽은 느려 쓸기 검사 횟수만 늘린다.");
                    Assert.IsTrue(Chain.SweepsSegment(Chain.BoneCount - 2), Chain.name + ": 끝 구간은 반드시 쓸어야 한다.");
                    Ropes++;
                }
                else
                {
                    Feet++;
                }
            }

            Assert.AreEqual(1, Ropes, "상모 끈 체인");
            Assert.AreEqual(2, Feet, "P04 발 체인");
        }

        [Test]
        public void MiniBoss02SogoAttacks_HitWindows_MatchVisibleContact()
        {
            List<FMiniBoss02HitResult> Results = new List<FMiniBoss02HitResult>();
            foreach (string Prefix in new[] { "MB2_P05", "MB2_P06", "MB2_P07" })
            {
                MiniBoss02HitMatch.Measure(new FMiniBoss02HitSettings { OnlyPrefix = Prefix }, Results);
            }

            Assert.AreEqual(3, Results.Count, "소고 공격 3개");
            foreach (FMiniBoss02HitResult Result in Results)
            {
                // 기준은 DEC-142 측정값에 여유를 둔 값 — 클립·소켓·판정 시각을 바꾸면 다시 잰다 (MiniBoss02HitMatchBenchmarkTests)
                Assert.Greater(Result.Both, 0, Result.Name + ": 판정 창 동안 소고·채가 닿아 보이는 칸이 없다 — 판정 시각이 휘두름과 어긋났다.");
                Assert.LessOrEqual(Result.HitNotLooks, 8, Result.Name + ": 안 닿아 보이는데 맞는 칸이 많다 — 판정 반지름·보조 막대를 확인한다.");
                Assert.LessOrEqual(Result.SwingLooksNotHit, 9, Result.Name + ": 휘두르며 닿아 보이는데 안 맞는 칸이 많다 — 판정 시각을 휘두름에 맞춘다.");
            }
        }

        [Test]
        public void MiniBoss02Prefab_Rope_OwnRibbonMatchesChainLength()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            GameObject TestPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PF_MiniBoss02_RopeTest.prefab");
            Transform Anchor = FindDeep(Prefab.transform, "Sangmo_Root");
            Assert.IsNotNull(Anchor);
            SkinnedMeshRenderer Ribbon = Anchor.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Assert.AreNotSame(TestPrefab.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh, Ribbon.sharedMesh, "끈 길이가 다른 시험 프리팹과 띠 메시를 나눠 쓰면 다시 만들 때 서로 덮어쓴다.");

            float ChainLength = 0f;
            foreach (EnemyStrikeChain Chain in Prefab.GetComponentsInChildren<EnemyStrikeChain>(true))
            {
                if (Chain.BoneCount <= 1) continue;
                SerializedProperty Bones = new SerializedObject(Chain).FindProperty("Bones");
                for (int I = 1; I < Bones.arraySize; I++)
                {
                    ChainLength += ((Transform)Bones.GetArrayElementAtIndex(I).objectReferenceValue).localPosition.magnitude;
                }
            }

            Assert.Greater(ChainLength, 3f, "키 4.5m 모델에서 기획 3m 끈은 서 있는 플레이어에 닿지 않는다 (DEC-143).");
            Assert.AreEqual(ChainLength, Ribbon.sharedMesh.bounds.max.z, 0.05f, "보이는 띠 길이와 판정 끈 길이가 같아야 한다.");
        }

        [Test]
        public void MiniBoss02Rope_AllMotions_StayAboveGround_AndStandingAttacksReachPlayer()
        {
            List<FMiniBoss02RopeHeight> Heights = new List<FMiniBoss02RopeHeight>();
            MiniBoss02HitMatch.RopeHeights(Heights);
            Assert.Greater(Heights.Count, 4);
            foreach (FMiniBoss02RopeHeight Row in Heights)
            {
                Assert.Greater(Row.LowestAll, 0.1f, Row.Name + ": 끈 마디가 지면을 뚫는다 — 내림 각을 줄인다.");
            }

            List<FMiniBoss02HitResult> Results = new List<FMiniBoss02HitResult>();
            foreach (string Prefix in new[] { "MB2_P01", "MB2_P02", "MB2_P03", "MB2_P04" })
            {
                MiniBoss02HitMatch.Measure(new FMiniBoss02HitSettings { OnlyPrefix = Prefix }, Results);
            }

            Assert.AreEqual(4, Results.Count);
            foreach (FMiniBoss02HitResult Result in Results)
            {
                // 기준은 DEC-143·144 측정값(P01 101칸·P02 232·P03 230·P04 84)에 여유를 둔 값
                Assert.Greater(Result.Both, 50, Result.Name + ": 판정 창 동안 끈이 서 있는 플레이어에 닿는 칸이 너무 적다.");
                Assert.LessOrEqual(Result.HitNotLooks, 35, Result.Name + ": 끈이 안 닿아 보이는데 맞는 칸이 많다.");
            }
        }

        private static Transform FindDeep(Transform Parent, string Name)
        {
            if (Parent.name == Name) return Parent;
            foreach (Transform Child in Parent)
            {
                Transform Found = FindDeep(Child, Name);
                if (Found != null) return Found;
            }

            return null;
        }

        private static void AssertSocket(SerializedObject Trace, string Field, Animator Model, HumanBodyBones Hand)
        {
            Transform Socket = Trace.FindProperty(Field).objectReferenceValue as Transform;
            Assert.IsNotNull(Socket, Field);
            Assert.IsTrue(Socket.IsChildOf(Model.GetBoneTransform(Hand)), Field + "는 " + Hand + " 아래 소켓이어야 한다 (모델을 바꾸면 다시 연결).");
        }
    }
}
