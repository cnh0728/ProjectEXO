namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-10-31 추가] 피격 판정 규칙 (Combat_Player.md §3, §11-9·10, DEC-003·DEC-013). 순수 함수.
    /// 회피 무적이 먼저이고(모든 공격은 회피 가능), 패링은 패링 가능 공격에 한해 창 안에서만 성립한다.
    /// 패링 불가 공격에 패링을 시도하면 그대로 맞는다. 기력 소모·후딜은 패링 입력 시점에 이미 치렀으므로 여기서 다루지 않는다.
    /// </summary>
    public static class ParryRules
    {
        public static EIncomingAttackResult Resolve(bool bAttackParryable, bool bInDodgeInvulnerability, bool bInParryWindow)
        {
            if (bInDodgeInvulnerability)
            {
                return EIncomingAttackResult.Dodged;
            }

            if (bInParryWindow && bAttackParryable)
            {
                return EIncomingAttackResult.Parried;
            }

            return EIncomingAttackResult.Hit;
        }

        /// <summary>패링 성공 시 피해 무효 (§3). 그 외에는 적 공격 피해값을 그대로 적용한다.</summary>
        public static float ResolveIncomingDamage(EIncomingAttackResult Result, float EnemyAttackDamage)
        {
            return Result == EIncomingAttackResult.Hit ? DamageFormula.ComputeIncomingDamage(EnemyAttackDamage) : 0f;
        }
    }
}
