using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss01ClothTests
    {
        private const string PrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss01.prefab";

        // MeshCloth는 메시·칠하기 맵 Read/Write가 꺼져 있으면 Play에서야 조용히 빠진다
        [Test]
        public void ClothParts_SkirtAndHansamSeparate_ReadableAndNotGlowing()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(Prefab);
            var ClothRenderers = new HashSet<Renderer>();
            var Gravity = new Dictionary<string, float>();
            foreach (MagicaCloth2.MagicaCloth Cloth in Prefab.GetComponentsInChildren<MagicaCloth2.MagicaCloth>(true))
            {
                MagicaCloth2.ClothSerializeData Data = Cloth.SerializeData;
                Assert.AreEqual(MagicaCloth2.ClothProcess.ClothType.MeshCloth, Data.clothType, Cloth.name);
                Assert.AreEqual(1, Data.sourceRenderers.Count, Cloth.name);
                var Skinned = Data.sourceRenderers[0] as SkinnedMeshRenderer;
                Assert.IsNotNull(Skinned, Cloth.name);
                Assert.IsTrue(Skinned.sharedMesh.isReadable, Cloth.name + " mesh Read/Write");
                Assert.AreEqual(1, Data.paintMaps.Count, Cloth.name);
                Assert.IsNotNull(Data.paintMaps[0], Cloth.name);
                Assert.IsTrue(Data.paintMaps[0].isReadable, Cloth.name + " paint map Read/Write");
                Assert.AreEqual(1, Data.paintMaps[0].mipmapCount, Cloth.name + " paint map mip");
                Assert.Greater(Data.colliderCollisionConstraint.colliderList.Count, 0, Cloth.name);
                foreach (MagicaCloth2.ColliderComponent Collider in Data.colliderCollisionConstraint.colliderList)
                {
                    Assert.IsNotNull(Collider, Cloth.name);
                }

                Assert.IsTrue(ClothRenderers.Add(Skinned), Cloth.name + " 렌더러를 다른 천과 같이 쓴다");
                Gravity[Skinned.name] = Data.gravity;
            }

            Assert.AreEqual(2, ClothRenderers.Count, "치마·한삼 천은 렌더러마다 하나");
            Assert.Greater(Gravity["SK_MiniBoss01_Yeoryeong_Skirt"], Gravity["SK_MiniBoss01_Yeoryeong_Hansam"], "치마가 한삼보다 무겁게 처진다");

            // 약점 발광 오버레이는 원래 스키닝을 복사하므로 천을 따라가지 않는다 (DEC-115)
            SerializedProperty Glow = new SerializedObject(Prefab.GetComponentInChildren<EnemyWeakPoint>(true)).FindProperty("GlowTargets");
            Assert.Greater(Glow.arraySize, 0);
            for (int I = 0; I < Glow.arraySize; I++)
            {
                Assert.IsFalse(ClothRenderers.Contains(Glow.GetArrayElementAtIndex(I).objectReferenceValue as Renderer), "GlowTargets[" + I + "]");
            }
        }

        // 프리셋 기본값(관성 1, 최대 거리 꺼짐)이면 걸을 때 치마가 뒤로 수평으로 날린다
        [Test]
        public void Skirt_FollowsBody_InertiaLimitedMaxDistanceAndCustomSkinning()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(Prefab);
            MagicaCloth2.MagicaCloth Skirt = null;
            foreach (MagicaCloth2.MagicaCloth Cloth in Prefab.GetComponentsInChildren<MagicaCloth2.MagicaCloth>(true))
            {
                if (Cloth.SerializeData.sourceRenderers[0].name == "SK_MiniBoss01_Yeoryeong_Skirt")
                {
                    Skirt = Cloth;
                }
            }

            Assert.IsNotNull(Skirt);
            MagicaCloth2.ClothSerializeData Data = Skirt.SerializeData;
            Assert.Less(Data.inertiaConstraint.worldInertia, 1f, "월드 관성");
            Assert.IsTrue(Data.inertiaConstraint.movementSpeedLimit.use, "이동 속도 제한");
            Assert.IsTrue(Data.inertiaConstraint.rotationSpeedLimit.use, "회전 속도 제한");
            Assert.IsTrue(Data.motionConstraint.useMaxDistance, "최대 거리");
            Assert.Greater(Data.motionConstraint.maxDistance.value, 0f, "최대 거리 값");
            Assert.IsTrue(Data.customSkinningSetting.enable, "커스텀 스키닝");
            Assert.AreEqual(3, Data.customSkinningSetting.skinningBones.Count, "골반·허벅지 L/R");
            foreach (Transform Bone in Data.customSkinningSetting.skinningBones)
            {
                Assert.IsNotNull(Bone, "커스텀 스키닝 뼈");
            }

            Assert.IsTrue(Skirt.GetSerializeData2().initData.HasData(), "초기화 캐시가 프리팹에 없으면 씬 인스턴스에 덮어쓰기가 생긴다");
        }
    }
}
