using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// 3인칭 추적 카메라. 로컬 플레이어만 대상으로 삼는다. Cinemachine 미설치 상태라 직접 구현했다.
    /// Look 입력(커서 잠금 중)으로 회전한다.
    /// [2026-10-30 변경] 락온은 캐릭터 방향만 고정하고 카메라는 항상 자유 시점이다 (DEC-010: 피치·롤 자동 이동으로 인한 멀미 방지, 주변 확인 가능).
    /// [2026-11-04 변경] 수치를 DA_PlayerCamera로 옮기고(DEC-027) 조준 시점(어깨 너머 줌)을 더했다 (DEC-032).
    /// 소유자가 매 프레임 <see cref="SetAiming"/>으로 조준 여부를 알려 주면 일반 ↔ 조준 시점을 부드럽게 섞는다.
    /// <see cref="TryGetAimPoint"/>는 화면 중앙(조준선) 레이가 처음 닿는 지점을 돌려준다 — 화살은 활에서 이 지점을 향해 쏜다.
    /// [2026-11-09 변경] 피격 셰이크(<see cref="SetShakeOffset"/>): HitFeedback이 매 프레임 넘기는 위치·회전 오프셋을 추적 결과 위에 더한다.
    /// 추적 위치는 <c>SmoothedPosition</c>에 따로 들어 흔들림이 다음 프레임 보간에 섞이지 않는다.
    /// </summary>
    public sealed class ThirdPersonFollowCamera : MonoBehaviour
    {
        private const int AimBufferSize = 16;
        private static readonly FPlayerCameraConfig FallbackConfig = new FPlayerCameraConfig();

        [SerializeField] private PlayerCameraData Data;
        [SerializeField] private Camera ViewCamera;

        private readonly RaycastHit[] AimBuffer = new RaycastHit[AimBufferSize];
        private Transform Target;
        private PlayerInputReader InputReader;
        private float Yaw;
        private float Pitch = 15f;
        private bool bAiming;
        private float AimBlend;
        // [2026-11-04 추가] 조준 흔들림 (장력, DEC-033). 세기는 무기가 정하고 카메라는 노이즈로 회전에 더한다.
        private float SwayTargetAmplitude;
        private float SwayAmplitude;
        private float SwayFrequency = 1f;
        private float SwayPhase;
        private bool bWarnedMissingData;
        // [2026-11-09 추가] 피격 셰이크 오프셋 (HitFeedback이 넘김). 위치는 카메라 로컬 축(m), 회전은 피치·요·롤(도).
        private Vector3 ShakePositionOffset;
        private Vector3 ShakeRotationOffset;
        /// <summary>[2026-11-09 추가] 셰이크를 뺀 추적 위치. 보간은 이 값에서 이어 간다.</summary>
        private Vector3 SmoothedPosition;
        // [2026-11-18 추가] DEC-073: 컷씬 카메라. 컷씬 쪽이 매 프레임 자세를 넘기는 동안 그 자세를 쓰고, 놓으면 스스로 추적 시점으로 섞어 돌아온다.
        // 추적 계산(Yaw·Pitch·SmoothedPosition)은 컷씬 중에도 그대로 돌아 돌아올 자리가 항상 최신이다.
        private bool bCinematicHeld;
        private float CinematicWeight;
        private float CinematicReleaseSeconds;
        private Vector3 CinematicPosition;
        private Quaternion CinematicRotation = Quaternion.identity;
        private float CinematicFieldOfView = 60f;
        private Vector3 LastFollowPosition;
        private Quaternion LastFollowRotation = Quaternion.identity;
        private float LastFollowFieldOfView = 60f;

        /// <summary>[2026-11-18 추가] DEC-073: 컷씬이 카메라를 쥐고 있거나 아직 돌아오는 중인가.</summary>
        public bool bCinematicActive => bCinematicHeld || CinematicWeight > 0f;
        /// <summary>[2026-11-18 추가] DEC-073: 컷씬과 무관한 추적 시점(가장 최근 프레임) — 컷씬이 출발점·복귀점으로 쓴다.</summary>
        public Vector3 FollowPosition => LastFollowPosition;
        public Quaternion FollowRotation => LastFollowRotation;
        public float FollowFieldOfView => LastFollowFieldOfView;

        /// <summary>이동 방향 기준으로 쓰는 카메라 Y 회전.</summary>
        public float YawDegrees => Yaw;
        public bool bHasTarget => Target != null;
        /// <summary>[2026-11-18 추가] DEC-074: 따라가는 대상(이 피어의 플레이어) — 컷씬 숄더 컷이 플레이어 어깨 너머 위치를 잡는 데 쓴다.</summary>
        public Transform FollowTarget => Target;
        /// <summary>조준 방향 (피치 포함). 원거리 발사 방향의 기본값이다.</summary>
        public Vector3 Forward => transform.forward;
        /// <summary>[2026-11-04 추가] 조준 시점이 섞인 정도 0(일반)~1(조준). HUD 조준선 표시에 쓴다.</summary>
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

        public void SetTarget(Transform InTarget, PlayerInputReader InInputReader)
        {
            Target = InTarget;
            InputReader = InInputReader;
            if (Target != null)
            {
                Yaw = Target.eulerAngles.y;
                SmoothedPosition = ComputeDesiredPosition(Config); // [2026-11-09 변경] 셰이크 분리
                transform.position = SmoothedPosition;
                transform.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
                // [2026-11-18 추가] DEC-073: 첫 LateUpdate 전에 컷씬이 시작돼도 출발점이 있게 한다
                LastFollowPosition = transform.position;
                LastFollowRotation = transform.rotation;
                if (ViewCamera != null) LastFollowFieldOfView = ViewCamera.fieldOfView;
            }
        }

        /// <summary>
        /// [2026-11-18 추가] DEC-073: 컷씬 자세. 컷씬 쪽이 컷씬 동안 매 프레임 부른다 (이 카메라의 LateUpdate보다 먼저).
        /// 부르는 동안 화면은 이 자세 그대로다. 끝나면 반드시 <see cref="ReleaseCinematic"/>을 부른다.
        /// </summary>
        public void SetCinematicPose(Vector3 Position, Quaternion Rotation, float FieldOfView)
        {
            bCinematicHeld = true;
            CinematicWeight = 1f;
            CinematicPosition = Position;
            CinematicRotation = Rotation;
            CinematicFieldOfView = FieldOfView;
        }

        /// <summary>
        /// [2026-11-18 추가] DEC-073: 컷씬이 카메라를 놓는다. 마지막 컷씬 자세에서 추적 시점으로 <paramref name="BlendSeconds"/>초에 걸쳐 돌아온다 (0 이하 = 즉시).
        /// 돌아오는 것은 이 카메라가 스스로 하므로 컷씬 쪽 오브젝트가 사라져도 된다.
        /// </summary>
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
            bAiming = false;
            ShakePositionOffset = Vector3.zero; // [2026-11-09 추가]
            ShakeRotationOffset = Vector3.zero;
            bCinematicHeld = false; // [2026-11-18 추가] DEC-073
            CinematicWeight = 0f;
        }

        /// <summary>
        /// [2026-11-09 추가] 피격 셰이크 오프셋. HitFeedback이 매 프레임 부른다 (0,0이면 흔들림 없음).
        /// <paramref name="LocalPositionOffset"/>은 카메라 로컬 축(m), <paramref name="RotationEulerDegrees"/>는 피치·요·롤(도). 입력 각도(Pitch/Yaw)에는 누적하지 않는다.
        /// </summary>
        public void SetShakeOffset(Vector3 LocalPositionOffset, Vector3 RotationEulerDegrees)
        {
            ShakePositionOffset = LocalPositionOffset;
            ShakeRotationOffset = RotationEulerDegrees;
        }

        /// <summary>[2026-11-04 추가] 조준 시점으로 들어가거나 나온다. 소유자가 매 프레임 호출한다 (DEC-032).</summary>
        public void SetAiming(bool bInAiming)
        {
            SetAiming(bInAiming, 0f, 0f);
        }

        /// <summary>
        /// [2026-11-04 추가] 조준 + 흔들림(DEC-033). <paramref name="SwayAmplitudeDegrees"/>만큼 카메라 회전이 노이즈로 떨린다.
        /// 조준선은 화면 중앙에 고정이므로 실제로 겨누는 지점(<see cref="TryGetAimPoint"/>)이 함께 흔들린다.
        /// </summary>
        public void SetAiming(bool bInAiming, float SwayAmplitudeDegrees, float SwayFrequencyHz)
        {
            bAiming = bInAiming;
            SwayTargetAmplitude = bInAiming ? Mathf.Max(0f, SwayAmplitudeDegrees) : 0f;
            if (SwayFrequencyHz > 0f) SwayFrequency = SwayFrequencyHz;
        }

        /// <summary>
        /// [2026-11-04 추가] 화면 중앙에서 앞으로 레이를 쏴 처음 닿는 지점을 구한다. <paramref name="IgnoreRoot"/> 아래 콜라이더와
        /// 카메라~캐릭터 사이 물체, 피격 영역이 아닌 트리거(줍기 범위 등)는 무시한다. 아무것도 안 맞으면 최대 거리 앞 지점.
        /// </summary>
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

            Pitch = Mathf.Clamp(Pitch, MinPitch, MaxPitch);

            // [2026-11-04 추가] 장력 흔들림: 세기는 부드럽게 따라가고, 펄린 노이즈로 피치·요에 작게 더한다 (입력 각도 Pitch/Yaw에는 누적하지 않음)
            SwayAmplitude = Mathf.Lerp(SwayAmplitude, SwayTargetAmplitude, 1f - Mathf.Exp(-8f * Time.deltaTime));
            SwayPhase += Time.deltaTime * SwayFrequency;
            float SwayPitch = (Mathf.PerlinNoise(SwayPhase, 0.37f) - 0.5f) * 2f * SwayAmplitude;
            float SwayYaw = (Mathf.PerlinNoise(0.71f, SwayPhase) - 0.5f) * 2f * SwayAmplitude;

            // [2026-11-09 변경] 피격 셰이크 회전을 더한다 (롤 포함). 셰이크가 0이면 이전과 같다.
            Quaternion Rotation = Quaternion.Euler(Pitch + SwayPitch + ShakeRotationOffset.x, Yaw + SwayYaw + ShakeRotationOffset.y, ShakeRotationOffset.z);
            // 조준 중에는 따라붙는 지연을 없애 조준선이 흔들리지 않게 한다
            float Sharpness = Mathf.Lerp(Cfg.FollowSharpness, Cfg.FollowSharpness * 4f, AimBlend);
            float Blend = 1f - Mathf.Exp(-Sharpness * Time.deltaTime);
            // [2026-11-09 변경] 보간은 셰이크를 뺀 SmoothedPosition에서 이어 가고, 셰이크 위치 오프셋은 카메라 로컬 축으로 마지막에 더한다
            SmoothedPosition = Vector3.Lerp(SmoothedPosition, ComputeDesiredPosition(Cfg), Blend);
            // [2026-11-18 변경] DEC-073: 추적 결과를 먼저 구해 두고, 컷씬이 쥐고 있으면 그 위에 컷씬 자세를 섞는다. 컷씬이 없으면 이전과 같다.
            LastFollowPosition = SmoothedPosition + Rotation * ShakePositionOffset;
            LastFollowRotation = Rotation;
            LastFollowFieldOfView = Mathf.Lerp(Cfg.Normal.FieldOfView, Cfg.Aim.FieldOfView, AimBlend);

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

        private Vector3 ComputeDesiredPosition(FPlayerCameraConfig Cfg)
        {
            float Distance = Mathf.Lerp(Cfg.Normal.Distance, Cfg.Aim.Distance, AimBlend);
            float PivotHeight = Mathf.Lerp(Cfg.Normal.PivotHeight, Cfg.Aim.PivotHeight, AimBlend);
            float Shoulder = Mathf.Lerp(Cfg.Normal.ShoulderOffset, Cfg.Aim.ShoulderOffset, AimBlend);
            Quaternion YawRotation = Quaternion.Euler(0f, Yaw, 0f);
            Vector3 Pivot = Target.position + Vector3.up * PivotHeight + YawRotation * Vector3.right * Shoulder;
            return Pivot - Quaternion.Euler(Pitch, Yaw, 0f) * Vector3.forward * Distance;
        }
    }
}
