using System.Collections.Generic;
using System.Text;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;

namespace ProjectEXO.Tests.EditMode
{
    // 측정용 자세 만들기·판정 재현·닿아 보임 표시·거리 계산 (MiniBoss02HitMatch.cs의 나머지)
    public static partial class MiniBoss02HitMatch
    {
        private static FRig BuildRig(GameObject Instance, FMiniBoss02HitSettings Settings)
        {
            FRig Rig = new FRig { Root = Instance.transform, Model = Instance.GetComponent<EnemyAnimatorDriver>().Animator };
            Rig.ModelLocalPosition = Rig.Model.transform.localPosition;
            Rig.ModelLocalRotation = Rig.Model.transform.localRotation;
            SerializedObject Trace = new SerializedObject(Instance.GetComponentInChildren<WeaponTrace>(true));
            Rig.BladeBase = Trace.FindProperty("BladeBase").objectReferenceValue as Transform;
            Rig.BladeTip = Trace.FindProperty("BladeTip").objectReferenceValue as Transform;
            Rig.OffBase = Trace.FindProperty("OffHandBladeBase").objectReferenceValue as Transform;
            Rig.OffTip = Trace.FindProperty("OffHandBladeTip").objectReferenceValue as Transform;
            Rig.BladeRadius = float.IsNaN(Settings.BladeRadius) ? Trace.FindProperty("BladeRadius").floatValue : Settings.BladeRadius;
            Rig.Assist = float.IsNaN(Settings.ForwardAssistLength) ? Trace.FindProperty("ForwardAssistLength").floatValue : Settings.ForwardAssistLength;
            Rig.WeaponSweep = float.IsNaN(Settings.WeaponSweepStep) ? Trace.FindProperty("MaxSweepStep").floatValue : Settings.WeaponSweepStep;

            SerializedProperty Chains = new SerializedObject(Instance.GetComponent<EnemyAttackPlayback>()).FindProperty("StrikeChains");
            Rig.Chains = new EnemyStrikeChain[Chains.arraySize];
            Rig.ChainSweep = new float[Chains.arraySize];
            Rig.ChainSweepFrom = new int[Chains.arraySize];
            for (int I = 0; I < Chains.arraySize; I++)
            {
                Rig.Chains[I] = (EnemyStrikeChain)Chains.GetArrayElementAtIndex(I).objectReferenceValue;
                SerializedObject Chain = new SerializedObject(Rig.Chains[I]);
                SerializedProperty From = Chain.FindProperty("SweepFromSegment");
                bool bRope = Rig.Chains[I].BoneCount > 1;
                float Override = bRope ? Settings.RopeSweepStep : Settings.FootSweepStep;
                Rig.ChainSweep[I] = float.IsNaN(Override) ? Rig.Chains[I].SweepStep : Override;
                Rig.ChainSweepFrom[I] = bRope && Settings.RopeSweepFromSegment >= 0 ? Settings.RopeSweepFromSegment : (From != null ? From.intValue : 0);
            }

            BoneChainMotion Rope = Instance.GetComponentInChildren<BoneChainMotion>(true);
            Rig.Follow = Instance.GetComponentInChildren<BoneChainBodyFollow>(true);
            SerializedProperty RopeBones = new SerializedObject(Rope).FindProperty("Bones");
            Rig.RopeBones = new Transform[RopeBones.arraySize];
            for (int I = 0; I < Rig.RopeBones.Length; I++) Rig.RopeBones[I] = RopeBones.GetArrayElementAtIndex(I).objectReferenceValue as Transform;
            Rig.RopeRenderers = Rope.GetComponentsInChildren<SkinnedMeshRenderer>(true);

            foreach (SkinnedMeshRenderer Renderer in Rig.Model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                for (int M = 0; M < Renderer.sharedMaterials.Length; M++)
                {
                    // 채·소고·손은 Parts 머티리얼 부분메시다 (A1_FormalModel_Rig.md)
                    if (Renderer.sharedMaterials[M] != null && Renderer.sharedMaterials[M].name.Contains("Parts"))
                    {
                        Rig.Body = Renderer;
                        Rig.PartsVertices = UniqueVertices(Renderer.sharedMesh.GetTriangles(M));
                    }
                }
            }

            Rig.FootVertices = new int[Rig.Chains.Length][];
            BoneWeight[] Weights = Rig.Body.sharedMesh.boneWeights;
            Transform[] BodyBones = Rig.Body.bones;
            for (int I = 0; I < Rig.Chains.Length; I++)
            {
                if (Rig.Chains[I].BoneCount != 1) continue;
                Transform Foot = Rig.Chains[I].GetBone(0).parent;
                List<int> Feet = new List<int>();
                for (int V = 0; V < Weights.Length; V++)
                {
                    Transform Dominant = BodyBones[Weights[V].boneIndex0];
                    if (Dominant != null && Dominant.IsChildOf(Foot)) Feet.Add(V);
                }

                Rig.FootVertices[I] = Feet.ToArray();
            }

            Rig.Baked = new Mesh();
            Rig.PartsLongEdges = FindLongEdges(Rig);
            return Rig;
        }

