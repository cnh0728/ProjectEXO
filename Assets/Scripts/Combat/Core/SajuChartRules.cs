namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-11-07 추가] STEP 1 팔자 생성 규칙 (사주 스탯 기여 기획안 4장, DEC-050). 순수 함수.
    /// ① 기둥은 음양이 같은 글자끼리만 = 60갑자 번호 i → (천간 i mod 10, 지지 i mod 12).
    /// ② 월간 = 연간 + 월지로 자동 (4-4 표). ③ 시간 = 일간 + 시지로 자동 (4-5 표).
    /// 두 표는 고정된 사주 규칙이라 데이터가 아니라 식으로 두고, EditMode 테스트가 기획안 표 전체와 대조한다.
    /// </summary>
    public static class SajuChartRules
    {
        public const int SexagenaryCount = 60;
        public const int BranchCount = 12;
        public const int StemCount = 10;

        /// <summary>지지 → 오행 (기획안 4-2).</summary>
        public static EFiveElement GetElement(EEarthlyBranch Branch)
        {
            switch (Branch)
            {
                case EEarthlyBranch.In:
                case EEarthlyBranch.Myo: return EFiveElement.Wood;
                case EEarthlyBranch.Sa:
                case EEarthlyBranch.O: return EFiveElement.Fire;
                case EEarthlyBranch.Chuk:
                case EEarthlyBranch.Jin:
                case EEarthlyBranch.Mi:
                case EEarthlyBranch.Sul: return EFiveElement.Earth;
                case EEarthlyBranch.Sin:
                case EEarthlyBranch.Yu: return EFiveElement.Metal;
                case EEarthlyBranch.Ja:
                case EEarthlyBranch.Hae: return EFiveElement.Water;
                default: return EFiveElement.None;
            }
        }

        public static bool IsYang(EHeavenlyStem Stem) => ((int)Stem & 1) == 0;
        public static bool IsYang(EEarthlyBranch Branch) => ((int)Branch & 1) == 0;

        /// <summary>60갑자 번호(0 = 갑자 … 59 = 계해) → 기둥.</summary>
        public static void GetPillar(int SexagenaryIndex, out EHeavenlyStem Stem, out EEarthlyBranch Branch)
        {
            int Index = ((SexagenaryIndex % SexagenaryCount) + SexagenaryCount) % SexagenaryCount;
            Stem = (EHeavenlyStem)(Index % StemCount);
            Branch = (EEarthlyBranch)(Index % BranchCount);
        }

        /// <summary>규칙 ② 월간 (4-4 표). 寅월 천간 = 2 × (연간 mod 5) + 2, 이후 월마다 +1. 사주의 1년은 寅월에 시작.</summary>
        public static EHeavenlyStem GetMonthStem(EHeavenlyStem YearStem, EEarthlyBranch MonthBranch)
        {
            int InMonthStem = (2 * ((int)YearStem % 5) + 2) % StemCount;
            int MonthsFromIn = ((int)MonthBranch - (int)EEarthlyBranch.In + BranchCount) % BranchCount;
            return (EHeavenlyStem)((InMonthStem + MonthsFromIn) % StemCount);
        }

        /// <summary>규칙 ③ 시간 (4-5 표). 子시 천간 = 2 × (일간 mod 5), 이후 시마다 +1.</summary>
        public static EHeavenlyStem GetHourStem(EHeavenlyStem DayStem, EEarthlyBranch HourBranch)
        {
            int JaHourStem = (2 * ((int)DayStem % 5)) % StemCount;
            return (EHeavenlyStem)((JaHourStem + (int)HourBranch) % StemCount);
        }

        /// <summary>뽑힌 값 4개로 명식을 만든다 (4-6 생성 순서). 테스트·저장 복원·전수 계산용.</summary>
        public static FSajuChart Build(int YearSexagenaryIndex, EEarthlyBranch MonthBranch, int DaySexagenaryIndex, EEarthlyBranch HourBranch)
        {
            FSajuChart Chart = default;
            GetPillar(YearSexagenaryIndex, out Chart.YearStem, out Chart.YearBranch);
            Chart.MonthBranch = MonthBranch;
            Chart.MonthStem = GetMonthStem(Chart.YearStem, MonthBranch);
            GetPillar(DaySexagenaryIndex, out Chart.DayStem, out Chart.DayBranch);
            Chart.HourBranch = HourBranch;
            Chart.HourStem = GetHourStem(Chart.DayStem, HourBranch);
            return Chart;
        }

        /// <summary>
        /// 무작위 명식 (4-6). 연주·일주는 60갑자, 월지·시지는 12지지에서 같은 확률로 뽑는다. 가능한 명식 60 × 12 × 60 × 12 = 518,400.
        /// 난수 주체·시드는 호출자가 정한다 (판정 주체·동기화는 기획안 11-2 "개발 재량", 아직 미연결).
        /// </summary>
        public static FSajuChart Generate(System.Random Random)
        {
            return Build(Random.Next(SexagenaryCount), (EEarthlyBranch)Random.Next(BranchCount),
                Random.Next(SexagenaryCount), (EEarthlyBranch)Random.Next(BranchCount));
        }

        /// <summary>실제 사주에서 나올 수 있는 명식인가 (음양 짝·월간·시간 규칙). 저장·수신 값 검증용.</summary>
        public static bool IsValid(in FSajuChart Chart)
        {
            return (int)Chart.YearStem < StemCount && (int)Chart.MonthStem < StemCount && (int)Chart.DayStem < StemCount && (int)Chart.HourStem < StemCount
                && (int)Chart.YearBranch < BranchCount && (int)Chart.MonthBranch < BranchCount && (int)Chart.DayBranch < BranchCount && (int)Chart.HourBranch < BranchCount
                && IsYang(Chart.YearStem) == IsYang(Chart.YearBranch)
                && IsYang(Chart.DayStem) == IsYang(Chart.DayBranch)
                && Chart.MonthStem == GetMonthStem(Chart.YearStem, Chart.MonthBranch)
                && Chart.HourStem == GetHourStem(Chart.DayStem, Chart.HourBranch);
        }
    }
}
