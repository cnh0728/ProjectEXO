using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FMeleeWeaponConfig
    {
        [Header("일반공격 [임시] — 3연타, 마지막 타가 표식 조건")]
        public int LightComboCount = 3;
        public float LightStaminaCost = 8f;
        public float LightWindup = 0.15f;
        public float LightActive = 0.2f;
        public float LightRecovery = 0.35f;
        public float LightFinalRecovery = 0.6f;
        public float LightComboGrace = 0.4f;
        public float[] LightMultipliers = { 0.8f, 0.9f, 1.3f };
        [Tooltip("일반공격 후딜이 시작된 뒤 이 시간(초)이 지나면 다음 타 입력이 후딜을 끊고 바로 이어진다. 0 = 후딜 시작 즉시. 음수 = 끔(후딜이 끝나야 다음 타). 마지막 타에는 적용하지 않는다.")]
        public float LightComboCancelDelay = 0.1f;

        [Header("공격 입력 [임시] — 좌클릭 탭/홀드 구분 (DEC-010)")]
        public float HeavyTapThreshold = 0.25f;

        [Header("강공격 [임시] — 완전 충전이 표식 조건")]
        public float HeavyStaminaCost = 15f;
        public float HeavyMultiplier = 1.0f;
        public float HeavyChargeTime = 1.0f;
        public float HeavyChargedStaminaCost = 30f;
        public float HeavyChargedMultiplier = 2.5f;
        public float HeavyWindup = 0.2f;
        public float HeavyActive = 0.25f;
        public float HeavyRecovery = 0.7f;
        [Tooltip("강공격 충전 중 이동 속도 배율 (평소 속도 대비). 0이면 충전 중 움직이지 못한다.")]
        [Range(0f, 1f)] public float ChargeMoveSpeedScale = 0.4f;

        [Header("강공격 충전 중 방어 [임시]")]
        public bool bCanParryWhileCharging = false;
        public bool bCanDodgeWhileCharging = false;
        public ProjectEXO.Combat.Core.EFeedbackCue ChargeCue = ProjectEXO.Combat.Core.EFeedbackCue.None;
        [Header("연출 큐")]
        public FWeaponFeedbackCues FeedbackCues = new FWeaponFeedbackCues
        {
            Swing = ProjectEXO.Combat.Core.EFeedbackCue.SwordSwing,
            HeavySwing = ProjectEXO.Combat.Core.EFeedbackCue.SwordSwingHeavy,
            Hit = ProjectEXO.Combat.Core.EFeedbackCue.AttackHit,
            HeavyHit = ProjectEXO.Combat.Core.EFeedbackCue.HeavyHit
        };

        [Header("공격 중 패링 캔슬 [임시] — 공격 모션을 끊고 패링 (반격·회피공격 포함)")]
        [Tooltip("후딜 구간(판정이 끝난 뒤)에서 패링 입력 시 공격을 끊고 패링한다. 기본 켜짐.")]
        public bool bCanParryCancelInRecovery = true;
        [Tooltip("선딜·판정 구간을 포함한 공격 전체에서 패링 캔슬을 허용한다. 켜면 후딜 값과 상관없이 전 구간 허용. 기본 꺼짐.")]
        public bool bCanParryCancelDuringAttack = false;

        [Header("충격 [임시] — 동작별 넉백(m)·그로기 축적량 (DEC-051)")]
        [Tooltip("일반공격 타별 충격 (1타부터). 배열이 짧으면 마지막 값을 쓰고, 비어 있으면 충격 없음.")]
        public FHitImpact[] LightImpacts = { new FHitImpact(0.3f, 5f), new FHitImpact(0.3f, 5f), new FHitImpact(0.5f, 10f) };
        [Tooltip("짧은 강공격(충전 안 됨)의 충격.")]
        public FHitImpact HeavyImpact = new FHitImpact(0.6f, 10f);
        [Tooltip("완전 충전 강공격의 충격.")]
        public FHitImpact HeavyChargedImpact = new FHitImpact(1.2f, 25f);

        public float GetLightMultiplier(int ComboIndex)
        {
            if (LightMultipliers == null || LightMultipliers.Length == 0)
            {
                return 1f;
            }

            int Index = Mathf.Clamp(ComboIndex - 1, 0, LightMultipliers.Length - 1);
            return LightMultipliers[Index];
        }

        public FHitImpact GetLightImpact(int ComboIndex)
        {
            if (LightImpacts == null || LightImpacts.Length == 0)
            {
                return FHitImpact.None;
            }

            int Index = Mathf.Clamp(ComboIndex - 1, 0, LightImpacts.Length - 1);
            return LightImpacts[Index];
        }
    }
}
