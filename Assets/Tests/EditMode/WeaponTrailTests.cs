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
    }
}
