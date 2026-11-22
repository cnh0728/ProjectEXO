using System;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    [Serializable]
    public sealed class FSpringChainBones
    {
        public Transform[] Bones = Array.Empty<Transform>();
        [Min(0)] public int NoCollisionRootCount;
        [Tooltip("이 체인 뿌리가 한 가닥 전체에서 어디쯤인지 (0 = 가닥 뿌리, 1 = 끝). 끝 강성 배율(TipStiffnessScale)을 가닥 위치로 계산한다.")]
        [Range(0f, 1f)] public float StrandStart;
        [Tooltip("이 체인 끝이 한 가닥 전체에서 어디쯤인지. 뒤에 자식 체인이 이어지면(땋은 머리 → 댕기) 자식의 StrandStart와 같게 둔다.")]
        [Range(0f, 1f)] public float StrandEnd = 1f;
    }

    public sealed class SpringChain : MonoBehaviour
    {
        [SerializeField] private SpringChainData Data;
        [SerializeField] private Animator TargetAnimator;
        [SerializeField] private FSpringChainBones[] Chains = Array.Empty<FSpringChainBones>();
        [SerializeField, Range(0f, 1f)] private float Weight = 1f;

        public float SpringWeight
        {
            get => Weight;
            set => Weight = Mathf.Clamp01(value);
        }

        private sealed class FChainState
        {
            public Transform[] Bones;
            public Quaternion[] RestLocal;
            public Vector3[] TipLocal;
            public Vector3[] Pos, Prev, Target;
            public float[] Lengths;
            public int Count;
            public Vector3[] WidthLocal;
            public Vector3[] WidthWorld;
            public Quaternion[] FrameLocalInv;
            public int CollisionStart = 1;
            public float StrandStart;
            public float StrandEnd = 1f;
            public bool bStripWidth;
            public float[] BoneWidthY;
            public Vector3[][] MeshOffsets;
            public float[] BoneDrop;
        }

        private FChainState[] States;
        private Transform[] CapsuleStartBones, CapsuleEndBones;
        private Vector3[] CapsuleStart, CapsuleEnd;
        private float[] CapsuleRadiusStart, CapsuleRadiusEnd;
        private int CapsuleCount;
        private Transform HipsBone, HeadBone;
        [NonSerialized] private bool bIsReady;
        [NonSerialized] private bool bUseRingLink;
        [NonSerialized] private float FlutterTime;
        [NonSerialized] private Vector3 LastAnchor;
        [NonSerialized] private bool bHasAnchor;

        private void Awake()
        {
            bIsReady = Build();
        }

        private void OnEnable()
        {
            if (States == null) bIsReady = Build();
            ResetSimulation();
        }

        public void ResetSimulation()
        {
            if (!bIsReady) return;
            for (int C = 0; C < States.Length; C++)
            {
                FChainState State = States[C];
                CollectTargets(State);
                for (int I = 0; I < State.Count; I++) { State.Pos[I] = State.Target[I]; State.Prev[I] = State.Target[I]; }
                ResetWidths(State);
            }

            bHasAnchor = false;
        }

        private void FollowRoot(float RootFollow)
        {
            Vector3 Anchor = States[0].Bones[0].position;
            if (bHasAnchor && RootFollow > 0f)
            {
                Vector3 Delta = (Anchor - LastAnchor) * RootFollow;
                for (int C = 0; C < States.Length; C++) SpringChainSolver.ShiftParticles(States[C].Pos, States[C].Prev, States[C].Count, Delta);
            }

            LastAnchor = Anchor;
            bHasAnchor = true;
        }

        private static void ResetWidths(FChainState State)
        {
            for (int I = 0; I < State.Bones.Length; I++) State.WidthWorld[I + 1] = (State.Bones[I].rotation * State.WidthLocal[I]).normalized;
            State.WidthWorld[0] = State.WidthWorld[1];
        }

        private static void UpdateLocalFrames(FChainState State)
        {
            for (int B = 0; B < State.Bones.Length; B++)
            {
                Vector3 Forward = State.TipLocal[B];
                if (Forward.sqrMagnitude < 1e-12f) { State.FrameLocalInv[B] = Quaternion.identity; continue; }
                Vector3 Axis = Forward.normalized;
                Vector3 Up = State.WidthLocal[B] - Axis * Vector3.Dot(State.WidthLocal[B], Axis);
                if (Up.sqrMagnitude < 1e-8f) Up = Vector3.Cross(Axis, Mathf.Abs(Axis.y) < 0.9f ? Vector3.up : Vector3.right);
                State.FrameLocalInv[B] = Quaternion.Inverse(Quaternion.LookRotation(Axis, Up));
            }
        }

        private static FSpringClothParams MakeCloth(FSpringChainConfig Config, FChainState State)
        {
            return new FSpringClothParams(Config.BendStiffness, Config.TipDampingScale, Config.DampingReferenceSeconds,
                Config.NormalDamping, Config.NormalDamping > 0f ? State.WidthWorld : null, State.CollisionStart,
                Config.TipStiffnessScale, State.StrandStart, State.StrandEnd);
        }

        private void LateUpdate()
        {
            if (!bIsReady) return;
            Tick(Time.deltaTime);
        }

        public void Tick(float DeltaSeconds)
        {
            FSpringChainConfig Config = Data.Config;
            UpdateCapsules();
            int Substeps = Mathf.Max(1, Config.Substeps);
            float StepSeconds = Mathf.Min(DeltaSeconds, Config.MaxFrameSeconds) / Substeps;
            float FloorY = TargetAnimator.transform.position.y + Config.FloorHeight;
            float FlutterStart = FlutterTime;
            FlutterTime += StepSeconds * Substeps;
            if (FlutterTime > 3600f) FlutterTime -= 3600f;
            FollowRoot(Config.RootFollow);
            if (bUseRingLink)
            {
                TickRing(Config, Substeps, StepSeconds, FloorY, FlutterStart);
                return;
            }
            for (int C = 0; C < States.Length; C++)
            {
                FChainState State = States[C];
                CollectTargets(State);
                for (int S = 0; S < Substeps; S++)
                {
                    SpringChainSolver.ApplyFlutter(State.Pos, State.Count, Config.FlutterAccel, Config.FlutterFrequency, Config.FlutterWaves,
                        FlutterStart + StepSeconds * S + C * 0.37f, StepSeconds);
                    SpringChainSolver.Step(State.Pos, State.Prev, State.Target, State.Lengths, State.Count,
                        Config.Stiffness, Config.Damping, Config.Gravity, StepSeconds, Mathf.Max(1, Config.ConstraintIterations),
                        CapsuleStart, CapsuleEnd, CapsuleRadiusStart, CapsuleRadiusEnd, CapsuleCount, Config.bCollideSegments,
                        Config.MaxParticleSpeed, MakeCloth(Config, State));
                    if (Config.bHasFloor) ClampFloor(State, Config, FloorY);
                }
                Apply(State, Config, Weight);
            }
        }

        private void TickRing(FSpringChainConfig Config, int Substeps, float StepSeconds, float FloorY, float FlutterStart)
        {
            int ChainCount = States.Length;
            for (int C = 0; C < ChainCount; C++) CollectTargets(States[C]);
            int Iterations = Mathf.Max(1, Config.ConstraintIterations);
            int LinkCount = Config.bRingLinkOpen ? ChainCount - 1 : ChainCount;
            bool bStripWidth = Config.bTransportTwist || Config.NormalDamping > 0f;
            for (int S = 0; S < Substeps; S++)
            {
                if (bStripWidth) UpdateStripWidths(Config.bRingLinkOpen);
                for (int C = 0; C < ChainCount; C++)
                {
                    FChainState State = States[C];
                    SpringChainSolver.ApplyFlutter(State.Pos, State.Count, Config.FlutterAccel, Config.FlutterFrequency, Config.FlutterWaves,
                        FlutterStart + StepSeconds * S + C * 0.37f, StepSeconds);
                    SpringChainSolver.Step(State.Pos, State.Prev, State.Target, State.Lengths, State.Count,
                        Config.Stiffness, Config.Damping, Config.Gravity, StepSeconds, Iterations,
                        CapsuleStart, CapsuleEnd, CapsuleRadiusStart, CapsuleRadiusEnd, CapsuleCount, Config.bCollideSegments,
                        Config.MaxParticleSpeed, MakeCloth(Config, State));
                }
                for (int C = 0; C < LinkCount; C++)
                {
                    FChainState A = States[C], B = States[(C + 1) % ChainCount];
                    for (int I = 1; I < A.Count; I++)
                        SpringChainSolver.KeepDistance(ref A.Pos[I], ref B.Pos[I], (B.Target[I] - A.Target[I]).magnitude, Config.RingLinkStiffness);
                }
                for (int C = 0; C < ChainCount; C++)
                {
                    SpringChainSolver.ResolveCapsules(States[C].Pos, States[C].Count, CapsuleStart, CapsuleEnd, CapsuleRadiusStart, CapsuleRadiusEnd, CapsuleCount, States[C].CollisionStart);
                    if (Config.bCollideSegments)
                        SpringChainSolver.ResolveSegmentCapsules(States[C].Pos, States[C].Prev, States[C].Count, CapsuleStart, CapsuleEnd, CapsuleRadiusStart, CapsuleRadiusEnd, CapsuleCount, States[C].CollisionStart);
                    if (Config.bHasFloor) ClampFloor(States[C], Config, FloorY);
                }
            }
            if (bStripWidth) UpdateStripWidths(Config.bRingLinkOpen);
            for (int C = 0; C < ChainCount; C++) Apply(States[C], Config, Weight);
        }

        private void UpdateStripWidths(bool bOpen)
        {
            int ChainCount = States.Length;
            for (int C = 0; C < ChainCount; C++)
            {
                int Before = C - 1, Next = C + 1;
                if (bOpen) { Before = Mathf.Max(0, Before); Next = Mathf.Min(ChainCount - 1, Next); }
                else { Before = (Before + ChainCount) % ChainCount; Next %= ChainCount; }
                FChainState State = States[C];
                State.bStripWidth = Before != Next;
                if (!State.bStripWidth) continue;
                SpringChainSolver.StripWidths(States[Before].Pos, States[Next].Pos, State.WidthWorld, State.Count);
            }
        }

        private static void ClampFloor(FChainState State, FSpringChainConfig Config, float FloorY)
        {
            if (Config.FloorClearance <= 0f)
            {
                SpringChainSolver.ClampAboveFloor(State.Pos, State.Count, FloorY);
                return;
            }
            ClampFloorPass(State, Config, FloorY);
            if (State.MeshOffsets != null) ClampFloorPass(State, Config, FloorY);
        }

        private static void ClampFloorPass(FChainState State, FSpringChainConfig Config, float FloorY)
        {
            int BoneCount = State.Bones.Length;
            Quaternion ParentApplied = Quaternion.identity;
            Vector3 TransportedWidth = Vector3.zero;
            for (int B = 0; B < BoneCount; B++)
            {
                bool bChildOfPrevious = B > 0 && State.Bones[B].parent == State.Bones[B - 1];
                Quaternion Animated = bChildOfPrevious ? ParentApplied * State.RestLocal[B] : State.Bones[B].rotation;
                Vector3 Wanted = State.Pos[B + 1] - State.Pos[B];
                Quaternion Applied = SolveBoneRotation(State, B, Animated, Animated * State.TipLocal[B], Wanted,
                    Config.bTransportTwist, ref TransportedWidth);
                State.BoneWidthY[B] = Mathf.Abs((Applied * State.WidthLocal[B]).normalized.y);
                Vector3[] Offsets = State.MeshOffsets != null ? State.MeshOffsets[B] : null;
                if (Offsets != null && Offsets.Length > 0)
                {
                    float Lowest = 0f;
                    for (int K = 0; K < Offsets.Length; K++) Lowest = Mathf.Min(Lowest, (Applied * Offsets[K]).y);
                    State.BoneDrop[B] = -Lowest;
                }
                else State.BoneDrop[B] = -1f;
                ParentApplied = Applied;
            }
            for (int I = 1; I < State.Count; I++)
            {
                float MinY;
                if (I < BoneCount && State.BoneDrop[I] >= 0f) MinY = FloorY + State.BoneDrop[I];
                else
                {
                    float Vertical = State.BoneWidthY[I - 1];
                    if (I < BoneCount) Vertical = Mathf.Max(Vertical, State.BoneWidthY[I]);
                    MinY = FloorY + Config.FloorClearance * Vertical;
                }
                float Lift = MinY - State.Pos[I].y;
                if (Lift <= 0f) continue;
                State.Pos[I].y += Lift;
                State.Prev[I].y += Lift;
            }
        }

        private bool Build()
        {
            if (Data == null || TargetAnimator == null)
            {
                Debug.LogError($"[SpringChain] {name}: Data 또는 TargetAnimator가 비어 있어 흔들림을 끕니다.", this);
                return false;
            }
            HipsBone = TargetAnimator.GetBoneTransform(HumanBodyBones.Hips);
            HeadBone = TargetAnimator.GetBoneTransform(HumanBodyBones.Head);
            if (HipsBone == null || HeadBone == null)
            {
                Debug.LogError($"[SpringChain] {name}: Humanoid Hips·Head를 찾지 못해 흔들림을 끕니다.", this);
                return false;
            }
            States = new FChainState[Chains.Length];
            for (int C = 0; C < Chains.Length; C++)
            {
                Transform[] Bones = Chains[C].Bones;
                bool bHasMissingBone = Bones == null || Bones.Length == 0;
                for (int B = 0; !bHasMissingBone && B < Bones.Length; B++) bHasMissingBone = Bones[B] == null;
                if (bHasMissingBone)
                {
                    Debug.LogError($"[SpringChain] {name}: 체인 {C}에 빈 본이 있어 흔들림을 끕니다.", this);
                    return false;
                }
                States[C] = BuildState(Bones, TargetAnimator.transform.TransformDirection(Data.Config.FloorWidthAxis));
                if (Data.Config.bHasFloor && Data.Config.FloorClearance > 0f)
                    SetWidthFromBindPose(States[C], TargetAnimator.transform.TransformDirection(Data.Config.FloorWidthAxis));
                UpdateLocalFrames(States[C]);
                ResetWidths(States[C]);
                States[C].CollisionStart = 1 + Mathf.Max(0, Chains[C].NoCollisionRootCount);
                States[C].StrandStart = Mathf.Clamp01(Chains[C].StrandStart);
                States[C].StrandEnd = Mathf.Clamp01(Chains[C].StrandEnd);
            }
            bUseRingLink = Data.Config.RingLinkStiffness > 0f && States.Length > 1;
            if (bUseRingLink)
            {
                for (int C = 1; C < States.Length; C++)
                {
                    if (States[C].Count != States[0].Count)
                    {
                        Debug.LogError($"[SpringChain] {name}: RingLinkStiffness를 쓰려면 모든 체인의 본 수가 같아야 합니다 (체인 0: {States[0].Count - 1}, 체인 {C}: {States[C].Count - 1}). 흔들림을 끕니다.", this);
                        return false;
                    }
                }
            }
            FSpringCollisionCapsule[] Capsules = Data.Config.Capsules ?? Array.Empty<FSpringCollisionCapsule>();
            CapsuleCount = Capsules.Length;
            CapsuleStartBones = new Transform[CapsuleCount]; CapsuleEndBones = new Transform[CapsuleCount];
            CapsuleStart = new Vector3[CapsuleCount]; CapsuleEnd = new Vector3[CapsuleCount];
            CapsuleRadiusStart = new float[CapsuleCount]; CapsuleRadiusEnd = new float[CapsuleCount];
            float TorsoLength = Vector3.Distance(HipsBone.position, HeadBone.position);
            for (int C = 0; C < CapsuleCount; C++)
            {
                FSpringCollisionCapsule Capsule = Capsules[C];
                CapsuleStartBones[C] = TargetAnimator.GetBoneTransform(Capsule.StartBone);
                CapsuleEndBones[C] = Capsule.bHasEnd ? TargetAnimator.GetBoneTransform(Capsule.EndBone) : null;
                if (CapsuleStartBones[C] == null || (Capsule.bHasEnd && CapsuleEndBones[C] == null))
                {
                    Debug.LogError($"[SpringChain] {name}: 충돌 캡슐 {C}의 부위({Capsule.StartBone}/{Capsule.EndBone})가 아바타에 없어 흔들림을 끕니다.", this);
                    return false;
                }
                CapsuleRadiusStart[C] = Capsule.RadiusStartRatio * TorsoLength;
                CapsuleRadiusEnd[C] = Capsule.RadiusEndRatio * TorsoLength;
            }
            return true;
        }

        private void SetWidthFromBindPose(FChainState State, Vector3 WidthAxisWorld)
        {
            SkinnedMeshRenderer[] Renderers = TargetAnimator.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            State.MeshOffsets = new Vector3[State.Bones.Length][];
            for (int I = 0; I < State.Bones.Length; I++)
            {
                Transform Bone = State.Bones[I];
                foreach (SkinnedMeshRenderer Renderer in Renderers)
                {
                    int Index = Array.IndexOf(Renderer.bones, Bone);
                    Mesh SharedMesh = Renderer.sharedMesh;
                    if (Index < 0 || SharedMesh == null || Index >= SharedMesh.bindposes.Length) continue;
                    Matrix4x4 BindWorld = Renderer.transform.localToWorldMatrix * SharedMesh.bindposes[Index].inverse;
                    Quaternion BindRotation = BindWorld.rotation;
                    State.WidthLocal[I] = Quaternion.Inverse(BindRotation) * WidthAxisWorld;
                    State.MeshOffsets[I] = CollectExtremeOffsets(Renderer, SharedMesh, Index, BindWorld, BindRotation);
                    if (State.MeshOffsets[I] != null) break;
                }
            }
        }

        private static Vector3[] CollectExtremeOffsets(SkinnedMeshRenderer Renderer, Mesh SharedMesh, int Index, Matrix4x4 BindWorld, Quaternion BindRotation)
        {
            Vector3[] Vertices = SharedMesh.vertices;
            BoneWeight[] Weights = SharedMesh.boneWeights;
            if (Weights.Length != Vertices.Length) return null;
            Vector3 Origin = BindWorld.MultiplyPoint3x4(Vector3.zero);
            Matrix4x4 MeshToWorld = Renderer.transform.localToWorldMatrix;
            Quaternion ToLocal = Quaternion.Inverse(BindRotation);
            var Directions = new System.Collections.Generic.List<Vector3>(26);
            for (int X = -1; X <= 1; X++) for (int Y = -1; Y <= 1; Y++) for (int Z = -1; Z <= 1; Z++)
                if (X != 0 || Y != 0 || Z != 0) Directions.Add(new Vector3(X, Y, Z).normalized);
            var Best = new Vector3[Directions.Count];
            var BestDot = new float[Directions.Count];
            for (int D = 0; D < BestDot.Length; D++) BestDot[D] = float.NegativeInfinity;
            for (int V = 0; V < Vertices.Length; V++)
            {
                if (Weights[V].boneIndex0 != Index || Weights[V].weight0 < 0.5f) continue;
                Vector3 Offset = ToLocal * (MeshToWorld.MultiplyPoint3x4(Vertices[V]) - Origin);
                for (int D = 0; D < Directions.Count; D++)
                {
                    float Dot = Vector3.Dot(Offset, Directions[D]);
                    if (Dot > BestDot[D]) { BestDot[D] = Dot; Best[D] = Offset; }
                }
            }
            var Result = new System.Collections.Generic.List<Vector3>(Directions.Count);
            for (int D = 0; D < Best.Length; D++)
                if (!float.IsNegativeInfinity(BestDot[D]) && !Result.Contains(Best[D])) Result.Add(Best[D]);
            return Result.Count > 0 ? Result.ToArray() : null;
        }

        private static FChainState BuildState(Transform[] Bones, Vector3 WidthAxisWorld)
        {
            int BoneCount = Bones.Length;
            var State = new FChainState
            {
                Bones = Bones, Count = BoneCount + 1,
                RestLocal = new Quaternion[BoneCount], TipLocal = new Vector3[BoneCount],
                Pos = new Vector3[BoneCount + 1], Prev = new Vector3[BoneCount + 1], Target = new Vector3[BoneCount + 1],
                Lengths = new float[BoneCount + 1],
                WidthLocal = new Vector3[BoneCount], WidthWorld = new Vector3[BoneCount + 1], BoneWidthY = new float[BoneCount], BoneDrop = new float[BoneCount],
                FrameLocalInv = new Quaternion[BoneCount]
            };
            for (int I = 0; I < BoneCount; I++)
            {
                State.RestLocal[I] = Bones[I].localRotation;
                State.WidthLocal[I] = Bones[I].InverseTransformDirection(WidthAxisWorld);
                Vector3 Next = I + 1 < BoneCount ? Bones[I + 1].position
                    : Bones[I].position + (Bones[I].position - Bones[Mathf.Max(0, I - 1)].position);
                State.TipLocal[I] = Bones[I].InverseTransformPoint(Next);
            }
            return State;
        }

        private static void CollectTargets(FChainState State)
        {
            int BoneCount = State.Bones.Length;
            for (int I = 0; I < BoneCount; I++) State.Bones[I].localRotation = State.RestLocal[I];
            for (int I = 0; I < BoneCount; I++) State.Target[I] = State.Bones[I].position;
            State.Target[BoneCount] = State.Bones[BoneCount - 1].TransformPoint(State.TipLocal[BoneCount - 1]);
            for (int I = 1; I < State.Count; I++) State.Lengths[I] = (State.Target[I] - State.Target[I - 1]).magnitude;
        }

        private void UpdateCapsules()
        {
            FSpringCollisionCapsule[] Capsules = Data.Config.Capsules;
            for (int C = 0; C < CapsuleCount; C++)
            {
                Vector3 Start = CapsuleStartBones[C].position;
                CapsuleStart[C] = Start;
                CapsuleEnd[C] = CapsuleEndBones[C] == null ? Start : Start + (CapsuleEndBones[C].position - Start) * (1f + Capsules[C].Extend);
            }
        }

        private static void Apply(FChainState State, FSpringChainConfig Config, float Weight)
        {
            bool bTrackWidth = Config.bTransportTwist || Config.NormalDamping > 0f;
            Vector3 TransportedWidth = Vector3.zero;
            for (int I = 0; I < State.Bones.Length; I++)
            {
                Transform Bone = State.Bones[I];
                Quaternion Animated = Bone.rotation;
                Vector3 Current = Bone.TransformPoint(State.TipLocal[I]) - Bone.position;
                Vector3 Wanted = State.Pos[I + 1] - Bone.position;
                Quaternion Solved = SolveBoneRotation(State, I, Animated, Current, Wanted, Config.bTransportTwist, ref TransportedWidth);
                Bone.rotation = Weight >= 1f ? Solved : Quaternion.Slerp(Animated, Solved, Weight);
                if (bTrackWidth) State.WidthWorld[I + 1] = (Bone.rotation * State.WidthLocal[I]).normalized;
            }
            if (bTrackWidth) State.WidthWorld[0] = State.WidthWorld[1];
        }

        private static Quaternion SolveBoneRotation(FChainState State, int B, Quaternion Animated, Vector3 Current, Vector3 Wanted,
            bool bTransport, ref Vector3 TransportedWidth)
        {
            if (Wanted.sqrMagnitude < 1e-10f || Current.sqrMagnitude < 1e-10f)
            {
                if (bTransport) TransportedWidth = Animated * State.WidthLocal[B];
                return Animated;
            }
            if (bTransport)
            {
                if (State.bStripWidth) TransportedWidth = State.WidthWorld[B + 1];
                else if (B == 0) TransportedWidth = Animated * State.WidthLocal[0];
                if (SpringChainSolver.TransportWidth(Wanted, ref TransportedWidth, State.WidthWorld[B + 1]))
                    return Quaternion.LookRotation(Wanted, TransportedWidth) * State.FrameLocalInv[B];
            }
            Quaternion Result = Quaternion.FromToRotation(Current, Wanted) * Animated;
            if (bTransport) TransportedWidth = Result * State.WidthLocal[B];
            return Result;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!bIsReady) return;
            Gizmos.color = Color.cyan;
            for (int C = 0; C < CapsuleCount; C++)
            {
                Gizmos.DrawWireSphere(CapsuleStart[C], CapsuleRadiusStart[C]);
                Gizmos.DrawWireSphere(CapsuleEnd[C], CapsuleRadiusEnd[C]);
                Gizmos.DrawLine(CapsuleStart[C], CapsuleEnd[C]);
            }
            Gizmos.color = Color.yellow;
            foreach (FChainState State in States)
                for (int I = 1; I < State.Count; I++) Gizmos.DrawLine(State.Pos[I - 1], State.Pos[I]);
        }
#endif
    }
}
