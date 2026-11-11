using System;

namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-10-31 추가] 협동 표식·태세·그로기·발화 규칙 수치. 전부 [임시] (Combat_Player.md §9).
    /// Core는 UnityEngine을 모르므로 [Serializable] 평범한 클래스로 두고, Gameplay 설정(<c>FEnemyCombatConfig.Rules</c>)에 중첩해 인스펙터로 노출한다.
    /// Phase C에서 ScriptableObject(DA_)로 옮긴다. 시간은 초.
    /// </summary>
    [Serializable]
    public sealed class FCoopRuleConfig
    {
        // 표식 (§4, §9)
        public float MarkDuration = 6f;
        public float MarkCooldown = 8f;

        // 태세 (§7.2, §9)
        public float BasePostureDamage = 25f;
        /// <summary>주스킬로 협동에 참여한 플레이어 1인당 더하는 비율 (오행 공통).</summary>
        public float PrimarySkillPostureBonus = 0.25f;

        // [2026-11-11 변경] PrimarySkillDamageBonus(주스킬 +20% 임시값) 제거: 스킬 피해 보정은 명식의 스킬 5종 배율(DA_SajuStat)이 정한다 (DEC-059 ⑦).

        // 그로기·상태 배율 (§2, §9)
        public float GroggyDuration = 8f;
        public float StateMultiplierNormal = 1.0f;
        public float StateMultiplierGroggy = 1.5f;

        // 원거리 불씨·발화 (§3, §4.2, §9)
        public int EmberCountToIgnite = 3;
        public float EmberWindow = 6f;
        public float IgnitionDuration = 5f;
        public float IgnitionTickInterval = 1f;
        public float IgnitionTickMultiplier = 0.2f;
    }
}
