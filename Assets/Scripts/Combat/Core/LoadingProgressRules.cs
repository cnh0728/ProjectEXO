using System;

namespace ProjectEXO.Combat.Core
{
    public struct FLoadingBar
    {
        public float Shown;
        public float From;
        public float To;
        public float StartedAt;
    }

    // UI 명세서 7장: 실제 진행률, 줄지 않음, 늘 때마다 정해진 시간 동안 부드럽게 채운다.
    public static class LoadingProgressRules
    {
        public static float Combine(float Level, float Art, bool bSpawned, float LevelWeight, float ArtWeight, float SpawnWeight)
        {
            float Lw = Math.Max(0f, LevelWeight);
            float Aw = Math.Max(0f, ArtWeight);
            float Sw = Math.Max(0f, SpawnWeight);
            float Total = Lw + Aw + Sw;
            if (Total <= 0f) return bSpawned ? 1f : 0f;
            return (Clamp01(Level) * Lw + Clamp01(Art) * Aw + (bSpawned ? Sw : 0f)) / Total;
        }

        public static void Reset(ref FLoadingBar Bar, float Value, float Now)
        {
            float V = Clamp01(Value);
            Bar.Shown = V;
            Bar.From = V;
            Bar.To = V;
            Bar.StartedAt = Now;
        }

        public static void SetTarget(ref FLoadingBar Bar, float Target, float Now)
        {
            float T = Clamp01(Target);
            if (T <= Bar.To) return;
            Bar.From = Bar.Shown;
            Bar.To = T;
            Bar.StartedAt = Now;
        }

        public static float Tick(ref FLoadingBar Bar, float Now, float FillSeconds)
        {
            float K = FillSeconds <= 0f ? 1f : Clamp01((Now - Bar.StartedAt) / FillSeconds);
            float Next = Bar.From + (Bar.To - Bar.From) * K;
            if (Next > Bar.Shown) Bar.Shown = Next;
            return Bar.Shown;
        }

        // 0 → Count → 0 … 순서로 점이 하나씩 늘었다가 모두 사라진다.
        public static int VisibleDots(float Elapsed, float StepSeconds, int Count)
        {
            if (Count <= 0 || StepSeconds <= 0f || Elapsed < 0f) return 0;
            // 2.0/0.4 comes out as 4.999…, so a step boundary would land one step late without the nudge.
            long Step = (long)Math.Floor(Elapsed / StepSeconds + 1e-4);
            return (int)(Step % (Count + 1));
        }

        private static float Clamp01(float V) => V < 0f ? 0f : (V > 1f ? 1f : V);
    }
}
