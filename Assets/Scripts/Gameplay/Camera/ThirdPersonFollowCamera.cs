using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// 스파이크용 3인칭 추적 카메라. 로컬 플레이어만 대상으로 삼는다. Cinemachine 미설치 상태라 직접 구현했다.
    /// Look 입력은 커서가 잠겨 있을 때만 적용한다 (디버그 IMGUI와 충돌 방지).
    /// </summary>
    public sealed class ThirdPersonFollowCamera : MonoBehaviour
    {
        [SerializeField] private float Distance = 5f;
        [SerializeField] private float PivotHeight = 1.6f;
        [SerializeField] private float LookSensitivityDegreesPerUnit = 0.15f;
        [SerializeField] private float MinPitch = -30f;
        [SerializeField] private float MaxPitch = 60f;
        [SerializeField] private float FollowSharpness = 14f;

        private Transform Target;
        private PlayerInputReader InputReader;
        private float Yaw;
        private float Pitch = 15f;

        /// <summary>이동 방향 기준으로 쓰는 카메라 Y 회전.</summary>
        public float YawDegrees => Yaw;
        public bool bHasTarget => Target != null;

        public void SetTarget(Transform InTarget, PlayerInputReader InInputReader)
        {
            Target = InTarget;
            InputReader = InInputReader;
            if (Target != null)
            {
                Yaw = Target.eulerAngles.y;
                transform.position = ComputeDesiredPosition();
                transform.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            }
        }

        public void ClearTarget()
        {
            Target = null;
            InputReader = null;
        }

        private void LateUpdate()
        {
            if (Target == null)
            {
                return;
            }

            if (InputReader != null && InputReader.bIsInputEnabled && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 Look = InputReader.Look;
                Yaw += Look.x * LookSensitivityDegreesPerUnit;
                Pitch = Mathf.Clamp(Pitch - Look.y * LookSensitivityDegreesPerUnit, MinPitch, MaxPitch);
            }

            Quaternion Rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            float Blend = 1f - Mathf.Exp(-FollowSharpness * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, ComputeDesiredPosition(), Blend);
            transform.rotation = Rotation;
        }

        private Vector3 ComputeDesiredPosition()
        {
            Vector3 Pivot = Target.position + Vector3.up * PivotHeight;
            return Pivot - Quaternion.Euler(Pitch, Yaw, 0f) * Vector3.forward * Distance;
        }
    }
}
