using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class ButterflyProjectileDataTests
    {
        private const string BossDataPath = "Assets/Data/Combat/DA_Enemy_FinalBoss.asset";

        private static GameObject FindProjectile(string NamePrefix)
        {
            SerializedObject Data = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(BossDataPath));
            SerializedProperty Attacks = Data.FindProperty("Values.Attacks");
            for (int I = 0; I < Attacks.arraySize; I++)
            {
                SerializedProperty Attack = Attacks.GetArrayElementAtIndex(I);
                if (Attack.FindPropertyRelative("Name").stringValue.StartsWith(NamePrefix))
                {
                    return Attack.FindPropertyRelative("ProjectilePrefab").objectReferenceValue as GameObject;
                }
            }

            Assert.Fail($"{NamePrefix} 행동이 {BossDataPath}에 없다.");
            return null;
        }

        [TestCase("FB_P05")]
        [TestCase("FB_P06")]
        public void FinalBossRangedAttack_IsParryableAndGuardable(string NamePrefix)
        {
            EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(BossDataPath);
            Assert.IsNotNull(Data, BossDataPath);
            FEnemyAttackDefinition[] Attacks = Data.Config.Attacks;
            for (int I = 0; I < Attacks.Length; I++)
            {
                if (!Attacks[I].Name.StartsWith(NamePrefix)) continue;
                Assert.IsTrue(Attacks[I].bIsRanged, $"{NamePrefix}는 투사체 공격이어야 한다.");
                for (int Hit = 0; Hit < Attacks[I].Hits; Hit++)
                {
                    Assert.IsTrue(Attacks[I].IsHitParryable(Hit), $"{NamePrefix} {Hit}타: 투사체도 패링할 수 있어야 한다 (DEC-132).");
                }

                Assert.IsTrue(Attacks[I].bGuardable, $"{NamePrefix}: 투사체도 가드할 수 있어야 한다 (DEC-132).");
                return;
            }

            Assert.Fail($"{NamePrefix} 행동이 {BossDataPath}에 없다.");
        }

        [TestCase("FB_P05")]
        [TestCase("FB_P06")]
        public void FinalBossRangedAttack_UsesButterflyProjectile_WithFlightAndLingeringFx(string NamePrefix)
        {
            GameObject Prefab = FindProjectile(NamePrefix);
            Assert.IsNotNull(Prefab, $"{NamePrefix} 투사체 프리팹이 비었다.");
            Assert.IsTrue(Prefab.TryGetComponent(out ButterflyProjectile Projectile), $"{Prefab.name}에 ButterflyProjectile이 없다.");

            SerializedObject Serialized = new SerializedObject(Projectile);
            Assert.IsNotNull(Serialized.FindProperty("Flight").objectReferenceValue as ProjectileFlightData, $"{Prefab.name}의 Flight가 비었다.");
            SerializedProperty Lingering = Serialized.FindProperty("Lingering");
            Assert.Greater(Lingering.arraySize, 0, $"{Prefab.name}의 Lingering이 비면 명중 순간 나비가 한꺼번에 사라진다.");
            for (int I = 0; I < Lingering.arraySize; I++)
            {
                Transform Child = Lingering.GetArrayElementAtIndex(I).objectReferenceValue as Transform;
                Assert.IsNotNull(Child);
                Assert.IsTrue(Child.IsChildOf(Prefab.transform) && Child != Prefab.transform, "Lingering은 투사체의 자식이어야 한다.");
            }

            Assert.IsEmpty(Prefab.GetComponentsInChildren<Collider>(true), "투사체 연출에 충돌체가 있으면 판정 SphereCast에 걸린다.");
            foreach (AudioSource Source in Prefab.GetComponentsInChildren<AudioSource>(true))
            {
                Assert.IsNotNull(Source.clip, $"{Prefab.name}/{Source.name} AudioSource에 클립이 없다.");
            }

            foreach (ParticleSystem Particles in Prefab.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (Particles.lights.enabled)
                {
                    Assert.IsNotNull(Particles.lights.light, $"{Prefab.name}/{Particles.name} Lights 모듈에 라이트 템플릿이 없다.");
                }
            }
        }
    }
}
