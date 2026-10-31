namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-10-31 추가] 사주 연계 규칙 (Combat_Player.md §5, DEC-004·DEC-013). 순수 함수.
    /// 생년월일 → 일간(천간) → 오행 → 주스킬. 생년월일은 로컬에서만 쓰고 네트워크에는 오행만 보낸다 (§11-8).
    /// 일간 계산은 기획자 확정 전까지 양력 날짜 기준 임시식 `(JDN + 9) mod 10` (DEC-013, 시간 미사용).
    /// </summary>
    public static class SajuRules
    {
        /// <summary>양력(그레고리력) 날짜의 율리우스 일수 (정오 기준 정수).</summary>
        public static int ComputeJulianDayNumber(int Year, int Month, int Day)
        {
            int A = (14 - Month) / 12;
            int Y = Year + 4800 - A;
            int M = Month + 12 * A - 3;
            return Day + (153 * M + 2) / 5 + 365 * Y + Y / 4 - Y / 100 + Y / 400 - 32045;
        }

        /// <summary>[임시] 일간 = (JDN + 9) mod 10. 검증: 2000-01-01 → 무, 1900-01-01 → 갑, 2024-02-10 → 갑.</summary>
        public static EHeavenlyStem ComputeDayStem(int Year, int Month, int Day)
        {
            int Index = (ComputeJulianDayNumber(Year, Month, Day) + 9) % 10;
            if (Index < 0)
            {
                Index += 10;
            }

            return (EHeavenlyStem)Index;
        }

        /// <summary>천간 → 오행 (갑을 목, 병정 화, 무기 토, 경신 금, 임계 수).</summary>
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

        /// <summary>오행 → 주스킬 (§5.1 표).</summary>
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

        /// <summary>스킬 피해 보정 (§7.1, §9: 주스킬 +20%, 비주스킬 0%). 같은 종류 보정은 호출자가 합산한다.</summary>
        public static float GetSkillDamageBonus(EFiveElement Element, EPlayerSkill Skill, float PrimarySkillBonusRate)
        {
            return IsPrimarySkill(Element, Skill) ? PrimarySkillBonusRate : 0f;
        }
    }
}
