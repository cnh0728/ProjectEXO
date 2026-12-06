using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class Z03IslandTreeTests
    {
        private const string PrefabPath = "Assets/Art/Environment/Gyeongbokgung/Prefabs/Foliage/PF_LV_Z03_HillTree.prefab";
        private const string BlockoutFbxPath = "Assets/Art/Environment/Gyeongbokgung/_Blockout/SM_BO_Z03.fbx";
        private const string ArtScenePath = "Assets/Scenes/LV_ART_Gyeongbokgung.unity";

        // 3D_Asset_Guide §2: 중간 소품 상한(1만), 큰 소품 텍스처 1K
        private const int MaxTriangles = 10000;
        private const int MaxTextureSize = 1024;

        private static readonly string[] BlockoutPineNames =
        {
            "Z03_Pine_E_01_Trunk", "Z03_Pine_E_01_Canopy", "Z03_Pine_W_01_Trunk", "Z03_Pine_W_01_Canopy",
        };

        [Test]
        public void HillTreePrefab_References_AreAssignedAndInBudget()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(Prefab);

            MeshRenderer[] Renderers = Prefab.GetComponentsInChildren<MeshRenderer>(true);
            Assert.AreEqual(1, Renderers.Length, "메시 하나로 합쳐 그리기 호출을 줄인다");
            Mesh Shared = Renderers[0].GetComponent<MeshFilter>().sharedMesh;
            Assert.IsNotNull(Shared);
            Assert.AreEqual(Shared.subMeshCount, Renderers[0].sharedMaterials.Length);

            long Triangles = 0;
            for (int I = 0; I < Shared.subMeshCount; I++) Triangles += Shared.GetIndexCount(I) / 3;
            Assert.LessOrEqual(Triangles, MaxTriangles);

            foreach (Material Mat in Renderers[0].sharedMaterials)
            {
                Assert.IsNotNull(Mat);
                Texture2D BaseMap = Mat.GetTexture("_BaseMap") as Texture2D;
                Assert.IsNotNull(BaseMap, Mat.name);
                Assert.IsNotNull(Mat.GetTexture("_BumpMap"), Mat.name);
                foreach (Texture Tex in new[] { BaseMap, Mat.GetTexture("_BumpMap") })
                {
                    TextureImporter Importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(Tex));
                    Assert.LessOrEqual(Importer.maxTextureSize, MaxTextureSize, Tex.name);
                }
            }
        }

        [Test]
        public void HillTreePrefab_HasCullingLodAndSimpleCollider()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            LODGroup Group = Prefab.GetComponent<LODGroup>();
            Assert.IsNotNull(Group);
            LOD[] Lods = Group.GetLODs();
            Assert.AreEqual(1, Lods.Length);
            Assert.Greater(Lods[0].screenRelativeTransitionHeight, 0f, "작게 보이면 컬링");
            Assert.AreEqual(1, Lods[0].renderers.Length);
            Assert.IsNotNull(Lods[0].renderers[0]);

            Assert.IsNotNull(Prefab.GetComponent<CapsuleCollider>());
            Assert.AreEqual(0, Prefab.GetComponentsInChildren<MeshCollider>(true).Length, "메시 콜라이더 금지");
        }

        [Test]
        public void ArtScene_PlacesTwoTrees_AndHidesBlockoutPines()
        {
            string SceneText = System.IO.File.ReadAllText(ArtScenePath);
            string PrefabGuid = AssetDatabase.AssetPathToGUID(PrefabPath);
            Assert.AreEqual(2, Regex.Matches(SceneText, @"m_SourcePrefab: \{fileID: 100100000, guid: " + PrefabGuid).Count, "동·서 섬 한 그루씩");

            string FbxGuid = AssetDatabase.AssetPathToGUID(BlockoutFbxPath);
            GameObject Fbx = AssetDatabase.LoadAssetAtPath<GameObject>(BlockoutFbxPath);
            foreach (string Name in BlockoutPineNames)
            {
                Transform Node = FindDeep(Fbx.transform, Name);
                Assert.IsNotNull(Node, Name);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(Node.GetComponent<MeshRenderer>(), out string _, out long RendererId);
                Assert.IsTrue(HasDisabledOverride(SceneText, RendererId, FbxGuid), Name + " 렌더러가 씬에서 꺼져 있어야 한다");
            }
        }

        private static bool HasDisabledOverride(string SceneText, long FileId, string Guid)
        {
            string Pattern = @"- target: \{fileID: " + FileId + @", guid: " + Guid + @", type: 3\}\s*\n\s*propertyPath: m_Enabled\s*\n\s*value: 0";
            return Regex.IsMatch(SceneText, Pattern);
        }

        private static Transform FindDeep(Transform Root, string Name)
        {
            if (Root.name == Name) return Root;
            foreach (Transform Child in Root)
            {
                Transform Found = FindDeep(Child, Name);
                if (Found != null) return Found;
            }

            return null;
        }
    }
}
