namespace ProjectEXO.Combat.Core
{
    public static class GuardReleaseRules
    {
        public static float ResolveGuardedDamage(bool bReleasesGuard, float IncomingDamage, float AttackStaminaDamage, float Stamina, float StaminaPerDamage, out float StaminaCost)
        {
            if (bReleasesGuard)
            {
                StaminaCost = 0f;
                return 0f;
            }

            return ParryRules.ResolveGuard(IncomingDamage, AttackStaminaDamage, Stamina, StaminaPerDamage, out StaminaCost);
        }

        public static bool CanEnterHeldGuard(bool bGuardHeld, bool bLockedUntilRelease)
        {
            return bGuardHeld && !bLockedUntilRelease;
        }

        public static bool NextReleaseLock(bool bGuardHeld, bool bLockedUntilRelease)
        {
            return bLockedUntilRelease && bGuardHeld;
        }
    }
}
