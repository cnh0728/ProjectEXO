namespace ProjectEXO.Combat.Core
{
    /// <summary>[2026-10-31 추가] 천간 10개 (Combat_Player.md §5.1). 값은 임시 계산식 `(JDN + 9) mod 10`의 결과와 같다.</summary>
    public enum EHeavenlyStem : byte
    {
        Gap = 0,     // 갑 (목)
        Eul = 1,     // 을 (목)
        Byeong = 2,  // 병 (화)
        Jeong = 3,   // 정 (화)
        Mu = 4,      // 무 (토)
        Gi = 5,      // 기 (토)
        Gyeong = 6,  // 경 (금)
        Sin = 7,     // 신 (금)
        Im = 8,      // 임 (수)
        Gye = 9      // 계 (수)
    }
}