        private static int[] FindLongEdges(FRig Rig)
        {
            Bake(Rig, Rig.Body, out Matrix4x4 ToWorld);
            int[] Triangles = null;
            for (int M = 0; M < Rig.Body.sharedMaterials.Length; M++)
            {
                if (Rig.Body.sharedMaterials[M] != null && Rig.Body.sharedMaterials[M].name.Contains("Parts")) Triangles = Rig.Body.sharedMesh.GetTriangles(M);
            }

            HashSet<long> Seen = new HashSet<long>();
            List<int> Edges = new List<int>();
            for (int I = 0; Triangles != null && I < Triangles.Length; I += 3)
            {
                for (int E = 0; E < 3; E++)
                {
                    int A = Triangles[I + E], B = Triangles[I + (E + 1) % 3];
                    long Pair = A < B ? ((long)A << 32) | (uint)B : ((long)B << 32) | (uint)A;
                    if (!Seen.Add(Pair)) continue;
                    if ((Rig.BakedVertices[A] - Rig.BakedVertices[B]).magnitude > EdgeSampleStep) { Edges.Add(A); Edges.Add(B); }
                }
            }

            return Edges.ToArray();
        }

        private static int[] UniqueVertices(int[] Triangles)
        {
            HashSet<int> Set = new HashSet<int>(Triangles);
            int[] Result = new int[Set.Count];
            Set.CopyTo(Result);
            return Result;
        }

        private static List<Vector2> BuildCells(float BossRadius)
        {
            List<Vector2> Cells = new List<Vector2>();
            for (float X = -GridHalf; X <= GridHalf + 0.001f; X += GridStep)
            {
                for (float Z = -GridHalf; Z <= GridHalf + 0.001f; Z += GridStep)
                {
                    // 보스 몸(CharacterController) 안에는 설 수 없다
                    if (X * X + Z * Z >= (BossRadius + PlayerRadius) * (BossRadius + PlayerRadius)) Cells.Add(new Vector2(X, Z));
                }
            }

            return Cells;
        }

        // SampleAnimation은 루트 이동을 몸에 그대로 남긴다(P06은 몸이 8m 나간다) — 게임처럼 루트 모션을 버리려고 Animator로 평가한다
        private static void Sample(FRig Rig, AnimationClip Clip, float ClipTime)
        {
            if (Rig.Clip != Clip)
            {
                if (Rig.Graph.IsValid()) Rig.Graph.Destroy();
                Rig.Graph = UnityEngine.Playables.PlayableGraph.Create("MiniBoss02HitMatch");
                Rig.Graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
                Rig.Playable = UnityEngine.Animations.AnimationClipPlayable.Create(Rig.Graph, Clip);
                UnityEngine.Animations.AnimationPlayableOutput.Create(Rig.Graph, "Out", Rig.Model).SetSourcePlayable(Rig.Playable);
                Rig.Clip = Clip;
            }

            Rig.Model.applyRootMotion = false;
            Rig.Playable.SetTime(Mathf.Min(ClipTime, Clip.length));
            Rig.Graph.Evaluate();
            Rig.Model.transform.localPosition = Rig.ModelLocalPosition;
            Rig.Model.transform.localRotation = Rig.ModelLocalRotation;
        }

