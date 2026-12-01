using System;

namespace ProjectEXO.Combat.Core
{
    public readonly struct FArcOffset
    {
        public readonly float Lateral;
        public readonly float Vertical;

        public FArcOffset(float InLateral, float InVertical)
        {
            Lateral = InLateral;
            Vertical = InVertical;
        }
    }

    public static class ProjectileArcPath
    {
        private const float TwoPi = (float)(Math.PI * 2.0);

        public static float ResolveConvergeDistance(float TargetDistance, float Fallback, float Min, float Max)
        {
            float Distance = TargetDistance > 0f ? TargetDistance : Fallback;
            return Math.Max(Min, Math.Min(Max, Distance));
        }

        // 시작 속도 = 평균 × StartSpeedRatio, 끝 = 평균 × (r + (1 − r) × Power). Power 2 = 일정 가속, 3 이상 = 갈수록 가속도 증가. 사거리·수명은 그대로.
        public static float EasedDistance(float Range, float TimeRatio, float StartSpeedRatio, float Power)
        {
            float U = Math.Max(0f, Math.Min(1f, TimeRatio));
            return Range * (StartSpeedRatio * U + (1f - StartSpeedRatio) * (float)Math.Pow(U, Math.Max(1f, Power)));
        }

        // 초승달: 수렴 지점까지 옆으로 부풀었다가 조준선으로 돌아오고, 그 뒤엔 끝 접선을 따라 반대쪽 사선으로 빠진다.
        public static float ArcLateral(float Along, float Converge, float ArcWidth)
        {
            if (Converge <= 0f || Along <= 0f)
            {
                return 0f;
            }

            if (Along <= Converge)
            {
                return ArcWidth * (float)Math.Sin(Math.PI * Along / Converge);
            }

            return -ArcWidth * (float)Math.PI / Converge * (Along - Converge);
        }

        public static FArcOffset Evaluate(float Along, float Elapsed, float Converge, float SideSign,
            float ArcWidth, float FlutterAmplitude, float FlutterFrequency)
        {
            float Phase = TwoPi * FlutterFrequency * Elapsed;
            float Vertical = FlutterAmplitude * (float)Math.Sin(Phase);
            // 좌우 흔들림은 위아래와 다른 박자로 둬야 날갯짓처럼 불규칙해 보인다
            float LateralFlutter = 0.5f * FlutterAmplitude * (float)Math.Sin(Phase * 1.7f);
            return new FArcOffset(SideSign * (ArcLateral(Along, Converge, ArcWidth) + LateralFlutter), Vertical);
        }
    }
}
