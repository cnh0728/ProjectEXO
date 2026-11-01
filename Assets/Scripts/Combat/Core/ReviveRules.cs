namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-11-01 추가] 동료 부활 게이지 규칙 (DEC-018). 순수 함수. 호스트가 매 프레임 사망자마다 호출한다.
    /// 거리 판정은 호출자가 하고(생존자 위치는 호스트가 복제본으로 안다) 여기서는 시간만 다룬다.
    /// </summary>
    public static class ReviveRules
    {
        public static bool IsInReviveRange(float SqrDistance, FReviveRuleConfig Config)
        {
            return SqrDistance <= Config.ReviveRadius * Config.ReviveRadius;
        }

        /// <summary>게이지(초 단위)를 한 프레임 진행한다. 반경 안이면 쌓이고, 밖이면 0으로 돌아가거나 줄어든다.</summary>
        public static float TickProgress(float Progress, bool bReviverInRange, float DeltaTime, FReviveRuleConfig Config)
        {
            if (DeltaTime < 0f) DeltaTime = 0f;
            if (Progress < 0f) Progress = 0f;

            if (bReviverInRange)
            {
                float Next = Progress + DeltaTime;
                return Next > Config.ReviveDuration ? Config.ReviveDuration : Next;
            }

            if (Config.bResetProgressWhenOutOfRange)
            {
                return 0f;
            }

            float Drained = Progress - DeltaTime * (Config.ProgressDrainMultiplier < 0f ? 0f : Config.ProgressDrainMultiplier);
            return Drained < 0f ? 0f : Drained;
        }

        public static bool IsComplete(float Progress, FReviveRuleConfig Config)
        {
            return Config.ReviveDuration <= 0f || Progress >= Config.ReviveDuration;
        }

        /// <summary>HUD용 0~1.</summary>
        public static float GetProgressRatio(float Progress, FReviveRuleConfig Config)
        {
            if (Config.ReviveDuration <= 0f) return 1f;
            float Ratio = Progress / Config.ReviveDuration;
            return Ratio < 0f ? 0f : (Ratio > 1f ? 1f : Ratio);
        }

        /// <summary>부활 직후 체력. 최소 1.</summary>
        public static float ComputeRevivedHealth(float MaxHealth, FReviveRuleConfig Config)
        {
            float Health = MaxHealth * Config.RevivedHealthRatio;
            if (Health > MaxHealth) Health = MaxHealth;
            return Health < 1f ? 1f : Health;
        }
    }

    /// <summary>[2026-11-01 추가] 파티(2인) 전멸·재시작 규칙 (DEC-018). 순수 함수.</summary>
    public static class PartyRules
    {
        /// <summary>접속한 플레이어가 1명 이상이고 전원 사망이면 전멸.</summary>
        public static bool IsPartyWiped(int AliveCount, int TotalCount)
        {
            return TotalCount > 0 && AliveCount <= 0;
        }

        /// <summary>전멸 확인 시각에서 재시작 시각을 구한다.</summary>
        public static double ComputeRespawnTime(double WipeTime, FReviveRuleConfig Config)
        {
            return WipeTime + (Config.PartyWipeRespawnDelay < 0f ? 0f : Config.PartyWipeRespawnDelay);
        }

        /// <summary>부활·재시작 때 물약 개수 (최대 개수로 리필).</summary>
        public static int ResolveConsumableCount(int CurrentCount, int Capacity, FReviveRuleConfig Config)
        {
            if (!Config.bRefillConsumablesOnRevive) return CurrentCount;
            return Capacity < 0 ? 0 : Capacity;
        }

        /// <summary>물약 회복량이 아직 정해지지 않았으면(0) 기본값.</summary>
        public static float ResolveConsumableHeal(float CurrentHeal, FReviveRuleConfig Config)
        {
            return CurrentHeal > 0f ? CurrentHeal : Config.DefaultConsumableHeal;
        }
    }
}