        private static void Release(FRig Rig)
        {
            if (Rig != null && Rig.Graph.IsValid()) Rig.Graph.Destroy();
        }

        private static void Pose(FRig Rig, FEnemyAttackDefinition Attack, float AttackTime, float Speed)
        {
            Sample(Rig, Attack.Clip, AttackTime * Speed);
            BoneChainMotionData Motion = Attack.ChainMotion;
            if (Motion == null) return;
            if (Rig.Follow != null)
            {
                // 끈이 머리 본의 자식이라 게임과 같은 순서(몸 → 끈)로 잡는다
                Motion.Evaluate(AttackTime, 0, out float RootX, out float RootY, out float RootZ);
                Rig.Follow.ApplyPose(ProjectEXO.Combat.Core.ChainBodyFollowRules.Compute(RootX, RootY, RootZ, Motion.BodyFollow), Rig.Root);
            }

            Quaternion Basis = Rig.Root.rotation;
            Vector3 Up = Rig.Root.up;
            float SagFloor = Motion.SagFloor(ProjectEXO.Gameplay.BoneChainMotion.HeightAbove(Rig.RopeBones[0], Rig.Root), ProjectEXO.Gameplay.BoneChainMotion.MeasureLength(Rig.RopeBones));
            for (int I = 0; I < Rig.RopeBones.Length; I++)
            {
                Motion.Evaluate(AttackTime, Mathf.Min(I, Rig.RopeBones.Length - 2), out float X, out float Y, out float Z, SagFloor, Rig.RopeBones.Length - 2);
                Vector3 Direction = Basis * new Vector3(X, Y, Z);
                Rig.RopeBones[I].rotation = Quaternion.LookRotation(Direction, Mathf.Abs(Vector3.Dot(Direction, Up)) > 0.99f ? Rig.Root.forward : Up);
            }
        }

        private static void SimulateJudgment(FRig Rig, FEnemyAttackDefinition Attack, float Start, float End, float Speed, float FrameRate, List<Vector2> Cells, bool[] Hit, ref long Queries, ref int Ticks, ref int MaxQueries)
        {
            List<FSegment> Shapes = new List<FSegment>();
            Vector3[][] Previous = null;
            for (float T = Start; T <= End + 0.0001f; T += 1f / FrameRate)
            {
                Pose(Rig, Attack, T, Speed);
                Shapes.Clear();
                Vector3[][] Now = CollectJudgmentPoints(Rig, Attack);
                for (int G = 0; G < Now.Length; G++)
                {
                    float Sweep = GroupSweep(Rig, Attack, G, out float Radius, out int SweepFrom);
                    Vector3[] Points = Now[G];
                    if (Points.Length == 1)
                    {
                        AddSwept(Shapes, Previous != null ? Previous[G][0] : Points[0], Previous != null ? Previous[G][0] : Points[0], Points[0], Points[0], Radius, Previous != null ? Sweep : 0f);
                        continue;
                    }

                    for (int S = 0; S + 1 < Points.Length; S++)
                    {
                        float SegmentRadius = Attack.bUsesChain ? Rig.Chains[Attack.ChainParts[G].Chain].GetSegmentRadius(S) : Radius;
                        bool bSweep = Previous != null && S >= SweepFrom;
                        AddSwept(Shapes, Previous != null ? Previous[G][S] : Points[S], Previous != null ? Previous[G][S + 1] : Points[S + 1], Points[S], Points[S + 1], SegmentRadius, bSweep ? Sweep : 0f);
                    }
                }

                if (!Attack.bUsesChain && Rig.Assist > 0f)
                {
                    Shapes.Add(new FSegment { A = Now[0][0], B = Now[0][0] + Rig.Root.forward * Rig.Assist, Radius = Rig.BladeRadius });
                }

                Previous = Now;
                Ticks++;
                Queries += Shapes.Count;
                MaxQueries = Mathf.Max(MaxQueries, Shapes.Count);
                for (int C = 0; C < Cells.Count; C++)
                {
                    if (Hit[C]) continue;
                    Vector3 P0 = new Vector3(Cells[C].x, PlayerBottom, Cells[C].y);
                    Vector3 P1 = new Vector3(Cells[C].x, PlayerTop, Cells[C].y);
                    foreach (FSegment Shape in Shapes)
                    {
                        if (SegmentDistance(Shape.A, Shape.B, P0, P1) <= Shape.Radius + PlayerRadius) { Hit[C] = true; break; }
                    }
                }
            }
        }

