using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.EditorTools
{
    public static class BuildingBayExpander
    {
        [MenuItem("ProjectEXO/Art/Expand Building Bays (선택한 DA_BuildingExpand)")]
        static void RunSelected()
        {
            var Data = Selection.activeObject as BuildingExpandData;
            if (Data == null)
            {
                Debug.LogError("[BuildingBayExpander] Project 창에서 DA_BuildingExpand_* 에셋을 선택하고 실행하세요.");
                return;
            }
            Expand(Data);
        }

        public static GameObject Expand(BuildingExpandData Data)
        {
            string MeshFolder = AssetDatabase.GetAssetPath(Data.MeshFolder);
            string PrefabFolder = AssetDatabase.GetAssetPath(Data.PrefabFolder);
            if (Data.SourcePrefab == null || !AssetDatabase.IsValidFolder(MeshFolder) || !AssetDatabase.IsValidFolder(PrefabFolder))
            {
                Debug.LogError("[BuildingBayExpander] SourcePrefab·MeshFolder·PrefabFolder를 데이터에 지정하세요.");
                return null;
            }

            var Root = Object.Instantiate(Data.SourcePrefab);
            Root.name = Data.PrefabName;
            var Targets = new List<(Transform Part, BuildingExpandData.FRule Rule)>();
            foreach (Transform Group in Root.transform)
                foreach (Transform Part in Group)
                {
                    if (Part.GetComponent<MeshFilter>() == null) continue;
                    var Rule = FindRule(Data, Part.name) ?? FindRule(Data, Group.name);
                    if (Rule == null)
                    {
                        Debug.LogError($"[BuildingBayExpander] {Group.name}/{Part.name}에 맞는 규칙이 없습니다.");
                        Object.DestroyImmediate(Root);
                        return null;
                    }
                    Targets.Add((Part, Rule));
                }

            var Written = new HashSet<string>();
            int TriangleTotal = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var (Part, Rule) in Targets)
                {
                    var Set = Data.BandSets[Rule.BandSet];
                    var Mesh = Part.GetComponent<MeshFilter>().sharedMesh;
                    var Center = Part.TransformPoint(Mesh.bounds.center);
                    switch (Rule.Mode)
                    {
                        case EBuildingExpandMode.MovePart:
                            Part.position += new Vector3(Shift(Set.X, Center.x), 0f, Shift(Set.Z, Center.z));
                            break;
                        case EBuildingExpandMode.CopyPart:
                            CopyPart(Part, CopyOffsets(Set.X, Center.x, Data.CopyTolerance), CopyOffsets(Set.Z, Center.z, Data.CopyTolerance));
                            break;
                        case EBuildingExpandMode.IslandCopy:
                            ExpandMesh(Data, Part, Mesh, Rule, Set, MeshFolder);
                            Written.Add(Part.name);
                            break;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            BuildingPartSplitter.DeleteStaleMeshes(MeshFolder, Data.MeshPrefix, Written);

            foreach (var Filter in Root.GetComponentsInChildren<MeshFilter>(true))
                for (int S = 0; S < Filter.sharedMesh.subMeshCount; S++) TriangleTotal += (int)Filter.sharedMesh.GetIndexCount(S) / 3;

            string PrefabPath = $"{PrefabFolder}/{Data.PrefabName}.prefab";
            var Prefab = PrefabUtility.SaveAsPrefabAsset(Root, PrefabPath);
            int Renderers = Root.GetComponentsInChildren<MeshRenderer>(true).Length;
            Object.DestroyImmediate(Root);
            Debug.Log($"[BuildingBayExpander] 렌더러 {Renderers}개, 삼각형 {TriangleTotal} → {PrefabPath}");
            return Prefab;
        }

        // 씬 오브젝트(행각·조명 등)에 같은 칸 규칙을 적용한다. bCopy면 반복 칸 안 오브젝트를 같은 부모 아래에 복사한다.
        public static int ApplyToSceneObjects(BuildingExpandData Data, int BandSet, bool bCopy, IList<Transform> Targets)
        {
            var Set = Data.BandSets[BandSet];
            int Copies = 0;
            foreach (var Target in Targets)
            {
                var Renderer = Target.GetComponent<Renderer>();
                var Center = Renderer != null ? Renderer.bounds.center : Target.position;
                Undo.RecordObject(Target, "Expand Building Bays");
                if (!bCopy)
                {
                    Target.position += new Vector3(Shift(Set.X, Center.x), 0f, Shift(Set.Z, Center.z));
                    continue;
                }
                var Origin = Target.position;
                var Xs = CopyOffsets(Set.X, Center.x, Data.CopyTolerance);
                var Zs = CopyOffsets(Set.Z, Center.z, Data.CopyTolerance);
                for (int I = 0; I < Xs.Count; I++)
                    for (int J = 0; J < Zs.Count; J++)
                    {
                        var Position = Origin + new Vector3(Xs[I], 0f, Zs[J]);
                        if (I == 0 && J == 0) { Target.position = Position; continue; }
                        var Copy = Object.Instantiate(Target.gameObject, Target.parent);
                        Copy.transform.position = Position;
                        Copy.name = $"{Target.name}_Copy{++Copies}";
                        Undo.RegisterCreatedObjectUndo(Copy, "Expand Building Bays");
                    }
            }
            return Copies;
        }

        static BuildingExpandData.FRule FindRule(BuildingExpandData Data, string Name)
        {
            foreach (var Rule in Data.Rules)
                if (Rule.Target == Name) return Rule;
            return null;
        }

        // 반복 칸 밖 위치가 밀리는 양: 칸 안은 늘어난 비율대로, 지난 쪽은 Extra 전부.
        static float Shift(BuildingExpandData.FBand[] Bands, float V)
        {
            float D = 0f;
            foreach (var B in Bands)
            {
                float Rate = B.Extra / (B.End - B.Start);
                if (B.bNegative)
                    D -= V < B.Start ? B.Extra : V < B.End ? (B.End - V) * Rate : 0f;
                else
                    D += V >= B.End ? B.Extra : V >= B.Start ? (V - B.Start) * Rate : 0f;
            }
            return D;
        }

        static float Stretch(BuildingExpandData.FBand[] Bands, float V)
        {
            float S = 1f;
            foreach (var B in Bands)
                if (V >= B.Start && V < B.End) S += B.Extra / (B.End - B.Start);
            return S;
        }

        // 칸 안이면 칸 간격으로 여러 번, 칸 밖이면 한 번 (계단식으로 밀림). 경계 기둥은 Tolerance로 앞 칸에 넣는다.
        static List<float> CopyOffsets(BuildingExpandData.FBand[] Bands, float V, float Tolerance)
        {
            float Base = 0f;
            BuildingExpandData.FBand Inside = null;
            foreach (var B in Bands)
            {
                float Lo = B.Start - Tolerance, Hi = B.End - Tolerance;
                if (V >= Lo && V < Hi) { Inside = B; continue; }
                if (B.bNegative) Base -= V < Lo ? B.Extra : 0f;
                else Base += V >= Hi ? B.Extra : 0f;
            }
            var Offsets = new List<float>();
            if (Inside == null) { Offsets.Add(Base); return Offsets; }
            float Period = Inside.End - Inside.Start;
            int Count = Mathf.RoundToInt(Inside.Extra / Period) + 1;
            if (Mathf.Abs((Count - 1) * Period - Inside.Extra) > 0.01f)
                Debug.LogError($"[BuildingBayExpander] 칸 {Inside.Start}~{Inside.End}의 Extra {Inside.Extra}가 간격 {Period}의 정수배가 아닙니다.");
            for (int K = 0; K < Count; K++) Offsets.Add(Base + (Inside.bNegative ? -K : K) * Period);
            return Offsets;
        }

        static float MaxPeriod(BuildingExpandData.FBand[] Bands)
        {
            float P = 0f;
            foreach (var B in Bands) P = Mathf.Max(P, B.End - B.Start);
            return P;
        }

        static void CopyPart(Transform Part, List<float> Xs, List<float> Zs)
        {
            var Origin = Part.position;
            int Index = 0;
            foreach (float Ox in Xs)
                foreach (float Oz in Zs)
                {
                    var Target = Index == 0 ? Part : Object.Instantiate(Part.gameObject, Part.parent).transform;
                    if (Index > 0) Target.name = $"{Part.name}_{Index + 1}";
                    Target.position = Origin + new Vector3(Ox, 0f, Oz);
                    Index++;
                }
        }

        static void ExpandMesh(BuildingExpandData Data, Transform Part, Mesh Source, BuildingExpandData.FRule Rule,
            BuildingExpandData.FBandSet Set, string MeshFolder)
        {
            var Origin = Part.position;
            var Positions = Source.vertices;
            var Normals = Source.normals;
            var Tangents = Source.tangents;
            var Uvs = Source.uv;
            for (int I = 0; I < Positions.Length; I++) Positions[I] += Origin;
            var SubIndices = new int[Source.subMeshCount][];
            for (int S = 0; S < SubIndices.Length; S++) SubIndices[S] = Source.GetTriangles(S);

            int[] IslandOf = BuildingPartSplitter.BuildIslands(Positions.Length, SubIndices, Positions, out var Islands);
            var IslandVerts = new List<int>[Islands.Length];
            var Local = new int[Positions.Length];
            for (int I = 0; I < IslandVerts.Length; I++) IslandVerts[I] = new List<int>();
            for (int V = 0; V < Positions.Length; V++)
            {
                Local[V] = IslandVerts[IslandOf[V]].Count;
                IslandVerts[IslandOf[V]].Add(V);
            }

            var Gu = new Vector3[Positions.Length];
            var Gv = new Vector3[Positions.Length];
            var bHasGradient = new bool[Positions.Length];
            foreach (var Idx in SubIndices)
                for (int K = 0; K < Idx.Length; K += 3)
                {
                    int A = Idx[K], B = Idx[K + 1], C = Idx[K + 2];
                    var E1 = Positions[B] - Positions[A];
                    var E2 = Positions[C] - Positions[A];
                    var Nn = Vector3.Cross(E1, E2);
                    float Area2 = Nn.sqrMagnitude;
                    if (Area2 < 1e-10f) continue;
                    var Du = Uvs[B] - Uvs[A];
                    var Dv = Uvs[C] - Uvs[A];
                    var Ga = Vector3.Cross(E2, Nn) / Area2;
                    var Gb = Vector3.Cross(Nn, E1) / Area2;
                    foreach (int V in new[] { A, B, C })
                    {
                        if (bHasGradient[V]) continue;
                        bHasGradient[V] = true;
                        Gu[V] = Du.x * Ga + Dv.x * Gb;
                        Gv[V] = Du.y * Ga + Dv.y * Gb;
                    }
                }

            float LongX = MaxPeriod(Set.X) * Rule.LongIslandRatio, LongZ = MaxPeriod(Set.Z) * Rule.LongIslandRatio;
            var P = new List<Vector3>();
            var N = new List<Vector3>();
            var T = new List<Vector4>();
            var U = new List<Vector2>();
            var InstanceBase = new List<int>[Islands.Length];
            for (int Is = 0; Is < Islands.Length; Is++)
            {
                var Size = Islands[Is].Max - Islands[Is].Min;
                var C = Islands[Is].Center;
                bool bCopyX = Rule.bCopyX && Size.x <= LongX;
                bool bCopyZ = Rule.bCopyZ && Size.z <= LongZ;
                var Xs = bCopyX ? CopyOffsets(Set.X, C.x, Data.CopyTolerance) : new List<float> { 0f };
                var Zs = bCopyZ ? CopyOffsets(Set.Z, C.z, Data.CopyTolerance) : new List<float> { 0f };
                // 반복 무늬(UV가 0~1을 넘는) 섬만 늘린 만큼 UV를 이어 붙인다: 한 장짜리 아틀라스 UV를 넘기면 다른 그림이 찍힌다
                var UvMin = Uvs[IslandVerts[Is][0]];
                var UvMax = UvMin;
                foreach (int V in IslandVerts[Is]) { UvMin = Vector2.Min(UvMin, Uvs[V]); UvMax = Vector2.Max(UvMax, Uvs[V]); }
                bool bRetexture = (!bCopyX || !bCopyZ || Rule.HeightScale != 1f) && Mathf.Max(UvMax.x - UvMin.x, UvMax.y - UvMin.y) > 1.1f;
                InstanceBase[Is] = new List<int>();
                foreach (float Ox in Xs)
                    foreach (float Oz in Zs)
                    {
                        InstanceBase[Is].Add(P.Count);
                        foreach (int V in IslandVerts[Is])
                        {
                            var Pos = Positions[V];
                            float Sx = bCopyX ? 1f : Stretch(Set.X, Pos.x);
                            float Sz = bCopyZ ? 1f : Stretch(Set.Z, Pos.z);
                            float Sy = Rule.HeightScale != 1f && Pos.y > Rule.HeightBase ? Rule.HeightScale : 1f;
                            var Warp = new Vector3(
                                bCopyX ? 0f : Shift(Set.X, Pos.x),
                                Sy != 1f ? (Pos.y - Rule.HeightBase) * (Sy - 1f) : 0f,
                                bCopyZ ? 0f : Shift(Set.Z, Pos.z));
                            P.Add(Pos + Warp + new Vector3(bCopyX ? Ox : 0f, 0f, bCopyZ ? Oz : 0f));
                            var Nv = Normals[V];
                            N.Add(new Vector3(Nv.x / Sx, Nv.y / Sy, Nv.z / Sz).normalized);
                            var Tv = Tangents[V];
                            var Tw = new Vector3(Tv.x * Sx, Tv.y * Sy, Tv.z * Sz).normalized;
                            T.Add(new Vector4(Tw.x, Tw.y, Tw.z, Tv.w));
                            U.Add(bRetexture ? Uvs[V] + new Vector2(Vector3.Dot(Gu[V], Warp), Vector3.Dot(Gv[V], Warp)) : Uvs[V]);
                        }
                    }
            }

            var Subs = new List<List<int>>();
            for (int S = 0; S < SubIndices.Length; S++)
            {
                var Out = new List<int>();
                var Idx = SubIndices[S];
                for (int K = 0; K < Idx.Length; K += 3)
                    foreach (int Base in InstanceBase[IslandOf[Idx[K]]])
                    {
                        Out.Add(Base + Local[Idx[K]]);
                        Out.Add(Base + Local[Idx[K + 1]]);
                        Out.Add(Base + Local[Idx[K + 2]]);
                    }
                Subs.Add(Out);
            }

            var Bounds = new Bounds(P[0], Vector3.zero);
            foreach (var V in P) Bounds.Encapsulate(V);
            var Pivot = new Vector3(Bounds.center.x, Bounds.min.y, Bounds.center.z);
            var Pa = P.ToArray();
            for (int I = 0; I < Pa.Length; I++) Pa[I] -= Pivot;
            var Mesh = BuildingPartSplitter.WriteMesh($"{MeshFolder}/{Data.MeshPrefix}{Part.name}.asset", Data.MeshPrefix + Part.name,
                Pa, N.ToArray(), T.ToArray(), U.ToArray(), Subs);
            Part.position = Pivot;
            Part.GetComponent<MeshFilter>().sharedMesh = Mesh;
            var Collider = Part.GetComponent<MeshCollider>();
            if (Collider != null) Collider.sharedMesh = Mesh;
        }
    }
}
