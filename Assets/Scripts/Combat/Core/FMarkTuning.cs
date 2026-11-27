namespace ProjectEXO.Combat.Core
{
    public struct FMarkTuning
    {
        public float MarkDuration;
        public float MarkCooldown;
        public float GroggyDuration;
        public float NoPrimaryPostureBonus;

        public static FMarkTuning From(FCoopRuleConfig Config)
        {
            return new FMarkTuning
            {
                MarkDuration = Config.MarkDuration,
                MarkCooldown = Config.MarkCooldown,
                GroggyDuration = Config.GroggyDuration,
                NoPrimaryPostureBonus = 0f
            };
        }
    }
}
