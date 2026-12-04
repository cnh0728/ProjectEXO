using System;

namespace ProjectEXO.Combat.Core
{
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

        public static EIncomingAttackResult Resolve(bool bAttackParryable, bool bInDodgeInvulnerability, bool bInParryWindow, bool bAttackFromParryArc)
        {
            return Resolve(bAttackParryable, bInDodgeInvulnerability, bInParryWindow && bAttackFromParryArc);
        }

        public static EIncomingAttackResult Resolve(bool bAttackParryable, bool bInDodgeInvulnerability, bool bInParryWindow, bool bGuarding, bool bAttackFromParryArc)
        {
            return Resolve(bAttackParryable, bAttackParryable, bInDodgeInvulnerability, bInParryWindow, bGuarding, bAttackFromParryArc);
        }

        public static EIncomingAttackResult Resolve(bool bAttackParryable, bool bAttackGuardable, bool bInDodgeInvulnerability, bool bInParryWindow, bool bGuarding, bool bAttackFromParryArc)
        {
            EIncomingAttackResult Result = Resolve(bAttackParryable, bInDodgeInvulnerability, bInParryWindow, bAttackFromParryArc);
            return Result == EIncomingAttackResult.Hit && bGuarding && bAttackGuardable && bAttackFromParryArc ? EIncomingAttackResult.Guarded : Result;
        }

        // 소유자(기력 차감·경직)와 호스트(HP)가 같은 식을 써야 결과가 맞는다
        public static float ResolveGuard(float IncomingDamage, float Stamina, float StaminaPerDamage, out float StaminaCost)
        {
            return ResolveGuard(IncomingDamage, 0f, Stamina, StaminaPerDamage, out StaminaCost);
        }

        public static float ResolveGuard(float IncomingDamage, float AttackStaminaDamage, float Stamina, float StaminaPerDamage, out float StaminaCost)
        {
            float Damage = DamageFormula.ComputeIncomingDamage(IncomingDamage);
            float Available = Math.Max(0f, Stamina);
            float Needed = AttackStaminaDamage > 0f ? AttackStaminaDamage : Damage * StaminaPerDamage;
            if (Needed <= 0f)
            {
                StaminaCost = 0f;
                return 0f;
            }

            if (Needed <= Available)
            {
                StaminaCost = Needed;
                return 0f;
            }

            StaminaCost = Available;
            return Damage * (1f - Available / Needed);
        }

        public static float ComputeGuardBreakStun(float OverflowDamage, float SecondsPerDamage, float MinSeconds, float MaxSeconds)
        {
            float Seconds = Math.Max(0f, OverflowDamage) * SecondsPerDamage;
            return Math.Min(Math.Max(Seconds, MinSeconds), Math.Max(MinSeconds, MaxSeconds));
        }

        // 입력 비용은 헛친 패링 연타를 막으려고 받는 것이라, 성공하면 낸 만큼 돌려준다 (DEC-132)
        public static float ResolveParryStaminaRefund(EIncomingAttackResult Result, float PaidParryCost)
        {
            return Result == EIncomingAttackResult.Parried ? Math.Max(0f, PaidParryCost) : 0f;
        }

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

        public static bool CanParryCancelAction(float Elapsed, float ActiveEnd, bool bAllowInRecovery, bool bAllowDuringAttack)
        {
            if (bAllowDuringAttack)
            {
                return true;
            }

            return bAllowInRecovery && Elapsed >= ActiveEnd;
        }

        public static float ResolveIncomingDamage(EIncomingAttackResult Result, float EnemyAttackDamage)
        {
            return Result == EIncomingAttackResult.Hit ? DamageFormula.ComputeIncomingDamage(EnemyAttackDamage) : 0f;
        }
    }
}