        private static float GroupSweep(FRig Rig, FEnemyAttackDefinition Attack, int Group, out float Radius, out int SweepFrom)
        {
            if (Attack.bUsesChain)
            {
                int Index = Attack.ChainParts[Group].Chain;
                Radius = Rig.Chains[Index].GetSegmentRadius(0);
                SweepFrom = Rig.ChainSweepFrom[Index];
                return Rig.ChainSweep[Index];
            }

            Radius = Rig.BladeRadius;
            SweepFrom = 0;
            return Rig.WeaponSweep;
        }

        // WeaponTrace.GetSweepSteps와 같은 나눔 (두 끝 중 더 움직인 쪽 / 간격, 최대 16)
        private static void AddSwept(List<FSegment> Shapes, Vector3 FromA, Vector3 FromB, Vector3 A, Vector3 B, float Radius, float Step)
        {
            int Steps = WeaponTrace.GetSweepSteps(Step > 0f, Step, FromA, FromB, A, B);
            for (int I = 1; I <= Steps; I++)
            {
                float Alpha = (float)I / Steps;
                Shapes.Add(new FSegment { A = Vector3.Lerp(FromA, A, Alpha), B = Vector3.Lerp(FromB, B, Alpha), Radius = Radius });
            }
        }

        private static Vector3[][] CollectJudgmentPoints(FRig Rig, FEnemyAttackDefinition Attack)
        {
            if (!Attack.bUsesChain)
            {
                return new[] { new[] { Rig.BladeBase.position, Rig.BladeTip.position }, new[] { Rig.OffBase.position, Rig.OffTip.position } };
            }

            Vector3[][] Groups = new Vector3[Attack.ChainParts.Length][];
            for (int P = 0; P < Groups.Length; P++)
            {
                EnemyStrikeChain Chain = Rig.Chains[Attack.ChainParts[P].Chain];
                Groups[P] = new Vector3[Chain.BoneCount];
                for (int B = 0; B < Chain.BoneCount; B++) Groups[P][B] = Chain.GetBone(B).position;
            }

            return Groups;
        }

        private static void SimulateVisual(FRig Rig, FEnemyAttackDefinition Attack, float Start, float End, float Speed, List<Vector2> Cells, bool[] Looks, float SpeedGate)
        {
            Vector3[][] Previous = null;
            Dictionary<long, int> CellIndex = new Dictionary<long, int>();
            for (int C = 0; C < Cells.Count; C++) CellIndex[Key(Cells[C].x, Cells[C].y)] = C;
            for (float T = Start; T <= End + 0.0001f; T += 1f / VisualRate)
            {
                Pose(Rig, Attack, T, Speed);
                Vector3[][] Now = CollectJudgmentPoints(Rig, Attack);
                bool bSlow = SpeedGate > 0f && (Previous == null || FastestPoint(Previous, Now) * VisualRate < SpeedGate);
                Previous = Now;
                if (bSlow) continue;
                if (!Attack.bUsesChain)
                {
                    MarkVertices(Rig, Rig.Body, Rig.PartsVertices, CellIndex, Looks);
                    continue;
                }

                foreach (FEnemyChainPart Part in Attack.ChainParts)
                {
                    if (Rig.Chains[Part.Chain].BoneCount == 1)
                    {
                        MarkVertices(Rig, Rig.Body, Rig.FootVertices[Part.Chain], CellIndex, Looks);
                    }
                    else
                    {
                        foreach (SkinnedMeshRenderer Ribbon in Rig.RopeRenderers) MarkRibbon(Rig, Ribbon, Cells, Looks);
                    }
                }
            }
        }

