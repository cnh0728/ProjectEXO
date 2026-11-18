using System;

namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-11-18 추가] DEC-073: 진입 컷씬 카메라 컷의 시각. 컷은 컷씬 단계(<see cref="FBossIntroStep"/>)에 매달려 있다 —
    /// 단계의 시작 시각을 바꾸면 그 단계의 컷이 함께 움직인다.
    /// </summary>
    [Serializable]
    public sealed class FBossIntroShotTiming
    {
        /// <summary>이 컷이 속한 단계 번호 (BossIntroData의 Steps 순서, 0부터).</summary>
        public int StepIndex;
        /// <summary>단계가 시작되고 이 시간(초) 뒤에 컷이 시작된다.</summary>
        public float Delay;
        /// <summary>앞 화면에서 이 컷으로 넘어오는 데 걸리는 시간(초). 0 = 즉시 컷.</summary>
        public float BlendSeconds;
    }

    /// <summary>[2026-11-18 추가] DEC-073: 진입 컷씬 카메라 컷·레터박스 규칙 (순수 함수 — EditMode로 검증).</summary>
    public static class BossIntroShotRules
    {
        /// <summary>컷의 시작 시각(컷씬 시작 기준, 초). 단계 번호가 잘못됐으면 -1.</summary>
        public static float GetShotStartTime(FBossIntroConfig Cfg, FBossIntroShotTiming Timing)
        {
            if (Cfg == null || Cfg.Steps == null || Timing == null || Timing.StepIndex < 0 || Timing.StepIndex >= Cfg.Steps.Length
                || Cfg.Steps[Timing.StepIndex] == null)
            {
                return -1f;
            }

            return Cfg.Steps[Timing.StepIndex].StartTime + Math.Max(0f, Timing.Delay);
        }

        /// <summary>지금 보여 줄 컷 = 시작 시각이 지난 컷 중 가장 늦은 것. 아직 아무 컷도 시작하지 않았으면 -1. 시작 시각은 오름차순이어야 한다.</summary>
        public static int FindActiveShot(float[] StartTimes, int Count, float Elapsed)
        {
            int Active = -1;
            for (int I = 0; StartTimes != null && I < Count && I < StartTimes.Length; I++)
            {
                if (StartTimes[I] >= 0f && StartTimes[I] <= Elapsed)
                {
                    Active = I;
                }
            }

            return Active;
        }

        /// <summary>컷의 끝 시각 = 다음 컷의 시작, 마지막 컷이면 컷씬 전체 길이.</summary>
        public static float GetShotEndTime(float[] StartTimes, int Count, int Index, float TotalDuration)
        {
            return Index + 1 < Count && Index + 1 < StartTimes.Length ? StartTimes[Index + 1] : TotalDuration;
        }

        /// <summary>구간 안에서의 진행도 0~1 (길이가 0 이하면 1).</summary>
        public static float GetProgress(float StartTime, float EndTime, float Elapsed)
        {
            float Length = EndTime - StartTime;
            if (Length <= 0f)
            {
                return 1f;
            }

            float Ratio = (Elapsed - StartTime) / Length;
            return Ratio < 0f ? 0f : (Ratio > 1f ? 1f : Ratio);
        }

        /// <summary>느리게 출발해 느리게 멈추는 곡선 (0~1 → 0~1).</summary>
        public static float EaseInOut(float Ratio)
        {
            float T = Ratio < 0f ? 0f : (Ratio > 1f ? 1f : Ratio);
            return T * T * (3f - 2f * T);
        }

        /// <summary>
        /// 레터박스 띠 하나의 높이(화면 높이에 대한 비율). 화면이 목표 화면비보다 좁을 때만 생긴다 —
        /// 16:9 화면에 2.39:1이면 위아래 각각 약 0.128.
        /// </summary>
        public static float GetLetterboxBarRatio(float ScreenAspect, float TargetAspect)
        {
            if (ScreenAspect <= 0f || TargetAspect <= 0f || ScreenAspect >= TargetAspect)
            {
                return 0f;
            }

            return (1f - ScreenAspect / TargetAspect) * 0.5f;
        }

        /// <summary>데이터 점검: 컷의 단계 번호가 있고, 지연·전환 시간이 음수가 아니고, 시작 시각 순서인지.</summary>
        public static bool Validate(FBossIntroConfig Cfg, FBossIntroShotTiming[] Timings, out string Error)
        {
            Error = null;
            if (Cfg == null || Timings == null)
            {
                Error = "설정이 비어 있다";
                return false;
            }

            float Previous = 0f;
            for (int I = 0; I < Timings.Length; I++)
            {
                FBossIntroShotTiming Timing = Timings[I];
                if (Timing == null) { Error = $"컷 {I}: 비어 있다"; return false; }
                if (Timing.Delay < 0f) { Error = $"컷 {I}: 지연이 음수"; return false; }
                if (Timing.BlendSeconds < 0f) { Error = $"컷 {I}: 전환 시간이 음수"; return false; }
                float Start = GetShotStartTime(Cfg, Timing);
                if (Start < 0f) { Error = $"컷 {I}: 단계 번호 {Timing.StepIndex}이(가) 컷씬 단계에 없다"; return false; }
                if (Start < Previous) { Error = $"컷 {I}: 앞 컷보다 먼저 시작한다 (시작 시각 순서로 적는다)"; return false; }
                Previous = Start;
            }

            return true;
        }
    }
}
