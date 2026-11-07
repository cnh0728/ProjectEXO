using System;

namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-11-07 추가] 궁위 거리 위치 가중치 (기획안 5-3·7-2, DEC-050). 일간은 규칙 ①에서 빠지므로 7자리만 있다.
    /// 값의 출처는 DA_SajuStat 에셋 하나다. 아래 기본값은 에셋이 새로 만들어질 때의 기획안 1차 값.
    /// </summary>
    [Serializable]
    public struct FSajuPositionWeights
    {
        public float YearStem;
        public float YearBranch;
        public float MonthStem;
        public float MonthBranch;
        public float DayBranch;
        public float HourStem;
        public float HourBranch;

        public static FSajuPositionWeights Default => new FSajuPositionWeights
        {
            YearStem = 0.6f, YearBranch = 0.6f, MonthStem = 1.0f, MonthBranch = 1.5f, DayBranch = 1.3f, HourStem = 1.0f, HourBranch = 0.8f
        };

        /// <summary>일간(DayStem)은 0.</summary>
        public float Get(ESajuPosition Position)
        {
            switch (Position)
            {
                case ESajuPosition.YearStem: return YearStem;
                case ESajuPosition.YearBranch: return YearBranch;
                case ESajuPosition.MonthStem: return MonthStem;
                case ESajuPosition.MonthBranch: return MonthBranch;
                case ESajuPosition.DayBranch: return DayBranch;
                case ESajuPosition.HourStem: return HourStem;
                case ESajuPosition.HourBranch: return HourBranch;
                default: return 0f;
            }
        }
    }

    /// <summary>
    /// [2026-11-07 추가] 산출 채널 하나의 계수 (기획안 7-1, DEC-050). 지금 채널은 "스킬 피해 배율" 하나지만,
    /// 최대 체력·최대 기력 등 다른 스탯도 같은 계산 틀(기본 + ① − ③, 일간 오행만 + ②)에 계수만 다르게 넣는다 (기획안 11-1).
    /// </summary>
    [Serializable]
    public struct FSajuChannelCoefficients
    {
        /// <summary>5개 공통 시작값.</summary>
        public float BaseValue;
        /// <summary>규칙 ① 글자 기여 단위값 (× 위치 가중치, 그 글자 오행에 더함).</summary>
        public float ContributionUnit;
        /// <summary>규칙 ② 신강 기본 보너스 (일간 오행에만).</summary>
        public float StrengthBaseBonus;
        /// <summary>규칙 ② 신강 계수 (× 돕는 글자 위치 가중치 합).</summary>
        public float StrengthCoefficient;
        /// <summary>규칙 ③ 상극 감점 계수 (× 누르는 글자 위치 가중치, 일간 오행 제외).</summary>
        public float OvercomePenalty;
        /// <summary>규칙 ③ 결핍 감점 (그 오행 글자 0개, 일간 오행 제외).</summary>
        public float AbsencePenalty;
        /// <summary>하한.</summary>
        public float MinValue;
        /// <summary>상한 사용 여부 (기획안: 상한 없음).</summary>
        public bool bHasMaxValue;
        public float MaxValue;

        public static FSajuChannelCoefficients SkillDamageDefault => new FSajuChannelCoefficients
        {
            BaseValue = 0.95f, ContributionUnit = 0.13f, StrengthBaseBonus = 0.50f, StrengthCoefficient = 0.02f,
            OvercomePenalty = 0.08f, AbsencePenalty = 0.05f, MinValue = 0.1f, bHasMaxValue = false, MaxValue = 0f
        };
    }

    /// <summary>[2026-11-07 추가] 오행 5개에 값 하나씩 (할당 없는 값 타입).</summary>
    [Serializable]
    public struct FFiveElementValues
    {
        public float Wood;
        public float Fire;
        public float Earth;
        public float Metal;
        public float Water;

        public float Get(EFiveElement Element)
        {
            switch (Element)
            {
                case EFiveElement.Wood: return Wood;
                case EFiveElement.Fire: return Fire;
                case EFiveElement.Earth: return Earth;
                case EFiveElement.Metal: return Metal;
                case EFiveElement.Water: return Water;
                default: return 0f;
            }
        }

        public void Add(EFiveElement Element, float Value)
        {
            switch (Element)
            {
                case EFiveElement.Wood: Wood += Value; break;
                case EFiveElement.Fire: Fire += Value; break;
                case EFiveElement.Earth: Earth += Value; break;
                case EFiveElement.Metal: Metal += Value; break;
                case EFiveElement.Water: Water += Value; break;
            }
        }

        public void Set(EFiveElement Element, float Value)
        {
            Add(Element, Value - Get(Element));
        }
    }

    /// <summary>
    /// [2026-11-07 추가] STEP 2 산출 (사주 스탯 기여 기획안 5장, DEC-050). 순수 함수, 더하기·빼기만 쓴다.
    /// 결과는 오행별 값이다. 오행 → 대상(스킬 등) 대응은 데이터(<c>SajuStatData</c>)가 정한다.
    /// - 일간 오행(주스킬) = 기본 + ① + ② / 나머지 4개 = 기본 + ① − ③ / 마지막에 하한·상한.
    /// - 합(合)은 이번 버전 제외 (기획안 2-1).
    /// </summary>
    public static class SajuStatCalculator
    {
        /// <summary>일간을 뺀 7자리 (규칙 ①·②·③의 대상).</summary>
        private static readonly ESajuPosition[] OtherPositions =
        {
            ESajuPosition.YearStem, ESajuPosition.YearBranch, ESajuPosition.MonthStem, ESajuPosition.MonthBranch,
            ESajuPosition.DayBranch, ESajuPosition.HourStem, ESajuPosition.HourBranch
        };

        /// <summary>상생: 목 → 화 → 토 → 금 → 수 → 목. 이 오행이 생하는(낳는) 오행.</summary>
        public static EFiveElement GetGenerated(EFiveElement Element)
        {
            if (Element == EFiveElement.None) return EFiveElement.None;
            return (EFiveElement)((int)Element % 5 + 1);
        }

        /// <summary>상극: 목 → 토 → 수 → 화 → 금 → 목. 이 오행이 누르는(극하는) 오행 = 생하는 오행이 생하는 오행.</summary>
        public static EFiveElement GetOvercome(EFiveElement Element)
        {
            return GetGenerated(GetGenerated(Element));
        }

        /// <summary>일간을 돕는 오행인가 (같은 오행 또는 일간을 생하는 오행, 5-4).</summary>
        public static bool IsSupporting(EFiveElement Element, EFiveElement DayMaster)
        {
            return Element != EFiveElement.None && (Element == DayMaster || GetGenerated(Element) == DayMaster);
        }

        /// <summary>규칙 ②에 쓰는 "돕는 글자의 위치 가중치 합".</summary>
        public static float ComputeSupportWeightSum(in FSajuChart Chart, in FSajuPositionWeights Weights)
        {
            EFiveElement DayMaster = Chart.DayMasterElement;
            float Sum = 0f;
            for (int I = 0; I < OtherPositions.Length; I++)
            {
                if (IsSupporting(Chart.GetElementAt(OtherPositions[I]), DayMaster))
                {
                    Sum += Weights.Get(OtherPositions[I]);
                }
            }

            return Sum;
        }

        /// <summary>명식 → 오행별 값 (5-2 산출 순서).</summary>
        public static FFiveElementValues Compute(in FSajuChart Chart, in FSajuPositionWeights Weights, in FSajuChannelCoefficients Coefficients)
        {
            EFiveElement DayMaster = Chart.DayMasterElement;
            FFiveElementValues Result = new FFiveElementValues
            {
                Wood = Coefficients.BaseValue, Fire = Coefficients.BaseValue, Earth = Coefficients.BaseValue,
                Metal = Coefficients.BaseValue, Water = Coefficients.BaseValue
            };

            FFiveElementValues Penalty = default;
            float SupportWeightSum = 0f;
            int PresentMask = 0;

            for (int I = 0; I < OtherPositions.Length; I++)
            {
                EFiveElement Element = Chart.GetElementAt(OtherPositions[I]);
                if (Element == EFiveElement.None) continue;
                float Weight = Weights.Get(OtherPositions[I]);

                // ① 궁위 거리: 자기 오행에 더한다 (일간 오행 포함, 5개 모두)
                Result.Add(Element, Coefficients.ContributionUnit * Weight);
                PresentMask |= 1 << (int)Element;

                // ② 신강/신약: 돕는 글자 가중치 합
                if (IsSupporting(Element, DayMaster)) SupportWeightSum += Weight;

                // ③ 상극: 누르는 오행에서 뺀다 (일간 오행은 아래에서 제외)
                Penalty.Add(GetOvercome(Element), Coefficients.OvercomePenalty * Weight);
            }

            for (int E = (int)EFiveElement.Wood; E <= (int)EFiveElement.Water; E++)
            {
                EFiveElement Element = (EFiveElement)E;
                if (Element == DayMaster)
                {
                    Result.Add(Element, Coefficients.StrengthBaseBonus + Coefficients.StrengthCoefficient * SupportWeightSum);
                }
                else
                {
                    float Total = Penalty.Get(Element);
                    if ((PresentMask & (1 << E)) == 0) Total += Coefficients.AbsencePenalty; // ③ 결핍
                    Result.Add(Element, -Total);
                }

                float Value = Result.Get(Element);
                if (Value < Coefficients.MinValue) Value = Coefficients.MinValue;
                if (Coefficients.bHasMaxValue && Value > Coefficients.MaxValue) Value = Coefficients.MaxValue;
                Result.Set(Element, Value);
            }

            return Result;
        }
    }
}
