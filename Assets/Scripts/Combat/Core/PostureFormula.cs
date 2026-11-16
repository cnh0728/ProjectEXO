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

        /// <summary>
        /// [2026-11-16 추가] DEC-067: 보스별 태세 감소 표 (몬스터 기획안 3-3, 플레이어 스테이터스 기획안 3-7).
        /// 연계에 주스킬을 쓴 인원(시작자·완성자 중 0·1·2명)에 해당하는 값을 그대로 돌려준다. 음수는 0.
        /// </summary>
        public static float ComputePostureDamageFromTable(bool bInitiatorUsedPrimarySkill, bool bCompleterUsedPrimarySkill, float NoPrimary, float OnePrimary, float TwoPrimary)
        {
            float Amount = bInitiatorUsedPrimarySkill && bCompleterUsedPrimarySkill ? TwoPrimary
                : bInitiatorUsedPrimarySkill || bCompleterUsedPrimarySkill ? OnePrimary
                : NoPrimary;
            return Amount < 0f ? 0f : Amount;
        }
    }
}
