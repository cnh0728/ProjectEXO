namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// 사주 일간 오행. 상대에게는 생년월일이 아니라 이 값만 동기화한다 (DEC-004).
    /// 순서와 값은 직렬화·네트워크 전송에 쓰이므로 바꾸지 않는다.
    /// </summary>
    public enum EFiveElement : byte
    {
        None = 0,
        Wood = 1,   // 목
        Fire = 2,   // 화
        Earth = 3,  // 토
        Metal = 4,  // 금
        Water = 5   // 수
    }
}
