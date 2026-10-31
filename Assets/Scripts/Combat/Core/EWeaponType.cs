namespace ProjectEXO.Combat.Core
{
    /// <summary>장비한 무기 종류. 근거리면 일반·강공격, 원거리면 원거리 공격 로직을 쓴다 (Combat_Player.md §3 "장비 교체로 결정", DEC-002).</summary>
    public enum EWeaponType : byte
    {
        Melee = 0,
        Ranged = 1
    }
}
