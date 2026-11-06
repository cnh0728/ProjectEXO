using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-06 추가] DEC-046: 활 시위 (BowString).
    /// [2026-11-06 변경] DEC-047: BowRig로 이름을 바꾸고 활 크기·시위 잡기·날개 휨을 한 곳에서 처리한다 (같은 LateUpdate 순서가 필요해서).
    ///  ① 크기: Animator가 매 프레임 Bow_Root 크기를 클립 값(1)으로 쓰므로, Animator 뒤(LateUpdate)에 <see cref="VisualScale"/>로 덮어 활 전체를 손잡이 기준으로 줄인다.
    ///  ② 시위: 평소 일자. 충전 중 당기는 손이 시위 선 가까이(GrabRadius) 와야 잡히고, 잡은 뒤에는 오늬가 손을 따라가 V자로 휜다. 충전이 끝나면 일자로 돌아온다.
    ///  ③ 날개 휨: 시위를 당긴 깊이에 비례해 위·아래 날개 본 사슬을 사수 쪽으로 더 굽힌다. 활은 날개 본이 있는 스킨 메시라 정점을 직접 옮기지 않고 본을 돌린다.
    ///  ④ [2026-11-07 추가] DEC-048 당기는 손 IK: 클립 손이 시위를 지나가지 않아, 오른팔만 IK로 시위를 잡고 당긴다 (활·왼팔·몸은 클립 그대로).
    /// 모두 각 피어가 매 프레임 스스로 계산한다 (전송 없음). 실행 순서를 PlayerAnimatorDriver(척추 조준 보정) 뒤로 둔다.
    /// </summary>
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

        // [2026-11-07 추가] DEC-048: 아처 클립의 오른손은 시위를 지나가지 않는다(시위 앞에서 출발, 시위 선에서 18~85 cm 옆으로 지나감).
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

        [Header("날개 휨")]
        [Tooltip("위 날개 본 사슬 (뿌리 → 끝).")]
        [SerializeField] private Transform[] UpperLimbBones = System.Array.Empty<Transform>();
        [Tooltip("아래 날개 본 사슬 (뿌리 → 끝).")]
        [SerializeField] private Transform[] LowerLimbBones = System.Array.Empty<Transform>();
        [Tooltip("이 깊이(m)만큼 당기면 날개가 최대로 휜다.")]
        [Min(0.01f)] [SerializeField] private float FullDrawDepth = 0.32f;
        [Tooltip("최대로 당겼을 때 날개 하나가 추가로 굽는 각도(도). 사슬의 본에 나눠 준다.")]
        [Range(0f, 60f)] [SerializeField] private float MaxLimbBendDegrees = 20f;
        // [2026-11-07 추가] DEC-048: 클립은 활을 들어 올리는 동안에도 날개를 굽혀(끝-끝 1.44 → 1.09 m) 시위가 일자인데 활이 휜 상태가 된다.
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

        /// <summary>테스트·디버그용: 마지막 프레임의 시위 당김 깊이(m)와 날개 추가 휨(도).</summary>
        public float LastDrawDepth { get; private set; }
        public float LastBendDegrees { get; private set; }
        /// <summary>[2026-11-07 추가] DEC-048 측정용: IK 뒤 손가락과 오늬 목표 사이 거리(m).</summary>
        public float LastHandToNockTarget { get; private set; }

        private void Awake()
        {
            if (Line == null) Line = GetComponent<LineRenderer>();
            Line.useWorldSpace = true;
            Line.positionCount = Points.Length;
            // [2026-11-07 추가] DEC-048: 프리팹 기본 자세(펴진 날개)를 기억해 둔다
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
                // [2026-11-07 추가] DEC-048
                ArmUpper = Source.GetBoneTransform(DrawUpperArm);
                ArmLower = Source.GetBoneTransform(DrawLowerArm);
                ArmWrist = Source.GetBoneTransform(DrawWrist);
                AnchorTransform = Source.GetBoneTransform(AnchorBone);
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

        /// <summary>한 프레임 처리 (LateUpdate에서 부른다. 에디터 측정에서도 직접 부른다).</summary>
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
                // [2026-11-07 추가] DEC-048: 클립 날개 굽힘을 지우고 펴진 활에서 시작한다 (시위 일자 = 활 펴짐)
                RestoreLocalRotations(UpperLimbBones, UpperLimbRest);
                RestoreLocalRotations(LowerLimbBones, LowerLimbRest);
            }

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
                // [2026-11-07 추가] DEC-048: 손 목표 = 오늬 점(일자 시위 위) → 고정점. IK 가중치 = 충전 자세 가중치 × 잡기 진행.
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

        /// <summary>
        /// [2026-11-07 추가] DEC-048: 충전 비율 → 오늬(손) 목표. 0~GrabPortion은 오늬 점에 머물며 잡기 가중치가 0→1로 오르고,
        /// 그 뒤로는 곡선을 따라 오늬 점 → 고정점으로 간다.
        /// </summary>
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

        /// <summary>날개 사슬을 끝이 Toward 쪽으로 오도록 각 본에 나눠 돌린다 (자식이 부모 회전을 물려받으므로 합계만큼 굽는다).</summary>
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
