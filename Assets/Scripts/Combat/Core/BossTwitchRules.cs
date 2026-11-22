using System;

namespace ProjectEXO.Combat.Core
{
    public static class BossTwitchRules
    {
        public static float ReleaseStart(float SnapSeconds, float HoldSeconds)
        {
            return Math.Max(0f, SnapSeconds) * 2f + Math.Max(0f, HoldSeconds);
        }

        public static float Duration(float SnapSeconds, float HoldSeconds, float ReleaseSeconds, float MaxDelay)
        {
            return ReleaseStart(SnapSeconds, HoldSeconds) + Math.Max(0f, ReleaseSeconds) + Math.Max(0f, MaxDelay);
        }

        public static float Envelope(float Since, float SnapSeconds, float Overshoot, float HoldSeconds, float ReleaseSeconds)
        {
            if (Since < 0f)
            {
                return 0f;
            }

            float Snap = BossIntroBeatRules.SnapWeight(Since, SnapSeconds, Overshoot);
            return Snap * BossIntroBeatRules.ReleaseWeight(Since, ReleaseStart(SnapSeconds, HoldSeconds), ReleaseSeconds);
        }

        public static float MoveScale(float Speed, float FullSpeed, float MovingScale)
        {
            if (FullSpeed <= 0f)
            {
                return 1f;
            }

            float T = Math.Min(1f, Math.Max(0f, Speed / FullSpeed));
            return 1f + (MovingScale - 1f) * T;
        }

        public static int PickWeighted(float[] Weights, int Count, float Roll01, int Exclude)
        {
            if (Weights == null)
            {
                return -1;
            }

            Count = Math.Min(Count, Weights.Length);
            float Total = 0f;
            for (int I = 0; I < Count; I++)
            {
                if (I != Exclude && Weights[I] > 0f) Total += Weights[I];
            }

            if (Total <= 0f)
            {
                return Exclude >= 0 && Exclude < Count && Weights[Exclude] > 0f ? Exclude : -1;
            }

            float Target = Math.Min(Math.Max(Roll01, 0f), 0.999999f) * Total;
            int Last = -1;
            for (int I = 0; I < Count; I++)
            {
                if (I == Exclude || Weights[I] <= 0f) continue;
                Last = I;
                Target -= Weights[I];
                if (Target < 0f) return I;
            }

            return Last;
        }
    }
}
