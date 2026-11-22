using System;

namespace ProjectEXO.Combat.Core
{
    public sealed class BossGaugeDelayTracker
    {
        private float HoldSeconds;
        private float DrainSeconds;
        private float DrainFrom;
        private float LastHitTime;
        private bool bDraining;

        public float Fill { get; private set; } = 1f;
        public float Delay { get; private set; } = 1f;
        public bool bIsAnimating => bDraining;

        public void Configure(float InHoldSeconds, float InDrainSeconds)
        {
            HoldSeconds = Math.Max(0f, InHoldSeconds);
            DrainSeconds = Math.Max(0f, InDrainSeconds);
        }

        public void Reset(float Ratio)
        {
            Fill = Clamp01(Ratio);
            Delay = Fill;
            DrainFrom = Fill;
            bDraining = false;
        }

        public bool SetFill(float Ratio, float Now)
        {
            float Target = Clamp01(Ratio);
            if (Target >= Delay)
            {
                Reset(Target);
                return false;
            }

            bool bHit = Target < Fill;
            if (bHit)
            {
                Delay = Evaluate(Now);
                DrainFrom = Delay;
                LastHitTime = Now;
            }

            Fill = Target;
            if (HoldSeconds <= 0f && DrainSeconds <= 0f)
            {
                Delay = Fill;
                DrainFrom = Fill;
            }

            bDraining = Delay > Fill;
            return bHit;
        }

        public bool Tick(float Now)
        {
            if (!bDraining)
            {
                return false;
            }

            Delay = Evaluate(Now);
            if (Delay <= Fill)
            {
                Delay = Fill;
                bDraining = false;
            }

            return bDraining;
        }

        private float Evaluate(float Now)
        {
            if (!bDraining)
            {
                return Delay;
            }

            float Elapsed = Now - LastHitTime - HoldSeconds;
            if (Elapsed <= 0f)
            {
                return DrainFrom;
            }

            if (DrainSeconds <= 0f)
            {
                return Fill;
            }

            float T = Math.Min(1f, Elapsed / DrainSeconds);
            float Eased = T * T * (3f - 2f * T);
            return DrainFrom + (Fill - DrainFrom) * Eased;
        }

        private static float Clamp01(float Value)
        {
            if (float.IsNaN(Value)) return 0f;
            return Value < 0f ? 0f : (Value > 1f ? 1f : Value);
        }
    }
}
