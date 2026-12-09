using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss02ClothPropsTests
    {
        private const string PropDir = "Assets/Art/Environment/Gyeongbokgung/Prefabs/Props/";
        private const string SwayShaderName = "ProjectEXO/Environment/Cloth Sway";
        private const int SmallPropTriBudget = 3000;
        private static readonly string[] FlagColors = { "Blue", "Red", "Yellow", "White", "Black" };

        [Test]
        public void ObangFlagVariants_EachColor_OwnPoleAndSwayMaterialWithoutClothPhysics()
        {
            var SeenColors = new System.Collections.Generic.HashSet<Color>();
            foreach (string ColorName in FlagColors)
            {
                string Path = PropDir + "PF_ObangFlag_" + ColorName + ".prefab";
                GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
                Assert.IsNotNull(Prefab, Path);
                Assert.AreEqual(PrefabAssetType.Variant, PrefabUtility.GetPrefabAssetType(Prefab), Path);

                Transform Cloth = Prefab.transform.Find("ObangFlag/SM_ObangFlag_Cloth");
                Transform Pole = Prefab.transform.Find("ObangFlag/SM_ObangFlag_Pole");
                Assert.IsNotNull(Cloth, Path);
                Assert.IsNotNull(Pole, Path);

                Material ClothMat = Cloth.GetComponent<MeshRenderer>().sharedMaterial;
                Assert.IsNotNull(ClothMat, Path);
                Assert.AreEqual(SwayShaderName, ClothMat.shader.name, Path);
                Assert.AreEqual("M_ObangFlag_" + ColorName, ClothMat.name);
                Assert.IsTrue(SeenColors.Add(ClothMat.GetColor("_BaseColor")), "색마다 장대 하나: 같은 색 깃발이 둘이면 안 된다");
                Assert.AreNotEqual(SwayShaderName, Pole.GetComponent<MeshRenderer>().sharedMaterial.shader.name, "장대는 흔들리면 안 된다");

                foreach (Component Comp in Prefab.GetComponentsInChildren<Component>(true))
                {
                    Assert.IsFalse(Comp.GetType().FullName.Contains("MagicaCloth"), "천 물리를 쓰면 고정점이 풀려 깃발이 떨어질 수 있다");
                }
                Assert.AreEqual(1, Prefab.GetComponentsInChildren<Collider>(true).Length, "장대 박스 하나만");
                Assert.IsInstanceOf<BoxCollider>(Prefab.GetComponent<Collider>());
                Assert.LessOrEqual(CountTris(Prefab), SmallPropTriBudget, Path);
            }
        }

        [Test]
        public void ObangFlagMesh_PoleSideVertices_HaveZeroSwayWeight()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PropDir + "PF_ObangFlag.prefab");
            Mesh ClothMesh = Prefab.transform.Find("ObangFlag/SM_ObangFlag_Cloth").GetComponent<MeshFilter>().sharedMesh;
            Vector3[] Verts = ClothMesh.vertices;
            Color[] Colors = ClothMesh.colors;
            Assert.AreEqual(Verts.Length, Colors.Length, "흔들림 가중치는 정점 색 R에 있다");

            float PoleSideX = float.MinValue;
            float FreeSideX = float.MaxValue;
            foreach (Vector3 V in Verts)
            {
                PoleSideX = Mathf.Max(PoleSideX, V.x);
                FreeSideX = Mathf.Min(FreeSideX, V.x);
            }
            int PinnedCount = 0;
            for (int i = 0; i < Verts.Length; i++)
            {
                if (Mathf.Abs(Verts[i].x - PoleSideX) < 0.01f)
                {
                    Assert.AreEqual(0f, Colors[i].r, "장대에 붙은 정점이 움직이면 깃발이 장대에서 떨어져 보인다");
                    PinnedCount++;
                }
                if (Mathf.Abs(Verts[i].x - FreeSideX) < 0.01f)
                {
                    Assert.AreEqual(1f, Colors[i].r, 0.01f);
                }
            }
            Assert.Greater(PinnedCount, 1);
            Assert.Less(Mathf.Abs(PoleSideX), 0.05f, "깃발 고정 변은 장대(원점) 바로 옆이어야 한다");
        }

        [Test]
        public void JijeonLine_Prefab_AlphaClipSwayWithoutCollider()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PropDir + "PF_JijeonLine.prefab");
            Assert.IsNotNull(Prefab);
            MeshRenderer Renderer = Prefab.GetComponentInChildren<MeshRenderer>();
            Material Mat = Renderer.sharedMaterial;
            Assert.IsNotNull(Mat);
            Assert.AreEqual(SwayShaderName, Mat.shader.name);
            Assert.IsTrue(Mat.IsKeywordEnabled("_ALPHATEST_ON"), "종이는 Alpha Clip (3D 가이드)");
            Assert.AreEqual(0f, Mat.GetFloat("_Cull"), "양면");
            Assert.IsNotNull(Mat.GetTexture("_BaseMap"));
            Assert.IsEmpty(Prefab.GetComponentsInChildren<Collider>(true));
            Assert.LessOrEqual(CountTris(Prefab), SmallPropTriBudget);

            Mesh LineMesh = Prefab.GetComponentInChildren<MeshFilter>().sharedMesh;
            Color[] Colors = LineMesh.colors;
            Assert.AreEqual(LineMesh.vertexCount, Colors.Length);
            int Pinned = 0;
            foreach (Color C in Colors) if (C.r == 0f) Pinned++;
            Assert.Greater(Pinned, LineMesh.vertexCount / 3, "줄·종이꽃·지전 윗변은 고정");
        }

        [Test]
        public void ClothPropMaterials_Translucency_InRangeAndOn()
        {
            string[] Paths =
            {
                "Assets/Art/Environment/Gyeongbokgung/Materials/Props/ObangFlag/M_ObangFlag_Blue.mat",
                "Assets/Art/Environment/Gyeongbokgung/Materials/Props/ObangFlag/M_ObangFlag_Red.mat",
                "Assets/Art/Environment/Gyeongbokgung/Materials/Props/ObangFlag/M_ObangFlag_Yellow.mat",
                "Assets/Art/Environment/Gyeongbokgung/Materials/Props/ObangFlag/M_ObangFlag_White.mat",
                "Assets/Art/Environment/Gyeongbokgung/Materials/Props/ObangFlag/M_ObangFlag_Black.mat",
                "Assets/Art/Environment/Gyeongbokgung/Materials/Props/JijeonLine/M_JijeonLine.mat",
            };
            foreach (string Path in Paths)
            {
                Material Mat = AssetDatabase.LoadAssetAtPath<Material>(Path);
                Assert.IsNotNull(Mat, Path);
                Assert.IsTrue(Mat.HasProperty("_Translucency"), Path);
                float Value = Mat.GetFloat("_Translucency");
                Assert.Greater(Value, 0f, "0이면 밤 역광에서 전장 쪽 면이 검게 보인다: " + Path);
                Assert.LessOrEqual(Value, 1f, Path);
                float Wrap = Mat.GetFloat("_TranslucencyWrap");
                Assert.GreaterOrEqual(Wrap, 0f, Path);
                Assert.LessOrEqual(Wrap, 1f, Path);
            }
        }

        [Test]
        public void ClothPropTextures_SmallPropSize_AtMost512()
        {
            string[] Paths =
            {
                "Assets/Art/Environment/Gyeongbokgung/Textures/Props/ObangFlag/T_ObangFlag_BC.png",
                "Assets/Art/Environment/Gyeongbokgung/Textures/Props/ObangFlag/T_ObangFlag_N.png",
                "Assets/Art/Environment/Gyeongbokgung/Textures/Props/JijeonLine/T_JijeonLine_BC.png",
                "Assets/Art/Environment/Gyeongbokgung/Textures/Props/JijeonLine/T_JijeonLine_N.png",
            };
            foreach (string Path in Paths)
            {
                var Importer = AssetImporter.GetAtPath(Path) as TextureImporter;
                Assert.IsNotNull(Importer, Path);
                Assert.LessOrEqual(Importer.maxTextureSize, 512, Path);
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