        private static float FastestPoint(Vector3[][] Previous, Vector3[][] Now)
        {
            float Max = 0f;
            for (int G = 0; G < Now.Length; G++)
                for (int P = 0; P < Now[G].Length; P++) Max = Mathf.Max(Max, (Now[G][P] - Previous[G][P]).magnitude);
            return Max;
        }

        private static long Key(float X, float Z) => ((long)Mathf.RoundToInt(X / GridStep) << 32) ^ (uint)Mathf.RoundToInt(Z / GridStep);

        private static void Bake(FRig Rig, SkinnedMeshRenderer Renderer, out Matrix4x4 ToWorld)
        {
            // 배율 1.875 모델에서 useScale=true는 배율을 두 번 줄인다 — 채 끝 소켓 위치와 맞는 쪽은 false + 배율 없는 변환
            Renderer.BakeMesh(Rig.Baked, false);
            Rig.Baked.GetVertices(Rig.BakedVertices);
            ToWorld = Matrix4x4.TRS(Renderer.transform.position, Renderer.transform.rotation, Vector3.one);
        }

        private static void MarkVertices(FRig Rig, SkinnedMeshRenderer Renderer, int[] Vertices, Dictionary<long, int> CellIndex, bool[] Looks)
        {
            Bake(Rig, Renderer, out Matrix4x4 ToWorld);
            foreach (int V in Vertices)
            {
                MarkPoint(ToWorld.MultiplyPoint3x4(Rig.BakedVertices[V]), CellIndex, Looks);
            }

            // 채 막대처럼 꼭짓점이 양 끝에만 있는 긴 변은 가운데가 비므로 변을 따라 점을 더 찍는다
            if (Vertices != Rig.PartsVertices) return;
            for (int E = 0; E + 1 < Rig.PartsLongEdges.Length; E += 2)
            {
                Vector3 A = ToWorld.MultiplyPoint3x4(Rig.BakedVertices[Rig.PartsLongEdges[E]]);
                Vector3 B = ToWorld.MultiplyPoint3x4(Rig.BakedVertices[Rig.PartsLongEdges[E + 1]]);
                int Steps = Mathf.CeilToInt((B - A).magnitude / EdgeSampleStep);
                for (int I = 1; I < Steps; I++) MarkPoint(Vector3.Lerp(A, B, (float)I / Steps), CellIndex, Looks);
            }
        }

        private static void MarkPoint(Vector3 P, Dictionary<long, int> CellIndex, bool[] Looks)
        {
            {
                if (P.y < -PlayerRadius + PlayerBottom || P.y > PlayerTop + PlayerRadius) return;
                int X0 = Mathf.CeilToInt((P.x - PlayerRadius) / GridStep), X1 = Mathf.FloorToInt((P.x + PlayerRadius) / GridStep);
                int Z0 = Mathf.CeilToInt((P.z - PlayerRadius) / GridStep), Z1 = Mathf.FloorToInt((P.z + PlayerRadius) / GridStep);
                for (int X = X0; X <= X1; X++)
                {
                    for (int Z = Z0; Z <= Z1; Z++)
                    {
                        if (!CellIndex.TryGetValue(Key(X * GridStep, Z * GridStep), out int C) || Looks[C]) continue;
                        Vector3 P0 = new Vector3(X * GridStep, PlayerBottom, Z * GridStep);
                        if (PointSegmentDistance(P, P0, P0 + Vector3.up * (PlayerTop - PlayerBottom)) <= PlayerRadius) Looks[C] = true;
                    }
                }
            }
        }

        // 띠는 얇아 꼭짓점 사이가 멀다 — 삼각형 변을 선분으로 본다
        private static void MarkRibbon(FRig Rig, SkinnedMeshRenderer Ribbon, List<Vector2> Cells, bool[] Looks)
        {
            Bake(Rig, Ribbon, out Matrix4x4 ToWorld);
            int[] Triangles = Ribbon.sharedMesh.triangles;
            for (int C = 0; C < Cells.Count; C++)
            {
                if (Looks[C]) continue;
                Vector3 P0 = new Vector3(Cells[C].x, PlayerBottom, Cells[C].y);
                Vector3 P1 = new Vector3(Cells[C].x, PlayerTop, Cells[C].y);
                for (int I = 0; I < Triangles.Length && !Looks[C]; I += 3)
                {
                    for (int E = 0; E < 3; E++)
                    {
                        Vector3 A = ToWorld.MultiplyPoint3x4(Rig.BakedVertices[Triangles[I + E]]);
                        Vector3 B = ToWorld.MultiplyPoint3x4(Rig.BakedVertices[Triangles[I + (E + 1) % 3]]);
                        if (SegmentDistance(A, B, P0, P1) <= PlayerRadius) { Looks[C] = true; break; }
                    }
                }
            }
        }

