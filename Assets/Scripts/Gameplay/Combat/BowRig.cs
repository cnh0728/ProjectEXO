using UnityEngine;

namespace ProjectEXO.Gameplay
{
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(LineRenderer))]
    public sealed class BowRig : MonoBehaviour
    {
        [Header("크기")]
        [Tooltip("클립이 움직이는 활 뿌리 본 (Bow_Root). 손잡이 기준으로 이 본의 크기를 바꾼다.")]
        [SerializeField] private Transform BowRoot;
        [Tooltip("활 전체 크기 배율. 원본 아처 활은 끝-끝 약 2.4 m.")]
        [Min(0.01f)] [SerializeField] private float VisualScale = 0.6f;

        [Header("시위")]
        [Tooltip("위쪽 활 끝 시위 고리 (위 날개 끝 본의 자식).")]
        [SerializeField] private Transform TopAnchor;
        [Tooltip("아래쪽 활 끝 시위 고리 (아래 날개 끝 본의 자식).")]
        [SerializeField] private Transform BottomAnchor;
        [Tooltip("시위를 당기는 손가락 본.")]
        [SerializeField] private HumanBodyBones DrawBone = HumanBodyBones.RightMiddleProximal;
        [Tooltip("충전 중 손이 시위 앞에서 뒤로 넘어올 때, 시위 선에서 이 거리(m) 안이면 시위를 잡는다. 잡은 뒤에는 충전이 끝날 때까지 오늬가 손을 따라간다.")]
        [Min(0.001f)] [SerializeField] private float GrabRadius = 0.35f;
        [Tooltip("잡은 순간 시위 위의 점에서 손까지 오늬가 옮겨 가는 시간(초).")]
        [Min(0f)] [SerializeField] private float GrabBlendSeconds = 0.08f;
        [SerializeField] private LineRenderer Line;

        // 아처 클립의 오른손은 시위를 지나가지 않는다(시위 앞에서 출발, 시위 선에서 18~85 cm 옆으로 지나감).
        // 활·왼팔·몸은 클립 그대로 두고, 시위를 당기는 오른팔만 2본 IK로 "일자 시위의 오늬 점을 잡고 → 충전 비율만큼 얼굴 옆 고정점으로" 옮긴다.
        [Header("당기는 손 IK")]
        [Tooltip("켜면 오른팔을 IK로 움직여 시위를 잡고 당긴다. 시위를 실제로 잡는 클립이 생기면 끈다(아래 '손이 시위를 넘을 때 잡기' 방식으로 돌아감).")]
        [SerializeField] private bool bDriveDrawHand = true;
        [SerializeField] private HumanBodyBones DrawUpperArm = HumanBodyBones.RightUpperArm;
        [SerializeField] private HumanBodyBones DrawLowerArm = HumanBodyBones.RightLowerArm;
        [SerializeField] private HumanBodyBones DrawWrist = HumanBodyBones.RightHand;
        [Tooltip("충전 비율 중 앞부분 이만큼은 손이 일자 시위로 가서 잡는 구간 (시위는 일자). 그 뒤부터 당긴다.")]
        [Range(0f, 0.95f)] [SerializeField] private float GrabPortion = 0.25f;
        [Tooltip("오늬 점 높이: 손잡이 높이에서 시위를 따라 위(+)로 이만큼(m).")]
        [SerializeField] private float NockHeightOffset = 0.03f;
        [Tooltip("완충 때 손이 오는 고정점의 기준 본 (보통 머리).")]
        [SerializeField] private HumanBodyBones AnchorBone = HumanBodyBones.Head;
        [Tooltip("고정점 = 기준 본 위치 + 이 값 (캐릭터 기준: x 오른쪽, y 위, z 앞, m).")]
        [SerializeField] private Vector3 AnchorOffset = new Vector3(0.1f, -0.1f, 0f);
        [Tooltip("당기기 구간의 진행 곡선 (가로 0~1 진행, 세로 0~1 = 오늬 점 → 고정점).")]
        [SerializeField] private AnimationCurve DrawCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("패링 양손 잡기")]
        // 패링 키는 Guard 상태를 재생하고 Parry 상태는 패링이 성공한 순간에만 나온다
        [Tooltip("이 동작들의 Animator 상태(기본 레이어)에 있는 동안 활을 기울이고 당기는 손으로 위 날개를 잡는다.")]
        [SerializeField] private ProjectEXO.Combat.Core.EPlayerAnimAction[] ParryHoldActions =
        {
            ProjectEXO.Combat.Core.EPlayerAnimAction.Guard,
            ProjectEXO.Combat.Core.EPlayerAnimAction.Parry
        };
        [SerializeField] private bool bHoldBowOnParry = true;
        // 아처 패링 자세는 몸이 옆으로 돌아서 있어 캐릭터 기준 방향이 아니라 몸(어깨) 기준으로 기울인다
        [Tooltip("패링 때 활 위 끝이 향할 인체 본 (손잡이에서 이 본으로 가는 수평 방향).")]
        [SerializeField] private HumanBodyBones ParryAxisTowardBone = HumanBodyBones.RightUpperArm;
        [Tooltip("그 수평 방향에서 위로 세우는 각도(도). 0 = 수평, 90 = 수직.")]
        [Range(0f, 90f)] [SerializeField] private float ParryAxisElevation = 45f;
        [Tooltip("손이 잡을 곳: 손잡이에서 위 끝 쪽으로 이 거리(m).")]
        [Min(0f)] [SerializeField] private float ParryGripDistance = 0.3f;
        [Min(0f)] [SerializeField] private float ParryBlendSeconds = 0.08f;
        private int[] ParryStateHashes = System.Array.Empty<int>();
        private float ParryWeight;
        private Transform ParryToward;

        public float LastParryWeight => ParryWeight;

        [Header("날개 휨")]
        [Tooltip("위 날개 본 사슬 (뿌리 → 끝).")]
        [SerializeField] private Transform[] UpperLimbBones = System.Array.Empty<Transform>();
        [Tooltip("아래 날개 본 사슬 (뿌리 → 끝).")]
        [SerializeField] private Transform[] LowerLimbBones = System.Array.Empty<Transform>();
        [Tooltip("이 깊이(m)만큼 당기면 날개가 최대로 휜다.")]
        [Min(0.01f)] [SerializeField] private float FullDrawDepth = 0.32f;
        [Tooltip("최대로 당겼을 때 날개 하나가 추가로 굽는 각도(도). 사슬의 본에 나눠 준다.")]
        [Range(0f, 60f)] [SerializeField] private float MaxLimbBendDegrees = 20f;
        // 클립은 활을 들어 올리는 동안에도 날개를 굽혀(끝-끝 1.44 → 1.09 m) 시위가 일자인데 활이 휜 상태가 된다.
        [Tooltip("켜면 클립의 날개 굽힘을 버리고(프리팹 기본 = 펴진 활) 시위 당김 깊이로만 굽힌다.")]
        [SerializeField] private bool bIgnoreClipLimbBend = true;
        private Quaternion[] UpperLimbRest;
        private Quaternion[] LowerLimbRest;

        private readonly Vector3[] Points = new Vector3[3];
        private PlayerAnimatorDriver Driver;
        private Transform DrawHand;
        private Transform ArmUpper;
        private Transform ArmLower;
        private Transform ArmWrist;
        private Transform AnchorTransform;
        private bool bGrabbed;
        private bool bSawHandInFront;
        private float GrabProgress;

        public float LastDrawDepth { get; private set; }
        public float LastBendDegrees { get; private set; }
        public float LastHandToNockTarget { get; private set; }

        private void Awake()
        {
            if (Line == null) Line = GetComponent<LineRenderer>();
            Line.useWorldSpace = true;
            Line.positionCount = Points.Length;
            // 프리팹 기본 자세(펴진 날개)를 기억해 둔다
            UpperLimbRest = CaptureLocalRotations(UpperLimbBones);
            LowerLimbRest = CaptureLocalRotations(LowerLimbBones);
        }

        private static Quaternion[] CaptureLocalRotations(Transform[] Chain)
        {
            Quaternion[] Result = new Quaternion[Chain != null ? Chain.Length : 0];
            for (int I = 0; I < Result.Length; I++)
            {
                Result[I] = Chain[I] != null ? Chain[I].localRotation : Quaternion.identity;
            }

            return Result;
        }

        private static void RestoreLocalRotations(Transform[] Chain, Quaternion[] Rest)
        {
            if (Chain == null || Rest == null) return;
            for (int I = 0; I < Chain.Length && I < Rest.Length; I++)
            {
                if (Chain[I] != null) Chain[I].localRotation = Rest[I];
            }
        }

        private void Start()
        {
            // 장착되면 플레이어 손 아래에 있으므로 부모에서 드라이버·Animator를 찾는다. 줍기 아이템처럼 플레이어가 없으면 일자 시위만 그린다.
            Driver = GetComponentInParent<PlayerAnimatorDriver>();
            Animator Source = Driver != null ? Driver.Animator : null;
            DrawHand = Source != null && Source.isHuman ? Source.GetBoneTransform(DrawBone) : null;
            if (Source != null && Source.isHuman)
            {
                // DEC-048
                ArmUpper = Source.GetBoneTransform(DrawUpperArm);
                ArmLower = Source.GetBoneTransform(DrawLowerArm);
                ArmWrist = Source.GetBoneTransform(DrawWrist);
                AnchorTransform = Source.GetBoneTransform(AnchorBone);
                ParryToward = Source.GetBoneTransform(ParryAxisTowardBone);
            }
            ParryStateHashes = new int[ParryHoldActions != null ? ParryHoldActions.Length : 0];
            for (int I = 0; I < ParryStateHashes.Length; I++)
            {
                ParryStateHashes[I] = Animator.StringToHash(ParryHoldActions[I].ToString());
            }
            if (TopAnchor == null || BottomAnchor == null)
            {
                Debug.LogError($"[BowRig] {name}: 시위 끝 마커(TopAnchor/BottomAnchor)가 비어 있습니다.", this);
            }
        }

        private void LateUpdate()
        {
            Tick(Time.deltaTime);
        }

        public void Tick(float DeltaTime)
        {
            if (BowRoot != null)
            {
                BowRoot.localScale = Vector3.one * VisualScale;
            }

            if (TopAnchor == null || BottomAnchor == null)
            {
                return;
            }

            if (bIgnoreClipLimbBend)
            {
                // 클립 날개 굽힘을 지우고 펴진 활에서 시작한다 (시위 일자 = 활 펴짐)
                RestoreLocalRotations(UpperLimbBones, UpperLimbRest);
                RestoreLocalRotations(LowerLimbBones, LowerLimbRest);
            }

            ApplyParryHold(DeltaTime);

            Vector3 Top = TopAnchor.position;
            Vector3 Bottom = BottomAnchor.position;
            Vector3 Rest = (Top + Bottom) * 0.5f;
            Vector3 Axis = Top - Bottom;
            if (Axis.sqrMagnitude < 1e-8f)
            {
                return;
            }

            Axis.Normalize();
            // 화살이 나가는 쪽 = 시위 → 손잡이 (시위 축 성분은 뺀다)
            Vector3 Grip = BowRoot != null ? BowRoot.position : transform.position;
            Vector3 Forward = Vector3.ProjectOnPlane(Grip - Rest, Axis);
            Forward = Forward.sqrMagnitude > 1e-8f ? Forward.normalized : Vector3.ProjectOnPlane(transform.forward, Axis).normalized;

            float Hold = Driver != null ? Driver.UpperBodyLayerWeight : 0f;
            bool bCharging = Driver != null && Driver.CurrentChargePose.bCharging;
            Vector3 NockOffset = Vector3.zero;
            if (bDriveDrawHand && DrawHand != null && ArmUpper != null && ArmLower != null && ArmWrist != null && Hold > 0f)
            {
                // 손 목표 = 오늬 점(일자 시위 위) → 고정점. IK 가중치 = 충전 자세 가중치 × 잡기 진행.
                float Ratio = Driver.CurrentChargeRatio;
                float GripAlong = Vector3.Dot(Grip - Rest, Axis);
                Vector3 NockRest = Rest + Axis * (GripAlong + NockHeightOffset);
                Vector3 Anchor = (AnchorTransform != null ? AnchorTransform.position : NockRest) + Driver.transform.rotation * AnchorOffset;
                Vector3 NockTarget = EvaluateDrawTarget(Ratio, GrabPortion, NockRest, Anchor, DrawCurve, out float GrabWeight);
                // 손목 목표 = 오늬 목표 − (손가락 − 손목). 손 회전은 클립 그대로라 손가락이 목표에 온다.
                Vector3 FingerFromWrist = DrawHand.position - ArmWrist.position;
                TwoBoneIK.Solve(ArmUpper, ArmLower, ArmWrist, NockTarget - FingerFromWrist, Hold * GrabWeight);
                LastHandToNockTarget = (DrawHand.position - NockTarget).magnitude;
                // 잡기 구간에는 오늬 = 시위 위의 점(일자), 당기기 구간에는 오늬 = 손 목표 (가중치가 내려가면 함께 일자로)
                NockOffset = ((Ratio > GrabPortion ? NockTarget : NockRest) - Rest) * Hold;
            }
            else if (!bDriveDrawHand && DrawHand != null && Hold > 0f)
            {
                Vector3 Offset = DrawHand.position - Rest;
                float HalfLength = (Top - Bottom).magnitude * 0.5f;
                float Along = Mathf.Clamp(Vector3.Dot(Offset, Axis), -HalfLength, HalfLength);
                if (!bGrabbed && bCharging && Hold >= 0.999f)
                {
                    // 잡는 순간: 충전 자세가 다 덮인 뒤, 손이 시위 앞(활 쪽)에 있다가 시위 선 뒤(사수 쪽)로 넘어올 때 (시위 선에서 GrabRadius 안).
                    // 자세가 섞이는 동안의 팔 흔들림(달리기)으로 잘못 잡지 않도록 완전히 덮인 뒤부터 본다. 그 전에는 일자.
                    float Behind = -Vector3.Dot(Offset, Forward);
                    if (Behind < 0f) bSawHandInFront = true;
                    float LineDistance = Vector3.ProjectOnPlane(Offset, Axis).magnitude;
                    bGrabbed = bSawHandInFront && Behind >= 0f && LineDistance <= GrabRadius;
                    GrabProgress = 0f;
                }

                if (bGrabbed)
                {
                    // 잡은 직후에는 시위 위의 가장 가까운 점에서 시작해 GrabBlendSeconds 동안 손으로 옮겨 간다 (튀지 않게).
                    // 충전이 끝나면 Hold가 0으로 내려가며 일자로 돌아온다.
                    GrabProgress = GrabBlendSeconds > 0f ? Mathf.Min(1f, GrabProgress + DeltaTime / GrabBlendSeconds) : 1f;
                    Vector3 OnString = Axis * Along;
                    NockOffset = Vector3.Lerp(OnString, Offset, GrabProgress) * Hold;
                    NockOffset -= Axis * (Vector3.Dot(NockOffset, Axis) - Along * Hold); // 축 방향은 잡은 높이 유지
                }
            }

            if (Hold <= 0f)
            {
                bGrabbed = false;
                bSawHandInFront = false;
                GrabProgress = 0f;
            }

            float Depth = Mathf.Max(0f, -Vector3.Dot(NockOffset, Forward));
            float Bend = MaxLimbBendDegrees * Mathf.Clamp01(Depth / FullDrawDepth);
            LastDrawDepth = Depth;
            LastBendDegrees = Bend;
            if (Bend > 0.001f)
            {
                BendChain(UpperLimbBones, Bend, -Forward);
                BendChain(LowerLimbBones, Bend, -Forward);
                // 날개가 휘었으므로 시위 끝을 다시 읽는다 (오늬는 손을 따라가므로 그대로)
                Top = TopAnchor.position;
                Bottom = BottomAnchor.position;
            }

            Points[0] = Top;
            Points[1] = Rest + NockOffset;
            Points[2] = Bottom;
            Line.SetPositions(Points);
        }

        // 패링 클립은 한 손으로만 활을 들어, 활을 기울이고 당기는 손을 위 날개로 옮겨 양손으로 막게 한다 (상태로 판단하므로 원격도 같다)
        private void ApplyParryHold(float DeltaTime)
        {
            Animator Source = Driver != null ? Driver.Animator : null;
            if (!bHoldBowOnParry || Source == null || BowRoot == null || ParryToward == null)
            {
                return;
            }

            int Current = Source.GetCurrentAnimatorStateInfo(0).shortNameHash;
            int Next = Source.IsInTransition(0) ? Source.GetNextAnimatorStateInfo(0).shortNameHash : 0;
            bool bInParry = System.Array.IndexOf(ParryStateHashes, Current) >= 0 || (Next != 0 && System.Array.IndexOf(ParryStateHashes, Next) >= 0);
            float Target = bInParry ? 1f : 0f;
            ParryWeight = ParryBlendSeconds > 0f ? Mathf.MoveTowards(ParryWeight, Target, DeltaTime / ParryBlendSeconds) : Target;
            if (ParryWeight <= 0f)
            {
                return;
            }

            Vector3 Axis = TopAnchor.position - BottomAnchor.position;
            Vector3 Wanted = ParryAxis(BowRoot.position, ParryToward.position, ParryAxisElevation);
            BowRoot.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Axis, Wanted), ParryWeight) * BowRoot.rotation;

            if (DrawHand == null || ArmUpper == null || ArmLower == null || ArmWrist == null)
            {
                return;
            }

            Vector3 GripPoint = BowRoot.position + (TopAnchor.position - BottomAnchor.position).normalized * ParryGripDistance;
            TwoBoneIK.Solve(ArmUpper, ArmLower, ArmWrist, GripPoint - (DrawHand.position - ArmWrist.position), ParryWeight);
        }

        public static Vector3 ParryAxis(Vector3 Grip, Vector3 Toward, float ElevationDegrees)
        {
            Vector3 Flat = Vector3.ProjectOnPlane(Toward - Grip, Vector3.up);
            if (Flat.sqrMagnitude < 1e-6f)
            {
                return Vector3.up;
            }

            Flat.Normalize();
            return Quaternion.AngleAxis(-ElevationDegrees, Vector3.Cross(Vector3.up, Flat)) * Flat;
        }

        public static Vector3 EvaluateDrawTarget(float Ratio, float GrabPortion, Vector3 NockRest, Vector3 Anchor, AnimationCurve Curve, out float GrabWeight)
        {
            Ratio = Mathf.Clamp01(Ratio);
            if (GrabPortion > 0f && Ratio < GrabPortion)
            {
                GrabWeight = Mathf.SmoothStep(0f, 1f, Ratio / GrabPortion);
                return NockRest;
            }

            GrabWeight = 1f;
            float Progress = GrabPortion < 1f ? (Ratio - GrabPortion) / (1f - GrabPortion) : 1f;
            float Eased = Curve != null && Curve.length > 0 ? Curve.Evaluate(Progress) : Progress;
            return Vector3.LerpUnclamped(NockRest, Anchor, Eased);
        }

        private static void BendChain(Transform[] Chain, float TotalDegrees, Vector3 Toward)
        {
            if (Chain == null || Chain.Length == 0)
            {
                return;
            }

            Transform Root = Chain[0];
            Transform Tip = Chain[Chain.Length - 1];
            if (Root == null || Tip == null)
            {
                return;
            }

            Vector3 LimbDirection = Tip.position - Root.position;
            Vector3 Hinge = Vector3.Cross(LimbDirection, Toward);
            if (Hinge.sqrMagnitude < 1e-10f)
            {
                return;
            }

            Quaternion Step = Quaternion.AngleAxis(TotalDegrees / Chain.Length, Hinge.normalized);
            for (int I = 0; I < Chain.Length; I++)
            {
                if (Chain[I] != null)
                {
                    Chain[I].rotation = Step * Chain[I].rotation;
                }
            }
        }
    }
}
