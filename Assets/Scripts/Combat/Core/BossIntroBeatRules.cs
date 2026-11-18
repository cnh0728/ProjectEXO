using System;

namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-11-18 추가] DEC-074: 진입 컷씬 조명 키 하나 — 이 시각부터 BlendSeconds에 걸쳐 달빛 배율·식힘 정도가 목표 값으로 간다.
    /// 시각은 컷씬 시작 기준(초). 컷씬 박자 데이터(BossIntroData.Beats)에서 컷씬 시작 때 만든다.
    /// </summary>
    [Serializable]
    public struct FBossIntroLightKey
    {
        public float Time;
        public float MoonScale;
        public float CoolBlend;
        /// <summary>[2026-11-18 추가] DEC-075: 기괴한 붉은 달빛으로 간 정도 0~1 (기획 "얼굴 공개 순간 달빛이 기괴한 붉은 조명으로"). 식힘보다 위에 덮인다.</summary>
        public float RevealBlend;
        public float BlendSeconds;
    }

    /// <summary>
    /// [2026-11-18 추가] DEC-074: 진입 컷씬 "박자"(단계 안의 세부 시점) 규칙 — 시각 계산, 조명 키 이어 붙이기, 키라이트 깜빡임, 관절 꺾임 가중치.
    /// 순수 함수라 EditMode로 검증한다. 각 피어가 자기 컷씬 경과 시간으로 계산한다(동기화 없음).
    /// </summary>
    public static class BossIntroBeatRules
    {
        /// <summary>박자 시각 = 단계 시작 + 지연(초). 단계 번호가 잘못됐으면 -1.</summary>
        public static float ResolveTime(FBossIntroConfig Cfg, int StepIndex, float Delay)
        {
            if (Cfg == null || Cfg.Steps == null || StepIndex < 0 || StepIndex >= Cfg.Steps.Length || Cfg.Steps[StepIndex] == null)
            {
                return -1f;
            }

            return Cfg.Steps[StepIndex].StartTime + Math.Max(0f, Delay);
        }

        /// <summary>경과 시간이 Previous → Current로 흐르는 사이에 Time을 지났는지 (첫 틱은 Previous에 음수).</summary>
        public static bool HasCrossed(float Time, float Previous, float Current)
        {
            return Time >= 0f && Time > Previous && Time <= Current;
        }

        /// <summary>
        /// 조명 키를 차례로 이어 붙인 지금 값. 첫 키 전에는 배율 1·식힘 0. 키는 시각 오름차순이어야 한다.
        /// 앞 키의 전환이 끝나기 전에 다음 키가 시작되면 그 순간의 값에서 출발한다 (튀지 않는다).
        /// </summary>
        public static void EvaluateLight(FBossIntroLightKey[] Keys, int Count, float Elapsed, out float MoonScale, out float CoolBlend)
        {
            EvaluateLight(Keys, Count, Elapsed, out MoonScale, out CoolBlend, out _);
        }

        /// <summary>[2026-11-18 추가] DEC-075: 붉은 달빛 정도까지 함께 낸다.</summary>
        public static void EvaluateLight(FBossIntroLightKey[] Keys, int Count, float Elapsed, out float MoonScale, out float CoolBlend, out float RevealBlend)
        {
            float FromScale = 1f, FromCool = 0f, FromReveal = 0f;
            MoonScale = 1f;
            CoolBlend = 0f;
            RevealBlend = 0f;
            for (int I = 0; Keys != null && I < Count && I < Keys.Length; I++)
            {
                FBossIntroLightKey Key = Keys[I];
                if (Key.Time < 0f || Elapsed < Key.Time)
                {
                    break;
                }

                // 이 키가 시작될 때의 값 = 앞 키 진행값을 이 키 시각에서 잰 것
                if (I > 0)
                {
                    FBossIntroLightKey Prev = Keys[I - 1];
                    float PrevRatio = BlendRatio(Key.Time - Prev.Time, Prev.BlendSeconds);
                    FromScale = Lerp(FromScale, Prev.MoonScale, PrevRatio);
                    FromCool = Lerp(FromCool, Prev.CoolBlend, PrevRatio);
                    FromReveal = Lerp(FromReveal, Prev.RevealBlend, PrevRatio);
                }

                float Ratio = BlendRatio(Elapsed - Key.Time, Key.BlendSeconds);
                MoonScale = Lerp(FromScale, Key.MoonScale, Ratio);
                CoolBlend = Lerp(FromCool, Key.CoolBlend, Ratio);
                RevealBlend = Lerp(FromReveal, Key.RevealBlend, Ratio);
            }
        }

        /// <summary>
        /// 키라이트 깜빡임 배율. 박자 뒤 Seconds 동안 Pulses번 어두워졌다 돌아온다(가장 어두울 때 1 - Depth). 구간 밖은 1.
        /// </summary>
        public static float FlickerFactor(float SinceBeat, float Seconds, float Depth, int Pulses)
        {
            if (SinceBeat < 0f || Seconds <= 0f || SinceBeat > Seconds || Pulses <= 0)
            {
                return 1f;
            }

            double Phase = 2.0 * Math.PI * Pulses * (SinceBeat / Seconds);
            float Dip = (float)(0.5 - 0.5 * Math.Cos(Phase)); // 0 → 1 → 0, Pulses번
            return 1f - Clamp01(Depth) * Dip;
        }

        /// <summary>
        /// 관절 꺾임 가중치. 꺾인 뒤 SnapSeconds 동안 0 → (1 + Overshoot)까지 확 꺾이고, 다음 SnapSeconds 동안 1로 내려앉아 그대로 유지된다.
        /// </summary>
        public static float SnapWeight(float SinceSnap, float SnapSeconds, float Overshoot)
        {
            if (SinceSnap < 0f)
            {
                return 0f;
            }

            if (SnapSeconds <= 0f)
            {
                return 1f;
            }

            float Peak = 1f + Math.Max(0f, Overshoot);
            if (SinceSnap < SnapSeconds)
            {
                float T = SinceSnap / SnapSeconds;
                return Peak * (1f - (1f - T) * (1f - T)); // 빠르게 출발해 꼭대기에서 멈춤
            }

            float Settle = Clamp01((SinceSnap - SnapSeconds) / SnapSeconds);
            return Lerp(Peak, 1f, Settle * Settle * (3f - 2f * Settle));
        }

        /// <summary>꺾임 풀림 배율: ReleaseTime 전에는 1, 그 뒤 ReleaseSeconds에 걸쳐 0. ReleaseTime이 음수면 풀지 않는다.</summary>
        public static float ReleaseWeight(float Elapsed, float ReleaseTime, float ReleaseSeconds)
        {
            if (ReleaseTime < 0f || Elapsed < ReleaseTime)
            {
                return 1f;
            }

            if (ReleaseSeconds <= 0f)
            {
                return 0f;
            }

            float T = Clamp01((Elapsed - ReleaseTime) / ReleaseSeconds);
            return 1f - T * T * (3f - 2f * T);
        }

        private static float BlendRatio(float Since, float BlendSeconds)
        {
            if (BlendSeconds <= 0f)
            {
                return Since >= 0f ? 1f : 0f;
            }

            float T = Clamp01(Since / BlendSeconds);
            return T * T * (3f - 2f * T);
        }

        private static float Lerp(float A, float B, float T)
        {
            return A + (B - A) * T;
        }

        private static float Clamp01(float V)
        {
            return V < 0f ? 0f : (V > 1f ? 1f : V);
        }
    }
}
