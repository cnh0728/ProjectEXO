namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// HP 피해 계산 (Combat_Player.md §7.1). 순수 함수. 모든 수치는 호출자가 설정에서 넣는다.
    /// 규칙 코어(Phase B)의 첫 조각이며 표식·태세·그로기 규칙은 별도 클래스로 추가한다.
    /// </summary>
    public static class DamageFormula
    {
        /// <summary>
        /// HP 피해 = 공격력 × 공격 동작별 기본 배율 × (1 + 스킬 피해 보정 합) × 적 상태 배율.
        /// 같은 종류의 증가율은 합산해서 <paramref name="SkillBonusRateSum"/>으로 넣는다 (예: +20% → 0.2).
        /// [2026-11-11 변경] 스킬 피해 보정은 명식의 스킬 배율이다 (DEC-059 ⑦). 호출자가 "배율 − 1"을 넣어 (1 + 합) = 배율이 되게 한다 (예: 배율 1.57 → 0.57, 0.82 → −0.18).
        /// 검증 예: 100 × 1.2 × (1 + 0.2) × 1.0 = 144.
        /// </summary>
        public static float ComputeHpDamage(float AttackPower, float MotionMultiplier, float SkillBonusRateSum, float EnemyStateMultiplier)
        {
            if (AttackPower <= 0f || MotionMultiplier <= 0f || EnemyStateMultiplier <= 0f)
            {
                return 0f;
            }

            float BonusFactor = 1f + SkillBonusRateSum;
            if (BonusFactor < 0f)
            {
                BonusFactor = 0f;
            }

            return AttackPower * MotionMultiplier * BonusFactor * EnemyStateMultiplier;
        }

        /// <summary>
        /// [2026-11-13 추가] 백어택 (개발자 지시): 공격자가 적의 등 뒤 <paramref name="BackArcDegrees"/> 범위(적 정면의 반대 방향 중심) 안에 있는지. 평면 x·z.
        /// 범위가 0 이하이거나 둘이 겹쳐 방향이 없으면 백어택이 아니다.
        /// </summary>
        public static bool IsBackAttack(float EnemyForwardX, float EnemyForwardZ, float ToAttackerX, float ToAttackerZ, float BackArcDegrees)
        {
            if (BackArcDegrees <= 0f || ToAttackerX * ToAttackerX + ToAttackerZ * ToAttackerZ < 1e-8f)
            {
                return false;
            }

            return ParryRules.IsInParryArc(-EnemyForwardX, -EnemyForwardZ, ToAttackerX, ToAttackerZ, BackArcDegrees);
        }

        /// <summary>
        /// 플레이어가 받는 피해. 방어력은 현재 개발에서 제외(DEC-003)라 적 공격 피해값을 그대로 쓴다.
        /// 방어력이 생기면 이 함수 한 곳만 바꾼다 (Combat_Player.md §11-7).
        /// </summary>
        public static float ComputeIncomingDamage(float EnemyAttackDamage)
        {
            return EnemyAttackDamage > 0f ? EnemyAttackDamage : 0f;
        }
    }
}
