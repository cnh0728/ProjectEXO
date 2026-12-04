using NUnit.Framework;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class WeaponTrailTests
    {
        [Test]
        public void BladeWeaponPrefabs_HaveTrailBetweenBladeMarkers()
        {
            int Checked = 0;
            foreach (string Guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Weapons" }))
            {
                GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(Guid));
                Transform Base = null, Tip = null;
                foreach (Transform Child in Prefab.GetComponentsInChildren<Transform>(true))
                {
                    if (Child.name == "BladeBase") Base = Child;
                    else if (Child.name == "BladeTip") Tip = Child;
                }

                if (Base == null || Tip == null) continue;
                Checked++;

                WeaponTrailEmitter Trail = Prefab.GetComponentInChildren<WeaponTrailEmitter>(true);
                Assert.IsNotNull(Trail, $"{Prefab.name}: 칼날 무기에 검기(WeaponTrailEmitter)가 없습니다.");
                Vector3 Mid = (Base.position + Tip.position) * 0.5f;
                Assert.Less(Vector3.Distance(Mid, Trail.transform.position), 0.05f, $"{Prefab.name}: 검기가 칼날 중점에 있지 않습니다.");
                Assert.Greater(Vector3.Dot(Trail.transform.up, (Tip.position - Base.position).normalized), 0.99f, $"{Prefab.name}: 검기 Y축이 칼날 방향과 다릅니다.");
            }

            Assert.Greater(Checked, 0, "칼날 마커가 있는 무기 프리팹이 없습니다.");
        }

        [Test]
        public void PlayerBowArrow_HasRegisteredTrailsWeakerThanSword()
        {
            GameObject Bow = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Weapons/PF_Weapon_Bow_Longbow.prefab");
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
