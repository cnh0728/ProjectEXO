namespace ProjectEXO.Combat.Core
{
    // 가드 불가 행동이라도 가드 중 첫 접촉 1회는 막는다(피해 0) → 가드가 풀리고, 같은 행동의 이후 접촉은 정상 피해 (미니보스 2 상모).
    // Group = 한 행동의 첫 공격 번호. 플레이어마다 따로 센다.
    public static class GuardFirstContactRules
    {
        public const uint NoGroup = 0;

        public static bool CanBlock(bool bAttackAllows, bool bGuarding, uint Group, uint LastBlockedGroup)
        {
            return bAttackAllows && bGuarding && Group != NoGroup && Group != LastBlockedGroup;
        }
    }
}
