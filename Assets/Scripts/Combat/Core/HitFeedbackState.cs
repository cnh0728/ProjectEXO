using System;

namespace ProjectEXO.Combat.Core
{
    public sealed class HitFeedbackState
    {
        private const float TwoPi = 6.2831853f;

        private float ShakePeak;
        private float ShakeElapsed;
        private float ShakeDuration;

        private float FlashPeak;
        private float FlashElapsed;

        private float HealthRatio = 1f;
        private float LowHealthBase;
        private float PulsePhase;

        public float ShakeStrength { get; private set; }
        public float FlashIntensity { get; private set; }
        public float LowHealthIntensity { get; private set; }
        public float VignetteIntensity => FlashIntensity > LowHealthIntensity ? FlashIntensity : LowHealthIntensity;
        public bool bIsActive => ShakeStrength > 0f || FlashIntensity > 0f || LowHealthIntensity > 0f;
        public float CurrentHealthRatio => HealthRatio;

        public void RegisterHit(float DamageRatio, FHitFeedbackTuning Tuning)
        {
            if (DamageRatio <= 0f || Tuning == null)
            {
                return;
            }

            float Ratio01 = DamageRatio > 1f ? 1f : DamageRatio;

            float Added = Clamp(DamageRatio * Tuning.ShakeStrengthPerDamageRatio, Tuning.ShakeMinStrength, Tuning.ShakeMaxStrength);
            float Stacked = ShakeStrength + Added;
            float Cap = Tuning.ShakeStackCap > 0f ? Tuning.ShakeStackCap : Tuning.ShakeMaxStrength;
            ShakePeak = Stacked > Cap ? Cap : Stacked;
            ShakeElapsed = 0f;
            ShakeDuration = Max(0.0001f, Lerp(Tuning.ShakeMinDuration, Tuning.ShakeMaxDuration, Ratio01));
            ShakeStrength = ShakePeak;

            float Flash = Clamp(DamageRatio * Tuning.FlashIntensityPerDamageRatio, Tuning.FlashMinIntensity, Tuning.FlashMaxIntensity);
            FlashPeak = Flash > FlashIntensity ? Flash : FlashIntensity;
            if (FlashPeak > 1f) FlashPeak = 1f;
            FlashElapsed = 0f;
            FlashIntensity = FlashPeak;
        }

        public void RegisterShake(float Strength, float Seconds, FHitFeedbackTuning Tuning)
        {
            if (Strength <= 0f || Seconds <= 0f || Tuning == null)
            {
                return;
            }

            // 피격 흔들림과 합치지 않는다 — 맞지 않은 충격이 피격보다 세지면 안 되므로 더 큰 쪽만 남긴다
            float Cap = Tuning.ShakeStackCap > 0f ? Tuning.ShakeStackCap : Tuning.ShakeMaxStrength;
            float Capped = Strength > Cap ? Cap : Strength;
            if (Capped <= ShakeStrength)
            {
                return;
            }

            ShakePeak = Capped;
            ShakeElapsed = 0f;
            ShakeDuration = Seconds;
            ShakeStrength = ShakePeak;
        }

        public void SetHealthRatio(float InHealthRatio)
        {
            HealthRatio = Clamp(InHealthRatio, 0f, 1f);
        }

        public void Tick(float DeltaTime, FHitFeedbackTuning Tuning)
        {
            if (DeltaTime <= 0f || Tuning == null)
            {
                return;
            }

            // 셰이크: ease-out 감쇠
            if (ShakePeak > 0f)
            {
                ShakeElapsed += DeltaTime;
                float T = ShakeDuration > 0f ? ShakeElapsed / ShakeDuration : 1f;
                if (T >= 1f)
                {
                    ShakePeak = 0f;
                    ShakeStrength = 0f;
                }
                else
                {
                    float Power = Tuning.ShakeDecayPower > 0f ? Tuning.ShakeDecayPower : 1f;
                    ShakeStrength = ShakePeak * (float)Math.Pow(1f - T, Power);
                }
            }

            // 플래시: 선형 페이드아웃
            if (FlashPeak > 0f)
            {
                FlashElapsed += DeltaTime;
                float Fade = Tuning.FlashFadeSeconds > 0f ? Tuning.FlashFadeSeconds : 0.0001f;
                float T = FlashElapsed / Fade;
                if (T >= 1f)
                {
                    FlashPeak = 0f;
                    FlashIntensity = 0f;
                }
                else
                {
                    FlashIntensity = FlashPeak * (1f - T);
                }
            }

            // 저체력: 기본 강도를 페이드로 따라가고, 맥동을 곱한다
            float TargetBase = 0f;
            if (Tuning.LowHealthThreshold > 0f && HealthRatio < Tuning.LowHealthThreshold)
            {
                float Depth = (Tuning.LowHealthThreshold - HealthRatio) / Tuning.LowHealthThreshold; // 임계 바로 아래 0 → 체력 0에서 1
                TargetBase = Lerp(Tuning.LowHealthMinIntensity, Tuning.LowHealthMaxIntensity, Clamp(Depth, 0f, 1f));
            }

            float FadeSeconds = Tuning.LowHealthFadeSeconds > 0f ? Tuning.LowHealthFadeSeconds : 0.0001f;
            float MaxStep = Tuning.LowHealthMaxIntensity > 0f ? Tuning.LowHealthMaxIntensity * DeltaTime / FadeSeconds : DeltaTime / FadeSeconds;
            LowHealthBase = MoveTowards(LowHealthBase, TargetBase, MaxStep);

            if (LowHealthBase > 0f)
            {
                float Period = Tuning.LowHealthPulsePeriod > 0f ? Tuning.LowHealthPulsePeriod : 1f;
                PulsePhase += DeltaTime / Period;
                if (PulsePhase >= 1f) PulsePhase -= (float)Math.Floor(PulsePhase);
                float Depth = Clamp(Tuning.LowHealthPulseDepth, 0f, 1f);
                // cos 맥동: phase 0에서 최대, 0.5에서 최소
                float Pulse = 1f - Depth * 0.5f * (1f - (float)Math.Cos(PulsePhase * TwoPi));
                LowHealthIntensity = Clamp(LowHealthBase * Pulse, 0f, 1f);
            }
            else
            {
                PulsePhase = 0f;
                LowHealthIntensity = 0f;
            }
        }

        public void Clear()
        {
            ShakePeak = 0f;
            ShakeElapsed = 0f;
            ShakeStrength = 0f;
            FlashPeak = 0f;
            FlashElapsed = 0f;
            FlashIntensity = 0f;
            HealthRatio = 1f;
            LowHealthBase = 0f;
            PulsePhase = 0f;
            LowHealthIntensity = 0f;
        }

        private static float Clamp(float Value, float Min, float Max)
        {
            if (Min > Max) Max = Min;
            return Value < Min ? Min : (Value > Max ? Max : Value);
        }

        private static float Lerp(float A, float B, float T)
        {
            return A + (B - A) * T;
        }

        private static float Max(float A, float B)
        {
            return A > B ? A : B;
        }

        private static float MoveTowards(float Current, float Target, float MaxDelta)
        {
            float Diff = Target - Current;
            if (Diff > MaxDelta) return Current + MaxDelta;
            if (Diff < -MaxDelta) return Current - MaxDelta;
            return Target;
        }
    }
}
