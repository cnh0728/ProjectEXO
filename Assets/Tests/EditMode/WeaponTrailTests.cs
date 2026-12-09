using NUnit.Framework;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class WeaponTrailTests
    {
        [Test]
        public void PlayerWeaponPrefabs_HaveNoSwingTrail()
        {
            foreach (string Guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Weapons" }))
            {
                GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(Guid));
                Assert.IsNull(Prefab.GetComponentInChildren<WeaponTrailEmitter>(true), $"{Prefab.name}: 플레이어 칼 트레일은 뺐다 (타격 위치 피로 대신)");
            }
        }

        [Test]
        public void EnemyPrefabs_HaveFaintWhiteTrail_UnderWeaponTrace()
        {
            Material White = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/VFX/Combat/Materials/M_FX_Trail_Slash_EnemyWhite.mat");
            Assert.IsNotNull(White);
            foreach (string Name in new[] { "Mob01", "MiniBoss01", "MiniBoss02", "FinalBoss" })
            {
                GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/PF_Enemy_{Name}.prefab");
                WeaponTrailEmitter[] Emitters = Prefab.GetComponentsInChildren<WeaponTrailEmitter>(true);
                Assert.AreEqual(1, Emitters.Length, $"{Name}: 무기 트레일 1개");
                // 적은 PlayerCombatController가 없어 WeaponTrace 판정 창(Active)에만 켜진다
                Assert.IsNotNull(Emitters[0].GetComponentInParent<WeaponTrace>(true), $"{Name}: 트레일이 WeaponTrace 아래에 있어야 판정 구간에만 켜진다");
                foreach (TrailRenderer Trail in Emitters[0].GetComponentsInChildren<TrailRenderer>(true))
                {
                    Assert.AreSame(White, Trail.sharedMaterial, $"{Name}: 흰 트레일 머티리얼");
                    Assert.LessOrEqual(Trail.colorGradient.alphaKeys[0].alpha, 0.5f, $"{Name}: 약하게");
                }
            }
        }

        [Test]
        public void PlayerBowArrow_HasRegisteredTrailsWeakerThanSword()
        {
            GameObject Bow = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Weapons/PF_Weapon_Bow_Musa.prefab");
            Assert.IsNotNull(Bow);
            RangedWeaponDefinition Def = Bow.GetComponentInChildren<RangedWeaponDefinition>(true);
            Projectile Arrow = (Projectile)new SerializedObject(Def).FindProperty("ProjectilePrefab").objectReferenceValue;
            Assert.IsNotNull(Arrow, "활 화살 프리팹");

            TrailRenderer[] Children = Arrow.GetComponentsInChildren<TrailRenderer>(true);
            SerializedProperty Registered = new SerializedObject(Arrow).FindProperty("Trails");
            Assert.Greater(Children.Length, 0, "화살 트레일");
            Assert.AreEqual(Children.Length, Registered.arraySize, "자식 트레일이 모두 Projectile.Trails에 등록돼야 적중 때 떼어 낸다");
            for (int I = 0; I < Registered.arraySize; I++)
            {
                TrailRenderer Trail = (TrailRenderer)Registered.GetArrayElementAtIndex(I).objectReferenceValue;
                Assert.IsNotNull(Trail, $"Trails[{I}]");
                Assert.IsTrue(Trail.transform.IsChildOf(Arrow.transform), $"Trails[{I}]는 화살 자식");
                Assert.IsNotNull(Trail.sharedMaterial, $"{Trail.name} 머티리얼");
            }

            TrailRenderer[] Sword = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/VFX/Combat/FX_Trail_Slash_01.prefab").GetComponentsInChildren<TrailRenderer>(true);
            float SwordWidth = 0f, SwordTime = 0f;
            foreach (TrailRenderer Trail in Sword)
            {
                SwordWidth = Mathf.Max(SwordWidth, Trail.widthMultiplier);
                SwordTime = Mathf.Max(SwordTime, Trail.time);
            }

            foreach (TrailRenderer Trail in Children)
            {
                Assert.Less(Trail.widthMultiplier, SwordWidth, $"{Trail.name}: 검기보다 가늘어야 한다");
                Assert.LessOrEqual(Trail.time, SwordTime, $"{Trail.name}: 검기보다 짧아야 한다");
            }
        }
    }
}
