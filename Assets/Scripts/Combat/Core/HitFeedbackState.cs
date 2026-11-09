using System;

namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-11-09 추가] 플레이어 피격 연출의 순수 C# 시뮬레이션. 카메라 셰이크 강도(0~StackCap), 피격 플래시 비네팅(0~1), 저체력 비네팅(0~1)을
    /// 시간에 따라 진행한다. 표현(카메라 오프셋·Volume·색)은 Gameplay의 <c>HitFeedback</c>이 이 값을 읽어 적용한다.
    /// 시간은 호출자가 넘긴 DeltaTime(초)으로만 진행한다 — Gameplay는 unscaled 시간을 넘겨 Time.timeScale 영향을 받지 않게 한다.
    /// 규칙:
    ///  - 피격: 강도 = clamp(비율 × 배율, Min, Max). 셰이크는 "남은 강도 + 새 강도"를 StackCap으로 자르고 타이머를 다시 시작한다.
    ///    플래시는 max(남은 값, 새 값)으로 즉시 켜고 FadeSeconds에 걸쳐 선형으로 꺼진다.
    ///  - 셰이크 감쇠: 강도 × (1 − t)^DecayPower (t = 경과/지속). DecayPower 2 = ease-out.
    ///  - 저체력: 체력 비율이 임계 미만이면 기본 강도 = lerp(Min, Max, (임계 − 비율)/임계)에 주기 PulsePeriod 맥동을 곱한 값을 목표로,
    ///    아니면 0을 목표로 FadeSeconds 속도로 따라간다(회복 시 자연스럽게 사라짐).
    ///  - 비네팅 출력 = max(플래시, 저체력).
    /// </summary>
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

        /// <summary>현재 셰이크 강도. 0이면 흔들림 없음. 최대 <see cref="FHitFeedbackTuning.ShakeStackCap"/>.</summary>
        public float ShakeStrength { get; private set; }
        /// <summary>피격 플래시 비네팅 강도 0~1.</summary>
        public float FlashIntensity { get; private set; }
        /// <summary>저체력 비네팅 강도 0~1 (맥동 포함, 페이드 적용).</summary>
        public float LowHealthIntensity { get; private set; }
        /// <summary>최종 비네팅 강도 = max(플래시, 저체력).</summary>
        public float VignetteIntensity => FlashIntensity > LowHealthIntensity ? FlashIntensity : LowHealthIntensity;
        /// <summary>셰이크·플래시·저체력 중 하나라도 보이는가 (표현 측이 Volume을 끄고 켤 때 쓴다).</summary>
        public bool bIsActive => ShakeStrength > 0f || FlashIntensity > 0f || LowHealthIntensity > 0f;
        /// <summary>마지막으로 넣은 체력 비율.</summary>
        public float CurrentHealthRatio => HealthRatio;

        /// <summary>피격 등록. <paramref name="DamageRatio"/> = 받은 데미지 / 최대 체력 (0 이하면 무시).</summary>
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

        /// <summary>현재 체력 비율(0~1)을 알려 준다. 저체력 비네팅의 목표가 바뀐다 — 즉시 반영이 아니라 Tick에서 페이드로 따라간다.</summary>
        public void SetHealthRatio(float InHealthRatio)
        {
            HealthRatio = Clamp(InHealthRatio, 0f, 1f);
        }

        /// <summary>시간 진행. <paramref name="DeltaTime"/>은 초(unscaled 권장).</summary>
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

        /// <summary>모든 상태를 지운다 (세션 이탈·리스폰 정리).</summary>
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
