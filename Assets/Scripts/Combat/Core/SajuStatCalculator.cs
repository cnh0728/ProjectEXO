using System;

namespace ProjectEXO.Combat.Core
{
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

    [Serializable]
    public struct FSajuChannelCoefficients
    {
        public float BaseValue;
        public float ContributionUnit;
        public float StrengthBaseBonus;
        public float StrengthCoefficient;
        public float OvercomePenalty;
        public float AbsencePenalty;
        public float MinValue;
        public bool bHasMaxValue;
        public float MaxValue;

        public static FSajuChannelCoefficients SkillDamageDefault => new FSajuChannelCoefficients
        {
            BaseValue = 0.95f, ContributionUnit = 0.13f, StrengthBaseBonus = 0.50f, StrengthCoefficient = 0.02f,
            OvercomePenalty = 0.08f, AbsencePenalty = 0.05f, MinValue = 0.1f, bHasMaxValue = false, MaxValue = 0f
        };
    }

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

    public static class SajuStatCalculator
    {
        private static readonly ESajuPosition[] OtherPositions =
        {
            ESajuPosition.YearStem, ESajuPosition.YearBranch, ESajuPosition.MonthStem, ESajuPosition.MonthBranch,
            ESajuPosition.DayBranch, ESajuPosition.HourStem, ESajuPosition.HourBranch
        };

        public static EFiveElement GetGenerated(EFiveElement Element)
        {
            if (Element == EFiveElement.None) return EFiveElement.None;
            return (EFiveElement)((int)Element % 5 + 1);
        }

        public static EFiveElement GetOvercome(EFiveElement Element)
        {
            return GetGenerated(GetGenerated(Element));
        }

        public static bool IsSupporting(EFiveElement Element, EFiveElement DayMaster)
        {
            return Element != EFiveElement.None && (Element == DayMaster || GetGenerated(Element) == DayMaster);
        }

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

        public static FFiveElementValues Compute(in FSajuChart Chart, in FSajuPositionWeights Weights, in FSajuChannelCoefficients Coefficients)
        {
            return Compute(Chart, Weights, Coefficients, default);
        }

        public static FFiveElementValues Compute(in FSajuChart Chart, in FSajuPositionWeights Weights, in FSajuChannelCoefficients Coefficients, in FFiveElementValues VirtualLetters)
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

                Result.Add(Element, Coefficients.ContributionUnit * Weight);
                PresentMask |= 1 << (int)Element;

                if (IsSupporting(Element, DayMaster)) SupportWeightSum += Weight;

                Penalty.Add(GetOvercome(Element), Coefficients.OvercomePenalty * Weight);
            }

            for (int E = (int)EFiveElement.Wood; E <= (int)EFiveElement.Water; E++)
            {
                EFiveElement Element = (EFiveElement)E;
                float Weight = VirtualLetters.Get(Element);
                if (Weight <= 0f) continue;
                Result.Add(Element, Coefficients.ContributionUnit * Weight);
                PresentMask |= 1 << E;
                if (IsSupporting(Element, DayMaster)) SupportWeightSum += Weight;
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
                    if ((PresentMask & (1 << E)) == 0) Total += Coefficients.AbsencePenalty;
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
