using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    // 근정전 조각 프리팹이 원본 합친 메시와 어긋나지 않는지: 다시 나누거나 조각을 손으로 고친 뒤 빠진 면·충돌체를 Play 전에 잡는다.
    public sealed class GeunjeongjeonPartsTests
    {
        private const string SourceModelPath = "Assets/Art/Environment/Gyeongbokgung/_Blockout/SM_BO_Z05.fbx";
        private const string SourceObjectName = "GJJ_Geunjeongjeon";
        private const string PartsPrefabPath = "Assets/Art/Environment/Gyeongbokgung/Prefabs/Architecture/PF_LV_Geunjeongjeon_Parts.prefab";

        private static GameObject Parts => AssetDatabase.LoadAssetAtPath<GameObject>(PartsPrefabPath);

        [Test]
        public void Parts_TrianglesPerMaterial_MatchSource()
        {
            Transform Source = AssetDatabase.LoadAssetAtPath<GameObject>(SourceModelPath).transform.Find(SourceObjectName);
            Mesh SourceMesh = Source.GetComponent<MeshFilter>().sharedMesh;
            Material[] SourceMaterials = Source.GetComponent<MeshRenderer>().sharedMaterials;

            var Expected = new Dictionary<Material, long>();
            for (int S = 0; S < SourceMesh.subMeshCount; S++)
                Expected[SourceMaterials[S]] = (Expected.TryGetValue(SourceMaterials[S], out long N) ? N : 0) + SourceMesh.GetIndexCount(S) / 3;

            var Actual = new Dictionary<Material, long>();
            foreach (MeshRenderer Renderer in Parts.GetComponentsInChildren<MeshRenderer>(true))
            {
                Mesh Mesh = Renderer.GetComponent<MeshFilter>().sharedMesh;
                Assert.AreEqual(Mesh.subMeshCount, Renderer.sharedMaterials.Length, Renderer.name);
                for (int S = 0; S < Mesh.subMeshCount; S++)
                    Actual[Renderer.sharedMaterials[S]] = (Actual.TryGetValue(Renderer.sharedMaterials[S], out long N) ? N : 0) + Mesh.GetIndexCount(S) / 3;
            }

            CollectionAssert.AreEquivalent(Expected, Actual);
        }

        [Test]
        public void Parts_EachPart_HasColliderOnSameMeshAndSharedProbeAnchor()
        {
            Transform Anchor = Parts.transform.Find("ProbeAnchor");
            Assert.IsNotNull(Anchor);
            foreach (MeshRenderer Renderer in Parts.GetComponentsInChildren<MeshRenderer>(true))
            {
                Mesh Mesh = Renderer.GetComponent<MeshFilter>().sharedMesh;
                Assert.IsNotNull(Mesh, Renderer.name);
                Assert.AreSame(Mesh, Renderer.GetComponent<MeshCollider>()?.sharedMesh, Renderer.name + " collider");
                Assert.AreSame(Anchor, Renderer.probeAnchor, Renderer.name + " probe anchor");
            }
        }
    }
}
