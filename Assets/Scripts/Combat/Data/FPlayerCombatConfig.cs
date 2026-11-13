using System;
using UnityEngine;

// [2026-11-01 변경] Phase C: 수치 클래스를 Combat.Data로 이동 (ScriptableObject 래퍼와 함께 둔다, DEC-017)
namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// 플레이어 전투 수치 중 무기와 무관한 것. 전부 [임시] (Combat_Player.md §9, 기획자가 추후 기입).
    /// 코드 상수를 두지 않기 위해 직렬화 클래스로 묶었고, Phase C에서 ScriptableObject(DA_)로 옮긴다.
    /// [2026-10-30 변경] 일반·강공격·원거리 수치는 무기 정의(<see cref="FMeleeWeaponConfig"/>, <see cref="FRangedWeaponConfig"/>)로 옮겼다 (DEC-014).
    /// 시간은 초, 거리는 m, 배율은 공격력에 곱하는 값이다.
    /// </summary>
    [Serializable]
    public sealed class FPlayerCombatConfig
    {
        [Header("체력·기력 [임시]")]
        public float MaxHealth = 100f;
        public float MaxStamina = 100f;
        public float StaminaRegenPerSecond = 20f;
        public float StaminaRegenDelay = 0.8f;
        // [2026-11-07 추가] DEC-051 (개발자 지시): 점프도 기력을 쓴다. 부족하면 점프하지 않는다.
        [Tooltip("점프 1회 기력 소모. 땅에서 실제로 뛰어오르는 순간에만 쓰고, 기력이 이보다 적으면 점프하지 않는다. 0 = 소모 없음.")]
        public float JumpStaminaCost = 10f;

        [Header("능력치 [임시]")]
        public float AttackPower = 100f;

        // [2026-11-13 변경] 가드 추가 (개발자 지시): 우클릭 = 가드, 가드를 올린 직후 ParryWindow 안에 막으면 패링. 자동 반격은 없애고 다음 공격 1회를 강화한다.
        [Header("가드·패링 [임시] — 패링 성공 + 강화된 다음 공격 적중이 '반격' 표식 조건")]
        [Tooltip("가드를 올린 뒤 이 시간(초) 안에 막으면 패링.")]
        public float ParryWindow = 0.2f;
        // [2026-11-06 추가] DEC-047: 전방에서 오는 공격만 패링된다 (개발자 지시, 기본 60°)
        [Tooltip("패링·가드가 막는 전방 범위의 전체 각도(도). 60이면 정면 기준 좌우 30°씩. 360이면 방향 제한 없음. 범위 밖 공격은 가드 중이어도 맞는다.")]
        [Range(0f, 360f)] public float ParryFrontArcDegrees = 60f;
        [Tooltip("우클릭을 짧게 눌렀다 떼도 가드가 유지되는 최소 시간(초) = 패링 창 + 이 값. 연타 남용을 막는다.")]
        public float ParryRecovery = 0.5f;
        [Tooltip("가드(우클릭) 입력 1회 기력 소모. 기력이 이보다 적으면 가드를 올리지 못한다.")]
        public float ParryStaminaCost = 15f;
        [Tooltip("패링 성공 뒤 강화된 다음 공격의 배율(공격 자체 배율에 곱함). 근거리·활 공통.")]
        public float CounterMultiplier = 1.2f;
        [Tooltip("패링 성공 뒤 강화가 유지되는 시간(초). 이 안에 시작한 첫 공격 1회만 강화된다.")]
        public float ParryEmpowerDuration = 3f;
        [Tooltip("가드로 막은 피해 1당 기력 소모. 기력이 모자라면 모자란 만큼(÷ 이 값)이 HP로 들어오고 가드 브레이크.")]
        // [2026-11-13 추가] 개발자 지시 "가드 성공 시 뒤로 주춤": 막을 때마다 공격자 반대 방향으로 밀리는 거리(m). 밀리는 시간은 KnockbackDuration. 0이면 밀리지 않음.
        public float GuardBlockPushback = 0.25f;
        public float GuardStaminaPerDamage = 2f;
        [Tooltip("가드 브레이크 경직 = 기력을 넘은 피해 × 이 값(초), 아래 최소·최대로 자른다.")]
        public float GuardBreakStunPerDamage = 0.05f;
        public float GuardBreakStunMin = 0.8f;
        public float GuardBreakStunMax = 3f;

        [Header("회피·회피공격 [임시] — 정밀 회피 + 적중이 표식 조건")]
        public float DodgeStaminaCost = 20f;
        public float DodgeDuration = 0.55f;
        public float DodgeDistance = 3.0f;
        public float DodgeInvulnerableStart = 0.05f;
        public float DodgeInvulnerableEnd = 0.35f;
        /// <summary>회피 시작 후 이 시간 안에 적 공격을 피하면 정밀 회피다.</summary>
        public float PreciseDodgeWindow = 0.25f;
        public float DodgeAttackMultiplier = 0.7f;
        public float DodgeAttackWindup = 0.08f;
        public float DodgeAttackActive = 0.18f;
        public float DodgeAttackRecovery = 0.4f;

        // [2026-11-13 추가] 백어택 (개발자 지시): 적 등 뒤에서 강공격이 적중하면 동작 배율에 곱한다. 판정은 호스트가 적 정면·공격자 위치로 한다.
        [Header("백어택 [임시] — 적 등 뒤 강공격 적중 시 피해 배수")]
        public float BackAttackMultiplier = 1.5f;
        /// <summary>적 정면의 반대 방향을 중심으로 한 등 뒤 범위(도). 0이면 백어택 없음.</summary>
        public float BackAttackArcDegrees = 90f;

        [Header("행동 캔슬 [임시] — DEC-012: 공격 중 다른 스킬 불가. 회피 캔슬은 추후 결정, 기본 꺼짐")]
        // 후딜 구간에서만 허용한다 (활성 구간 캔슬은 없음)
        public bool bAllowDodgeCancelInRecovery = false;
        // [2026-11-06 변경] DEC-041: 패링 캔슬 플래그(bAllowParryCancelInRecovery)는 무기별 데이터(DA_Weapon_*)로 옮겼다 — 수치 출처를 하나로 둔다.

        [Header("피격 [임시]")]
        public float HitStunDuration = 0.45f;
        // [2026-11-07 추가] DEC-051: 적 공격의 넉백 거리(적 공격 정의 Knockback)만큼 이 시간 동안 밀려난다 (감속 곡선, KnockbackMotion).
        [Tooltip("적 공격에 맞아 밀려나는 데 걸리는 시간(초). 밀려나는 거리는 적 공격 정의의 Knockback. 피격 경직보다 길면 경직이 끝나며 멈춘다.")]
        public float KnockbackDuration = 0.2f;

        // [2026-11-07 추가] DEC-051: 무기와 무관한 스킬(회피공격)의 충격은 배율과 같이 플레이어 수치에 둔다. 무기 정의가 먼저 답하면 그 값을 쓴다.
        // [2026-11-13 변경] 자동 반격 제거: CounterImpact 삭제. 강화된 공격은 원래 공격의 충격을 쓴다.
        [Header("충격 [임시] — 회피공격 넉백(m)·그로기 축적량 (DEC-051)")]
        public FHitImpact DodgeAttackImpact = new FHitImpact(0.3f, 5f);

        [Header("루트 모션 적 앞 정지 [임시] — 2026-11-04 추가, DEC-029")]
        /// <summary>
        /// 동작 데이터가 bStopAtTarget을 켠 루트 이동(공격·패링·회피)은 적과의 수평 중심 거리가 이 값보다 가까워지지 않는다.
        /// [2026-11-04 변경] 벽 슬라이드: 정면이면 멈추고, 사선이면 이 반지름의 원을 따라 비껴 지나간다. 앞쪽 원뿔 반각 값은 없앴다.
        /// </summary>
        public float RootMotionStopDistance = 0.9f;
        /// <summary>
        /// [2026-11-04 추가] 정면 기준 각도(도, DEC-031). 이동 방향과 적 방향 사이 각이 이 값 이내면 그 자리에서 멈추고,
        /// 이보다 비스듬하면 적 둘레를 따라 비껴 지나간다(슬라이드).
        /// </summary>
        public float RootMotionHeadOnAngle = 30f;
        /// <summary>정지 판정에 쓸 적 탐색 반경 여유(m). 정지 거리 + 이번 프레임 이동량 + 이 값 안의 피격 영역만 본다.</summary>
        public float RootMotionStopSearchMargin = 0.5f;

        [Header("조준 [임시]")]
        /// <summary>[2026-10-30 추가] 락온 대상 조준 방향을 구할 때의 눈높이 (이전 RangedLaunchHeight 역할 중 무기 무관 부분).</summary>
        public float AimOriginHeight = 1.4f;
    }
}
