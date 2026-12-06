using System;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public struct FMotorInput
    {
        public Vector2 Move;
        public bool bJump;
        public float CameraYawDegrees;
        public bool bLockMovement;
        public bool bUseDash;
        public Vector3 DashVelocity;
        public bool bUseRootMotion;
        public Vector3 RootMotionDelta;
        public bool bHasFacingTarget;
        public Vector3 FacingTargetPosition;
    }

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

        public float PlanarSpeed => PlanarVelocity.magnitude;
        public Vector3 CurrentPlanarVelocity => PlanarVelocity;
        public float MaxSpeed => MoveSpeed;
        public bool bIsGrounded { get; private set; }
        public event Action Jumped;
        public event Action<float> Landed;

        private float AirTime;

        private void Awake()
        {
            Controller = GetComponent<CharacterController>();
        }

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
            // Each peer loads the floor (art scene) on its own; gravity before that drops the character through the world.
            if (!Controller.enabled || DeltaTime <= 0f || !LevelSceneLoader.bAllReady)
            {
                return;
            }

            bool bWasGrounded = bIsGrounded;
            bIsGrounded = Controller.isGrounded;
            if (!bIsGrounded)
            {
                AirTime += DeltaTime;
            }
            else
            {
                if (!bWasGrounded) Landed?.Invoke(AirTime);
                AirTime = 0f;
            }

            Quaternion CameraYaw = Quaternion.Euler(0f, Input.CameraYawDegrees, 0f);
            Vector3 WishDirection = Input.bLockMovement ? Vector3.zero : CameraYaw * new Vector3(Input.Move.x, 0f, Input.Move.y);
            if (WishDirection.sqrMagnitude > 1f)
            {
                WishDirection.Normalize();
            }

            if (Input.bUseRootMotion)
            {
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
                Jumped?.Invoke();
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
            Motion = BossArena.ClampPlayerMotion(transform.position, Motion);
            Controller.Move(Motion);
        }
    }
}
