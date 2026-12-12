using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // Cinemachine 미설치라 직접 구현. 락온 중에도 카메라는 자유 시점이다 (DEC-010: 자동 피치·롤 이동은 멀미를 부른다)
    public sealed class ThirdPersonFollowCamera : MonoBehaviour
    {
        private const int AimBufferSize = 16;
        private static readonly FPlayerCameraConfig FallbackConfig = new FPlayerCameraConfig();

        [SerializeField] private PlayerCameraData Data;
        [SerializeField] private Camera ViewCamera;

        private readonly RaycastHit[] AimBuffer = new RaycastHit[AimBufferSize];
        private readonly CameraOcclusionFader OcclusionFader = new CameraOcclusionFader();
        private Transform Target;
        private PlayerInputReader InputReader;
        private float Yaw;
        private float Pitch = 15f;
        private bool bAiming;
        private float AimBlend;
        private float SwayTargetAmplitude;
        private float SwayAmplitude;
        private float SwayFrequency = 1f;
        private float SwayPhase;
        private bool bWarnedMissingData;
        private Vector3 ShakePositionOffset;
        private Vector3 ShakeRotationOffset;
        // 셰이크를 뺀 추적 위치. 흔들림이 다음 프레임 보간에 섞이지 않게 따로 둔다
        private Vector3 SmoothedPosition;
        // 컷씬 중에도 추적 계산은 계속 돌아 복귀할 자리가 항상 최신이다 (DEC-073)
        private bool bCinematicHeld;
        private bool bFollowTargetYaw;
        private float CinematicWeight;
        private float CinematicReleaseSeconds;
        private Vector3 CinematicPosition;
        private Quaternion CinematicRotation = Quaternion.identity;
        private float CinematicFieldOfView = 60f;
        private Vector3 LastFollowPosition;
        private Quaternion LastFollowRotation = Quaternion.identity;
        private float LastFollowFieldOfView = 60f;

        public bool bCinematicActive => bCinematicHeld || CinematicWeight > 0f;
        public Vector3 FollowPosition => LastFollowPosition;
        public Quaternion FollowRotation => LastFollowRotation;
        public float FollowFieldOfView => LastFollowFieldOfView;

        public float YawDegrees => Yaw;
        public bool bHasTarget => Target != null;
        public Transform FollowTarget => Target;
        public Vector3 Forward => transform.forward;
        public float AimBlendRatio => AimBlend;

        private FPlayerCameraConfig Config
        {
            get
            {
                if (Data != null)
                {
                    return Data.Config;
                }

                if (!bWarnedMissingData)
                {
                    bWarnedMissingData = true;
                    Debug.LogError($"[ThirdPersonFollowCamera] {name}: PlayerCameraData(DA_PlayerCamera)가 비어 있어 코드 기본값으로 동작합니다.", this);
                }

                return FallbackConfig;
            }
        }

        private void Awake()
        {
            if (ViewCamera == null) ViewCamera = GetComponent<Camera>();
        }

        private void OnDestroy()
        {
            OcclusionFader.Dispose();
        }

        public void SetTarget(Transform InTarget, PlayerInputReader InInputReader)
        {
            Target = InTarget;
            InputReader = InInputReader;
            bFollowTargetYaw = false;
            if (Target != null)
            {
                Yaw = Target.eulerAngles.y;
                SmoothedPosition = ComputeDesiredPosition(Config);
                transform.position = SmoothedPosition;
                transform.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
                // 첫 LateUpdate 전에 컷씬이 시작돼도 출발점이 있게 한다
                LastFollowPosition = transform.position;
                LastFollowRotation = transform.rotation;
                if (ViewCamera != null) LastFollowFieldOfView = ViewCamera.fieldOfView;
            }
        }

        // 쓰러진 플레이어가 동료를 등 뒤에서 본다. 마우스 입력은 받지 않는다.
        public void SetSpectateTarget(Transform InTarget)
        {
            SetTarget(InTarget, null);
            bFollowTargetYaw = InTarget != null;
        }

        // 컷씬 쪽이 이 카메라의 LateUpdate보다 먼저 매 프레임 부르고, 끝나면 반드시 ReleaseCinematic을 부른다
        public void SetCinematicPose(Vector3 Position, Quaternion Rotation, float FieldOfView)
        {
            bCinematicHeld = true;
            CinematicWeight = 1f;
            CinematicPosition = Position;
            CinematicRotation = Rotation;
            CinematicFieldOfView = FieldOfView;
        }

        // 컷 중 몸을 옮긴 뒤, 돌아올 시점이 몸이 보는 쪽을 향하게
        public void SnapYaw(float Degrees)
        {
            Yaw = Degrees;
        }

        public void ReleaseCinematic(float BlendSeconds)
        {
            bCinematicHeld = false;
            CinematicReleaseSeconds = BlendSeconds;
            if (BlendSeconds <= 0f)
            {
                CinematicWeight = 0f;
            }
        }

        public void ClearTarget()
        {
            Target = null;
            InputReader = null;
            bFollowTargetYaw = false;
            bAiming = false;
            ShakePositionOffset = Vector3.zero;
            ShakeRotationOffset = Vector3.zero;
            bCinematicHeld = false;
            CinematicWeight = 0f;
            OcclusionFader.RestoreAll();
        }

        // 입력 각도(Pitch/Yaw)에는 누적하지 않는다. 위치는 카메라 로컬 축(m), 회전은 피치·요·롤(도)
        public void SetShakeOffset(Vector3 LocalPositionOffset, Vector3 RotationEulerDegrees)
        {
            ShakePositionOffset = LocalPositionOffset;
            ShakeRotationOffset = RotationEulerDegrees;
        }

        public void SetAiming(bool bInAiming)
        {
            SetAiming(bInAiming, 0f, 0f);
        }

        // 조준선은 화면 중앙 고정이라 흔들림이 실제 겨누는 지점(TryGetAimPoint)까지 흔든다 (DEC-033)
        public void SetAiming(bool bInAiming, float SwayAmplitudeDegrees, float SwayFrequencyHz)
        {
            bAiming = bInAiming;
            SwayTargetAmplitude = bInAiming ? Mathf.Max(0f, SwayAmplitudeDegrees) : 0f;
            if (SwayFrequencyHz > 0f) SwayFrequency = SwayFrequencyHz;
        }

        // 카메라~캐릭터 사이 물체와 피격 영역이 아닌 트리거(줍기 범위 등)는 조준을 가로막지 않는다
        public bool TryGetAimPoint(Transform IgnoreRoot, out Vector3 Point)
        {
            FPlayerCameraConfig Cfg = Config;
            Vector3 Origin = transform.position;
            Vector3 Direction = transform.forward;
            float MinDistance = IgnoreRoot != null ? Vector3.Dot(IgnoreRoot.position - Origin, Direction) : 0f;
            int Count = Physics.RaycastNonAlloc(Origin, Direction, AimBuffer, Cfg.AimMaxDistance, ~0, QueryTriggerInteraction.Collide);
            float Best = Cfg.AimMaxDistance;
            for (int I = 0; I < Count; I++)
            {
                RaycastHit Hit = AimBuffer[I];
                Collider Col = Hit.collider;
                if (Col == null || Hit.distance < MinDistance || Hit.distance >= Best)
                {
                    continue;
                }

                if (IgnoreRoot != null && Col.transform.IsChildOf(IgnoreRoot))
                {
                    continue;
                }

                if (Col.isTrigger && !Col.TryGetComponent(out Hurtbox _))
                {
                    continue;
                }

                Best = Hit.distance;
            }

            Point = Origin + Direction * Best;
            return true;
        }

        private void LateUpdate()
        {
            if (Target == null)
            {
                // 엔딩 중 동료가 나가 내 캐릭터가 사라져도 컷은 이어진다 (DEC-205)
                if (bCinematicHeld)
                {
                    transform.SetPositionAndRotation(CinematicPosition, CinematicRotation);
                    if (ViewCamera != null) ViewCamera.fieldOfView = CinematicFieldOfView;
                }

                return;
            }

            FPlayerCameraConfig Cfg = Config;
            float AimTarget = bAiming ? 1f : 0f;
            AimBlend = Mathf.Lerp(AimBlend, AimTarget, 1f - Mathf.Exp(-Cfg.AimBlendSharpness * Time.deltaTime));

            float Sensitivity = Cfg.LookSensitivityDegreesPerUnit * Mathf.Lerp(Cfg.Normal.SensitivityScale, Cfg.Aim.SensitivityScale, AimBlend);
            float MinPitch = Mathf.Lerp(Cfg.MinPitch, Cfg.AimMinPitch, AimBlend);
            float MaxPitch = Mathf.Lerp(Cfg.MaxPitch, Cfg.AimMaxPitch, AimBlend);
            if (InputReader != null && InputReader.bIsInputEnabled && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 Look = InputReader.Look;
                Yaw += Look.x * Sensitivity;
                Pitch -= Look.y * Sensitivity;
            }

            if (bFollowTargetYaw)
            {
                Yaw = Mathf.LerpAngle(Yaw, Target.eulerAngles.y, 1f - Mathf.Exp(-Cfg.SpectateYawSharpness * Time.deltaTime));
            }

            Pitch = Mathf.Clamp(Pitch, MinPitch, MaxPitch);

            SwayAmplitude = Mathf.Lerp(SwayAmplitude, SwayTargetAmplitude, 1f - Mathf.Exp(-8f * Time.deltaTime));
            SwayPhase += Time.deltaTime * SwayFrequency;
            float SwayPitch = (Mathf.PerlinNoise(SwayPhase, 0.37f) - 0.5f) * 2f * SwayAmplitude;
            float SwayYaw = (Mathf.PerlinNoise(0.71f, SwayPhase) - 0.5f) * 2f * SwayAmplitude;

            Quaternion Rotation = Quaternion.Euler(Pitch + SwayPitch + ShakeRotationOffset.x, Yaw + SwayYaw + ShakeRotationOffset.y, ShakeRotationOffset.z);
            // 조준 중에는 따라붙는 지연을 없애 조준선이 흔들리지 않게 한다
            float Sharpness = Mathf.Lerp(Cfg.FollowSharpness, Cfg.FollowSharpness * 4f, AimBlend);
            float Blend = 1f - Mathf.Exp(-Sharpness * Time.deltaTime);
            SmoothedPosition = Vector3.Lerp(SmoothedPosition, ComputeDesiredPosition(Cfg), Blend);
            LastFollowPosition = SmoothedPosition + Rotation * ShakePositionOffset;
            LastFollowRotation = Rotation;
            LastFollowFieldOfView = Mathf.Lerp(Cfg.Normal.FieldOfView, Cfg.Aim.FieldOfView, AimBlend);

            OcclusionFader.Tick(ComputePivot(Cfg), LastFollowPosition, Target, Cfg.OcclusionFade, bCinematicActive, Time.deltaTime);

            Vector3 FinalPosition = LastFollowPosition;
            Quaternion FinalRotation = LastFollowRotation;
            float FinalFieldOfView = LastFollowFieldOfView;
            if (CinematicWeight > 0f)
            {
                if (!bCinematicHeld)
                {
                    CinematicWeight = CinematicReleaseSeconds > 0f ? Mathf.Max(0f, CinematicWeight - Time.deltaTime / CinematicReleaseSeconds) : 0f;
                }

                float Weight = Mathf.SmoothStep(0f, 1f, CinematicWeight);
                FinalPosition = Vector3.Lerp(LastFollowPosition, CinematicPosition, Weight);
                FinalRotation = Quaternion.Slerp(LastFollowRotation, CinematicRotation, Weight);
                FinalFieldOfView = Mathf.Lerp(LastFollowFieldOfView, CinematicFieldOfView, Weight);
            }

            transform.position = FinalPosition;
            transform.rotation = FinalRotation;

            if (ViewCamera != null)
            {
                ViewCamera.fieldOfView = FinalFieldOfView;
            }
        }

        private Vector3 ComputePivot(FPlayerCameraConfig Cfg)
        {
            float PivotHeight = Mathf.Lerp(Cfg.Normal.PivotHeight, Cfg.Aim.PivotHeight, AimBlend);
            float Shoulder = Mathf.Lerp(Cfg.Normal.ShoulderOffset, Cfg.Aim.ShoulderOffset, AimBlend);
            return Target.position + Vector3.up * PivotHeight + Quaternion.Euler(0f, Yaw, 0f) * Vector3.right * Shoulder;
        }

        private Vector3 ComputeDesiredPosition(FPlayerCameraConfig Cfg)
        {
            float Distance = Mathf.Lerp(Cfg.Normal.Distance, Cfg.Aim.Distance, AimBlend);
            return ComputePivot(Cfg) - Quaternion.Euler(Pitch, Yaw, 0f) * Vector3.forward * Distance;
        }
    }
}
