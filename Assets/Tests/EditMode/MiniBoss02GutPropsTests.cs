using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss02GutPropsTests
    {
        private const string Root = "Assets/Art/Environment/Gyeongbokgung/";

        [Test]
        public void PungmulPile_Prefab_WithinTriBudgetWithOneBoxCollider()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Props/PF_PungmulPile.prefab");
            Assert.IsNotNull(Prefab);
            Assert.LessOrEqual(CountTris(Prefab), 2000, "개발자 지정 상한 2천");
            Collider[] Colliders = Prefab.GetComponentsInChildren<Collider>(true);
            Assert.AreEqual(1, Colliders.Length);
            Assert.IsInstanceOf<BoxCollider>(Colliders[0], "메시 콜라이더 금지 (3D 가이드)");
            AssertMaterial(Prefab, "M_PungmulPile");
        }

        [Test]
        public void ExecutionTrace_Prefab_WithinTriBudgetWithoutCollider()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Props/PF_ExecutionTrace.prefab");
            Assert.IsNotNull(Prefab);
            Assert.LessOrEqual(CountTris(Prefab), 500, "개발자 지정 상한 500");
            Assert.IsEmpty(Prefab.GetComponentsInChildren<Collider>(true), "바닥에 깔린 소품이라 길을 막지 않는다");
            AssertMaterial(Prefab, "M_ExecutionTrace");
        }

        [Test]
        public void GutPropTextures_SmallPropSize_AtMost512()
        {
            string[] Paths =
            {
                Root + "Textures/Props/PungmulPile/T_PungmulPile_BC.png",
                Root + "Textures/Props/PungmulPile/T_PungmulPile_N.png",
                Root + "Textures/Props/PungmulPile/T_PungmulPile_MASK.png",
                Root + "Textures/Props/ExecutionTrace/T_ExecutionTrace_BC.png",
                Root + "Textures/Props/ExecutionTrace/T_ExecutionTrace_N.png",
            };
            foreach (string Path in Paths)
            {
                var Importer = AssetImporter.GetAtPath(Path) as TextureImporter;
                Assert.IsNotNull(Importer, Path);
                Assert.LessOrEqual(Importer.maxTextureSize, 512, Path);
            }
        }

        private static void AssertMaterial(GameObject Prefab, string MaterialName)
        {
            foreach (MeshRenderer Renderer in Prefab.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material Mat = Renderer.sharedMaterial;
                Assert.IsNotNull(Mat, Renderer.name);
                Assert.AreEqual(MaterialName, Mat.name);
                Assert.IsNotNull(Mat.GetTexture("_BaseMap"), MaterialName);
                Assert.IsNotNull(Mat.GetTexture("_BumpMap"), MaterialName);
            }
        }

        private static int CountTris(GameObject Root)
        {
            int Tris = 0;
            foreach (MeshFilter Filter in Root.GetComponentsInChildren<MeshFilter>(true))
            {
                Tris += (int)(Filter.sharedMesh.GetIndexCount(0) / 3);
            }
            return Tris;
        }
    }
}
