using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// PlayerMotor 상태를 Animator 파라미터로 옮긴다. 소유자만 Tick을 호출하고, 원격에서는 NetworkAnimator가 파라미터를 받아 재생한다.
    /// 트리거를 쓰지 않는다 (NGO에서 트리거는 NetworkAnimator.SetTrigger로만 동기화되므로 Gameplay가 네트워크를 알아야 하게 된다).
    /// 점프/낙하는 bIsGrounded 불리언으로 표현한다.
    /// </summary>
    public sealed class PlayerAnimatorDriver : MonoBehaviour
    {
        public const string SpeedParameter = "Speed";
        public const string GroundedParameter = "bIsGrounded";

        private static readonly int SpeedHash = Animator.StringToHash(SpeedParameter);
        private static readonly int GroundedHash = Animator.StringToHash(GroundedParameter);

        [SerializeField] private Animator TargetAnimator;
        [SerializeField] private PlayerMotor Motor;
        [SerializeField] private float SpeedDampTime = 0.08f;

        public void Tick(float DeltaTime)
        {
            if (TargetAnimator == null || Motor == null)
            {
                return;
            }

            float NormalizedSpeed = Motor.MaxSpeed > 0f ? Motor.PlanarSpeed / Motor.MaxSpeed : 0f;
            TargetAnimator.SetFloat(SpeedHash, NormalizedSpeed, SpeedDampTime, DeltaTime);
            TargetAnimator.SetBool(GroundedHash, Motor.bIsGrounded);
        }
    }
}
