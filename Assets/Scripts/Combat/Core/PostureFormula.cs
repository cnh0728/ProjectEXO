namespace ProjectEXO.Combat.Core
{
    /// <summary>[2026-10-31 추가] 협동 태세 감소량 (Combat_Player.md §7.2). HP 피해와 별도 계산이며 공격력에 영향받지 않는다.</summary>
    public static class PostureFormula
    {
        /// <summary>
        /// 태세 감소량 = 기본량 × (1 + 시작자 보너스 + 완성자 보너스).
        /// 각 보너스는 그 플레이어가 자신의 주스킬로 표식 조건을 충족했을 때만 더한다 (§5.3).
        /// </summary>
        public static float ComputePostureDamage(float BaseAmount, bool bInitiatorUsedPrimarySkill, bool bCompleterUsedPrimarySkill, float PrimarySkillBonusPerPlayer)
        {
            if (BaseAmount <= 0f)
            {
                return 0f;
            }

            float Factor = 1f;
            if (bInitiatorUsedPrimarySkill) Factor += PrimarySkillBonusPerPlayer;
            if (bCompleterUsedPrimarySkill) Factor += PrimarySkillBonusPerPlayer;
            return BaseAmount * (Factor < 0f ? 0f : Factor);
        }
    }
}
