namespace ProjectEXO.Combat.Core
{
    public static class SajuRules
    {
        public static int ComputeJulianDayNumber(int Year, int Month, int Day)
        {
            int A = (14 - Month) / 12;
            int Y = Year + 4800 - A;
            int M = Month + 12 * A - 3;
            return Day + (153 * M + 2) / 5 + 365 * Y + Y / 4 - Y / 100 + Y / 400 - 32045;
        }

        public static EHeavenlyStem ComputeDayStem(int Year, int Month, int Day)
        {
            int Index = (ComputeJulianDayNumber(Year, Month, Day) + 9) % 10;
            if (Index < 0)
            {
                Index += 10;
            }

            return (EHeavenlyStem)Index;
        }

        public static EFiveElement GetElement(EHeavenlyStem Stem)
        {
            switch ((int)Stem / 2)
            {
                case 0: return EFiveElement.Wood;
                case 1: return EFiveElement.Fire;
                case 2: return EFiveElement.Earth;
                case 3: return EFiveElement.Metal;
                case 4: return EFiveElement.Water;
                default: return EFiveElement.None;
            }
        }

        public static EFiveElement ComputeElement(int Year, int Month, int Day)
        {
            return GetElement(ComputeDayStem(Year, Month, Day));
        }

        public static EPlayerSkill GetPrimarySkill(EFiveElement Element)
        {
            switch (Element)
            {
                case EFiveElement.Wood: return EPlayerSkill.LightAttack;
                case EFiveElement.Fire: return EPlayerSkill.HeavyAttack;
                case EFiveElement.Earth: return EPlayerSkill.Ranged;
                case EFiveElement.Metal: return EPlayerSkill.Counter;
                case EFiveElement.Water: return EPlayerSkill.DodgeAttack;
                default: return EPlayerSkill.None;
            }
        }

        public static bool IsPrimarySkill(EFiveElement Element, EPlayerSkill Skill)
        {
            return Skill != EPlayerSkill.None && GetPrimarySkill(Element) == Skill;
        }

        public static EFiveElement ResolvePrimaryElement(in FFiveElementValues SkillMultipliers, EFiveElement DayElement, float TieTolerance)
        {
            if (DayElement == EFiveElement.None)
            {
                return EFiveElement.None;
            }

            EFiveElement Best = EFiveElement.Wood;
            float BestValue = SkillMultipliers.Get(Best);
            for (int E = (int)EFiveElement.Fire; E <= (int)EFiveElement.Water; E++)
            {
                float Value = SkillMultipliers.Get((EFiveElement)E);
                if (Value > BestValue)
                {
                    Best = (EFiveElement)E;
                    BestValue = Value;
                }
            }

            return SkillMultipliers.Get(DayElement) >= BestValue - TieTolerance ? DayElement : Best;
        }

        public static EPlayerSkill ResolvePrimarySkill(in FFiveElementValues SkillMultipliers, EFiveElement DayElement, float TieTolerance)
        {
            return GetPrimarySkill(ResolvePrimaryElement(SkillMultipliers, DayElement, TieTolerance));
        }

    }
}
