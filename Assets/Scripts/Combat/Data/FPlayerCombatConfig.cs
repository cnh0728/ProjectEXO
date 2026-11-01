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

        [Header("능력치 [임시]")]
        public float AttackPower = 100f;

        [Header("반격(패링) [임시] — 패링 성공 + 반격 적중이 표식 조건")]
        public float ParryWindow = 0.2f;
        public float ParryRecovery = 0.5f;
        public float ParryStaminaCost = 15f;
        public float CounterMultiplier = 1.2f;
        public float CounterWindup = 0.1f;
        public float CounterActive = 0.2f;
        public float CounterRecovery = 0.5f;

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

        [Header("행동 캔슬 [임시] — DEC-012: 공격 중 다른 스킬 불가. 패링·회피 캔슬은 추후 결정, 기본 꺼짐")]
        // 후딜 구간에서만 허용한다 (활성 구간 캔슬은 없음)
        public bool bAllowDodgeCancelInRecovery = false;
        public bool bAllowParryCancelInRecovery = false;

        [Header("피격 [임시]")]
        public float HitStunDuration = 0.45f;

        [Header("조준 [임시]")]
        /// <summary>[2026-10-30 추가] 락온 대상 조준 방향을 구할 때의 눈높이 (이전 RangedLaunchHeight 역할 중 무기 무관 부분).</summary>
        public float AimOriginHeight = 1.4f;
    }
}
