using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// [2026-11-13 추가] 적 원거리 공격 데이터 ↔ 에셋 검증 (DEC-027·DEC-062): 모든 DA_Enemy_*의 원거리 공격은 Projectile 프리팹과
    /// 쏠 수 있는 수치(속도·수명·반경 &gt; 0)를 가져야 한다. 어긋나면 런타임에는 Error 로그만 내고 공격이 아무 일도 하지 않는다.
    /// </summary>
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

        // [2026-11-14 추가] 잡기 예고: 가드 불가 공격이 있는 적 데이터는 예고 이미지를 가져야 하고, PF_Enemy에 예고 컴포넌트가 연결돼 있어야 한다
        [Test]
        public void EnemyCombatData_WithUnparryableAttack_HasWarningSprite_AndPrefabHasWarningComponent()
        {
            foreach (string Guid in AssetDatabase.FindAssets("t:EnemyCombatData"))
            {
                string Path = AssetDatabase.GUIDToAssetPath(Guid);
                FEnemyCombatConfig Config = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(Path).Config;
                bool bHasUnparryable = System.Array.Exists(Config.Attacks, A => A != null && !A.bParryable);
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
    }
}
