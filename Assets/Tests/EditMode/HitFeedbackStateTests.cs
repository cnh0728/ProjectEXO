using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class HitFeedbackStateTests
    {
        private const float Step = 1f / 120f;

        private static FHitFeedbackTuning DefaultTuning()
        {
            return new FHitFeedbackTuning();
        }

        private static void Advance(HitFeedbackState State, FHitFeedbackTuning Tuning, float Seconds)
        {
            int Steps = (int)(Seconds / Step + 0.5f);
            for (int I = 0; I < Steps; I++)
            {
                State.Tick(Step, Tuning);
            }
        }

        [Test]
        public void RegisterHit_LargerDamageRatio_StrongerShakeAndFlash()
        {
            FHitFeedbackTuning Tuning = DefaultTuning();
            HitFeedbackState Small = new HitFeedbackState();
            HitFeedbackState Large = new HitFeedbackState();

            Small.RegisterHit(0.1f, Tuning);
            Large.RegisterHit(0.4f, Tuning);

            Assert.Greater(Large.ShakeStrength, Small.ShakeStrength);
            Assert.Greater(Large.FlashIntensity, Small.FlashIntensity);
        }

        [Test]
        public void RegisterHit_StrengthClampedBetweenMinAndMax()
        {
            FHitFeedbackTuning Tuning = DefaultTuning();
            HitFeedbackState Tiny = new HitFeedbackState();
            HitFeedbackState Huge = new HitFeedbackState();

            Tiny.RegisterHit(0.001f, Tuning);
            Huge.RegisterHit(5f, Tuning);

            Assert.AreEqual(Tuning.ShakeMinStrength, Tiny.ShakeStrength, 1e-5f);
            Assert.AreEqual(Tuning.ShakeMaxStrength, Huge.ShakeStrength, 1e-5f);
            Assert.AreEqual(Tuning.FlashMinIntensity, Tiny.FlashIntensity, 1e-5f);
            Assert.AreEqual(Tuning.FlashMaxIntensity, Huge.FlashIntensity, 1e-5f);
        }

        [Test]
        public void RegisterHit_Repeated_ShakeNeverExceedsStackCap()
        {
            FHitFeedbackTuning Tuning = DefaultTuning();
            HitFeedbackState State = new HitFeedbackState();

            for (int I = 0; I < 20; I++)
            {
                State.RegisterHit(0.5f, Tuning); // 개별 강도 1.0 → 누적 시 상한 1.3에서 멈춘다
                State.Tick(Step, Tuning);
                Assert.LessOrEqual(State.ShakeStrength, Tuning.ShakeStackCap + 1e-5f);
            }

            Assert.Greater(State.ShakeStrength, Tuning.ShakeMaxStrength, "연속 피격은 단발 상한보다는 커야 누적이 의미 있다");
        }

        [Test]
        public void RegisterHit_Repeated_FlashNeverExceedsOne()
        {
            FHitFeedbackTuning Tuning = DefaultTuning();
            HitFeedbackState State = new HitFeedbackState();

            for (int I = 0; I < 10; I++)
            {
                State.RegisterHit(0.9f, Tuning);
                Assert.LessOrEqual(State.FlashIntensity, 1f);
            }
        }

        [Test]
        public void Tick_ShakeDecaysMonotonicallyAndEndsWithinDuration()
        {
            FHitFeedbackTuning Tuning = DefaultTuning();
            HitFeedbackState State = new HitFeedbackState();
            State.RegisterHit(1f, Tuning); // 지속 = MaxDuration

            float Previous = State.ShakeStrength;
            float Elapsed = 0f;
            while (Elapsed < Tuning.ShakeMaxDuration)
            {
                State.Tick(Step, Tuning);
                Elapsed += Step;
                Assert.LessOrEqual(State.ShakeStrength, Previous + 1e-6f, "감쇠는 단조 감소");
                Previous = State.ShakeStrength;
            }

            State.Tick(Step, Tuning);
            Assert.AreEqual(0f, State.ShakeStrength);
        }

        [Test]
        public void Tick_ShakeDecay_IsEaseOut_FrontLoaded()
        {
            FHitFeedbackTuning Tuning = DefaultTuning();
            HitFeedbackState State = new HitFeedbackState();
            State.RegisterHit(1f, Tuning);
            float Peak = State.ShakeStrength;

            Advance(State, Tuning, Tuning.ShakeMaxDuration * 0.5f);

            // (1 - 0.5)^2 = 0.25 → 절반 시점에 이미 25% 이하로 떨어져 있어야 ease-out
            Assert.Less(State.ShakeStrength, Peak * 0.3f);
        }

        [Test]
        public void Tick_ShakeDuration_ScalesWithDamageRatio()
        {
            FHitFeedbackTuning Tuning = DefaultTuning();
            HitFeedbackState Light = new HitFeedbackState();
            HitFeedbackState Heavy = new HitFeedbackState();
            Light.RegisterHit(0.05f, Tuning);
            Heavy.RegisterHit(1f, Tuning);

            Advance(Light, Tuning, Tuning.ShakeMinDuration + Step * 2f);
            Advance(Heavy, Tuning, Tuning.ShakeMinDuration + Step * 2f);

            Assert.AreEqual(0f, Light.ShakeStrength, "약한 피격은 최소 지속 안에 끝난다");
            Assert.Greater(Heavy.ShakeStrength, 0f, "강한 피격은 최소 지속 뒤에도 남아 있다");
        }

        [Test]
        public void Tick_FlashFadesToZeroAfterFadeSeconds()
        {
            FHitFeedbackTuning Tuning = DefaultTuning();
            HitFeedbackState State = new HitFeedbackState();
            State.RegisterHit(0.5f, Tuning);
            float Peak = State.FlashIntensity;

            Advance(State, Tuning, Tuning.FlashFadeSeconds * 0.5f);
            Assert.Greater(State.FlashIntensity, 0f);
            Assert.Less(State.FlashIntensity, Peak);

            Advance(State, Tuning, Tuning.FlashFadeSeconds * 0.5f + Step * 2f);
            Assert.AreEqual(0f, State.FlashIntensity);
        }

        [Test]
        public void LowHealth_AboveThreshold_NoVignette()
        {
            FHitFeedbackTuning Tuning = DefaultTuning();
            HitFeedbackState State = new HitFeedbackState();
            State.SetHealthRatio(Tuning.LowHealthThreshold + 0.05f);

            Advance(State, Tuning, 2f);

            Assert.AreEqual(0f, State.LowHealthIntensity);
            Assert.IsFalse(State.bIsActive);
        }

        [Test]
        public void LowHealth_BelowThreshold_PulsesWithConfiguredPeriod()
        {
            FHitFeedbackTuning Tuning = DefaultTuning();
            HitFeedbackState State = new HitFeedbackState();
            State.SetHealthRatio(0.2f);
            Advance(State, Tuning, Tuning.LowHealthFadeSeconds + 0.1f); // 페이드 완료

            float Min = float.MaxValue;
            float Max = float.MinValue;
            int StepsPerPeriod = (int)(Tuning.LowHealthPulsePeriod / Step + 0.5f);
            float[] Samples = new float[StepsPerPeriod];
            for (int I = 0; I < StepsPerPeriod; I++)
            {
                State.Tick(Step, Tuning);
                Samples[I] = State.LowHealthIntensity;
                if (Samples[I] < Min) Min = Samples[I];
                if (Samples[I] > Max) Max = Samples[I];
            }

            Assert.Greater(Min, 0f, "저체력 비네팅은 맥동 중에도 꺼지지 않는다");
            Assert.Greater(Max - Min, 0.01f, "맥동 진폭이 있어야 한다");

            // 한 주기 뒤에는 거의 같은 값으로 돌아온다 (주기 = LowHealthPulsePeriod)
            State.Tick(Step, Tuning);
            Assert.AreEqual(Samples[0], State.LowHealthIntensity, 0.02f);
        }

        [Test]
        public void LowHealth_LowerHealth_StrongerVignette()
        {
            FHitFeedbackTuning Tuning = DefaultTuning();
            HitFeedbackState Mild = new HitFeedbackState();
            HitFeedbackState Critical = new HitFeedbackState();
            Mild.SetHealthRatio(0.25f);
            Critical.SetHealthRatio(0.05f);

            // 같은 위상에서 비교하기 위해 같은 시간만큼 진행
            Advance(Mild, Tuning, Tuning.LowHealthFadeSeconds * 2f);
            Advance(Critical, Tuning, Tuning.LowHealthFadeSeconds * 2f);

            Assert.Greater(Critical.LowHealthIntensity, Mild.LowHealthIntensity);
        }

        [Test]
        public void LowHealth_HealedAboveThreshold_FadesOutWithinFadeSeconds()
        {
            FHitFeedbackTuning Tuning = DefaultTuning();
            HitFeedbackState State = new HitFeedbackState();
            State.SetHealthRatio(0.1f);
            Advance(State, Tuning, Tuning.LowHealthFadeSeconds + 0.2f);
            Assert.Greater(State.LowHealthIntensity, 0f);

            State.SetHealthRatio(0.8f);
            State.Tick(Step, Tuning);
            Assert.Greater(State.LowHealthIntensity, 0f, "회복 직후 즉시 꺼지지 않고 페이드로 사라진다");

            Advance(State, Tuning, Tuning.LowHealthFadeSeconds + 0.1f);
            Assert.AreEqual(0f, State.LowHealthIntensity);
        }

        [Test]
        public void Vignette_FlashAndLowHealth_CombineAsMax()
        {
            FHitFeedbackTuning Tuning = DefaultTuning();
            HitFeedbackState State = new HitFeedbackState();
            State.SetHealthRatio(0.05f);
            Advance(State, Tuning, Tuning.LowHealthFadeSeconds + 0.2f);
            float Low = State.LowHealthIntensity;
            Assert.Greater(Low, 0f);

            State.RegisterHit(1f, Tuning); // 플래시 1.0
            Assert.AreEqual(1f, State.VignetteIntensity, 1e-5f, "플래시가 더 세면 플래시 값");

            Advance(State, Tuning, Tuning.FlashFadeSeconds + 0.1f); // 플래시 소멸
            Assert.AreEqual(0f, State.FlashIntensity);
            Assert.AreEqual(State.LowHealthIntensity, State.VignetteIntensity, 1e-6f, "플래시가 꺼지면 저체력 값으로");
        }

        [Test]
        public void Clear_ResetsEverything()
        {
            FHitFeedbackTuning Tuning = DefaultTuning();
            HitFeedbackState State = new HitFeedbackState();
            State.SetHealthRatio(0.05f);
            State.RegisterHit(1f, Tuning);
            Advance(State, Tuning, 0.3f);

            State.Clear();

            Assert.AreEqual(0f, State.ShakeStrength);
            Assert.AreEqual(0f, State.FlashIntensity);
            Assert.AreEqual(0f, State.LowHealthIntensity);
            Assert.AreEqual(1f, State.CurrentHealthRatio);
            Assert.IsFalse(State.bIsActive);
        }

        [Test]
        public void RegisterHit_ZeroOrNegativeDamage_Ignored()
        {
            FHitFeedbackTuning Tuning = DefaultTuning();
            HitFeedbackState State = new HitFeedbackState();

            State.RegisterHit(0f, Tuning);
            State.RegisterHit(-0.5f, Tuning);

            Assert.AreEqual(0f, State.ShakeStrength);
            Assert.AreEqual(0f, State.FlashIntensity);
        }

        [Test]
        public void RegisterShake_ShakesWithoutFlash_AndFadesOut()
        {
            FHitFeedbackTuning Tuning = DefaultTuning();
            HitFeedbackState State = new HitFeedbackState();
            State.RegisterShake(0.5f, 0.35f, Tuning);
            Assert.AreEqual(0.5f, State.ShakeStrength, 1e-4f);
            Assert.AreEqual(0f, State.FlashIntensity, "맞지 않은 충격에 피격 테두리가 뜨면 안 된다.");
            Advance(State, Tuning, 0.4f);
            Assert.AreEqual(0f, State.ShakeStrength);
        }

        [Test]
        public void RegisterShake_WeakerThanCurrentHitShake_IsIgnored()
        {
            FHitFeedbackTuning Tuning = DefaultTuning();
            HitFeedbackState State = new HitFeedbackState();
            State.RegisterHit(0.4f, Tuning);
            float FromHit = State.ShakeStrength;
            State.RegisterShake(FromHit * 0.5f, 5f, Tuning);
            Assert.AreEqual(FromHit, State.ShakeStrength, 1e-4f);
            Advance(State, Tuning, Tuning.ShakeMaxDuration + 0.05f);
            Assert.AreEqual(0f, State.ShakeStrength, "약한 흔들림이 피격 흔들림의 길이를 늘리면 안 된다.");
        }

        [Test]
        public void RegisterShake_AboveStackCap_IsCapped()
        {
            FHitFeedbackTuning Tuning = DefaultTuning();
            HitFeedbackState State = new HitFeedbackState();
            State.RegisterShake(Tuning.ShakeStackCap * 3f, 0.3f, Tuning);
            Assert.AreEqual(Tuning.ShakeStackCap, State.ShakeStrength, 1e-4f);
        }
    }
}
