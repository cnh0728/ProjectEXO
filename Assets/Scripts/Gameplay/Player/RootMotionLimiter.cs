using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-04 추가] 루트 모션 적 앞 정지 계산 (DEC-029). 상태 없는 순수 함수라 EditMode로 검증한다.
    /// [2026-11-04 변경] DEC-030: 그 자리 정지 → 벽 슬라이드.
    /// [2026-11-04 변경] DEC-031: **정면은 정지, 사선만 슬라이드.** 벽 슬라이드만 쓰면 공격 클립의 작은 옆 성분이 남아
    /// 연타 중 적 둘레를 돌았다(시나리오 20 FAIL). 이동 방향과 적 방향의 각도가 정면 기준 각도 이내면 이동량 전체를 줄여 멈추고,
    /// 그보다 비스듬하면 적 방향 성분만 덜어 옆으로 비껴 지나가게 한다.
    /// </summary>
    public static class RootMotionLimiter
    {
        /// <param name="Delta">이번 프레임 수평 이동량(월드).</param>
        /// <param name="ToTarget">내 위치 → 대상 위치 (월드). 높이는 무시한다.</param>
        /// <param name="StopDistance">대상 중심까지 남겨 둘 수평 거리(m) = 벽 반지름.</param>
        /// <param name="CosHeadOnAngle">정면 기준 각도의 코사인. 이동 방향과 대상 방향 사이 각이 이보다 작으면(코사인이 크면) 정지, 크면 슬라이드.</param>
        public static Vector3 LimitTowardTarget(Vector3 Delta, Vector3 ToTarget, float StopDistance, float CosHeadOnAngle)
        {
            Delta.y = 0f;
            ToTarget.y = 0f;
            float Step = Delta.magnitude;
            float Distance = ToTarget.magnitude;
            if (Step < 0.00001f || Distance < 0.00001f)
            {
                return Delta;
            }

            Vector3 Direction = ToTarget / Distance;
            float Along = Vector3.Dot(Delta, Direction);
            float Allowed = Mathf.Max(0f, Distance - StopDistance);
            if (Along <= Allowed)
            {
                return Delta; // 멀어지거나, 벽에 닿기 전
            }

            if (Along / Step >= CosHeadOnAngle)
            {
                // 정면: 방향은 그대로 두고 크기만 줄여 정지 거리에서 멈춘다 (옆 성분도 함께 줄어 적 둘레를 돌지 않는다)
                return Delta * (Allowed / Along);
            }

            // 사선: 벽을 넘는 만큼의 적 방향 성분만 덜어 낸다 → 옆 성분은 그대로 (비껴 지나감)
            return Delta - Direction * (Along - Allowed);
        }
    }
}
