using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FPlayerCombatConfig
    {
        public FPlayerCombatConfig Clone()
        {
            return (FPlayerCombatConfig)MemberwiseClone();
        }

        [Header("체력·기력 [임시]")]
        public float MaxHealth = 100f;
        public float MaxStamina = 100f;
        public float StaminaRegenPerSecond = 20f;
        public float StaminaRegenDelay = 0.8f;
        [Tooltip("점프 1회 기력 소모. 땅에서 실제로 뛰어오르는 순간에만 쓰고, 기력이 이보다 적으면 점프하지 않는다. 0 = 소모 없음.")]
        public float JumpStaminaCost = 10f;

        [Header("능력치 [임시]")]
        public float AttackPower = 100f;

        [Header("가드·패링 [임시] — 패링 성공 + 강화된 다음 공격 적중이 '반격' 표식 조건")]
        [Tooltip("가드를 올린 뒤 이 시간(초) 안에 막으면 패링.")]
        public float ParryWindow = 0.2f;
        [Tooltip("패링·가드가 막는 전방 범위의 전체 각도(도). 60이면 정면 기준 좌우 30°씩. 360이면 방향 제한 없음. 범위 밖 공격은 가드 중이어도 맞는다.")]
        [Range(0f, 360f)] public float ParryFrontArcDegrees = 60f;
        [Tooltip("우클릭을 짧게 눌렀다 떼도 가드가 유지되는 최소 시간(초) = 패링 창 + 이 값. 연타 남용을 막는다.")]
        public float ParryRecovery = 0.5f;
        [Tooltip("켜면 패링 성공 직후 위 최소 유지 시간을 기다리지 않고 바로 다시 패링할 수 있다(기력은 다시 든다).")]
        public bool bParryAgainOnSuccess = true;
        [Tooltip("가드(우클릭) 입력 1회 기력 소모. 기력이 이보다 적으면 가드를 올리지 못한다.")]
        public float ParryStaminaCost = 15f;
        [Tooltip("패링 성공 뒤 강화된 다음 공격의 배율(공격 자체 배율에 곱함). 근거리·활 공통.")]
        public float CounterMultiplier = 1.2f;
        [Tooltip("패링 성공 뒤 강화가 유지되는 시간(초). 이 안에 시작한 첫 공격 1회만 강화된다.")]
        public float ParryEmpowerDuration = 3f;
        [Tooltip("가드로 막은 피해 1당 기력 소모. 기력이 모자라면 모자란 만큼(÷ 이 값)이 HP로 들어오고 가드 브레이크.")]
        public float GuardBlockPushback = 0.25f;
        public float GuardStaminaPerDamage = 2f;
        [Tooltip("가드 브레이크 경직 = 기력을 넘은 피해 × 이 값(초), 아래 최소·최대로 자른다.")]
        public float GuardBreakStunPerDamage = 0.05f;
        public float GuardBreakStunMin = 0.8f;
        public float GuardBreakStunMax = 3f;

        [Header("회피·회피공격 [임시] — 정밀 회피 + 적중이 표식 조건")]
        public float DodgeStaminaCost = 20f;
        public float DodgeDuration = 0.55f;
        [Tooltip("회피 한 번 이동 거리(m). 무기 회피가 루트 모션이어도 클립 이동을 이 거리에 맞춘다.")]
        public float DodgeDistance = 3.0f;
        public float DodgeInvulnerableStart = 0.05f;
        public float DodgeInvulnerableEnd = 0.35f;
        public float PreciseDodgeWindow = 0.25f;
        public float DodgeAttackMultiplier = 0.7f;
        public float DodgeAttackWindup = 0.08f;
        public float DodgeAttackActive = 0.18f;
        public float DodgeAttackRecovery = 0.4f;

        [Header("백어택 [임시] — 적 등 뒤 강공격 적중 시 피해 배수")]
        public float BackAttackMultiplier = 1.5f;
        public float BackAttackArcDegrees = 90f;

        [Header("행동 캔슬 [임시] — DEC-012: 공격 중 다른 스킬 불가. 회피 캔슬은 추후 결정, 기본 꺼짐")]
        public bool bAllowDodgeCancelInRecovery = false;

        [Header("피격 [임시]")]
        public float HitStunDuration = 0.45f;
        [Tooltip("적 공격에 맞아 밀려나는 데 걸리는 시간(초). 밀려나는 거리는 적 공격 정의의 Knockback. 피격 경직보다 길면 경직이 끝나며 멈춘다.")]
        public float KnockbackDuration = 0.2f;

        [Header("충격 [임시] — 회피공격 넉백(m)·그로기 축적량 (DEC-051)")]
        public FHitImpact DodgeAttackImpact = new FHitImpact(0.3f, 5f);

        [Header("루트 모션 적 앞 정지 [임시] — 2026-11-04 추가, DEC-029")]
        public float RootMotionStopDistance = 0.9f;
        public float RootMotionHeadOnAngle = 30f;
        public float RootMotionStopSearchMargin = 0.5f;

        [Header("조준 [임시]")]
        public float AimOriginHeight = 1.4f;

        [Header("유인/은신 — 방울(Q)·앉기(X). 방울 기력은 회피 1회(DodgeStaminaCost)와 같다")]
        public float BellWindup = 0.3f;
        public float BellRecovery = 0.5f;
        public float BellCooldown = 10f;
        public float CrouchMoveSpeedScale = 0.5f;
    }
}
