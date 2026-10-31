namespace ProjectEXO.Combat.Core
{
    /// <summary>플레이어 공통 스킬 5종 (Combat_Player.md §3). 적중 보고와 표식 조건 판정의 키다.</summary>
    public enum EPlayerSkill : byte
    {
        None = 0,
        /// <summary>일반공격 (연속 공격, 마지막 타가 표식 조건).</summary>
        LightAttack = 1,
        /// <summary>강공격 (완전 충전이 표식 조건).</summary>
        HeavyAttack = 2,
        /// <summary>반격 (패링 성공 후 이어지는 공격).</summary>
        Counter = 3,
        /// <summary>회피공격 (정밀 회피 후 이어지는 공격).</summary>
        DodgeAttack = 4,
        /// <summary>원거리 공격 (미구현).</summary>
        Ranged = 5
    }
}
