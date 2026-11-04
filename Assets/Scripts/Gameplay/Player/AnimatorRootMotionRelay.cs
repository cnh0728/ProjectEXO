using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-03 추가] 상태별 루트 모션 (DEC-025). Animator와 같은 오브젝트(모델 자식)에 붙는다.
    /// OnAnimatorMove를 구현하므로 Animator가 모델을 직접 옮기지 않고("Handled by script"), 수평 이동량만 모아 둔다.
    /// 소유자의 PlayerCombatController가 동작별 설정에 따라 꺼내 PlayerMotor(CharacterController)로 넘긴다.
    /// 원격 피어는 꺼내지 않으므로 움직이지 않는다 (위치는 NetworkTransform이 맞춘다 → 이중 이동 없음).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class AnimatorRootMotionRelay : MonoBehaviour
    {
        private Animator TargetAnimator;
        private Vector3 AccumulatedDelta;

        private void Awake()
        {
            TargetAnimator = GetComponent<Animator>();
            // deltaPosition은 applyRootMotion이 켜져 있어야 계산된다. 실제 적용은 OnAnimatorMove가 막는다.
            TargetAnimator.applyRootMotion = true;
        }

        private void OnAnimatorMove()
        {
            Vector3 Delta = TargetAnimator.deltaPosition;
            Delta.y = 0f; // 높이는 포즈에 포함돼 있고 수직 이동은 중력·점프가 맡는다
            AccumulatedDelta += Delta;
        }

        /// <summary>마지막으로 꺼낸 뒤 쌓인 수평 이동량(월드)을 돌려주고 비운다.</summary>
        public Vector3 ConsumePlanarDelta()
        {
            Vector3 Result = AccumulatedDelta;
            AccumulatedDelta = Vector3.zero;
            return Result;
        }
    }
}
