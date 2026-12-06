using NUnit.Framework;
using ProjectEXO.Combat.Data;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss01LungeCurveTests
    {
        private const string DataPath = "Assets/Data/Combat/DA_Enemy_MiniBoss01.asset";

        [Test]
        public void LungeCurves_AllEnemies_StartZeroEndOneNonDecreasing()
        {
            foreach (string Guid in AssetDatabase.FindAssets("t:EnemyCombatData"))
            {
                string Path = AssetDatabase.GUIDToAssetPath(Guid);
                EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(Path);
                foreach (FEnemyAttackDefinition Attack in Data.Config.Attacks)
                {
                    if (!Attack.bHasLungeCurve)
                    {
                        continue;
                    }

                    string Label = Path + " " + Attack.Name;
                    Assert.Greater(Attack.LungeDistance, 0f, Label);
                    Assert.AreEqual(0f, Attack.LungeCurve.Evaluate(0f), 0.001f, Label);
                    Assert.AreEqual(1f, Attack.LungeCurve.Evaluate(Attack.TotalDuration), 0.001f, Label);
                    float Previous = 0f;
                    for (int Step = 1; Step <= 100; Step++)
                    {
                        float Value = Attack.LungeCurve.Evaluate(Attack.TotalDuration * Step / 100f);
                        Assert.GreaterOrEqual(Value, Previous - 0.0001f, Label + " 되돌아감");
                        Previous = Value;
                    }
                }
            }
        }

        // 곡선이 클립의 몸 이동과 어긋나면 예비 동작·빈틈에서 다시 미끄러진다
        [TestCase("MB1_P03")]
        [TestCase("MB1_P04")]
        [TestCase("MB1_P07")]
        public void Lunge_FollowsClipRootForward_AndTravelsFullDistance(string AttackName)
        {
            FEnemyAttackDefinition Attack = Find(AttackName);
            Assert.IsTrue(Attack.bHasLungeCurve, AttackName);
            Assert.IsNotNull(Attack.Clip, AttackName);

            AnimationCurve Root = AnimationUtility.GetEditorCurve(Attack.Clip, EditorCurveBinding.FloatCurve("", typeof(Animator), "RootT.z"));
            Assert.IsNotNull(Root, AttackName + " RootT.z");
            float Start = Root.Evaluate(0f);
            float Peak = 0f;
            for (int Step = 0; Step <= 60; Step++)
            {
                Peak = Mathf.Max(Peak, Root.Evaluate(Attack.Clip.length * Step / 60f) - Start);
            }

            float Furthest = 0f;
            for (int Step = 0; Step <= 60; Step++)
            {
                float Ratio = Step / 60f;
                Furthest = Mathf.Max(Furthest, (Root.Evaluate(Attack.Clip.length * Ratio) - Start) / Peak);
                Assert.AreEqual(Furthest, Attack.LungeCurve.Evaluate(Attack.TotalDuration * Ratio), 0.08f, AttackName + " " + Ratio.ToString("F2"));
            }

            const float DeltaTime = 1f / 60f;
            float Moved = 0f;
            for (float Elapsed = DeltaTime; Elapsed < Attack.TotalDuration + DeltaTime; Elapsed += DeltaTime)
            {
                Moved += Attack.GetLungeStep(Elapsed, DeltaTime);
            }

            Assert.AreEqual(Attack.LungeDistance, Moved, 0.01f, AttackName);
        }

        private static FEnemyAttackDefinition Find(string AttackName)
        {
            EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(DataPath);
            Assert.IsNotNull(Data);
            foreach (FEnemyAttackDefinition Attack in Data.Config.Attacks)
            {
                if (Attack.Name == AttackName)
                {
                    return Attack;
                }
            }

            Assert.Fail(AttackName + " 없음");
            return null;
        }
    }
}
