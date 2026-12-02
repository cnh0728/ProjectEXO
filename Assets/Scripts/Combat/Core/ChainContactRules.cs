using System;

namespace ProjectEXO.Combat.Core
{
    // 본 체인 판정(상모 끈)의 반복 접촉 규칙: 플레이어별 피해 쿨타임, 부위 우선순위, 접촉마다 다른 공격 번호.
    // 호스트는 공격 번호 하나로 공격 데이터를 찾으므로, 타·접촉·부위를 번호 안에 정해진 순서로 넣는다 (네트워크 메시지 형식은 그대로).
    public static class ChainContactRules
    {
        public const float Never = float.NegativeInfinity;

        // 한 타의 판정 구간 안에서 같은 플레이어가 맞을 수 있는 최대 횟수.
        public static int ContactSlots(float Active, float Cooldown)
        {
            if (Cooldown <= 0f || Active <= 0f)
            {
                return 1;
            }

            return (int)Math.Floor(Active / Cooldown) + 1;
        }

        public static int InstanceCount(int Hits, int Slots, int Parts)
        {
            return Math.Max(1, Hits) * Math.Max(1, Slots) * Math.Max(1, Parts);
        }

        public static int EncodeOffset(int Hit, int Contact, int Part, int Slots, int Parts)
        {
            Slots = Math.Max(1, Slots);
            Parts = Math.Max(1, Parts);
            return (Hit * Slots + Contact) * Parts + Part;
        }

        public static void DecodeOffset(int Offset, int Slots, int Parts, out int Hit, out int Contact, out int Part)
        {
            Slots = Math.Max(1, Slots);
            Parts = Math.Max(1, Parts);
            Offset = Math.Max(0, Offset);
            Part = Offset % Parts;
            int HitContact = Offset / Parts;
            Contact = HitContact % Slots;
            Hit = HitContact / Slots;
        }

        public static bool IsReady(float LastContactTime, float Now, float Cooldown)
        {
            return float.IsNegativeInfinity(LastContactTime) || Now - LastContactTime >= Cooldown;
        }

        // 같은 순간 여러 부위가 닿으면 피해가 큰 부위 하나만 (끈 1.2 / 발 1.5 → 발).
        public static bool IsStronger(float CandidateDamage, float CurrentDamage, bool bHasCurrent)
        {
            return !bHasCurrent || CandidateDamage > CurrentDamage;
        }
    }
}
