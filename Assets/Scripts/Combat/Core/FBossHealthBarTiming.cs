using System;

namespace ProjectEXO.Combat.Core
{
    [Serializable]
    public struct FBossHealthBarTiming
    {
        public float AppearSeconds;
        public float AppearRisePixels;
        public float DelayHoldSeconds;
        public float DelayDrainSeconds;
        public float ShakeSeconds;
        public float ShakePixels;
        public float FrameFlashSeconds;
        public float DeathGraceSeconds;
        public float DeathFadeSeconds;
        public float DeathInkPortion;

        public static FBossHealthBarTiming Default => new FBossHealthBarTiming
        {
            AppearSeconds = 0.8f,
            AppearRisePixels = 24f,
            DelayHoldSeconds = 0.5f,
            DelayDrainSeconds = 1f,
            ShakeSeconds = 0.1f,
            ShakePixels = 2.5f,
            FrameFlashSeconds = 0.15f,
            DeathGraceSeconds = 0.2f,
            DeathFadeSeconds = 1.2f,
            DeathInkPortion = 0.6f,
        };
    }
}