        private static List<float> FindSwings(FRig Rig, AnimationClip Clip, out float MaxSpeed)
        {
            Transform[] Tips = { Rig.BladeTip, Rig.OffTip, Rig.OffBase };
            int Frames = Mathf.CeilToInt(Clip.length * SwingRate);
            float[] Speed = new float[Frames];
            Vector3[] Previous = new Vector3[Tips.Length];
            for (int F = 0; F < Frames; F++)
            {
                Sample(Rig, Clip, F / SwingRate);
                for (int K = 0; K < Tips.Length; K++)
                {
                    Vector3 Local = Rig.Root.InverseTransformPoint(Tips[K].position);
                    if (F > 0) Speed[F] = Mathf.Max(Speed[F], (Local - Previous[K]).magnitude * SwingRate);
                    Previous[K] = Local;
                }
            }

            // BossRulesTests.MiniBoss01Data_MultiHitAttacks_HitWindowsMatchClipSwings와 같은 꼭짓점 찾기
            float Max = 0f;
            MaxSpeed = 0f;
            for (int F = 1; F < Frames - 1; F++) { Max = Mathf.Max(Max, Speed[F - 1] + Speed[F] + Speed[F + 1]); MaxSpeed = Mathf.Max(MaxSpeed, Speed[F]); }
            List<float> Swings = new List<float>();
            for (int F = 2; F < Frames - 2; F++)
            {
                float Here = Speed[F - 1] + Speed[F] + Speed[F + 1];
                if (Here >= Max * 0.45f && Here >= Speed[F - 2] + Speed[F - 1] + Speed[F] && Here >= Speed[F] + Speed[F + 1] + Speed[F + 2])
                {
                    float Time = F / SwingRate;
                    if (Swings.Count == 0 || Time - Swings[Swings.Count - 1] > 0.1f) Swings.Add(Time);
                }
            }

            return Swings;
        }

        private static float PointSegmentDistance(Vector3 P, Vector3 A, Vector3 B)
        {
            Vector3 AB = B - A;
            float T = Mathf.Clamp01(Vector3.Dot(P - A, AB) / Mathf.Max(AB.sqrMagnitude, 1e-8f));
            return (A + AB * T - P).magnitude;
        }

        private static float SegmentDistance(Vector3 P1, Vector3 Q1, Vector3 P2, Vector3 Q2)
        {
            Vector3 D1 = Q1 - P1, D2 = Q2 - P2, R = P1 - P2;
            float A = Vector3.Dot(D1, D1), E = Vector3.Dot(D2, D2), F = Vector3.Dot(D2, R);
            float S, T;
            if (A <= 1e-8f && E <= 1e-8f) return R.magnitude;
            if (A <= 1e-8f) { S = 0f; T = Mathf.Clamp01(F / E); }
            else
            {
                float C = Vector3.Dot(D1, R);
                if (E <= 1e-8f) { T = 0f; S = Mathf.Clamp01(-C / A); }
                else
                {
                    float B = Vector3.Dot(D1, D2), Denom = A * E - B * B;
                    S = Denom > 1e-8f ? Mathf.Clamp01((B * F - C * E) / Denom) : 0f;
                    T = (B * S + F) / E;
                    if (T < 0f) { T = 0f; S = Mathf.Clamp01(-C / A); }
                    else if (T > 1f) { T = 1f; S = Mathf.Clamp01((B - C) / A); }
                }
            }

            return (P1 + D1 * S - (P2 + D2 * T)).magnitude;
        }
    }
}
