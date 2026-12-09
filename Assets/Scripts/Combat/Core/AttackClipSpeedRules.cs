namespace ProjectEXO.Combat.Core
{
    // 공격 클립 재생 속도 구간: 준비동작(느림) → 보통 → 중간 느린 구간 → 보통. 보통 배속은 남은 클립을 남은 시간에 맞춘다.
    public static class AttackClipSpeedRules
    {
        public const int Lead = 0;
        public const int Normal = 1;
        public const int Slow = 2;

        public static float GetNormalSpeed(float ClipLength, float TotalSeconds, float LeadClip, float LeadSeconds, float SlowClip, float SlowSeconds)
        {
            float RestClip = ClipLength - LeadClip - SlowClip;
            float RestSeconds = TotalSeconds - LeadSeconds - SlowSeconds;
            return RestClip > 0f && RestSeconds > 0f ? RestClip / RestSeconds : 0f;
        }

        public static float GetSlowStart(float LeadClip, float LeadSeconds, float SlowClipStart, float NormalSpeed)
        {
            return LeadSeconds + (SlowClipStart - LeadClip) / NormalSpeed;
        }

        public static int GetSegment(float Elapsed, float LeadSeconds, float SlowStart, float SlowSeconds)
        {
            if (Elapsed < LeadSeconds)
            {
                return Lead;
            }

            return Elapsed >= SlowStart && Elapsed < SlowStart + SlowSeconds ? Slow : Normal;
        }
    }
}
