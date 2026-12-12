using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public static class SlowMotion
    {
        private static bool bRunning;
        private static float EndUnscaledTime;
        private static float RestoreScale = 1f;
        private static SlowMotionRunner Runner;

        public static bool bActive => bRunning;

        public static void Begin(float Scale, float RealSeconds)
        {
            if (RealSeconds <= 0f || Scale >= 1f)
            {
                return;
            }

            // 타격 슬로우 중의 배속을 되돌릴 값으로 기억하면 게임이 계속 느려진다
            HitSlowMotion.Cancel();
            if (!bRunning)
            {
                RestoreScale = Time.timeScale;
            }

            bRunning = true;
            EndUnscaledTime = Time.unscaledTime + RealSeconds;
            Time.timeScale = Mathf.Max(0.01f, Scale);
            EnsureRunner();
        }

        public static void Cancel()
        {
            if (!bRunning)
            {
                return;
            }

            bRunning = false;
            Time.timeScale = RestoreScale;
        }

        public static bool ShouldEnd(float EndTime, float Now) => Now >= EndTime;

        internal static void Tick(float NowUnscaled)
        {
            if (bRunning && ShouldEnd(EndUnscaledTime, NowUnscaled))
            {
                Cancel();
            }
        }

        private static void EnsureRunner()
        {
            if (Runner != null || !Application.isPlaying)
            {
                return;
            }

            GameObject Go = new GameObject("SlowMotionRunner");
            Go.hideFlags = HideFlags.HideAndDontSave;
            Object.DontDestroyOnLoad(Go);
            Runner = Go.AddComponent<SlowMotionRunner>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            bRunning = false;
            EndUnscaledTime = 0f;
            RestoreScale = 1f;
            Runner = null;
        }
    }

    public sealed class SlowMotionRunner : MonoBehaviour
    {
        private void Update()
        {
            SlowMotion.Tick(Time.unscaledTime);
        }

        private void OnDestroy()
        {
            SlowMotion.Cancel();
        }
    }
}
