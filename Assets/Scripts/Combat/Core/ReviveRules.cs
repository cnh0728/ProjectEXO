namespace ProjectEXO.Combat.Core
{
    // 동료 근접 부활 게이지 (DEC-176). 판정은 호스트가 한다.
    public static class ReviveRules
    {
        public static bool IsInRange(float SqrDistance, float Radius)
        {
            return Radius > 0f && SqrDistance <= Radius * Radius;
        }

        public static float TickProgress(float Progress, bool bAnyReviverInRange, float DeltaSeconds, float ReviveSeconds)
        {
            if (!bAnyReviverInRange) return 0f;
            if (ReviveSeconds <= 0f) return 1f;
            float Next = Progress + DeltaSeconds / ReviveSeconds;
            return Next > 1f ? 1f : (Next < 0f ? 0f : Next);
        }

        public static bool IsComplete(float Progress)
        {
            return Progress >= 1f;
        }

        // 동기화는 1% 단위 바이트로 보낸다.
        public static byte ToPercent(float Progress)
        {
            if (Progress <= 0f) return 0;
            if (Progress >= 1f) return 100;
            return (byte)(Progress * 100f);
        }

        public static float ReviveHealth(float MaxHealth, float Ratio)
        {
            float Clamped = Ratio <= 0f ? 0.01f : (Ratio > 1f ? 1f : Ratio);
            return MaxHealth * Clamped;
        }
    }
}
