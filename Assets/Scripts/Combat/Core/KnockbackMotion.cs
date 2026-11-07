namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-11-07 추가] 넉백 이동 곡선 (DEC-051). 순수 함수. 플레이어(피격)·적(피격) 양쪽이 같은 곡선을 쓴다.
    /// 시작에서 빠르고 끝으로 갈수록 느려지는 선형 감속이며, <see cref="ComputeSpeed"/>를 0~Duration 동안 적분하면 정확히 Distance가 된다
    /// (회피 대시와 같은 형태: v(t) = 2·D/T · (1 − t/T)).
    /// </summary>
    public static class KnockbackMotion
    {
        /// <summary>넉백이 아직 진행 중인지. 거리·시간이 0 이하이면 즉시 끝난 것으로 본다.</summary>
        public static bool IsActive(float Distance, float Duration, float Elapsed)
        {
            return Distance > 0f && Duration > 0f && Elapsed >= 0f && Elapsed < Duration;
        }

        /// <summary>경과 시각의 수평 속력(m/s). 범위 밖이면 0.</summary>
        public static float ComputeSpeed(float Distance, float Duration, float Elapsed)
        {
            if (!IsActive(Distance, Duration, Elapsed))
            {
                return 0f;
            }

            float Progress = Elapsed / Duration;
            return 2f * Distance / Duration * (1f - Progress);
        }
    }
}
