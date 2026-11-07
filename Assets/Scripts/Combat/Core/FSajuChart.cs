namespace ProjectEXO.Combat.Core
{
    /// <summary>[2026-11-07 추가] 명식의 글자 자리 8개 (기획안 3장 "글자 위치 부르는 법"). 일간(DayStem)은 "나".</summary>
    public enum ESajuPosition : byte
    {
        YearStem = 0,    // 연간
        YearBranch = 1,  // 연지
        MonthStem = 2,   // 월간
        MonthBranch = 3, // 월지
        DayStem = 4,     // 일간 (나)
        DayBranch = 5,   // 일지
        HourStem = 6,    // 시간 (시주의 천간)
        HourBranch = 7   // 시지
    }

    /// <summary>
    /// [2026-11-07 추가] 명식 = 기둥 4개 × (천간, 지지) = 8글자 (기획안 4-1, DEC-050).
    /// 값 타입 8바이트. 배율은 명식으로 항상 같은 결과가 나오므로 저장·전송은 이 8글자만 하면 된다 (기획안 11-2).
    /// 만드는 방법은 <see cref="SajuChartRules"/>.
    /// </summary>
    [System.Serializable]
    public struct FSajuChart
    {
        public EHeavenlyStem YearStem;
        public EEarthlyBranch YearBranch;
        public EHeavenlyStem MonthStem;
        public EEarthlyBranch MonthBranch;
        public EHeavenlyStem DayStem;
        public EEarthlyBranch DayBranch;
        public EHeavenlyStem HourStem;
        public EEarthlyBranch HourBranch;

        /// <summary>일간 오행. 주스킬을 정한다.</summary>
        public EFiveElement DayMasterElement => SajuRules.GetElement(DayStem);

        /// <summary>자리의 글자 오행.</summary>
        public EFiveElement GetElementAt(ESajuPosition Position)
        {
            switch (Position)
            {
                case ESajuPosition.YearStem: return SajuRules.GetElement(YearStem);
                case ESajuPosition.YearBranch: return SajuChartRules.GetElement(YearBranch);
                case ESajuPosition.MonthStem: return SajuRules.GetElement(MonthStem);
                case ESajuPosition.MonthBranch: return SajuChartRules.GetElement(MonthBranch);
                case ESajuPosition.DayStem: return SajuRules.GetElement(DayStem);
                case ESajuPosition.DayBranch: return SajuChartRules.GetElement(DayBranch);
                case ESajuPosition.HourStem: return SajuRules.GetElement(HourStem);
                case ESajuPosition.HourBranch: return SajuChartRules.GetElement(HourBranch);
                default: return EFiveElement.None;
            }
        }

        public override string ToString()
        {
            // 화면 관례 순서: 시주 / 일주 / 월주 / 연주 (기획안 4-8)
            return $"{HourStem}{HourBranch} / {DayStem}{DayBranch} / {MonthStem}{MonthBranch} / {YearStem}{YearBranch}";
        }
    }
}
