using System;

namespace ProjectEXO.Combat.Core
{
    [Serializable]
    public struct FVictoryBannerTiming
    {
        public float DimInSeconds;
        public float InkAt;
        public float InkInSeconds;
        public float TextInAt;
        public float TextRevealSeconds;
        public float TextOutAt;
        public float TextOutSeconds;
        public float BgmRestoreAt;
        public float ExitAt;
        public float ExitSeconds;

        public static FVictoryBannerTiming Default => new FVictoryBannerTiming
        {
            DimInSeconds = 0.8f,
            InkAt = 0.8f,
            InkInSeconds = 1.5f,
            TextInAt = 1.5f,
            TextRevealSeconds = 1.8f,
            TextOutAt = 5.0f,
            TextOutSeconds = 1.5f,
            BgmRestoreAt = 5.0f,
            ExitAt = 6.5f,
            ExitSeconds = 0.5f,
        };

        public float TotalSeconds => Math.Max(TextOutAt + TextOutSeconds, ExitAt + ExitSeconds);

        public FVictoryBannerTiming Scaled(float Scale)
        {
            float S = Scale > 0f ? Scale : 1f;
            return new FVictoryBannerTiming
            {
                DimInSeconds = DimInSeconds * S,
                InkAt = InkAt * S,
                InkInSeconds = InkInSeconds * S,
                TextInAt = TextInAt * S,
                TextRevealSeconds = TextRevealSeconds * S,
                TextOutAt = TextOutAt * S,
                TextOutSeconds = TextOutSeconds * S,
                BgmRestoreAt = BgmRestoreAt * S,
                ExitAt = ExitAt * S,
                ExitSeconds = ExitSeconds * S,
            };
        }
    }

    public struct FVictoryBannerFrame
    {
        public float ScreenDim;
        public float InkSpread;
        public float InkAlpha;
        public float TextReveal;
        public float TextAlpha;
        public bool bTextStarted;
        public bool bRestoreBgm;
        public bool bFinished;
    }

    public static class VictoryBannerTimeline
    {
        public static FVictoryBannerFrame Evaluate(in FVictoryBannerTiming Timing, float Elapsed)
        {
            float Exit = SmoothStep(Ratio(Elapsed, Timing.ExitAt, Timing.ExitSeconds));
            float InkIn = Ratio(Elapsed, Timing.InkAt, Timing.InkInSeconds);
            bool bTextStarted = Elapsed >= Timing.TextInAt;

            return new FVictoryBannerFrame
            {
                ScreenDim = SmoothStep(Ratio(Elapsed, 0f, Timing.DimInSeconds)) * (1f - Exit),
                InkSpread = EaseOut(InkIn) * (1f - Exit * 0.5f),
                InkAlpha = Elapsed >= Timing.InkAt ? 1f - Exit : 0f,
                TextReveal = SmoothStep(Ratio(Elapsed, Timing.TextInAt, Timing.TextRevealSeconds)),
                TextAlpha = bTextStarted ? 1f - SmoothStep(Ratio(Elapsed, Timing.TextOutAt, Timing.TextOutSeconds)) : 0f,
                bTextStarted = bTextStarted,
                bRestoreBgm = Elapsed >= Timing.BgmRestoreAt,
                bFinished = Elapsed >= Timing.TotalSeconds,
            };
        }

        public static float Ratio(float Elapsed, float Start, float Duration)
        {
            if (Elapsed <= Start)
            {
                return 0f;
            }

            if (Duration <= 0f)
            {
                return 1f;
            }

            float T = (Elapsed - Start) / Duration;
            return T >= 1f ? 1f : T;
        }

        public static float EaseOut(float T)
        {
            float Inv = 1f - T;
            return 1f - Inv * Inv * Inv;
        }

        public static float SmoothStep(float T)
        {
            return T * T * (3f - 2f * T);
        }
    }
}
