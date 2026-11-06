using System;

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

        /// <summary>
        /// [2026-11-06 추가] DEC-047: 방향 조건을 더한 판정. 패링 창 안이어도 공격이 전방 범위 밖에서 오면 맞는다. 회피 무적은 방향과 무관하다.
        /// </summary>
        public static EIncomingAttackResult Resolve(bool bAttackParryable, bool bInDodgeInvulnerability, bool bInParryWindow, bool bAttackFromParryArc)
        {
            return Resolve(bAttackParryable, bInDodgeInvulnerability, bInParryWindow && bAttackFromParryArc);
        }

        /// <summary>
        /// [2026-11-06 추가] DEC-047: 공격이 전방 패링 범위 안에서 왔는지. 정면(+Z)과 공격자 방향(평면 x·z)의 끼인각이 ArcDegrees/2 이하면 안이다.
        /// ArcDegrees가 360 이상이면 방향 제한이 없다. 공격자 방향이 0 벡터(겹침)면 안으로 본다.
        /// </summary>
        public static bool IsInParryArc(float ForwardX, float ForwardZ, float ToAttackerX, float ToAttackerZ, float ArcDegrees)
        {
            if (ArcDegrees >= 360f)
            {
                return true;
            }

            double ForwardLength = Math.Sqrt(ForwardX * ForwardX + ForwardZ * ForwardZ);
            double ToLength = Math.Sqrt(ToAttackerX * ToAttackerX + ToAttackerZ * ToAttackerZ);
            if (ForwardLength < 1e-6 || ToLength < 1e-6)
            {
                return true;
            }

            double Cos = (ForwardX * ToAttackerX + ForwardZ * ToAttackerZ) / (ForwardLength * ToLength);
            double HalfArcRadians = Math.Max(0.0, ArcDegrees) * 0.5 * Math.PI / 180.0;
            return Cos >= Math.Cos(HalfArcRadians) - 1e-9;
        }

        /// <summary>
        /// [2026-11-06 추가] DEC-041: 진행 중인 공격(일반·강·반격·회피공격·발사)을 패링 입력으로 끊을 수 있는지.
        /// 전 구간 허용이면 언제든, 아니면 후딜 허용일 때 판정이 끝난 뒤(경과 ≥ 선딜+판정)만. 기력은 호출 측이 따로 확인한다.
        /// </summary>
        public static bool CanParryCancelAction(float Elapsed, float ActiveEnd, bool bAllowInRecovery, bool bAllowDuringAttack)
        {
            if (bAllowDuringAttack)
            {
                return true;
            }

            return bAllowInRecovery && Elapsed >= ActiveEnd;
        }

        /// <summary>패링 성공 시 피해 무효 (§3). 그 외에는 적 공격 피해값을 그대로 적용한다.</summary>
        public static float ResolveIncomingDamage(EIncomingAttackResult Result, float EnemyAttackDamage)
        {
            return Result == EIncomingAttackResult.Hit ? DamageFormula.ComputeIncomingDamage(EnemyAttackDamage) : 0f;
        }
    }
}
