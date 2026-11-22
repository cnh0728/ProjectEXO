using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public static class BgmDuck
    {
        private static float FromScale = 1f;
        private static float ToScale = 1f;
        private static float StartTime;
        private static float FadeSeconds;
        private static int Holders;

        public static float CurrentScale => Evaluate(FromScale, ToScale, StartTime, FadeSeconds, Time.unscaledTime);

        public static int HolderCount => Holders;

        public static void Begin(float TargetScale, float InFadeSeconds)
        {
            Holders++;
            Retarget(Mathf.Clamp01(TargetScale), InFadeSeconds);
        }

        public static void End(float InFadeSeconds)
        {
            if (Holders == 0)
            {
                return;
            }

            Holders--;
            if (Holders == 0)
            {
                Retarget(1f, InFadeSeconds);
            }
        }

        public static float Evaluate(float From, float To, float Start, float Fade, float Now)
        {
            if (Fade <= 0f || Now >= Start + Fade)
            {
                return To;
            }

            return Mathf.Lerp(From, To, Mathf.Clamp01((Now - Start) / Fade));
        }

        private static void Retarget(float Target, float InFadeSeconds)
        {
            FromScale = CurrentScale;
            ToScale = Target;
            StartTime = Time.unscaledTime;
            FadeSeconds = Mathf.Max(0f, InFadeSeconds);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            FromScale = 1f;
            ToScale = 1f;
            StartTime = 0f;
            FadeSeconds = 0f;
            Holders = 0;
        }
    }
}
