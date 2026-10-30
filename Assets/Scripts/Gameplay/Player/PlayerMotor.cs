using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// CharacterController 기반 이동. 네트워크를 모른다. 소유자가 Tick을 호출하고, 결과 위치·회전은 NetworkTransform이 동기화한다.
    /// 이동 수치는 스파이크용 [임시] 값이며 전투 수치와 별개다.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [Header("이동 [임시]")]
        [SerializeField] private float WalkSpeed = 4f;
        [SerializeField] private float SprintSpeed = 7f;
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
        public float MaxSpeed => SprintSpeed;
        public bool bIsGrounded { get; private set; }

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

        /// <param name="MoveInput">카메라 기준 입력 (x: 우, y: 전).</param>
        /// <param name="CameraYawDegrees">이동 기준이 되는 카메라 Y 회전.</param>
        public void Tick(Vector2 MoveInput, bool bSprint, bool bJump, float CameraYawDegrees, float DeltaTime)
        {
            if (!Controller.enabled || DeltaTime <= 0f)
            {
                return;
            }

            bIsGrounded = Controller.isGrounded;

            Quaternion CameraYaw = Quaternion.Euler(0f, CameraYawDegrees, 0f);
            Vector3 WishDirection = CameraYaw * new Vector3(MoveInput.x, 0f, MoveInput.y);
            if (WishDirection.sqrMagnitude > 1f)
            {
                WishDirection.Normalize();
            }

            float TargetSpeed = bSprint ? SprintSpeed : WalkSpeed;
            PlanarVelocity = Vector3.MoveTowards(PlanarVelocity, WishDirection * TargetSpeed, Acceleration * DeltaTime);

            if (bIsGrounded && VerticalVelocity < 0f)
            {
                VerticalVelocity = GroundedStickVelocity;
            }

            if (bIsGrounded && bJump)
            {
                VerticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);
            }

            VerticalVelocity += Gravity * DeltaTime;

            if (WishDirection.sqrMagnitude > 0.0001f)
            {
                Quaternion TargetRotation = Quaternion.LookRotation(WishDirection, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, TargetRotation, RotationSpeedDegrees * DeltaTime);
            }

            Vector3 Motion = (PlanarVelocity + Vector3.up * VerticalVelocity) * DeltaTime;
            Controller.Move(Motion);
        }
    }
}
