using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

// [2026-11-01 변경] Phase C: 수치 클래스를 Combat.Data로 이동 (ScriptableObject 래퍼와 함께 둔다, DEC-017)
namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// [2026-10-30 추가] 원거리 무기 수치 [임시]. <see cref="FPlayerCombatConfig"/>에서 떼어 내 <see cref="RangedWeaponDefinition"/>으로 옮겼다 (DEC-014).
    /// 한조식 홀드 (DEC-010): 홀드 비율에 따라 속도·비거리·배율을 보간한다. 값은 이전과 같다.
    /// </summary>
    [Serializable]
    public sealed class FRangedWeaponConfig
    {
        [Header("발사 [임시]")]
        public float StaminaCost = 10f;
        public float FullChargeTime = 1.0f;
        /// <summary>즉시 놓아도 이 비율만큼은 당긴 것으로 본다.</summary>
        public float MinChargeRatio = 0.2f;
        public float MinSpeed = 18f;
        public float MaxSpeed = 45f;
        /// <summary>직접 타격 배율의 최소(살짝 당김)~최대(완전 당김). 최대는 Combat_Player.md §9의 0.6.</summary>
        public float MinMultiplier = 0.25f;
        public float MaxMultiplier = 0.6f;
        public float EffectiveRange = 15f;
        public float Recovery = 0.25f;
        /// <summary>발사 마커(Muzzle)가 없을 때의 발사 높이.</summary>
        public float LaunchHeight = 1.4f;
        public float LaunchForwardOffset = 0.4f;

        // [2026-11-04 추가] DEC-033 (개발자 지시): 당기는 중 패링·회피 → 충전 버림, 활 반격, 완충 후 장력 흔들림, 활시위 소리
        [Header("방어 [임시] — 당기는 중 패링·회피 (하면 처음부터 다시 당김)")]
        public bool bCanParryWhileCharging = true;
        public bool bCanDodgeWhileCharging = true;

        // [2026-11-06 추가] DEC-041 (개발자 지시): 공격 중 패링 캔슬을 무기별로 켜고 끈다. 활 발사는 선딜·판정이 0이라 발사 동작 전체가 후딜이다.
        [Header("공격 중 패링 캔슬 [임시] — 발사·반격 모션을 끊고 패링")]
        [Tooltip("후딜 구간에서 패링 입력 시 동작을 끊고 패링한다. 활 발사는 동작 전체가 후딜이다. 기본 켜짐.")]
        public bool bCanParryCancelInRecovery = true;
        [Tooltip("선딜·판정 구간을 포함한 공격 전체에서 패링 캔슬을 허용한다 (활 반격의 선딜·판정 포함). 기본 꺼짐.")]
        public bool bCanParryCancelDuringAttack = false;

        [Header("반격 [임시] — 활로 패링한 뒤 활 자체로 때림 (검 반격 1.2보다 약하게)")]
        public float CounterMultiplier = 0.8f;

        [Header("조준 흔들림 [임시] — 완충 후 장력으로 팔이 떨림. 조준점이 실제로 움직인다")]
        /// <summary>완충된 뒤 흔들림이 시작되기까지(초).</summary>
        public float AimSwayDelayAfterFull = 0.3f;
        /// <summary>흔들림이 최대 세기에 이르기까지(초).</summary>
        public float AimSwayRampTime = 0.6f;
        public float AimSwayAmplitudeDegrees = 0.6f;
        public float AimSwayFrequency = 1.4f;

        // [2026-11-07 추가] DEC-051 (개발자 지시): 직접 타격 충격. 홀드 비율로 최소~최대를 보간한다 (배율과 같은 방식). 발화 틱은 충격 없음.
        [Header("충격 [임시] — 직접 타격 넉백(m)·그로기 축적량, 홀드 비율로 보간 (DEC-051)")]
        public FHitImpact MinImpact = FHitImpact.None;
        public FHitImpact MaxImpact = FHitImpact.None;

        [Header("연출")]
        public EFeedbackCue ChargeCue = EFeedbackCue.BowDraw;

        [Header("투사체 [임시]")]
        public float ProjectileGravity = 9.81f;
        public float ProjectileRadius = 0.08f;
        public float ProjectileLifetime = 4f;

        /// <summary>[2026-11-07 추가] 홀드 비율(0~1)에 따른 직접 타격 충격.</summary>
        public FHitImpact GetImpact(float ChargeRatio)
        {
            return FHitImpact.Lerp(in MinImpact, in MaxImpact, ChargeRatio);
        }
    }
}
