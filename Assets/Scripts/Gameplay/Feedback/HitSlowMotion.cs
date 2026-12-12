using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public struct FHitSlowState
    {
        public float SlowLeft;
        public float Debt;
        public int CatchUpLeft;
    }

    public static class HitSlowMotion
    {
        // 한 프레임에 다 건너뛰면 가장 짧은 적 공격 판정(0.1초)이 통째로 빠질 수 있다
        public const int CatchUpFrames = 2;

        private static FHitSlowState State;
        private static float SlowScale = 1f;
        private static float NextAllowedTime;
        private static int BeginFrame;
        private static HitSlowMotionRunner Runner;

        public static bool bActive { get; private set; }

        public static void Begin(float Scale, float RealSeconds, float MinInterval)
        {
            // 배속이 1이 아니면 보스 마무리 슬로우나 이 슬로우가 이미 도는 중이다
            if (RealSeconds <= 0f || Scale >= 1f || Time.timeScale != 1f || Time.unscaledTime < NextAllowedTime)
            {
                return;
            }

            State = NewState(RealSeconds);
            SlowScale = Mathf.Max(0.01f, Scale);
            NextAllowedTime = Time.unscaledTime + MinInterval;
            BeginFrame = Time.frameCount;
            bActive = true;
            Time.timeScale = SlowScale;
            EnsureRunner();
        }

        public static void Cancel()
        {
            if (!bActive)
            {
                return;
            }

            bActive = false;
            Time.timeScale = 1f;
        }

        public static FHitSlowState NewState(float RealSeconds) => new FHitSlowState { SlowLeft = RealSeconds, CatchUpLeft = CatchUpFrames };

        // 방금 지난 프레임의 두 델타로 다음 프레임 배속을 정한다. false면 끝.
        public static bool TryStep(ref FHitSlowState S, float Scale, float UnscaledDelta, float Delta, out float NextScale)
        {
            S.SlowLeft -= UnscaledDelta;
            S.Debt += UnscaledDelta - Delta;
            NextScale = Scale;
            if (S.SlowLeft > 0f)
            {
                return true;
            }

            if (S.CatchUpLeft <= 0 || S.Debt <= 0f || UnscaledDelta <= 0f)
            {
                NextScale = 1f;
                return false;
            }

            NextScale = Mathf.Min(100f, 1f + S.Debt / (S.CatchUpLeft * UnscaledDelta));
            S.CatchUpLeft--;
            return true;
        }

        internal static void Tick()
        {
            if (!bActive || Time.frameCount == BeginFrame)
            {
                return;
            }

            if (TryStep(ref State, SlowScale, Time.unscaledDeltaTime, Time.deltaTime, out float NextScale))
            {
                Time.timeScale = NextScale;
            }
            else
            {
                Cancel();
            }
        }

        private static void EnsureRunner()
        {
            if (Runner != null)
            {
                return;
            }

            GameObject Go = new GameObject("HitSlowMotionRunner");
            Go.hideFlags = HideFlags.HideAndDontSave;
            Object.DontDestroyOnLoad(Go);
            Runner = Go.AddComponent<HitSlowMotionRunner>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            bActive = false;
            NextAllowedTime = 0f;
            Runner = null;
        }
    }

    public sealed class HitSlowMotionRunner : MonoBehaviour
    {
        private void Update()
        {
            HitSlowMotion.Tick();
        }

        private void OnDestroy()
        {
            HitSlowMotion.Cancel();
        }
    }
}
