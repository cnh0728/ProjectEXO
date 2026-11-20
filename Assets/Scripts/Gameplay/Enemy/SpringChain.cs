using System;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>[2026-11-20 추가] 흔들리는 본 체인 하나 (뿌리부터 끝까지 순서대로 연결). 본은 프리팹에서 직접 참조한다.</summary>
    // [2026-11-20 변경] 이름 FHairChain → FSpringChainBones (개발자 결정). 직렬화 필드 이름(Bones)은 그대로
    [Serializable]
    public sealed class FSpringChainBones
    {
        public Transform[] Bones = Array.Empty<Transform>();
        /// <summary>
        /// [2026-11-20 추가] 뿌리 쪽에서 몸 캡슐 충돌을 빼는 질점 수 (0 = 기존, 전부 충돌). 팔을 내리면 뿌리(손)가 치마 캡슐 안에서 시작하는
        /// 한삼 아래 가장자리(C) 줄처럼, 처음 몇 마디가 캡슐에 밀려 튀는 줄에만 쓴다. 바닥 제한은 그대로 적용.
        /// </summary>
        [Min(0)] public int NoCollisionRootCount;
    }

    /// <summary>
    /// [2026-11-20 추가] 땋은 머리·댕기 같은 머리카락 본 체인을 애니메이션 위에서 흔든다 (미니보스 1 한복 귀신, 원본 초안: 02_Hair/V3_Final_Clean).
    /// - LateUpdate에서 체인 본의 회전만 덮어쓴다. 수치·충돌 캡슐은 <see cref="SpringChainData"/>(DA_HairSpring_*)에 둔다.
    /// - 충돌 캡슐 본은 Humanoid 부위로 찾고(<see cref="Animator.GetBoneTransform"/>), 반지름은 몸통 길이(Hips → Head) 비율로 계산한다.
    /// - 화면 연출 전용 — 네트워크 동기화하지 않는다(각 피어가 자기 화면에서 계산). 새 RPC·동기화 변수 없음.
    /// - 체인 본에 애니메이션 커브가 있으면 덮어쓴다(지금 Killer Doll 클립에는 없다).
    /// - [2026-11-20 추가] 치마 뼈 줄(Skirt_*)에도 같은 컴포넌트를 하나 더 붙여 쓴다 (DA_SkirtSpring_*, 다리 캡슐 + 둘레 간격 유지).
    /// - [2026-11-20 추가] 한삼(Hansam_L/R_*)도 같은 방식 (DA_HansamSpring_*, 몸·치마 캡슐 + 바닥 높이 제한).
    /// </summary>
    // [2026-11-20 변경] 이름 HairSpringChain → SpringChain (머리·치마·한삼 공용, 개발자 결정). 스크립트 GUID 유지 → 프리팹 참조 그대로
    public sealed class SpringChain : MonoBehaviour
    {
        [SerializeField] private SpringChainData Data;
        /// <summary>충돌 캡슐 부위를 찾을 Humanoid Animator.</summary>
        [SerializeField] private Animator TargetAnimator;
        /// <summary>
        /// 부모 체인을 먼저 (예: 땋은 머리 → 댕기). 자식 체인 뿌리 위치가 부모 계산 결과를 따라간다.
        /// [2026-11-20 추가] 데이터의 RingLinkStiffness가 0보다 크면(치마) 둘레 순서대로 넣는다 — 이웃 체인끼리 간격을 유지한다.
        /// </summary>
        [SerializeField] private FSpringChainBones[] Chains = Array.Empty<FSpringChainBones>();
        /// <summary>
        /// [2026-11-20 추가] 흔들림 세기 (0 = 애니메이션 포즈 그대로, 1 = 계산 결과 100%). 계산은 0이어도 계속 돌아 다시 올릴 때 튀지 않는다.
        /// 연출 동작에서 키로 잡을 수 있게 직렬화한다(Animator 파라미터 연결은 하지 않음 — AC 수정은 개발 승인 대상).
        /// </summary>
        [SerializeField, Range(0f, 1f)] private float Weight = 1f;

        /// <summary>[2026-11-20 추가] 흔들림 세기 (0~1). 0 = 애니메이션 포즈 그대로, 1 = 계산 100%.</summary>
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
            public Vector3[] WidthLocal;  // [2026-11-20 추가] 본별 천 폭 방향 (본 로컬, 기본 자세에서 계산)
            // [2026-11-20 변경] 질점별 천 폭 방향(월드). 질점 I(≥1) = 본 I-1의 지난 프레임 적용 회전 기준, 질점 0 = 질점 1과 같음.
            // 면 수직 저항(NormalDamping)과 비틀림 이어 넘기기의 대체값으로 쓴다
            public Vector3[] WidthWorld;
            public Quaternion[] FrameLocalInv; // [2026-11-20 추가] 본별 Inverse(LookRotation(TipLocal, 폭 방향)) — 비틀림 이어 넘기기에서 본 회전을 만든다
            public int CollisionStart = 1;     // [2026-11-20 추가] 몸 캡슐 충돌을 시작할 질점 번호 (FSpringChainBones.NoCollisionRootCount + 1)
            public bool bStripWidth;           // [2026-11-20 추가] WidthWorld를 이웃 줄 위치 차이로 이번 프레임에 구했는지 (띠·둘레 모드)
            public float[] BoneWidthY;    // [2026-11-20 추가] 본별 천 폭 방향의 세로 성분 (바닥 제한용, 서브스텝마다 계산)
            public Vector3[][] MeshOffsets; // [2026-11-20 추가] 본별 메시 바깥 점 (본 원점 기준, 회전만 적용하는 좌표). 없으면 null
            public float[] BoneDrop;      // [2026-11-20 추가] 본별 "본 원점 아래로 메시가 내려가는 깊이" (서브스텝마다 계산, -1 = 메시 정보 없음)
        }

        private FChainState[] States;
        private Transform[] CapsuleStartBones, CapsuleEndBones;
        private Vector3[] CapsuleStart, CapsuleEnd;
        private float[] CapsuleRadiusStart, CapsuleRadiusEnd;
        private int CapsuleCount;
        private Transform HipsBone, HeadBone;
        // [2026-11-20 변경] NonSerialized: Play 중 스크립트 재컴파일(도메인 리로드) 때 bool만 살아남고 States가 비어 NullReference가 나던 문제 방지
        [NonSerialized] private bool bIsReady;
        [NonSerialized] private bool bUseRingLink; // [2026-11-20 추가] 치마 둘레 간격 유지 사용 여부 (Build에서 데이터로 결정)
        [NonSerialized] private float FlutterTime; // [2026-11-20 추가] 펄럭임 물결 시각(초). 연출용이라 동기화하지 않는다

        private void Awake()
        {
            bIsReady = Build();
        }

        private void OnEnable()
        {
            // [2026-11-20 추가] 재컴파일 뒤에는 Awake 없이 OnEnable만 불리므로 여기서 다시 만든다
            if (States == null) bIsReady = Build();
            ResetSimulation();
        }

        /// <summary>스폰·순간이동·재도전 직후 호출하면 머리가 튀지 않는다.</summary>
        public void ResetSimulation()
        {
            if (!bIsReady) return;
            for (int C = 0; C < States.Length; C++)
            {
                FChainState State = States[C];
                CollectTargets(State);
                for (int I = 0; I < State.Count; I++) { State.Pos[I] = State.Target[I]; State.Prev[I] = State.Target[I]; }
                ResetWidths(State); // [2026-11-20 추가] 폭 방향도 지금 애니메이션 자세로
            }
        }

        // [2026-11-20 추가] 질점별 천 폭 방향을 지금 본 회전에서 다시 잡는다 (Build·Reset 때).
        private static void ResetWidths(FChainState State)
        {
            for (int I = 0; I < State.Bones.Length; I++) State.WidthWorld[I + 1] = (State.Bones[I].rotation * State.WidthLocal[I]).normalized;
            State.WidthWorld[0] = State.WidthWorld[1];
        }

        // [2026-11-20 추가] 본별 로컬 기준 틀(본 끝 방향 + 폭 방향)의 역회전. 폭 방향이 본 끝 방향과 나란하면 아무 수직 방향을 쓴다.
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

        // [2026-11-20 추가] 데이터의 천 옵션을 Step 옵션으로 묶는다 (할당 없음). 면 수직 저항이 꺼져 있으면 폭 배열을 넘기지 않는다.
        private static FSpringClothParams MakeCloth(FSpringChainConfig Config, FChainState State)
        {
            return new FSpringClothParams(Config.BendStiffness, Config.TipDampingScale, Config.DampingReferenceSeconds,
                Config.NormalDamping, Config.NormalDamping > 0f ? State.WidthWorld : null, State.CollisionStart); // [2026-11-20 변경] 뿌리 쪽 충돌 제외
        }

        private void LateUpdate()
        {
            if (!bIsReady) return;
            Tick(Time.deltaTime);
        }

        /// <summary>한 프레임 계산 (경과 시간을 받는다).</summary>
        public void Tick(float DeltaSeconds)
        {
            FSpringChainConfig Config = Data.Config;
            UpdateCapsules();
            int Substeps = Mathf.Max(1, Config.Substeps);
            float StepSeconds = Mathf.Min(DeltaSeconds, Config.MaxFrameSeconds) / Substeps;
            // [2026-11-20 추가] 바닥 = 캐릭터 루트(Animator 오브젝트) 높이 + FloorHeight. 꺼져 있으면 쓰지 않는다
            float FloorY = TargetAnimator.transform.position.y + Config.FloorHeight;
            float FlutterStart = FlutterTime; // [2026-11-20 추가] 펄럭임 물결 시각 (서브스텝마다 진행)
            FlutterTime += StepSeconds * Substeps;
            if (FlutterTime > 3600f) FlutterTime -= 3600f; // 오래 켜 둬도 float 정밀도가 떨어지지 않게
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
                    // [2026-11-20 추가] 펄럭임 물결 (한삼, 0 = 끔). 체인마다 박자를 어긋나게(C × 0.37초) 좌우가 똑같이 움직이지 않게
                    SpringChainSolver.ApplyFlutter(State.Pos, State.Count, Config.FlutterAccel, Config.FlutterFrequency, Config.FlutterWaves,
                        FlutterStart + StepSeconds * S + C * 0.37f, StepSeconds);
                    // [2026-11-20 변경] 선분 충돌 여부를 데이터에서 넘긴다 (한삼만 켬)
                    SpringChainSolver.Step(State.Pos, State.Prev, State.Target, State.Lengths, State.Count,
                        Config.Stiffness, Config.Damping, Config.Gravity, StepSeconds, Mathf.Max(1, Config.ConstraintIterations),
                        CapsuleStart, CapsuleEnd, CapsuleRadiusStart, CapsuleRadiusEnd, CapsuleCount, Config.bCollideSegments,
                        Config.MaxParticleSpeed, MakeCloth(Config, State)); // [2026-11-20 변경] 속도 상한 + 천 옵션 전달 (모두 기본값이면 기존과 같음)
                    if (Config.bHasFloor) ClampFloor(State, Config, FloorY); // [2026-11-20 추가] 한삼
                }
                Apply(State, Config, Weight); // [2026-11-20 변경] 비틀림 이어 넘기기·흔들림 세기
            }
        }

        // [2026-11-20 추가] 치마: 모든 체인을 서브스텝마다 함께 진행하고, 이웃 체인의 같은 마디끼리 포즈 간격을 유지한 뒤 다시 캡슐 밖으로 민다.
        // 체인들이 같은 부모(Hips)에 붙어 서로의 뿌리를 따라가지 않으므로 순서대로 Apply할 필요가 없다.
        private void TickRing(FSpringChainConfig Config, int Substeps, float StepSeconds, float FloorY, float FlutterStart)
        {
            int ChainCount = States.Length;
            for (int C = 0; C < ChainCount; C++) CollectTargets(States[C]);
            int Iterations = Mathf.Max(1, Config.ConstraintIterations);
            // [2026-11-20 추가] 열린 띠(한삼 A–B–C)는 마지막 ↔ 처음을 잇지 않는다
            int LinkCount = Config.bRingLinkOpen ? ChainCount - 1 : ChainCount;
            // [2026-11-20 추가] 띠·둘레 모드에서 폭 방향이 필요하면 이웃 줄 위치 차이로 구한다 (별도 추정보다 정확)
            bool bStripWidth = Config.bTransportTwist || Config.NormalDamping > 0f;
            for (int S = 0; S < Substeps; S++)
            {
                if (bStripWidth) UpdateStripWidths(Config.bRingLinkOpen);
                for (int C = 0; C < ChainCount; C++)
                {
                    FChainState State = States[C];
                    // [2026-11-20 추가] 펄럭임 물결 (데이터가 켜야만 동작, 치마는 0)
                    SpringChainSolver.ApplyFlutter(State.Pos, State.Count, Config.FlutterAccel, Config.FlutterFrequency, Config.FlutterWaves,
                        FlutterStart + StepSeconds * S + C * 0.37f, StepSeconds);
                    SpringChainSolver.Step(State.Pos, State.Prev, State.Target, State.Lengths, State.Count,
                        Config.Stiffness, Config.Damping, Config.Gravity, StepSeconds, Iterations,
                        CapsuleStart, CapsuleEnd, CapsuleRadiusStart, CapsuleRadiusEnd, CapsuleCount, Config.bCollideSegments,
                        Config.MaxParticleSpeed, MakeCloth(Config, State)); // [2026-11-20 변경] 선분 충돌·속도 상한·천 옵션 전달
                }
                for (int C = 0; C < LinkCount; C++) // [2026-11-20 변경] 열린 띠면 마지막 ↔ 처음 제외
                {
                    FChainState A = States[C], B = States[(C + 1) % ChainCount];
                    for (int I = 1; I < A.Count; I++)
                        SpringChainSolver.KeepDistance(ref A.Pos[I], ref B.Pos[I], (B.Target[I] - A.Target[I]).magnitude, Config.RingLinkStiffness);
                }
                for (int C = 0; C < ChainCount; C++)
                {
                    // [2026-11-20 변경] 줄별 뿌리 쪽 충돌 제외(CollisionStart) 전달
                    SpringChainSolver.ResolveCapsules(States[C].Pos, States[C].Count, CapsuleStart, CapsuleEnd, CapsuleRadiusStart, CapsuleRadiusEnd, CapsuleCount, States[C].CollisionStart);
                    if (Config.bCollideSegments) // [2026-11-20 추가]
                        SpringChainSolver.ResolveSegmentCapsules(States[C].Pos, States[C].Prev, States[C].Count, CapsuleStart, CapsuleEnd, CapsuleRadiusStart, CapsuleRadiusEnd, CapsuleCount, States[C].CollisionStart); // [2026-11-20 변경] Prev 전달(속도 보존)
                    if (Config.bHasFloor) ClampFloor(States[C], Config, FloorY); // [2026-11-20 추가]
                }
            }
            if (bStripWidth) UpdateStripWidths(Config.bRingLinkOpen); // [2026-11-20 추가] 마지막 위치 기준으로 본 회전을 정한다
            for (int C = 0; C < ChainCount; C++) Apply(States[C], Config, Weight); // [2026-11-20 변경]
        }

        // [2026-11-20 추가] 줄마다 이웃 줄(앞·뒤)의 같은 마디 위치 차이로 폭 방향을 구한다. 열린 띠의 끝 줄은 자기 줄과 이웃 하나로.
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

        // [2026-11-20 추가] 바닥 제한. FloorClearance > 0이면 천 폭 방향이 세로일수록 반폭만큼 더 띄운다.
        // [2026-11-20 변경] 천 폭 방향은 "지금 질점 위치로 Apply했을 때의 본 회전"을 뿌리부터 차례로 계산해 쓴다.
        // 지난 프레임 회전(한 프레임 늦음)을 쓰면 물구나무처럼 빠른 동작에서 천이 누웠다고 잘못 판단해 17cm까지 바닥을 뚫었다.
        // 질점 I는 양쪽 구간(본 I-1, 본 I) 중 더 세로인 쪽 기준으로 띄운다 — 본 하나의 천이 양 끝 질점 사이에 걸쳐 있기 때문.
        private static void ClampFloor(FChainState State, FSpringChainConfig Config, float FloorY)
        {
            if (Config.FloorClearance <= 0f)
            {
                SpringChainSolver.ClampAboveFloor(State.Pos, State.Count, FloorY);
                return;
            }
            // [2026-11-20 추가] 한 질점을 올리면 이웃 본의 기울기가 바뀌어 낮은 점이 달라지므로 두 번 푼다 (1프레임 튐 감소)
            ClampFloorPass(State, Config, FloorY);
            if (State.MeshOffsets != null) ClampFloorPass(State, Config, FloorY);
        }

        private static void ClampFloorPass(FChainState State, FSpringChainConfig Config, float FloorY)
        {
            int BoneCount = State.Bones.Length;
            Quaternion ParentApplied = Quaternion.identity;
            Vector3 TransportedWidth = Vector3.zero; // [2026-11-20 추가] 비틀림 이어 넘기기 (Apply와 같은 규칙)
            for (int B = 0; B < BoneCount; B++)
            {
                // Apply와 같은 순서: 부모가 휜 뒤의 애니메이션 회전 → 끝이 질점 B+1을 향하게 돌린 회전
                bool bChildOfPrevious = B > 0 && State.Bones[B].parent == State.Bones[B - 1];
                Quaternion Animated = bChildOfPrevious ? ParentApplied * State.RestLocal[B] : State.Bones[B].rotation;
                Vector3 Wanted = State.Pos[B + 1] - State.Pos[B];
                Quaternion Applied = SolveBoneRotation(State, B, Animated, Animated * State.TipLocal[B], Wanted,
                    Config.bTransportTwist, ref TransportedWidth); // [2026-11-20 변경] Apply와 같은 함수
                State.BoneWidthY[B] = Mathf.Abs((Applied * State.WidthLocal[B]).normalized.y);
                // [2026-11-20 추가] 이 본에 붙은 메시의 가장 낮은 점 (본 원점 기준 높이, 바인드 포즈에서 뽑은 바깥 점들을 지금 회전으로 돌려 본다)
                Vector3[] Offsets = State.MeshOffsets != null ? State.MeshOffsets[B] : null;
                if (Offsets != null && Offsets.Length > 0)
                {
                    float Lowest = 0f;
                    for (int K = 0; K < Offsets.Length; K++) Lowest = Mathf.Min(Lowest, (Applied * Offsets[K]).y);
                    State.BoneDrop[B] = -Lowest;
                }
                else State.BoneDrop[B] = -1f; // 메시 정보 없음 → 폭 방향 근사 사용
                ParentApplied = Applied;
            }
            for (int I = 1; I < State.Count; I++)
            {
                // [2026-11-20 변경] 메시 정보가 있는 본은 "그 본의 가장 낮은 메시 점이 바닥 위"가 되게 본 원점(질점 I)을 띄운다.
                // 찢어진 끝자락처럼 천이 판이 아닌 곳도 정확히 막는다. 없으면(끝 질점 포함) 폭 방향 근사.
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
                // [2026-11-20 추가] 올린 만큼 Prev도 올려 위치 보정이 위쪽 속도로 남지 않게 한다 — 안 하면 길이 제약과 번갈아 당겨
                // 가만히 선 동작(Idle03)에서 한삼 끝이 평균 5.9 m/s로 튀었다 (바닥 제한 끔 0.47, 본만 0.19)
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
                // [2026-11-20 변경] Array.IndexOf(Bones, null)은 C# 비교라 모델 교체로 본이 사라진 "Missing" 참조를 못 잡아
                // BuildState에서 MissingReferenceException이 났다 (v30 한삼 뼈 교체 때 확인). Unity 비교(== null)로 검사한다
                bool bHasMissingBone = Bones == null || Bones.Length == 0;
                for (int B = 0; !bHasMissingBone && B < Bones.Length; B++) bHasMissingBone = Bones[B] == null;
                if (bHasMissingBone)
                {
                    Debug.LogError($"[SpringChain] {name}: 체인 {C}에 빈 본이 있어 흔들림을 끕니다.", this);
                    return false;
                }
                // [2026-11-20 변경] 천 폭 방향(캐릭터 루트 기준 → 월드)도 함께 넘긴다
                States[C] = BuildState(Bones, TargetAnimator.transform.TransformDirection(Data.Config.FloorWidthAxis));
                // [2026-11-20 추가] 천 폭 방향은 지금 자세가 아니라 메시의 바인드 포즈 기준으로 다시 잡는다 —
                // Build 때 이미 동작이 적용돼 있으면(손이 돌아가 있으면) 폭 방향이 그만큼 틀어져 한삼이 20cm까지 바닥을 뚫었다
                if (Data.Config.bHasFloor && Data.Config.FloorClearance > 0f)
                    SetWidthFromBindPose(States[C], TargetAnimator.transform.TransformDirection(Data.Config.FloorWidthAxis));
                UpdateLocalFrames(States[C]); // [2026-11-20 추가] 폭 방향이 정해진 뒤 본별 기준 틀
                ResetWidths(States[C]);
                States[C].CollisionStart = 1 + Mathf.Max(0, Chains[C].NoCollisionRootCount); // [2026-11-20 추가] 줄별 뿌리 쪽 충돌 제외
            }
            // [2026-11-20 추가] 둘레 간격 유지는 같은 마디끼리 짝을 지으므로 체인 길이가 같아야 한다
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
                // 모델 크기와 무관하게 쓰도록 반지름은 몸통 길이 비율 (깨어날 때의 기본 자세 기준)
                CapsuleRadiusStart[C] = Capsule.RadiusStartRatio * TorsoLength;
                CapsuleRadiusEnd[C] = Capsule.RadiusEndRatio * TorsoLength;
            }
            return true;
        }

        // [2026-11-20 추가] 체인 본을 스키닝하는 SkinnedMeshRenderer의 bindposes에서 본의 바인드 회전을 읽어 천 폭 방향(본 로컬)을 정한다.
        // 바인드 포즈를 못 찾은 본은 BuildState에서 지금 자세로 잡은 값을 그대로 둔다. Build 때 한 번만 실행(할당 허용).
        // [2026-11-20 추가] 같은 때 본별 메시 바깥 점(이 본 웨이트가 가장 큰 정점 중 26방향 극점)을 뽑아 둔다 — 바닥 제한이 실제 천 모양으로 막게.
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
                    // 몸 메시처럼 본 목록에만 있고 이 본에 붙은 정점이 없는 렌더러는 건너뛰고 다음 렌더러를 본다
                    State.MeshOffsets[I] = CollectExtremeOffsets(Renderer, SharedMesh, Index, BindWorld, BindRotation);
                    if (State.MeshOffsets[I] != null) break;
                }
            }
        }

        // [2026-11-20 추가] 본 Index의 웨이트가 가장 큰 정점들을 바인드 포즈 월드로 옮겨 본 원점 기준 오프셋(회전만 되돌린 좌표)으로 만들고,
        // 26방향(정육면체 면·모서리·꼭짓점) 각각에서 가장 바깥 점만 남긴다. 회전 뒤 가장 낮은 점은 이 극점들 중 하나에 아주 가깝다.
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
                WidthLocal = new Vector3[BoneCount], WidthWorld = new Vector3[BoneCount + 1], BoneWidthY = new float[BoneCount], BoneDrop = new float[BoneCount], // [2026-11-20 추가]
                FrameLocalInv = new Quaternion[BoneCount] // [2026-11-20 추가] 비틀림 이어 넘기기
            };
            for (int I = 0; I < BoneCount; I++)
            {
                State.RestLocal[I] = Bones[I].localRotation;
                State.WidthLocal[I] = Bones[I].InverseTransformDirection(WidthAxisWorld); // [2026-11-20 추가] 기본 자세 기준 천 폭 방향
                // 끝 본 다음 질점은 리프 본이 없으므로 앞 본과 같은 길이·방향으로 만든다
                Vector3 Next = I + 1 < BoneCount ? Bones[I + 1].position
                    : Bones[I].position + (Bones[I].position - Bones[Mathf.Max(0, I - 1)].position);
                State.TipLocal[I] = Bones[I].InverseTransformPoint(Next);
            }
            return State;
        }

        private static void CollectTargets(FChainState State)
        {
            int BoneCount = State.Bones.Length;
            for (int I = 0; I < BoneCount; I++) State.Bones[I].localRotation = State.RestLocal[I];   // 지난 프레임 결과가 쌓이지 않게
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

        // [2026-11-20 변경] 비틀림 이어 넘기기(bTransportTwist)·흔들림 세기(Weight)·폭 방향 기록 추가. 둘 다 기본값(끔, 1)이면 기존과 같은 회전.
        private static void Apply(FChainState State, FSpringChainConfig Config, float Weight)
        {
            bool bTrackWidth = Config.bTransportTwist || Config.NormalDamping > 0f;
            Vector3 TransportedWidth = Vector3.zero;
            for (int I = 0; I < State.Bones.Length; I++)
            {
                Transform Bone = State.Bones[I];
                Quaternion Animated = Bone.rotation; // 부모(앞 본)가 이미 적용된 애니메이션 회전
                Vector3 Current = Bone.TransformPoint(State.TipLocal[I]) - Bone.position;
                Vector3 Wanted = State.Pos[I + 1] - Bone.position;
                Quaternion Solved = SolveBoneRotation(State, I, Animated, Current, Wanted, Config.bTransportTwist, ref TransportedWidth);
                // [2026-11-20 추가] 흔들림 세기: 0 = 애니메이션 그대로, 1 = 계산 결과
                Bone.rotation = Weight >= 1f ? Solved : Quaternion.Slerp(Animated, Solved, Weight);
                if (bTrackWidth) State.WidthWorld[I + 1] = (Bone.rotation * State.WidthLocal[I]).normalized;
            }
            if (bTrackWidth) State.WidthWorld[0] = State.WidthWorld[1];
        }

        // [2026-11-20 추가] 본 하나의 흔들림 적용 회전 (Apply·바닥 판정 공용).
        // - 끔(기존): 본 끝 방향 Current를 Wanted로 돌리는 최소 회전(FromToRotation) × Animated. 두 방향이 거의 반대면 회전축이 임의로 정해져 천 면이 뒤집힐 수 있다.
        // - 켬(bTransport): 앞 본의 폭 방향(뿌리는 손이 돌린 애니메이션 폭 방향)을 이번 본 방향에 수직으로 투영해 넘기고, 본 끝 방향 + 폭 방향으로 회전을 정한다.
        //   투영이 안 되면(폭과 본이 나란함) 지난 프레임 폭 방향, 그래도 안 되면 기존 방식으로 대체한다.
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
                // [2026-11-20 추가] 띠·둘레 모드면 이웃 줄로 구한 이번 프레임 폭 방향을 본마다 그대로 쓴다(이어 넘기기보다 정확)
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
