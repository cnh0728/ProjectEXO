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

        public float GetLightMultiplier(int ComboIndex)
        {
            if (LightMultipliers == null || LightMultipliers.Length == 0)
            {
                return 1f;
            }

            int Index = Mathf.Clamp(ComboIndex - 1, 0, LightMultipliers.Length - 1);
            return LightMultipliers[Index];
        }
    }
}
