namespace ProjectEXO.Combat.Core
{
    public static class GuardReleaseRules
    {
        public static bool IsForcedGuardBreak(float GuardBreakStun)
        {
            return GuardBreakStun > 0f;
        }

        public static float ResolveGuardedDamage(float GuardBreakStun, float IncomingDamage, float AttackStaminaDamage, float Stamina, float StaminaPerDamage, out float StaminaCost)
        {
            if (IsForcedGuardBreak(GuardBreakStun))
            {
                StaminaCost = 0f;
                return 0f;
            }

            return ParryRules.ResolveGuard(IncomingDamage, AttackStaminaDamage, Stamina, StaminaPerDamage, out StaminaCost);
        }
    }
}
