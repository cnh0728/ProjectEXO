namespace ProjectEXO.Combat.Core
{
    public static class HitStunRules
    {
        public static float Resolve(float AttackHitStunOverride, float PlayerDefaultHitStun)
        {
            return AttackHitStunOverride > 0f ? AttackHitStunOverride : PlayerDefaultHitStun;
        }
    }
}
