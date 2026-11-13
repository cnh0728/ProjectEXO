namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// 플레이어 애니메이터의 일회성 동작. AC_Player의 트리거 이름·상태 이름은 이 열거 이름과 같다 (EditMode 테스트가 검증).
    /// [2026-11-03 변경] Gameplay에서 Core로 이동. 무기별 애니메이션 세트(`PlayerAnimationSetData`, Combat.Data)가 키로 쓰기 위함이다 (DEC-026). 직렬화 값은 그대로다.
    /// </summary>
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
        /// <summary>[2026-11-13 추가] 가드 올리기·가드로 막은 순간 (같은 상태를 다시 재생). 우클릭을 떼면 bIsGuarding으로 빠진다.</summary>
        Guard = 9,
        /// <summary>[2026-11-13 추가] 가드 브레이크 경직 (기력을 넘는 피해를 가드로 받음).</summary>
        GuardBreak = 10
    }
}
