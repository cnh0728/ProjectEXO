using System.Collections.Generic;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectEXO.EditorTools
{
    public static class BuildingPartSplitter
    {
        sealed class FPart
        {
            public readonly Dictionary<int, int> VertexMap = new Dictionary<int, int>();
            public readonly List<int> SourceVertices = new List<int>();
            public readonly SortedDictionary<int, List<int>> Triangles = new SortedDictionary<int, List<int>>();
            public string GroupName;
        }

        internal struct FIsland
        {
            public Vector3 Min;
            public Vector3 Max;
            public Vector3 Center => (Min + Max) * 0.5f;
        }

        [MenuItem("ProjectEXO/Art/Split Building Into Parts (선택한 DA_BuildingSplit)")]
        static void RunSelected()
        {
            var Data = Selection.activeObject as BuildingSplitData;
            if (Data == null)
            {
                Debug.LogError("[BuildingPartSplitter] Project 창에서 DA_BuildingSplit_* 에셋을 선택하고 실행하세요.");
                return;
            }
            Split(Data);
        }

        public static GameObject Split(BuildingSplitData Data)
        {
            var Source = FindSourceFilter(Data.SourceMesh);
            if (Source == null)
            {
                Debug.LogError($"[BuildingPartSplitter] 열린 씬에 {Data.SourceMesh?.name} 메시를 쓰는 MeshFilter가 없습니다.");
                return null;
            }
            var SourceRenderer = Source.GetComponent<MeshRenderer>();
            var SourceMaterials = SourceRenderer.sharedMaterials;
            var L2W = Source.transform.localToWorldMatrix;
            float TangentSign = L2W.determinant < 0f ? -1f : 1f;
            // 원본 변환에 비균일 스케일이 있어(y 0.0094) 법선은 역전치 행렬로 옮긴다
            var NormalMatrix = L2W.inverse.transpose;

            Vector3[] Positions, Normals;
            Vector4[] Tangents;
            Vector2[] Uvs;
            int[][] SubIndices;
            using (var Array = Mesh.AcquireReadOnlyMeshData(Data.SourceMesh))
            {
                var D = Array[0];
                int Count = D.vertexCount;
                using var P = new NativeArray<Vector3>(Count, Allocator.Temp);
                using var N = new NativeArray<Vector3>(Count, Allocator.Temp);
                using var T = new NativeArray<Vector4>(Count, Allocator.Temp);
                using var U = new NativeArray<Vector2>(Count, Allocator.Temp);
                D.GetVertices(P);
                D.GetNormals(N);
                D.GetTangents(T);
                D.GetUVs(0, U);
                Positions = new Vector3[Count];
                Normals = new Vector3[Count];
                Tangents = new Vector4[Count];
                Uvs = U.ToArray();
                for (int I = 0; I < Count; I++)
                {
                    Positions[I] = L2W.MultiplyPoint3x4(P[I]);
                    Normals[I] = NormalMatrix.MultiplyVector(N[I]).normalized;
                    var Tw = L2W.MultiplyVector(new Vector3(T[I].x, T[I].y, T[I].z)).normalized;
                    Tangents[I] = new Vector4(Tw.x, Tw.y, Tw.z, T[I].w * TangentSign);
                }
                SubIndices = new int[D.subMeshCount][];
                for (int S = 0; S < D.subMeshCount; S++)
                {
                    using var Idx = new NativeArray<int>(D.GetSubMesh(S).indexCount, Allocator.Temp);
                    D.GetIndices(Idx, S);
                    SubIndices[S] = Idx.ToArray();
                }
            }

            int[] IslandOf = BuildIslands(Positions.Length, SubIndices, Positions, out var Islands);

            var GroupOfSub = new int[SubIndices.Length];
            for (int S = 0; S < SubIndices.Length; S++)
            {
                GroupOfSub[S] = -1;
                for (int G = 0; G < Data.Groups.Length && GroupOfSub[S] < 0; G++)
                    if (System.Array.IndexOf(Data.Groups[G].Materials, SourceMaterials[S]) >= 0)
                        GroupOfSub[S] = G;
                if (GroupOfSub[S] < 0)
                    Debug.LogError($"[BuildingPartSplitter] 서브메시 {S} ({SourceMaterials[S]?.name})가 어느 묶음에도 없습니다 → Unassigned");
            }

            var GroupIslands = new List<int>[Data.Groups.Length];
            var GroupBounds = new Bounds[Data.Groups.Length];
            for (int G = 0; G < GroupIslands.Length; G++)
                GroupIslands[G] = new List<int>();
            var Seen = new HashSet<long>();
            for (int S = 0; S < SubIndices.Length; S++)
            {
                int G = GroupOfSub[S];
                if (G < 0) continue;
                foreach (int V in SubIndices[S])
                {
                    int Is = IslandOf[V];
                    if (!Seen.Add(((long)G << 32) | (uint)Is)) continue;
                    var B = new Bounds(Islands[Is].Center, Islands[Is].Max - Islands[Is].Min);
                    if (GroupIslands[G].Count == 0) GroupBounds[G] = B; else GroupBounds[G].Encapsulate(B);
                    GroupIslands[G].Add(Is);
                }
            }

            var ClusterName = new Dictionary<long, string>();
            for (int G = 0; G < Data.Groups.Length; G++)
                if (Data.Groups[G].Mode == EBuildingSplitMode.Cluster)
                    BuildClusters(Data.Groups[G], G, GroupIslands[G], Islands, ClusterName);

            var Parts = new Dictionary<string, FPart>();
            for (int S = 0; S < SubIndices.Length; S++)
            {
                int G = GroupOfSub[S];
                var Idx = SubIndices[S];
                for (int K = 0; K < Idx.Length; K += 3)
                {
                    string Name = G < 0
                        ? "Unassigned"
                        : PartName(Data, G, IslandOf[Idx[K]], Islands, GroupBounds[G], ClusterName,
                            (Positions[Idx[K]].y + Positions[Idx[K + 1]].y + Positions[Idx[K + 2]].y) / 3f);
                    if (!Parts.TryGetValue(Name, out var Part))
                    {
                        Part = new FPart { GroupName = G < 0 ? "Unassigned" : Data.Groups[G].Name };
                        Parts.Add(Name, Part);
                    }
                    if (!Part.Triangles.TryGetValue(S, out var List))
                        Part.Triangles.Add(S, List = new List<int>());
                    for (int C = 0; C < 3; C++)
                    {
                        int V = Idx[K + C];
                        if (!Part.VertexMap.TryGetValue(V, out int New))
                        {
                            New = Part.SourceVertices.Count;
                            Part.VertexMap.Add(V, New);
                            Part.SourceVertices.Add(V);
                        }
                        List.Add(New);
                    }
                }
            }

            return WriteAssets(Data, Source.gameObject, SourceRenderer, SourceMaterials, Parts, Positions, Normals, Tangents, Uvs);
        }

        static MeshFilter FindSourceFilter(Mesh SourceMesh)
        {
            if (SourceMesh == null) return null;
            foreach (var F in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (F.sharedMesh == SourceMesh) return F;
            return null;
        }

        internal static int[] BuildIslands(int Count, int[][] SubIndices, Vector3[] Positions, out FIsland[] Islands)
        {
            var Parent = new int[Count];
            for (int I = 0; I < Count; I++) Parent[I] = I;
            int Find(int X)
            {
                while (Parent[X] != X) { Parent[X] = Parent[Parent[X]]; X = Parent[X]; }
                return X;
            }
            foreach (var Idx in SubIndices)
                for (int K = 0; K < Idx.Length; K += 3)
                {
                    int A = Find(Idx[K]);
                    int B = Find(Idx[K + 1]);
                    if (A != B) Parent[B] = A;
                    int C = Find(Idx[K + 2]);
                    A = Find(A);
                    if (A != C) Parent[C] = A;
                }

            var IslandOf = new int[Count];
            var RootToIsland = new Dictionary<int, int>();
            var List = new List<FIsland>();
            for (int I = 0; I < Count; I++)
            {
                int R = Find(I);
                if (!RootToIsland.TryGetValue(R, out int Is))
                {
                    Is = List.Count;
                    RootToIsland.Add(R, Is);
                    List.Add(new FIsland { Min = Positions[I], Max = Positions[I] });
                }
                var Island = List[Is];
                Island.Min = Vector3.Min(Island.Min, Positions[I]);
                Island.Max = Vector3.Max(Island.Max, Positions[I]);
                List[Is] = Island;
                IslandOf[I] = Is;
            }
            Islands = List.ToArray();
            return IslandOf;
        }

        static void BuildClusters(BuildingSplitData.FPartGroup Group, int G, List<int> Members, FIsland[] Islands, Dictionary<long, string> ClusterName)
        {
            float Touch = Group.ClusterTouchDistance;
            var Small = new List<int>();
            foreach (int Is in Members)
            {
                var Size = Islands[Is].Max - Islands[Is].Min;
                if (Mathf.Max(Size.x, Size.z) > Group.MaxClusterWidth)
                    ClusterName[((long)G << 32) | (uint)Is] = Group.Name + "_Rest";
                else
                    Small.Add(Is);
            }

            var Parent = new int[Small.Count];
            for (int I = 0; I < Parent.Length; I++) Parent[I] = I;
            int Find(int X)
            {
                while (Parent[X] != X) { Parent[X] = Parent[Parent[X]]; X = Parent[X]; }
                return X;
            }
            for (int A = 0; A < Small.Count; A++)
            {
                var Ia = Islands[Small[A]];
                for (int B = A + 1; B < Small.Count; B++)
                {
                    var Ib = Islands[Small[B]];
                    if (Ia.Min.x - Touch > Ib.Max.x || Ib.Min.x - Touch > Ia.Max.x ||
                        Ia.Min.y - Touch > Ib.Max.y || Ib.Min.y - Touch > Ia.Max.y ||
                        Ia.Min.z - Touch > Ib.Max.z || Ib.Min.z - Touch > Ia.Max.z) continue;
                    int Ra = Find(A), Rb = Find(B);
                    if (Ra != Rb) Parent[Rb] = Ra;
                }
            }

            var Centers = new Dictionary<int, Bounds>();
            for (int I = 0; I < Small.Count; I++)
            {
                int R = Find(I);
                var B = new Bounds(Islands[Small[I]].Center, Islands[Small[I]].Max - Islands[Small[I]].Min);
                if (Centers.TryGetValue(R, out var Acc)) { Acc.Encapsulate(B); Centers[R] = Acc; }
                else Centers.Add(R, B);
            }
            var Roots = new List<int>();
            foreach (var Pair in Centers)
                if (Pair.Value.size.y >= Group.MinClusterHeight) Roots.Add(Pair.Key);
            Roots.Sort((A, B) =>
            {
                int Cx = Mathf.RoundToInt(Centers[A].center.x * 2f).CompareTo(Mathf.RoundToInt(Centers[B].center.x * 2f));
                return Cx != 0 ? Cx : Centers[A].center.z.CompareTo(Centers[B].center.z);
            });
            var RootName = new Dictionary<int, string>();
            for (int I = 0; I < Roots.Count; I++)
                RootName[Roots[I]] = $"{Group.Name}_{I + 1:00}";
            for (int I = 0; I < Small.Count; I++)
                ClusterName[((long)G << 32) | (uint)Small[I]] = RootName.TryGetValue(Find(I), out var Name) ? Name : Group.Name + "_Rest";
        }

        static string PartName(BuildingSplitData Data, int G, int Island, FIsland[] Islands, Bounds GroupBounds,
            Dictionary<long, string> ClusterName, float TriangleHeight)
        {
            var Group = Data.Groups[G];
            var I = Islands[Island];
            switch (Group.Mode)
            {
                case EBuildingSplitMode.Height:
                    float Y = I.Max.y - I.Min.y > Data.MaxIslandHeightForHeightSplit ? TriangleHeight : I.Center.y;
                    return Group.Name + (Y < Group.SplitHeight ? "_Lower" : "_Upper");
                case EBuildingSplitMode.Side:
                case EBuildingSplitMode.SideBay:
                {
                    var C = I.Center;
                    float Nx = (C.x - GroupBounds.center.x) / Mathf.Max(GroupBounds.extents.x, 0.001f);
                    float Nz = (C.z - GroupBounds.center.z) / Mathf.Max(GroupBounds.extents.z, 0.001f);
                    if (Mathf.Max(Mathf.Abs(Nx), Mathf.Abs(Nz)) < Data.InteriorRatio)
                        return Group.Name + "_Interior";
                    bool bAlongX = Mathf.Abs(Nx) >= Mathf.Abs(Nz);
                    string Side = Data.SideNames[bAlongX ? (Nx < 0f ? 0 : 1) : (Nz < 0f ? 2 : 3)];
                    if (Group.Mode == EBuildingSplitMode.Side)
                        return $"{Group.Name}_{Side}";
                    return $"{Group.Name}_{Side}_Bay{BayIndex(bAlongX ? Data.BayLinesZ : Data.BayLinesX, bAlongX ? C.z : C.x)}";
                }
                case EBuildingSplitMode.Cluster:
                    return ClusterName[((long)G << 32) | (uint)Island];
                default:
                    return Group.Name;
            }
        }

        static int BayIndex(float[] Lines, float Value)
        {
            int Bay = 1;
            for (int I = 1; I < Lines.Length - 1; I++)
                if (Value > Lines[I]) Bay++;
            return Bay;
        }

        static GameObject WriteAssets(BuildingSplitData Data, GameObject SourceObject, MeshRenderer SourceRenderer, Material[] SourceMaterials,
            Dictionary<string, FPart> Parts, Vector3[] Positions, Vector3[] Normals, Vector4[] Tangents, Vector2[] Uvs)
        {
            string MeshFolder = AssetDatabase.GetAssetPath(Data.MeshFolder);
            string PrefabFolder = AssetDatabase.GetAssetPath(Data.PrefabFolder);
            if (!AssetDatabase.IsValidFolder(MeshFolder) || !AssetDatabase.IsValidFolder(PrefabFolder))
            {
                Debug.LogError("[BuildingPartSplitter] MeshFolder·PrefabFolder를 데이터에 지정하세요.");
                return null;
            }

            var PartBounds = new Dictionary<string, Bounds>();
            Bounds All = default;
            bool bFirst = true;
            foreach (var Pair in Parts)
            {
                var B = new Bounds(Positions[Pair.Value.SourceVertices[0]], Vector3.zero);
                foreach (int V in Pair.Value.SourceVertices) B.Encapsulate(Positions[V]);
                PartBounds[Pair.Key] = B;
                if (bFirst) { All = B; bFirst = false; } else All.Encapsulate(B);
            }
            var RootPivot = new Vector3(All.center.x, All.min.y, All.center.z);

            var Root = new GameObject(Data.PrefabName);
            Root.transform.position = RootPivot;
            Transform ProbeAnchor = null;
            if (Data.bKeepSourceProbeAnchor)
            {
                ProbeAnchor = new GameObject("ProbeAnchor").transform;
                ProbeAnchor.SetParent(Root.transform, false);
                // 원본이 꺼져 있으면 Renderer.bounds가 비어 있어 메시 범위로 중심을 구한다
                ProbeAnchor.position = SourceRenderer.probeAnchor != null
                    ? SourceRenderer.probeAnchor.position
                    : SourceObject.transform.TransformPoint(Data.SourceMesh.bounds.center);
            }
            var GroupObjects = new Dictionary<string, Transform>();
            var Flags = GameObjectUtility.GetStaticEditorFlags(SourceObject);
            var SourceCollider = SourceObject.GetComponent<MeshCollider>();
            int TriangleTotal = 0;

            var Names = new List<string>(Parts.Keys);
            Names.Sort(System.StringComparer.Ordinal);
            AssetDatabase.StartAssetEditing();
            var Meshes = new Dictionary<string, Mesh>();
            try
            {
                foreach (string Name in Names)
                {
                    var Part = Parts[Name];
                    var B = PartBounds[Name];
                    var Pivot = new Vector3(B.center.x, B.min.y, B.center.z);
                    int Count = Part.SourceVertices.Count;
                    var P = new Vector3[Count];
                    var N = new Vector3[Count];
                    var T = new Vector4[Count];
                    var U = new Vector2[Count];
                    for (int I = 0; I < Count; I++)
                    {
                        int V = Part.SourceVertices[I];
                        P[I] = Positions[V] - Pivot;
                        N[I] = Normals[V];
                        T[I] = Tangents[V];
                        U[I] = Uvs[V];
                    }
                    var Target = WriteMesh($"{MeshFolder}/{Data.MeshPrefix}{Name}.asset", Data.MeshPrefix + Name, P, N, T, U, Part.Triangles.Values);
                    foreach (var Tri in Part.Triangles.Values) TriangleTotal += Tri.Count / 3;
                    Meshes[Name] = Target;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            DeleteStaleMeshes(MeshFolder, Data.MeshPrefix, Meshes.Keys);

            foreach (string Name in Names)
            {
                var Part = Parts[Name];
                if (!GroupObjects.TryGetValue(Part.GroupName, out var Parent))
                {
                    Parent = new GameObject(Part.GroupName).transform;
                    Parent.SetParent(Root.transform, false);
                    GroupObjects.Add(Part.GroupName, Parent);
                }
                var B = PartBounds[Name];
                var Go = new GameObject(Name);
                Go.transform.SetParent(Parent, false);
                Go.transform.position = new Vector3(B.center.x, B.min.y, B.center.z);
                Go.layer = SourceObject.layer;
                GameObjectUtility.SetStaticEditorFlags(Go, Flags);
                Go.AddComponent<MeshFilter>().sharedMesh = Meshes[Name];
                var Renderer = Go.AddComponent<MeshRenderer>();
                var Materials = new Material[Part.Triangles.Count];
                int Sub = 0;
                foreach (var Tri in Part.Triangles) Materials[Sub++] = SourceMaterials[Tri.Key];
                Renderer.sharedMaterials = Materials;
                Renderer.shadowCastingMode = SourceRenderer.shadowCastingMode;
                Renderer.receiveShadows = SourceRenderer.receiveShadows;
                Renderer.lightProbeUsage = SourceRenderer.lightProbeUsage;
                Renderer.reflectionProbeUsage = SourceRenderer.reflectionProbeUsage;
                Renderer.receiveGI = SourceRenderer.receiveGI;
                Renderer.probeAnchor = ProbeAnchor;
                if (SourceCollider != null)
                {
                    var Collider = Go.AddComponent<MeshCollider>();
                    Collider.cookingOptions = SourceCollider.cookingOptions;
                    Collider.sharedMesh = Meshes[Name];
                }
            }

            // shortcut: 프리팹을 덮어쓰면 자식 fileID가 새로 생겨 씬의 조각별 수정(위치 등)이 끊긴다, 다시 나눌 일이 생기면 기존 자식 이름으로 맞춰 갱신하게 바꾼다
            string PrefabPath = $"{PrefabFolder}/{Data.PrefabName}.prefab";
            var Prefab = PrefabUtility.SaveAsPrefabAsset(Root, PrefabPath);
            Object.DestroyImmediate(Root);

            int SourceTriangles = 0;
            for (int S = 0; S < Data.SourceMesh.subMeshCount; S++) SourceTriangles += (int)Data.SourceMesh.GetIndexCount(S) / 3;
            Debug.Log($"[BuildingPartSplitter] 조각 {Names.Count}개, 삼각형 {TriangleTotal} / 원본 {SourceTriangles} → {PrefabPath}");
            return Prefab;
        }

        internal static Mesh WriteMesh(string Path, string Name, Vector3[] P, Vector3[] N, Vector4[] T, Vector2[] U, IEnumerable<List<int>> SubTriangles)
        {
            // CopySerialized로 덮으면 렌더용 GPU 버퍼가 예전 내용으로 남아 기존 메시에 직접 써 넣는다
            var Target = AssetDatabase.LoadAssetAtPath<Mesh>(Path);
            bool bNew = Target == null;
            if (bNew) Target = new Mesh();
            Target.Clear();
            Target.name = Name;
            Target.indexFormat = P.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            Target.SetVertices(P);
            Target.SetNormals(N);
            Target.SetTangents(T);
            Target.SetUVs(0, U);
            var Subs = new List<List<int>>(SubTriangles);
            Target.subMeshCount = Subs.Count;
            for (int S = 0; S < Subs.Count; S++) Target.SetTriangles(Subs[S], S, false);
            Target.RecalculateBounds();
            if (bNew) AssetDatabase.CreateAsset(Target, Path);
            else EditorUtility.SetDirty(Target);
            return Target;
        }

        internal static void DeleteStaleMeshes(string Folder, string Prefix, ICollection<string> KeepNames)
        {
            var Stale = new List<string>();
            foreach (string Guid in AssetDatabase.FindAssets("t:Mesh", new[] { Folder }))
            {
                string Path = AssetDatabase.GUIDToAssetPath(Guid);
                string File = System.IO.Path.GetFileNameWithoutExtension(Path);
                if (File.StartsWith(Prefix) && !KeepNames.Contains(File.Substring(Prefix.Length)))
                    Stale.Add(Path);
            }
            if (Stale.Count == 0) return;
            AssetDatabase.DeleteAssets(Stale.ToArray(), new List<string>());
            Debug.Log($"[BuildingPartSplitter] 이번에 나오지 않은 이전 메시 {Stale.Count}개를 지웠습니다 ({Folder}).");
        }
    }
}
