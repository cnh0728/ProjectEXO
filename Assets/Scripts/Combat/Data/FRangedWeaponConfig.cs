using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FRangedWeaponConfig
    {
        [Header("발사 [임시]")]
        public float StaminaCost = 10f;
        public float FullChargeTime = 1.0f;
        public float MinChargeRatio = 0.2f;
        public float MinSpeed = 18f;
        public float MaxSpeed = 45f;
        public float MinMultiplier = 0.25f;
        public float MaxMultiplier = 0.6f;
        public float EffectiveRange = 15f;
        public float Recovery = 0.25f;
        public float LaunchHeight = 1.4f;
        public float LaunchForwardOffset = 0.4f;

        [Header("방어 [임시] — 당기는 중 패링·회피 (하면 처음부터 다시 당김)")]
        public bool bCanParryWhileCharging = true;
        public bool bCanDodgeWhileCharging = true;

        [Header("공격 중 패링 캔슬 [임시] — 발사·반격 모션을 끊고 패링")]
        [Tooltip("후딜 구간에서 패링 입력 시 동작을 끊고 패링한다. 활 발사는 동작 전체가 후딜이다. 기본 켜짐.")]
        public bool bCanParryCancelInRecovery = true;
        [Tooltip("선딜·판정 구간을 포함한 공격 전체에서 패링 캔슬을 허용한다 (활 반격의 선딜·판정 포함). 기본 꺼짐.")]
        public bool bCanParryCancelDuringAttack = false;

        [Header("반격 [임시] — 활로 패링한 뒤 활 자체로 때림 (검 반격 1.2보다 약하게)")]
        public float CounterMultiplier = 0.8f;

        [Header("조준 흔들림 [임시] — 완충 후 장력으로 팔이 떨림. 조준점이 실제로 움직인다")]
        public float AimSwayDelayAfterFull = 0.3f;
        public float AimSwayRampTime = 0.6f;
        public float AimSwayAmplitudeDegrees = 0.6f;
        public float AimSwayFrequency = 1.4f;

        [Header("충격 [임시] — 직접 타격 넉백(m)·그로기 축적량, 홀드 비율로 보간 (DEC-051)")]
        public FHitImpact MinImpact = FHitImpact.None;
        public FHitImpact MaxImpact = FHitImpact.None;

        [Header("연출")]
        public EFeedbackCue ChargeCue = EFeedbackCue.BowDraw;
        public FWeaponFeedbackCues FeedbackCues = new FWeaponFeedbackCues
        {
            Hit = EFeedbackCue.ArrowImpactBody,
            Release = EFeedbackCue.BowRelease
        };

        [Header("투사체 [임시]")]
        public float ProjectileGravity = 9.81f;
        public float ProjectileRadius = 0.08f;
        public float ProjectileLifetime = 4f;

        public FHitImpact GetImpact(float ChargeRatio)
        {
            return FHitImpact.Lerp(in MinImpact, in MaxImpact, ChargeRatio);
        }
    }
}
