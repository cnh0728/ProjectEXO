using System.Collections.Generic;
using System.IO;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectEXO.EditorTools
{
    public static class HansamClothTool
    {
        private const string MenuPath = "ProjectEXO/Enemy/계산용 천 만들기 (선택한 ClothBoneFollower)";

        [MenuItem(MenuPath)]
        private static void ApplyToSelection()
        {
            foreach (GameObject Selected in Selection.gameObjects)
            {
                ClothBoneFollower Follower = Selected.GetComponent<ClothBoneFollower>();
                if (Follower == null)
                {
                    Debug.LogError($"[{nameof(HansamClothTool)}] 프리팹 편집 화면에서 ClothBoneFollower 오브젝트를 골라 주세요: {Selected.name}", Selected);
                    continue;
                }

                Debug.Log(BuildProxy(Follower), Follower);
                EditorUtility.SetDirty(Follower.gameObject);
            }
        }

        [MenuItem(MenuPath, true)]
        private static bool CanApplyToSelection()
        {
            return Selection.activeGameObject != null && Selection.activeGameObject.GetComponent<ClothBoneFollower>() != null;
        }

        public static string ProxyMeshPathFor(ClothBoneFollower Follower)
        {
            Animator Model = Follower.GetComponentInParent<Animator>(true);
            Object Source = Model != null ? PrefabUtility.GetCorrespondingObjectFromOriginalSource(Model.gameObject) : null;
            string SourcePath = Source != null ? AssetDatabase.GetAssetPath(Source) : string.Empty;
            string Folder = string.IsNullOrEmpty(SourcePath) ? "Assets" : Path.GetDirectoryName(SourcePath).Replace('\\', '/');
            string ModelName = Model != null ? Model.name : "Model";
            return $"{Folder}/{ModelName}_{Follower.gameObject.name}.asset";
        }

        public static string BuildProxy(ClothBoneFollower Follower)
        {
            FSpringChainBones[] Chains = Follower.ChainBones;
            Transform Space = Follower.transform;
            var Vertices = new List<Vector3>();
            var Weights = new List<BoneWeight>();
            var Roots = new List<Transform>();
            var Reach = new List<float>();
            var Triangles = new List<int>();
            var ChainStart = new int[Chains.Length];

            for (int C = 0; C < Chains.Length; C++)
            {
                Transform[] Bones = Chains[C].Bones;
                if (Bones.Length == 0 || Bones[0] == null || Bones[0].parent == null)
                {
                    return $"줄 {C}의 뼈가 비어 있습니다.";
                }

                Transform Root = Bones[0].parent;
                int RootIndex = Roots.IndexOf(Root);
                if (RootIndex < 0)
                {
                    RootIndex = Roots.Count;
                    Roots.Add(Root);
                }

                ChainStart[C] = Vertices.Count;
                float Along = 0f;
                Vector3 Previous = ClothBoneFollower.TipPointOf(Bones, 0);
                for (int I = 0; I <= Bones.Length; I++)
                {
                    Vector3 World = ClothBoneFollower.TipPointOf(Bones, I);
                    Along += (World - Previous).magnitude;
                    Previous = World;
                    Vertices.Add(Space.InverseTransformPoint(World));
                    Weights.Add(new BoneWeight { boneIndex0 = RootIndex, weight0 = 1f });
                    Reach.Add(I == 0 ? 0f : Along);
                }

                bool bSameStrip = C > 0 && Chains[C - 1].Bones.Length == Bones.Length && Chains[C - 1].Bones[0].parent == Root;
                if (!bSameStrip) continue;
                int A = ChainStart[C - 1];
                int B = ChainStart[C];
                for (int I = 0; I < Bones.Length; I++)
                {
                    Triangles.Add(A + I); Triangles.Add(B + I); Triangles.Add(B + I + 1);
                    Triangles.Add(A + I); Triangles.Add(B + I + 1); Triangles.Add(A + I + 1);
                }
            }

            var Bindposes = new Matrix4x4[Roots.Count];
            for (int R = 0; R < Roots.Count; R++) Bindposes[R] = Roots[R].worldToLocalMatrix * Space.localToWorldMatrix;

            var Proxy = new Mesh { name = Follower.gameObject.name };
            Proxy.SetVertices(Vertices);
            Proxy.boneWeights = Weights.ToArray();
            Proxy.bindposes = Bindposes;
            Proxy.SetTriangles(Triangles, 0);
            Proxy.RecalculateNormals();
            Proxy.RecalculateBounds();

            string MeshPath = ProxyMeshPathFor(Follower);
            Mesh Saved = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (Saved == null)
            {
                AssetDatabase.CreateAsset(Proxy, MeshPath);
                Saved = Proxy;
            }
            else
            {
                EditorUtility.CopySerialized(Proxy, Saved);
                Object.DestroyImmediate(Proxy);
                EditorUtility.SetDirty(Saved);
            }

            AssetDatabase.SaveAssets();

            SkinnedMeshRenderer Renderer = Follower.GetComponent<SkinnedMeshRenderer>();
            if (Renderer == null) Renderer = Follower.gameObject.AddComponent<SkinnedMeshRenderer>();
            Renderer.sharedMesh = Saved;
            Renderer.bones = Roots.ToArray();
            Renderer.rootBone = Space;
            Renderer.updateWhenOffscreen = true;
            Renderer.shadowCastingMode = ShadowCastingMode.Off;
            Renderer.receiveShadows = false;

            Cloth Cloth = Follower.GetComponent<Cloth>();
            if (Cloth == null)
            {
                Cloth = Follower.gameObject.AddComponent<Cloth>();
                ApplyDefaults(Cloth);
            }

            ClothSkinningCoefficient[] Coefficients = Cloth.coefficients;
            if (Coefficients.Length != Vertices.Count)
            {
                return $"천 점 수({Coefficients.Length})가 만든 점 수({Vertices.Count})와 다릅니다.";
            }

            int Pinned = 0;
            for (int V = 0; V < Coefficients.Length; V++)
            {
                Coefficients[V].maxDistance = Reach[V];
                Coefficients[V].collisionSphereDistance = float.MaxValue;
                if (Reach[V] <= 0f) Pinned++;
            }

            Cloth.coefficients = Coefficients;
            return $"[{nameof(HansamClothTool)}] {Follower.name}: 줄 {Chains.Length}, 천 점 {Vertices.Count}, 삼각형 {Triangles.Count / 3}, 고정 {Pinned}, 메시 {MeshPath}";
        }

        private static void ApplyDefaults(Cloth Cloth)
        {
            Cloth.useGravity = true;
            Cloth.stretchingStiffness = 1f;
            Cloth.bendingStiffness = 0.9f;
            Cloth.damping = 0.4f;
            Cloth.useTethers = true;
            Cloth.worldVelocityScale = 0.3f;
            Cloth.worldAccelerationScale = 0.8f;
            Cloth.friction = 0.5f;
            Cloth.clothSolverFrequency = 120f;
            Cloth.sleepThreshold = 0.1f;
        }
    }
}
