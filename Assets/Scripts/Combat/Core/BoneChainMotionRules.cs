using System;

namespace ProjectEXO.Combat.Core
{
    // 본 체인(상모 끈)을 시간값만으로 정하는 자세 계산. 물리를 쓰지 않아 같은 시간이면 모든 피어에서 같은 자세 = 판정 위치가 같다.
    // 좌표: 적 기준 정면 +Z, 오른쪽 +X, 위 +Y. 회전각 0 = 정면, + = 위에서 보아 시계 방향.
    public static class BoneChainMotionRules
    {
        private const float DegToRad = (float)(Math.PI / 180.0);

        public static float WrapTime(float Time, float Duration, bool bLoop)
        {
            if (Duration <= 0f)
            {
                return Math.Max(0f, Time);
            }

            if (!bLoop)
            {
                return Math.Min(Math.Max(0f, Time), Duration);
            }

            float Wrapped = Time - (float)Math.Floor(Time / Duration) * Duration;
            return Wrapped < 0f ? 0f : Wrapped;
        }

        // 뿌리에서 Bone번째 구간의 방향(단위 벡터). Angle = 원을 도는 각, Bank = 원을 정면 축으로 기울인 각(+ = 오른쪽이 아래),
        // Lift = 위로 든 각. AngleLag·Droop은 본마다 뒤처지고 처지는 양이라 띠가 휘어 보인다.
        public static void SegmentDirection(float Angle, float Bank, float Lift, float AngleLag, float Droop, int Bone, out float X, out float Y, out float Z)
        {
            float Theta = (Angle - AngleLag * Bone) * DegToRad;
            float Alpha = Bank * DegToRad;
            float Beta = (Lift - Droop * Bone) * DegToRad;

            float HX = (float)Math.Sin(Theta);
            float HZ = (float)Math.Cos(Theta);
            float BX = HX * (float)Math.Cos(Alpha);
            float BY = -HX * (float)Math.Sin(Alpha);
            float BZ = HZ;

            float CosB = (float)Math.Cos(Beta);
            float SinB = (float)Math.Sin(Beta);
            X = BX * CosB;
            Y = BY * CosB + SinB;
            Z = BZ * CosB;

            float Length = (float)Math.Sqrt(X * X + Y * Y + Z * Z);
            if (Length > 1e-6f)
            {
                X /= Length;
                Y /= Length;
                Z /= Length;
            }
            else
            {
                X = 0f;
                Y = 0f;
                Z = 1f;
            }
        }

        public static float BlendAlpha(float SinceSwitch, float BlendSeconds)
        {
            if (BlendSeconds <= 0f)
            {
                return 1f;
            }

            float Alpha = SinceSwitch / BlendSeconds;
            return Alpha < 0f ? 0f : Alpha > 1f ? 1f : Alpha;
        }
    }
}
