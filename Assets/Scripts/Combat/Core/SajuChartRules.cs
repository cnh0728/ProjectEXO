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

        // [2026-11-11 추가] 명식 출처 절충안 (개발자 지시): 일주(본명)만 양력 생년월일로 계산하고 연·월·시주(이번 생의 운)는 무작위.
        // 절기 테이블이 필요한 연주·월주 계산은 v1에서 하지 않는다. 음력 입력도 v1 제외.

        /// <summary>
        /// 60갑자 번호에 더하는 율리우스 일수 보정값. 기준: 1900-01-01(JDN 2415021) = 甲戌(10) → (2415021 + 49) mod 60 = 10.
        /// 일간만 보면 <see cref="SajuRules.ComputeDayStem"/>의 (JDN + 9) mod 10과 같은 값이다 (49 mod 10 = 9).
        /// </summary>
        public const int DayPillarJulianOffset = 49;

        /// <summary>양력(그레고리력)에 실제로 있는 날짜인가 (2/30, 평년 2/29 등 차단). 입력 가능한 연도 범위는 UI 쪽 정책이다.</summary>
        public static bool IsValidSolarDate(int Year, int Month, int Day)
        {
            if (Year < 1 || Month < 1 || Month > 12 || Day < 1)
            {
                return false;
            }

            return Day <= GetDaysInSolarMonth(Year, Month);
        }

        /// <summary>양력 그 달의 날 수. 일 드롭다운 항목 수에도 쓴다.</summary>
        public static int GetDaysInSolarMonth(int Year, int Month)
        {
            switch (Month)
            {
                case 2:
                    bool bLeap = (Year % 4 == 0 && Year % 100 != 0) || Year % 400 == 0;
                    return bLeap ? 29 : 28;
                case 4:
                case 6:
                case 9:
                case 11: return 30;
                default: return 31;
            }
        }

        /// <summary>
        /// 양력 생년월일 → 일주의 60갑자 번호 (0 = 갑자 … 59 = 계해). 검증: 1900-01-01 → 甲戌(10), 2000-01-01 → 戊午(54).
        /// 날짜 경계는 자정이다 (23시대 출생을 다음 날로 넘기지 않음 — 시각은 입력받지 않는다).
        /// 호출 전에 <see cref="IsValidSolarDate"/>로 검사한다.
        /// </summary>
        public static int ComputeDaySexagenaryIndex(int Year, int Month, int Day)
        {
            int Index = (SajuRules.ComputeJulianDayNumber(Year, Month, Day) + DayPillarJulianOffset) % SexagenaryCount;
            return Index < 0 ? Index + SexagenaryCount : Index;
        }

        /// <summary>
        /// 일주(본명)는 고정하고 연주·월지·시지만 무작위로 뽑는다. 월간·시간은 규칙 ②③으로 자동이라 항상 유효한 명식이다.
        /// 가능한 명식 60 × 12 × 12 = 8,640 (일주 하나당). 생년월일 미입력이면 <see cref="Generate"/>(전부 무작위)를 쓴다.
        /// </summary>
        public static FSajuChart GenerateWithDayPillar(System.Random Random, int DaySexagenaryIndex)
        {
            return Build(Random.Next(SexagenaryCount), (EEarthlyBranch)Random.Next(BranchCount),
                DaySexagenaryIndex, (EEarthlyBranch)Random.Next(BranchCount));
        }

        // [2026-11-11 추가] 명식 전송·저장 형식 (DEC-059 ⑥, 개발자 승인: NetworkPlayer 8바이트·스냅샷). 배율은 명식에서 다시 계산하므로 넣지 않는다.
        // 글자 하나 4비트 × 8자리(ESajuPosition 순서) = 비트 0~31, 비트 32 = 일주가 생년월일에서 왔는가("본명" 표시용). 나머지 비트는 0이어야 한다.
        // 0은 "명식 없음"이다 (모든 글자가 0인 명식은 월간 규칙에 어긋나 유효하지 않다).
        private const int PackedBitsPerCharacter = 4;
        private const int PackedBirthDayPillarBit = 32;
        private const ulong PackedKnownBits = (1UL << (PackedBirthDayPillarBit + 1)) - 1UL;

        /// <summary>명식 + "본명" 표시 → 8바이트 값. 형식은 저장 파일에 들어가므로 비트 배치를 바꾸지 않는다.</summary>
        public static ulong Pack(in FSajuChart Chart, bool bBirthDayPillar)
        {
            ulong Packed = (ulong)Chart.YearStem
                | (ulong)Chart.YearBranch << (PackedBitsPerCharacter * (int)ESajuPosition.YearBranch)
                | (ulong)Chart.MonthStem << (PackedBitsPerCharacter * (int)ESajuPosition.MonthStem)
                | (ulong)Chart.MonthBranch << (PackedBitsPerCharacter * (int)ESajuPosition.MonthBranch)
                | (ulong)Chart.DayStem << (PackedBitsPerCharacter * (int)ESajuPosition.DayStem)
                | (ulong)Chart.DayBranch << (PackedBitsPerCharacter * (int)ESajuPosition.DayBranch)
                | (ulong)Chart.HourStem << (PackedBitsPerCharacter * (int)ESajuPosition.HourStem)
                | (ulong)Chart.HourBranch << (PackedBitsPerCharacter * (int)ESajuPosition.HourBranch);
            return bBirthDayPillar ? Packed | 1UL << PackedBirthDayPillarBit : Packed;
        }

        /// <summary>
        /// 8바이트 값 → 명식. 알 수 없는 비트가 켜져 있거나 <see cref="IsValid"/>가 아니면 false (호스트의 수신 값 검증·저장 복원에 쓴다).
        /// 실패하면 <paramref name="Chart"/>는 default다.
        /// </summary>
        public static bool TryUnpack(ulong Packed, out FSajuChart Chart, out bool bBirthDayPillar)
        {
            Chart = default;
            bBirthDayPillar = false;
            if (Packed == 0UL || (Packed & ~PackedKnownBits) != 0UL)
            {
                return false;
            }

            FSajuChart Unpacked;
            Unpacked.YearStem = (EHeavenlyStem)UnpackCharacter(Packed, ESajuPosition.YearStem);
            Unpacked.YearBranch = (EEarthlyBranch)UnpackCharacter(Packed, ESajuPosition.YearBranch);
            Unpacked.MonthStem = (EHeavenlyStem)UnpackCharacter(Packed, ESajuPosition.MonthStem);
            Unpacked.MonthBranch = (EEarthlyBranch)UnpackCharacter(Packed, ESajuPosition.MonthBranch);
            Unpacked.DayStem = (EHeavenlyStem)UnpackCharacter(Packed, ESajuPosition.DayStem);
            Unpacked.DayBranch = (EEarthlyBranch)UnpackCharacter(Packed, ESajuPosition.DayBranch);
            Unpacked.HourStem = (EHeavenlyStem)UnpackCharacter(Packed, ESajuPosition.HourStem);
            Unpacked.HourBranch = (EEarthlyBranch)UnpackCharacter(Packed, ESajuPosition.HourBranch);
            if (!IsValid(Unpacked))
            {
                return false;
            }

            Chart = Unpacked;
            bBirthDayPillar = (Packed & 1UL << PackedBirthDayPillarBit) != 0UL;
            return true;
        }

        private static int UnpackCharacter(ulong Packed, ESajuPosition Position)
        {
            return (int)(Packed >> (PackedBitsPerCharacter * (int)Position)) & 0xF;
        }

        /// <summary>
        /// [2026-11-11 추가] 명식 8글자(일간 포함) 가운데 이 오행인 글자 수. 사주 화면의 오행 분포 표시용 (개발자 지시).
        /// 배율 계산(<see cref="SajuStatCalculator"/>)은 일간을 뺀 7글자에 위치 가중치를 쓰므로 이 개수와는 다른 값이다.
        /// </summary>
        public static int CountElement(in FSajuChart Chart, EFiveElement Element)
        {
            int Count = 0;
            for (int Position = (int)ESajuPosition.YearStem; Position <= (int)ESajuPosition.HourBranch; Position++)
            {
                if (Chart.GetElementAt((ESajuPosition)Position) == Element)
                {
                    Count++;
                }
            }

            return Count;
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
