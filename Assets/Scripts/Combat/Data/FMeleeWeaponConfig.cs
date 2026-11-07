using System;
using UnityEngine;

// [2026-11-01 변경] Phase C: 수치 클래스를 Combat.Data로 이동 (ScriptableObject 래퍼와 함께 둔다, DEC-017)
namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// [2026-10-30 추가] 근거리 무기 수치 [임시]. <see cref="FPlayerCombatConfig"/>에서 떼어 내 무기 정의(<see cref="MeleeWeaponDefinition"/>)로 옮겼다 (DEC-014).
    /// 값은 이전과 같다 (Combat_Player.md §9).
    /// </summary>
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
        /// <summary>후딜이 끝난 뒤 이 시간 안에 다시 누르면 다음 타 (DEC-012: 입력 버퍼 없음).</summary>
        public float LightComboGrace = 0.4f;
        public float[] LightMultipliers = { 0.8f, 0.9f, 1.3f };
        // [2026-11-06 추가] DEC-042 (개발자 지시): 연타끼리 빨리 이어지도록 후딜 캔슬 시점을 기획자가 기입한다.
        [Tooltip("일반공격 후딜이 시작된 뒤 이 시간(초)이 지나면 다음 타 입력이 후딜을 끊고 바로 이어진다. 0 = 후딜 시작 즉시. 음수 = 끔(후딜이 끝나야 다음 타). 마지막 타에는 적용하지 않는다.")]
        public float LightComboCancelDelay = 0.1f;

        [Header("공격 입력 [임시] — 좌클릭 탭/홀드 구분 (DEC-010)")]
        /// <summary>이 시간보다 짧게 누르면 일반공격, 길게 누르고 있으면 강공격 충전.</summary>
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

        // [2026-11-04 추가] DEC-033: 충전(강공격) 중 방어 허용 여부·충전 연출. 근거리는 지금까지처럼 허용하지 않는다.
        [Header("강공격 충전 중 방어 [임시]")]
        public bool bCanParryWhileCharging = false;
        public bool bCanDodgeWhileCharging = false;
        public ProjectEXO.Combat.Core.EFeedbackCue ChargeCue = ProjectEXO.Combat.Core.EFeedbackCue.None;

        // [2026-11-06 추가] DEC-041 (개발자 지시): 공격 중 패링 캔슬을 무기별로 켜고 끈다. 반격·회피공격도 들고 있는 무기 값을 따른다.
        [Header("공격 중 패링 캔슬 [임시] — 공격 모션을 끊고 패링 (반격·회피공격 포함)")]
        [Tooltip("후딜 구간(판정이 끝난 뒤)에서 패링 입력 시 공격을 끊고 패링한다. 기본 켜짐.")]
        public bool bCanParryCancelInRecovery = true;
        [Tooltip("선딜·판정 구간을 포함한 공격 전체에서 패링 캔슬을 허용한다. 켜면 후딜 값과 상관없이 전 구간 허용. 기본 꺼짐.")]
        public bool bCanParryCancelDuringAttack = false;

        // [2026-11-07 추가] DEC-051 (개발자 지시): 공격 동작별 넉백 거리·그로기 축적량. 기획이 무기 데이터(DA_Weapon_*)에서 기입한다.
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

        /// <summary>[2026-11-07 추가] 일반공격 타별 충격. 배열이 짧으면 마지막 값, 비어 있으면 없음 (배율 조회와 같은 규칙).</summary>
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
