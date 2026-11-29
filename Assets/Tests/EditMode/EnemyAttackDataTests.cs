using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class EnemyAttackDataTests
    {
        [Test]
        public void EnemyCombatData_RangedAttacks_HaveProjectilePrefabAndPositiveValues()
        {
            string[] Guids = AssetDatabase.FindAssets("t:EnemyCombatData");
            Assert.IsNotEmpty(Guids, "EnemyCombatData 에셋이 없습니다.");

            foreach (string Guid in Guids)
            {
                string Path = AssetDatabase.GUIDToAssetPath(Guid);
                EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(Path);
                Assert.IsNotNull(Data, Path);
                FEnemyAttackDefinition[] Attacks = Data.Config.Attacks;
                Assert.IsNotNull(Attacks, Path);

                foreach (FEnemyAttackDefinition Attack in Attacks)
                {
                    if (!Attack.bIsRanged)
                    {
                        continue;
                    }

                    string Label = Path + " / " + Attack.Name;
                    Assert.IsTrue(Attack.ProjectilePrefab.TryGetComponent(out Projectile _), Label + ": 프리팹에 Projectile 컴포넌트가 없습니다.");
                    Assert.Greater(Attack.ProjectileSpeed, 0f, Label);
                    Assert.Greater(Attack.ProjectileLifetime, 0f, Label);
                    Assert.Greater(Attack.ProjectileRadius, 0f, Label);
                }
            }
        }

        [Test]
        public void EnemyCombatData_WithUnparryableAttack_HasWarningSprite_AndPrefabHasWarningComponent()
        {
            foreach (string Guid in AssetDatabase.FindAssets("t:EnemyCombatData"))
            {
                string Path = AssetDatabase.GUIDToAssetPath(Guid);
                FEnemyCombatConfig Config = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(Path).Config;
                bool bHasUnparryable = !Config.bUsesBossRules && System.Array.Exists(Config.Attacks, A => A != null && !A.bParryable);
                if (bHasUnparryable)
                {
                    Assert.IsNotNull(Config.UnparryableWarningSprite, Path + ": 가드 불가 공격이 있는데 예고 이미지(UnparryableWarningSprite)가 비었습니다.");
                    Assert.Greater(Config.UnparryableWarningSize, 0f, Path);
                }
            }

            UnityEngine.GameObject Enemy = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Enemy.prefab");
            EnemyUnparryableWarning Warning = Enemy.GetComponent<EnemyUnparryableWarning>();
            Assert.IsNotNull(Warning, "PF_Enemy에 EnemyUnparryableWarning이 없습니다.");
            SerializedObject So = new SerializedObject(Warning);
            Assert.IsNotNull(So.FindProperty("Playback").objectReferenceValue, "EnemyUnparryableWarning.Playback");
            Assert.IsNotNull(So.FindProperty("Brain").objectReferenceValue, "EnemyUnparryableWarning.Brain");
        }

        [Test]
        public void AttackDefinition_EmptyHitStartTimes_UsesWindupAndEvenInterval()
        {
            FEnemyAttackDefinition Attack = new FEnemyAttackDefinition { Windup = 0.5f, Active = 0.2f, Recovery = 1.2f, HitCount = 3, HitInterval = 0.4f };
            Assert.IsFalse(Attack.bUsesHitStartTimes);
            Assert.AreEqual(0.5f, Attack.GetHitStart(0), 0.0001f);
            Assert.AreEqual(1.1f, Attack.GetHitStart(1), 0.0001f);
            Assert.AreEqual(1.7f, Attack.GetHitStart(2), 0.0001f);
            Assert.AreEqual(1.4f, Attack.StrikeDuration, 0.0001f);
            Assert.AreEqual(3.1f, Attack.TotalDuration, 0.0001f);
            Assert.AreEqual(0, Attack.GetHitAt(1.09f));
            Assert.AreEqual(1, Attack.GetHitAt(1.11f));
            Assert.AreEqual(2, Attack.GetHitAt(5f));
        }

        [Test]
        public void AttackDefinition_HitStartTimes_DriveEachHit()
        {
            FEnemyAttackDefinition Attack = new FEnemyAttackDefinition { Windup = 9f, Active = 0.15f, Recovery = 0.1f, HitCount = 3, HitInterval = 9f, HitStartTimes = new[] { 0.8f, 1.2f, 3.3f } };
            Assert.IsTrue(Attack.bUsesHitStartTimes);
            Assert.AreEqual(0.8f, Attack.StrikeStart, 0.0001f);
            Assert.AreEqual(3.3f, Attack.GetHitStart(2), 0.0001f);
            Assert.AreEqual(2.65f, Attack.StrikeDuration, 0.0001f);
            Assert.AreEqual(3.55f, Attack.TotalDuration, 0.0001f);
            Assert.AreEqual(0, Attack.GetHitAt(1.19f));
            Assert.AreEqual(1, Attack.GetHitAt(2f));
            Assert.AreEqual(2, Attack.GetHitAt(3.3f));

            Attack.HitStartTimes = new[] { 0.8f, 1.2f };
            Assert.IsFalse(Attack.bUsesHitStartTimes, "길이가 타수와 다르면 쓰지 않는다");
            Assert.AreEqual(9f, Attack.StrikeStart, 0.0001f);
        }

        [Test]
        public void EnemyCombatData_HitStartTimes_MatchHitCount_Ascending_NoOverlap()
        {
            foreach (string Guid in AssetDatabase.FindAssets("t:EnemyCombatData"))
            {
                string Path = AssetDatabase.GUIDToAssetPath(Guid);
                foreach (FEnemyAttackDefinition Attack in AssetDatabase.LoadAssetAtPath<EnemyCombatData>(Path).Config.Attacks)
                {
                    if (Attack == null || Attack.HitStartTimes == null || Attack.HitStartTimes.Length == 0)
                    {
                        continue;
                    }

                    string Label = Path + " / " + Attack.Name;
                    Assert.AreEqual(Attack.Hits, Attack.HitStartTimes.Length, Label + ": 타별 시작 시각 수가 타수와 다릅니다.");
                    Assert.GreaterOrEqual(Attack.HitStartTimes[0], 0f, Label);
                    for (int I = 1; I < Attack.HitStartTimes.Length; I++)
                    {
                        Assert.GreaterOrEqual(Attack.HitStartTimes[I], Attack.HitStartTimes[I - 1] + Attack.Active, Label + ": " + (I + 1) + "타 판정이 앞 타와 겹칩니다.");
                    }
                }
            }
        }
    }
}
