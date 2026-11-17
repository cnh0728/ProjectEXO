using System;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>한 프레임의 이동 명령. 전투 컨트롤러가 상태에 맞춰 채운다.</summary>
    public struct FMotorInput
    {
        /// <summary>카메라 기준 이동 입력 (x: 우, y: 전).</summary>
        public Vector2 Move;
        public bool bJump;
        public float CameraYawDegrees;
        /// <summary>true면 이동 입력을 무시한다 (공격·피격 등). 중력은 계속 적용된다.</summary>
        public bool bLockMovement;
        /// <summary>true면 <see cref="DashVelocity"/>를 수평 속도로 강제한다 (회피).</summary>
        public bool bUseDash;
        public Vector3 DashVelocity;
        /// <summary>[2026-11-03 추가] true면 <see cref="RootMotionDelta"/>(이번 프레임 수평 이동량, 월드)를 그대로 옮긴다. 대시보다 우선 (DEC-025).</summary>
        public bool bUseRootMotion;
        public Vector3 RootMotionDelta;
        /// <summary>true면 이동 방향 대신 <see cref="FacingTargetPosition"/>을 바라본다 (락온 스트레이프, 공격 중 조준).</summary>
        public bool bHasFacingTarget;
        public Vector3 FacingTargetPosition;
    }

    /// <summary>
    /// CharacterController 기반 이동. 네트워크를 모른다. 소유자가 Tick을 호출하고, 결과 위치·회전은 NetworkTransform이 동기화한다.
    /// 달리기는 없다(개발자 결정). 이동 수치는 [임시]이며 전투 수치와 별개다.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [Header("이동 [임시]")]
        [SerializeField] private float MoveSpeed = 4f;
        [SerializeField] private float Acceleration = 24f;
        [SerializeField] private float RotationSpeedDegrees = 720f;

        [Header("점프·중력 [임시]")]
        [SerializeField] private float JumpHeight = 1.2f;
        [SerializeField] private float Gravity = -25f;
        [SerializeField] private float GroundedStickVelocity = -2f;

        private CharacterController Controller;
        private Vector3 PlanarVelocity;
        private float VerticalVelocity;

        /// <summary>수평 속력 (m/s). 애니메이션 파라미터의 입력이다.</summary>
        public float PlanarSpeed => PlanarVelocity.magnitude;
        /// <summary>[2026-11-06 추가] DEC-044: 월드 기준 수평 속도. 방향별 이동 애니메이션(MoveX/MoveY)의 입력이다.</summary>
        public Vector3 CurrentPlanarVelocity => PlanarVelocity;
        public float MaxSpeed => MoveSpeed;
        public bool bIsGrounded { get; private set; }
        /// <summary>[2026-11-02 추가] 점프가 실제로 시작된 프레임. 연출(PlayerFeedbackPlayer)이 듣는다.</summary>
        public event Action Jumped;

        private void Awake()
        {
            Controller = GetComponent<CharacterController>();
        }

        /// <summary>CharacterController는 transform 직접 변경을 무시하므로 끄고 옮긴 뒤 켠다.</summary>
        public void Teleport(Vector3 InPosition)
        {
            bool bWasEnabled = Controller.enabled;
            Controller.enabled = false;
            transform.position = InPosition;
            Controller.enabled = bWasEnabled;
            PlanarVelocity = Vector3.zero;
            VerticalVelocity = 0f;
        }

        public void Tick(in FMotorInput Input, float DeltaTime)
        {
            if (!Controller.enabled || DeltaTime <= 0f)
            {
                return;
            }

            bIsGrounded = Controller.isGrounded;

            Quaternion CameraYaw = Quaternion.Euler(0f, Input.CameraYawDegrees, 0f);
            Vector3 WishDirection = Input.bLockMovement ? Vector3.zero : CameraYaw * new Vector3(Input.Move.x, 0f, Input.Move.y);
            if (WishDirection.sqrMagnitude > 1f)
            {
                WishDirection.Normalize();
            }

            if (Input.bUseRootMotion)
            {
                // [2026-11-03 추가] 애니메이션 루트 이동을 CharacterController로 옮긴다 (벽·경사 충돌은 그대로 막힌다)
                Vector3 Delta = Input.RootMotionDelta;
                Delta.y = 0f;
                PlanarVelocity = Delta / DeltaTime;
            }
            else if (Input.bUseDash)
            {
                PlanarVelocity = Input.DashVelocity;
            }
            else
            {
                PlanarVelocity = Vector3.MoveTowards(PlanarVelocity, WishDirection * MoveSpeed, Acceleration * DeltaTime);
            }

            if (bIsGrounded && VerticalVelocity < 0f)
            {
                VerticalVelocity = GroundedStickVelocity;
            }

            if (bIsGrounded && Input.bJump && !Input.bLockMovement)
            {
                VerticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);
                Jumped?.Invoke(); // [2026-11-02 추가] 점프 연출 훅
            }

            VerticalVelocity += Gravity * DeltaTime;

            Vector3 FacingDirection = Vector3.zero;
            if (Input.bHasFacingTarget)
            {
                FacingDirection = Input.FacingTargetPosition - transform.position;
                FacingDirection.y = 0f;
            }
            else if (!Input.bLockMovement && WishDirection.sqrMagnitude > 0.0001f)
            {
                FacingDirection = WishDirection;
            }

            if (FacingDirection.sqrMagnitude > 0.0001f)
            {
                Quaternion TargetRotation = Quaternion.LookRotation(FacingDirection.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, TargetRotation, RotationSpeedDegrees * DeltaTime);
            }

            Vector3 Motion = (PlanarVelocity + Vector3.up * VerticalVelocity) * DeltaTime;
            // [2026-11-16 추가] DEC-066 6-B단계: 전투 중인 보스 구역 안에 있으면 구역 밖으로 나가는 이동을 자른다 (기획안 5-1 "보이지 않는 벽").
            // 잠긴 구역이 없으면 이동량이 그대로라 기존 동작과 같다. 회피·넉백·루트 모션도 이 경로를 지나므로 함께 막힌다.
            Motion = BossArena.ClampPlayerMotion(transform.position, Motion);
            Controller.Move(Motion);
        }
    }
}
