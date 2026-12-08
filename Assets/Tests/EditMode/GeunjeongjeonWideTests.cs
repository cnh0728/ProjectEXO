using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    // 넓힌 근정전(DA_BuildingExpand_Geunjeongjeon 결과)이 계획한 칸 수·기둥 줄과 맞는지: 칸 범위 데이터를 고친 뒤 칸이 겹치거나 빠지는 것을 Play 전에 잡는다.
    public sealed class GeunjeongjeonWideTests
    {
        private const string WidePrefabPath = "Assets/Art/Environment/Gyeongbokgung/Prefabs/Architecture/PF_LV_Geunjeongjeon_Wide.prefab";
        private const float LineTolerance = 0.35f;

        private static GameObject Wide => AssetDatabase.LoadAssetAtPath<GameObject>(WidePrefabPath);

        private static IEnumerable<(Vector3 Center, float Bottom)> OuterPillars()
        {
            foreach (Transform Part in Wide.transform.Find("Pillar"))
            {
                Bounds B = Part.GetComponent<MeshFilter>().sharedMesh.bounds;
                Vector3 Center = Part.TransformPoint(B.center);
                float Bottom = Part.TransformPoint(B.min).y;
                if (Bottom < 4f) yield return (Center, Bottom);
            }
        }

        [Test]
        public void Wide_Wall1F_HasSevenBaysFrontBackAndEightSides()
        {
            var Names = Wide.transform.Find("Wall1F").Cast<Transform>().Select(T => T.name).ToList();
            Assert.AreEqual(7, Names.Count(N => N.StartsWith("Wall1F_Front_")), "Front");
            Assert.AreEqual(7, Names.Count(N => N.StartsWith("Wall1F_Back_")), "Back");
            Assert.AreEqual(8, Names.Count(N => N.StartsWith("Wall1F_South_")), "South");
            Assert.AreEqual(8, Names.Count(N => N.StartsWith("Wall1F_North_")), "North");
        }

        [Test]
        public void Wide_FrontPillarLine_MatchesRepeatedBayPlan()
        {
            float[] Expected = { 219.9f, 225.1f, 231.5f, 237.9f, 244.7f, 251.0f, 257.3f, 262.6f };
            var Actual = OuterPillars().Where(P => Mathf.Abs(P.Center.x + 15.6f) < 0.6f).Select(P => P.Center.z).OrderBy(Z => Z).ToArray();
            Assert.AreEqual(Expected.Length, Actual.Length, "front pillars: " + string.Join(", ", Actual.Select(Z => Z.ToString("F1"))));
            for (int I = 0; I < Expected.Length; I++)
                Assert.AreEqual(Expected[I], Actual[I], LineTolerance, $"front pillar {I}");
        }

        [Test]
        public void Wide_SouthPillarLine_MatchesRepeatedBayPlan()
        {
            float[] Expected = { -15.6f, -10.3f, -6.8f, -3.3f, 0f, 3.5f, 7.0f, 10.3f, 15.6f };
            var Actual = OuterPillars().Where(P => Mathf.Abs(P.Center.z - 219.9f) < 0.6f).Select(P => P.Center.x).OrderBy(X => X).ToArray();
            Assert.AreEqual(Expected.Length, Actual.Length, "south pillars: " + string.Join(", ", Actual.Select(X => X.ToString("F1"))));
            for (int I = 0; I < Expected.Length; I++)
                Assert.AreEqual(Expected[I], Actual[I], LineTolerance, $"south pillar {I}");
        }

        [Test]
        public void Wide_EachPart_HasColliderOnSameMeshAndSharedProbeAnchor()
        {
            Transform Anchor = Wide.transform.Find("ProbeAnchor");
            Assert.IsNotNull(Anchor);
            foreach (MeshRenderer Renderer in Wide.GetComponentsInChildren<MeshRenderer>(true))
            {
                Mesh Mesh = Renderer.GetComponent<MeshFilter>().sharedMesh;
                Assert.IsNotNull(Mesh, Renderer.name);
                Assert.AreEqual(Mesh.subMeshCount, Renderer.sharedMaterials.Length, Renderer.name + " materials");
                Assert.AreSame(Mesh, Renderer.GetComponent<MeshCollider>()?.sharedMesh, Renderer.name + " collider");
                Assert.AreSame(Anchor, Renderer.probeAnchor, Renderer.name + " probe anchor");
            }
        }
    }
}
