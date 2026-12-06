namespace ProjectEXO.Combat.Core
{
    // 페이즈 전환으로 무너지는 전장(미니보스 1: 경회루)을 무너진 모습으로 보일지. 각 피어가 동기화된 상태 값만으로 같은 답을 낸다.
    public static class BossArenaRuinRules
    {
        public static bool IsRuined(int CutStage, int RuinStage, bool bInPhaseChange, float SinceBegin, float SwapSeconds, bool bSeenBefore)
        {
            if (RuinStage <= 0 || CutStage < RuinStage) return false;
            if (CutStage > RuinStage || !bInPhaseChange || bSeenBefore) return true;
            // 첫 전환에서는 화면이 덮이는 전장 이동 순간에 바꾼다
            return SwapSeconds < 0f || SinceBegin >= SwapSeconds;
        }
    }
}
