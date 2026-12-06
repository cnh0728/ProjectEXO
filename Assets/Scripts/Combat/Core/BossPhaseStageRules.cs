namespace ProjectEXO.Combat.Core
{
    // 페이즈 전환 동안 전장을 옮기는 보스(미니보스 1: 경회루 → 연못)의 시점 규칙. 호스트가 쓴다.
    public static class BossPhaseStageRules
    {
        public static FBossPhaseConfig GetEnteredPhase(BossRuleState S, FBossRuleConfig Cfg)
        {
            int Index = S.Phase - 1;
            return Cfg != null && Cfg.Phases != null && Index >= 0 && Index < Cfg.Phases.Length ? Cfg.Phases[Index] : null;
        }

        public static bool IsSeen(int SeenMask, int Phase) => Phase > 0 && Phase < 32 && (SeenMask & (1 << Phase)) != 0;

        public static int MarkSeen(int SeenMask, int Phase) => Phase > 0 && Phase < 32 ? SeenMask | (1 << Phase) : SeenMask;

        // 재도전이면 전환 첫 순간에 옮긴다 (짧은 전환 안에 들어가게)
        public static float GetRelocateSeconds(FBossPhaseConfig Phase, bool bRetry)
        {
            if (Phase == null || Phase.RelocateSeconds < 0f) return -1f;
            return bRetry && Phase.RetryTransitionDuration >= 0f ? 0f : Phase.RelocateSeconds;
        }

        public static bool IsRelocateDue(float RelocateSeconds, float SinceBegin, bool bSkipAgreed)
        {
            return RelocateSeconds >= 0f && (bSkipAgreed || SinceBegin >= RelocateSeconds);
        }

        public static bool IsSkippable(FBossPhaseConfig Phase) => Phase != null && Phase.SkipAllowedAfter >= 0f;

        public static bool CanSkip(FBossPhaseConfig Phase, float SinceBegin)
        {
            return IsSkippable(Phase) && SinceBegin >= Phase.SkipAllowedAfter;
        }

        // 이미 더 짧으면 그대로 둔다. 다음 TickPhase가 끝을 알린다
        public static void LimitTransition(BossRuleState S, float Now, float Seconds)
        {
            if (!S.bPhaseTransitioning) return;
            float Until = Now + (Seconds > 0f ? Seconds : 0f);
            if (Until < S.PhaseTransitionUntil) S.PhaseTransitionUntil = Until;
        }

        // 재도전·건너뛰기는 달리기·뛰어들기 없이 도착 지점으로 바로 옮긴다
        public static bool UsesRunOut(FBossPhaseConfig Phase, bool bRetry)
        {
            return !bRetry && Phase != null && Phase.RelocateSeconds >= 0f && Phase.PlayerRunOutSeconds >= 0f;
        }

        public static bool UsesBossLeap(FBossPhaseConfig Phase, bool bRetry)
        {
            return !bRetry && Phase != null && Phase.RelocateSeconds >= 0f && Phase.BossLeapSeconds >= 0f && Phase.BossLeapDuration > 0f;
        }

        // 0 = 뛰어내릴 지점, 1 = 도착 지점. 시작 전 음수
        public static float GetLeapProgress(FBossPhaseConfig Phase, float SinceBegin)
        {
            if (Phase == null || Phase.BossLeapDuration <= 0f) return 1f;
            float T = (SinceBegin - Phase.BossLeapSeconds) / Phase.BossLeapDuration;
            return T < 0f ? T : T > 1f ? 1f : T;
        }

        // 두 지점을 잇는 직선 위로 더하는 높이 (포물선, 가운데에서 Height)
        public static float GetLeapArcHeight(float Height, float Progress)
        {
            if (Progress <= 0f || Progress >= 1f) return 0f;
            return 4f * Height * Progress * (1f - Progress);
        }

        public static bool Validate(FBossPhaseConfig Phase, out string Error)
        {
            Error = null;
            if (Phase == null) return true;
            if (Phase.PlayerRunOutSeconds >= 0f && Phase.RelocateSeconds >= 0f && Phase.PlayerRunOutSeconds >= Phase.RelocateSeconds)
            {
                Error = "달려 나가기 시각이 전장 이동 시각보다 늦다";
                return false;
            }

            if (Phase.BossLeapSeconds >= 0f && (Phase.BossLeapSeconds < Phase.RelocateSeconds || Phase.BossLeapSeconds + Phase.BossLeapDuration > Phase.TransitionDuration))
            {
                Error = "보스 뛰어들기는 전장 이동 뒤에 시작해 전환이 끝나기 전에 착지해야 한다";
                return false;
            }

            if (Phase.RelocateSeconds >= 0f && Phase.RelocateSeconds >= Phase.TransitionDuration)
            {
                Error = "전장 이동 시각이 전환 길이보다 늦다 (전환이 끝나기 전에 옮겨야 한다)";
                return false;
            }

            if (Phase.SkipAllowedAfter >= Phase.TransitionDuration && Phase.SkipAllowedAfter >= 0f)
            {
                Error = "건너뛰기 허용 시각이 전환 길이보다 늦다";
                return false;
            }

            if (Phase.RetryTransitionDuration > Phase.TransitionDuration)
            {
                Error = "재도전 전환 길이가 전체 전환 길이보다 길다";
                return false;
            }

            return true;
        }
    }
}
