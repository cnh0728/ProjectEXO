using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed class DeathDissolveSampler
    {
        private readonly List<Vector3> Vertices = new List<Vector3>(1024);
        private readonly List<int> Indices = new List<int>(4096);
        private readonly List<Vector3> ScratchVertices = new List<Vector3>(1024);
        private readonly List<int> ScratchIndices = new List<int>(4096);
        private Mesh Baked;
        private uint RandomState = 1u;

        public Vector3[] Positions = Array.Empty<Vector3>();
        public Vector3[] Directions = Array.Empty<Vector3>();
        public float[] Keys = Array.Empty<float>();
        public int[] Order = Array.Empty<int>();

        public int Count { get; private set; }
        public float SurfaceArea { get; private set; }
        public int TriangleCount => Indices.Count / 3;
        public bool bHasGeometry => Indices.Count >= 3;
        public float MinY { get; private set; }
        public float MaxY { get; private set; }

        public void Clear()
        {
            Vertices.Clear();
            Indices.Clear();
            Count = 0;
            SurfaceArea = 0f;
            MinY = float.MaxValue;
            MaxY = float.MinValue;
        }

        public bool AddRenderer(Renderer Target)
        {
            if (Target is SkinnedMeshRenderer Skinned)
            {
                if (Skinned.sharedMesh == null) return false;
                if (Baked == null) Baked = new Mesh { name = "DeathDissolveBake", hideFlags = HideFlags.HideAndDontSave };
                Skinned.BakeMesh(Baked, true);
                Transform Root = Skinned.transform;
                return AddMesh(Baked, Matrix4x4.TRS(Root.position, Root.rotation, Vector3.one));
            }

            if (Target is MeshRenderer && Target.TryGetComponent(out MeshFilter Filter) && Filter.sharedMesh != null && Filter.sharedMesh.isReadable)
            {
                return AddMesh(Filter.sharedMesh, Target.transform.localToWorldMatrix);
            }

            return false;
        }

        public bool AddMesh(Mesh Source, Matrix4x4 ToWorld)
        {
            Source.GetVertices(ScratchVertices);
            int Offset = Vertices.Count;
            for (int I = 0; I < ScratchVertices.Count; I++)
            {
                Vector3 World = ToWorld.MultiplyPoint3x4(ScratchVertices[I]);
                Vertices.Add(World);
                if (World.y < MinY) MinY = World.y;
                if (World.y > MaxY) MaxY = World.y;
            }

            bool bAdded = false;
            for (int Sub = 0; Sub < Source.subMeshCount; Sub++)
            {
                if (Source.GetTopology(Sub) != MeshTopology.Triangles) continue;
                Source.GetTriangles(ScratchIndices, Sub);
                for (int I = 0; I < ScratchIndices.Count; I++)
                {
                    Indices.Add(ScratchIndices[I] + Offset);
                }

                bAdded |= ScratchIndices.Count >= 3;
            }

            return bAdded;
        }

        public int Build(float PointsPerSquareMeter, int MaxPoints, Vector3 Origin, float InverseHeight, float NoiseWeight, float NoiseScale, float OutwardBias, uint Seed)
        {
            Count = 0;
            RandomState = Seed == 0u ? 1u : Seed;
            if (Positions.Length < MaxPoints)
            {
                Positions = new Vector3[MaxPoints];
                Directions = new Vector3[MaxPoints];
                Keys = new float[MaxPoints];
                Order = new int[MaxPoints];
            }

            float Area = 0f;
            int IndexCount = Indices.Count - Indices.Count % 3;
            for (int I = 0; I < IndexCount; I += 3)
            {
                Vector3 A = Vertices[Indices[I]];
                Area += 0.5f * Vector3.Cross(Vertices[Indices[I + 1]] - A, Vertices[Indices[I + 2]] - A).magnitude;
            }

            SurfaceArea = Area;
            float Density = DeathDissolveRules.GetPointDensity(Area, PointsPerSquareMeter, MaxPoints);
            if (Density <= 0f) return 0;

            for (int I = 0; I < IndexCount && Count < MaxPoints; I += 3)
            {
                Vector3 A = Vertices[Indices[I]];
                Vector3 B = Vertices[Indices[I + 1]];
                Vector3 C = Vertices[Indices[I + 2]];
                Vector3 Cross = Vector3.Cross(B - A, C - A);
                float Twice = Cross.magnitude;
                if (Twice <= 1e-12f) continue;

                int Points = DeathDissolveRules.GetTrianglePointCount(0.5f * Twice, Density, Next01());
                Vector3 Normal = Cross / Twice;
                for (int K = 0; K < Points && Count < MaxPoints; K++)
                {
                    float Root = Mathf.Sqrt(Next01());
                    float R2 = Next01();
                    Vector3 Point = A * (1f - Root) + B * (Root * (1f - R2)) + C * (Root * R2);
                    Vector3 Local = (Point - Origin) * NoiseScale;
                    float Noise = DeathDissolveRules.SmoothNoise(Local.x, Local.y, Local.z);
                    Positions[Count] = Point;
                    Directions[Count] = GetOutwardDirection(Normal, Point, Origin, OutwardBias);
                    Keys[Count] = DeathDissolveRules.GetKey((Point.y - Origin.y) * InverseHeight, Noise, NoiseWeight);
                    Order[Count] = Count;
                    Count++;
                }
            }

            Array.Sort(Keys, Order, 0, Count);
            return Count;
        }

        private static Vector3 GetOutwardDirection(Vector3 Normal, Vector3 Point, Vector3 Origin, float OutwardBias)
        {
            Vector3 Radial = new Vector3(Point.x - Origin.x, 0f, Point.z - Origin.z);
            float Distance = Radial.magnitude;
            if (Distance <= 1e-4f) return Normal;

            Radial /= Distance;
            Vector3 Mixed = Vector3.LerpUnclamped(Normal, Radial, OutwardBias);
            // 치마 안쪽·팔 안쪽처럼 몸 중심을 보는 면의 입자가 몸을 가로지르지 않게 한다
            float Inward = Vector3.Dot(Mixed, Radial);
            if (Inward < 0f) Mixed -= 2f * Inward * Radial;
            float Length = Mixed.magnitude;
            return Length > 1e-5f ? Mixed / Length : Radial;
        }

        public float Next01()
        {
            RandomState ^= RandomState << 13;
            RandomState ^= RandomState >> 17;
            RandomState ^= RandomState << 5;
            return (RandomState & 0xFFFFFF) / 16777216f;
        }

        public void Dispose()
        {
            if (Baked == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(Baked);
            else UnityEngine.Object.DestroyImmediate(Baked);
            Baked = null;
        }
    }
}
