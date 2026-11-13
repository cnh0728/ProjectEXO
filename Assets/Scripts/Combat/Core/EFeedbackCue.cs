namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-11-02 추가] 플레이어 연출 큐(사운드 + 이펙트). 애니메이션 이벤트 문자열·네트워크 전송(byte)·에셋 직렬화에 쓰므로
    /// 값은 바꾸지 않고 뒤에만 추가한다. 큐별 클립·프리팹은 `DA_PlayerFeedbackCues`(FeedbackCueData)에서 고른다.
    /// </summary>
    public enum EFeedbackCue : byte
    {
        None = 0,
        /// <summary>점프 시작.</summary>
        Jump = 1,
        /// <summary>패링 성공(적 공격을 패링 창 안에서 받음).</summary>
        ParrySuccess = 2,
        /// <summary>정밀 회피(무적 시작 직후 창 안에서 피함).</summary>
        PerfectDodge = 3,
        /// <summary>내 공격(근거리·투사체)이 적에 적중.</summary>
        AttackHit = 4,
        /// <summary>소모품(물약) 사용.</summary>
        ItemUse = 5,
        /// <summary>[2026-11-04 추가] 활시위 당기기 시작 (충전 연출, DEC-033). 충전이 끝나거나 취소되면 멈춘다.</summary>
        BowDraw = 6,
        /// <summary>[2026-11-10 추가] 마른 바닥 발소리 (클립 애니메이션 이벤트 Footstep, FootWaterEmitter).</summary>
        Footstep = 7,
        /// <summary>[2026-11-10 추가] 물에 잠긴 발의 발소리.</summary>
        FootstepWater = 8,
        /// <summary>[2026-11-10 추가] 발이 수면을 뚫고 들어가는 순간의 첨벙 (큰 물보라).</summary>
        WaterSplash = 9,
        /// <summary>[2026-11-10 추가] 물속 보행(발이 물 밖으로 안 나온 걸음)의 작은 물보라.</summary>
        WaterWade = 10,
        /// <summary>[2026-11-13 추가] 가드로 막음 (패링 창 밖, 개발자 지시: 가드 성공 효과음·이펙트).</summary>
        GuardBlock = 11
    }
}
