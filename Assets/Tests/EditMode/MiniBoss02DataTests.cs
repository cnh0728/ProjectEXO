using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss02DataTests
    {
        private const string DataPath = "Assets/Data/Combat/DA_Enemy_MiniBoss02.asset";
        private const string PrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss02.prefab";
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss02.asset";
        private const int P01 = 0, P02 = 1, P03 = 2, P04 = 3, P07 = 6;

        private static FEnemyCombatConfig Config => AssetDatabase.LoadAssetAtPath<EnemyCombatData>(DataPath).Config;

        [Test]
        public void Prefab_ReferencesMiniBoss02DataAndController()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(Prefab);
            Object Data = new SerializedObject(Prefab.GetComponent<EnemyBrain>()).FindProperty("Data").objectReferenceValue;
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<EnemyCombatData>(DataPath), Data);

            AnimatorController Controller = Prefab.GetComponentInChildren<Animator>().runtimeAnimatorController as AnimatorController;
            Assert.IsNotNull(Controller);
            HashSet<string> Triggers = new HashSet<string>();
            foreach (AnimatorControllerParameter Param in Controller.parameters)
            {
                Triggers.Add(Param.name);
            }

            HashSet<string> States = new HashSet<string>();
            foreach (ChildAnimatorState Child in Controller.layers[0].stateMachine.states)
            {
                States.Add(Child.state.name);
                if (Triggers.Contains(Child.state.name) && Child.state.name.StartsWith("MB2_"))
                {
                    Assert.IsNotNull(Child.state.motion, $"{Child.state.name}: 클립 없음");
                }
            }

            foreach (FEnemyAttackDefinition Attack in Config.Attacks)
            {
                if (string.IsNullOrEmpty(Attack.AnimatorTrigger))
                {
                    continue;
                }

                Assert.IsTrue(Triggers.Contains(Attack.AnimatorTrigger), $"{Attack.Name}: 트리거 {Attack.AnimatorTrigger} 없음");
                Assert.IsTrue(States.Contains(Attack.AnimatorTrigger), $"{Attack.Name}: 상태 {Attack.AnimatorTrigger} 없음");
                Assert.IsNotNull(Attack.Clip, $"{Attack.Name}: 클립 없음");
            }
        }

        [Test]
        public void Prefab_StrikeChainsAreRopeThenFeet()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            SerializedProperty Chains = new SerializedObject(Prefab.GetComponent<EnemyAttackPlayback>()).FindProperty("StrikeChains");
            Assert.AreEqual(3, Chains.arraySize);
            Assert.AreEqual("Sangmo_Root", Chains.GetArrayElementAtIndex(0).objectReferenceValue.name);
            Assert.AreEqual("MB2_FootChain_L", Chains.GetArrayElementAtIndex(1).objectReferenceValue.name);
            Assert.AreEqual("MB2_FootChain_R", Chains.GetArrayElementAtIndex(2).objectReferenceValue.name);
        }

        // 기획 6-3 구간 가중치: 각 구간 합 100 (2.5~6m는 페이즈 2의 P04 15 포함)
        [TestCase(1f, 100f)]
        [TestCase(4f, 100f)]
        [TestCase(10f, 100f)]
        public void BandWeights_SumMatchesDesign(float Distance, float Expected)
        {
            float Sum = 0f;
            foreach (FEnemyAttackDefinition Attack in Config.Attacks)
            {
                foreach (FBossBandWeight Band in Attack.BandWeights)
                {
                    if (Distance >= Band.MinRange && Distance < Band.MaxRange)
                    {
                        Sum += Band.Weight;
                    }
                }
            }

            Assert.AreEqual(Expected, Sum, 0.001f);
        }

        [Test]
        public void Rules_MatchDesign()
        {
            FEnemyCombatConfig C = Config;
            Assert.AreEqual(EBossRuleSet.MiniBoss02, C.Boss.RuleSet);
            Assert.AreEqual(1, C.Boss.Phases.Length);
            Assert.AreEqual(P04, C.Boss.Phases[0].FirstAttackIndex);
            Assert.AreEqual(1, C.Attacks[P04].MinPhase);
            CollectionAssert.AreEquivalent(new[] { P04, P07 }, C.Attacks[P04].BlocksNext);
            for (int I = 0; I <= P07; I++)
            {
                CollectionAssert.Contains(C.Attacks[I].BlocksNext, I, $"{C.Attacks[I].Name}: 같은 행동 연속 금지");
            }

            CollectionAssert.AreEqual(new[] { HumanBodyBones.Neck }, C.WeakPoint.Bones);
        }

        [Test]
        public void SangmoAttacks_MatchDesign()
        {
            FEnemyCombatConfig C = Config;
            float[][] Damages =
            {
                new[] { 18f },
                new[] { 21f },
                new[] { 24f },
                new[] { 36f, 45f, 45f },
            };

            for (int I = P01; I <= P04; I++)
            {
                FEnemyAttackDefinition A = C.Attacks[I];
                Assert.IsTrue(A.bUsesChain, A.Name);
                Assert.IsTrue(A.bGuardBlocksFirstContact, $"{A.Name}: 첫 접촉 가드");
                Assert.IsNotNull(A.ChainMotion, $"{A.Name}: 상모 움직임");
                Assert.AreEqual(Damages[I].Length, A.ChainParts.Length, A.Name);
                for (int Part = 0; Part < A.ChainParts.Length; Part++)
                {
                    Assert.AreEqual(Part, A.ChainParts[Part].Chain, A.Name);
                    Assert.AreEqual(Damages[I][Part], A.ChainParts[Part].Damage, 0.001f, A.Name);
                }
            }

            CollectionAssert.AreEqual(new[] { false, false, true }, C.Attacks[P01].HitParryable);
        }

        [Test]
        public void Feedback_HasCueSlotPerAttack()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            Assert.AreEqual(Config.Attacks.Length, Feedback.AttackCues.Length);
        }
    }
}
