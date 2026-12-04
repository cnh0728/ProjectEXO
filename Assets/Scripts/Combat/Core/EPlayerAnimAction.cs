namespace ProjectEXO.Combat.Core
{
    // AC_Player의 트리거·상태 이름 = 이 열거 이름 (AnimationSetDataTests가 검증). 직렬화 값이라 번호를 바꾸지 않는다.
    public enum EPlayerAnimAction : byte
    {
        None = 0,
        Attack1 = 1,
        Attack2 = 2,
        Attack3 = 3,
        Heavy = 4,
        Dodge = 5,
        Parry = 6,
        Hit = 7,
        Death = 8,
        Guard = 9,
        GuardBreak = 10,
        Bell = 11
    }
}
