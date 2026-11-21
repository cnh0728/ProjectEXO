using System;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public static class GameplayInputLock
    {
        private static int Count;
        private static int LockedFrame = -100;
        private static int ReleasedFrame = -100;

        public static bool bLocked => Count > 0;

        public static bool bJustLocked => Count > 0 && Time.frameCount - LockedFrame <= 1;

        public static bool bLockedOrReleasedThisFrame => Count > 0 || ReleasedFrame == Time.frameCount;

        public static event Action SkipPressed;

        private static float CoastSeconds;
        private static float LockedTime;

        public static void Acquire()
        {
            Acquire(0f);
        }

        public static void Acquire(float InCoastSeconds)
        {
            if (Count == 0)
            {
                LockedFrame = Time.frameCount;
                LockedTime = Time.time;
                CoastSeconds = Mathf.Max(0f, InCoastSeconds);
            }

            Count++;
        }

        public static float CoastScale
        {
            get
            {
                if (Count == 0 || CoastSeconds <= 0f)
                {
                    return 0f;
                }

                float T = Mathf.Clamp01((Time.time - LockedTime) / CoastSeconds);
                return 1f - T * T * (3f - 2f * T);
            }
        }

        public static void Release()
        {
            if (Count > 0)
            {
                Count--;
                if (Count == 0) ReleasedFrame = Time.frameCount;
            }
        }

        public static void RaiseSkipPressed()
        {
            SkipPressed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Count = 0;
            LockedFrame = -100;
            ReleasedFrame = -100;
            CoastSeconds = 0f;
            LockedTime = 0f;
            SkipPressed = null;
        }
    }
}
