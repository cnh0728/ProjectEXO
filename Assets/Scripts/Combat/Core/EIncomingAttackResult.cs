namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// 적 공격을 받은 플레이어가 자기 화면 기준으로 내린 판정 (Networking/README §3 판정 분리안).
    /// 피해량은 보내지 않고 결과만 보고한다. 피해량은 호스트의 공격 데이터로 계산한다.
    /// </summary>
    public enum EIncomingAttackResult : byte
    {
        None = 0,
        /// <summary>그대로 맞음. 패링 불가 공격에 패링을 시도한 경우도 여기에 해당한다.</summary>
        Hit = 1,
        /// <summary>패링 성공 (패링 가능 공격 + 판정 창 안).</summary>
        Parried = 2,
        /// <summary>회피 무적 시간에 회피.</summary>
        Dodged = 3,
        /// <summary>[2026-11-13 추가] 가드로 막음 (패링 가능 공격 + 전방 범위 + 가드 중, 패링 창 밖). 기력이 모자란 만큼은 HP로 들어오고 가드 브레이크된다.</summary>
        Guarded = 4
    }
}
