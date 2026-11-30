using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    // 최종보스 2단계: 적 판정 모양(원·부채꼴·직사각형)과 데이터 검증.
    public sealed class EnemyHitShapeTests
    {
        [Test]
        public void Circle_InsideRadiusPlusMargin_Hits()
        {
            Assert.IsTrue(EnemyHitShapeRules.Contains(EEnemyHitShape.Circle, 3f, 0f, 0f, 0f, 0f, -3.2f, 0.3f));
            Assert.IsTrue(EnemyHitShapeRules.Contains(EEnemyHitShape.Circle, 3f, 0f, 0f, 0f, 2f, 2f, 0f));
            Assert.IsFalse(EnemyHitShapeRules.Contains(EEnemyHitShape.Circle, 3f, 0f, 0f, 0f, 0f, 3.4f, 0.3f));
        }

        [Test]
        public void Cone_FrontInside_SideAndBehindOutside()
        {
            Assert.IsTrue(EnemyHitShapeRules.Contains(EEnemyHitShape.Cone, 3f, 120f, 0f, 0f, 0f, 2f, 0f));
            Assert.IsTrue(EnemyHitShapeRules.Contains(EEnemyHitShape.Cone, 3f, 120f, 0f, 0f, 1.5f, 1f, 0f)); // 약 56°
            Assert.IsFalse(EnemyHitShapeRules.Contains(EEnemyHitShape.Cone, 3f, 120f, 0f, 0f, 2f, 0.5f, 0f)); // 약 76°
            Assert.IsFalse(EnemyHitShapeRules.Contains(EEnemyHitShape.Cone, 3f, 120f, 0f, 0f, 0f, -1f, 0f));
            Assert.IsFalse(EnemyHitShapeRules.Contains(EEnemyHitShape.Cone, 3f, 120f, 0f, 0f, 0f, 3.5f, 0f));
        }

        [Test]
        public void Cone_TargetInsideMargin_HitsRegardlessOfAngle()
        {
            Assert.IsTrue(EnemyHitShapeRules.Contains(EEnemyHitShape.Cone, 3f, 60f, 0f, 0f, 0.2f, -0.1f, 0.3f));
        }

        [Test]
        public void Box_FrontWithinLengthAndWidth_Hits()
        {
            Assert.IsTrue(EnemyHitShapeRules.Contains(EEnemyHitShape.Box, 0f, 0f, 4f, 1.2f, 0.5f, 3.9f, 0f));
            Assert.IsFalse(EnemyHitShapeRules.Contains(EEnemyHitShape.Box, 0f, 0f, 4f, 1.2f, 0.7f, 2f, 0f));
            Assert.IsFalse(EnemyHitShapeRules.Contains(EEnemyHitShape.Box, 0f, 0f, 4f, 1.2f, 0f, 4.5f, 0f));
            Assert.IsFalse(EnemyHitShapeRules.Contains(EEnemyHitShape.Box, 0f, 0f, 4f, 1.2f, 0f, -1f, 0f));
        }

        [Test]
        public void Weapon_IsNeverAnAreaHit()
        {
            Assert.IsFalse(EnemyHitShapeRules.Contains(EEnemyHitShape.Weapon, 10f, 360f, 10f, 10f, 0f, 1f, 1f));
        }

        [Test]
        public void BoundingRadius_CoversBoxCorner()
        {
            float Bound = EnemyHitShapeRules.BoundingRadius(EEnemyHitShape.Box, 0f, 4f, 1.2f, 0.3f);
            float CornerX = 0.6f + 0.3f;
            float CornerZ = 4f + 0.3f;
            Assert.GreaterOrEqual(Bound * Bound + 0.0001f, CornerX * CornerX + CornerZ * CornerZ);
        }

        [Test]
        public void EnemyData_AreaShapesHaveSizeAndPierceIsRangedOnly()
        {
            foreach (string Guid in AssetDatabase.FindAssets("t:EnemyCombatData", new[] { "Assets/Data" }))
            {
                string Path = AssetDatabase.GUIDToAssetPath(Guid);
                EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(Path);
                foreach (FEnemyAttackDefinition Attack in Data.Config.Attacks)
                {
                    string Label = $"{Path} / {Attack.Name}";
                    switch (Attack.HitShape)
                    {
                        case EEnemyHitShape.Circle:
                            Assert.Greater(Attack.ShapeRadius, 0f, Label);
                            break;
                        case EEnemyHitShape.Cone:
                            Assert.Greater(Attack.ShapeRadius, 0f, Label);
                            Assert.Greater(Attack.ShapeAngle, 0f, Label);
                            break;
                        case EEnemyHitShape.Box:
                            Assert.Greater(Attack.ShapeLength, 0f, Label);
                            Assert.Greater(Attack.ShapeWidth, 0f, Label);
                            break;
                    }

                    Assert.IsTrue(!Attack.bPierce || Attack.bIsRanged, $"{Label}: 관통은 투사체 공격에만");
                    Assert.IsTrue(!Attack.bUsesAreaShape || !Attack.bIsRanged, $"{Label}: 투사체 공격에는 판정 모양을 쓰지 않는다");
                }
            }
        }
    }
}
