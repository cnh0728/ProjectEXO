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

        // 끈이 방향을 바꾸는 빠르기(도/초)가 TautSpeed 이상이면 0(팽팽), 멈추면 1(다 늘어짐).
        public static float SlackFactor(float DegreesPerSecond, float TautSpeed)
        {
            if (TautSpeed <= 0f)
            {
                return 0f;
            }

            float F = 1f - Math.Min(1f, Math.Max(0f, DegreesPerSecond / TautSpeed));
            return F * F * (3f - 2f * F);
        }

        public static float AngleBetween(float AX, float AY, float AZ, float BX, float BY, float BZ)
        {
            float Dot = Math.Min(1f, Math.Max(-1f, AX * BX + AY * BY + AZ * BZ));
            return (float)Math.Acos(Dot) / DegToRad;
        }

        // 방향을 수직 아래 쪽으로 Degrees만큼 돌린다. 수직 아래를 넘어 반대편으로 꺾이지 않고, 위쪽 성분이 FloorY보다 낮아지지도 않는다
        // (FloorY = −(뿌리 높이 ÷ 끈 길이)면 모든 구간이 그 기울기라도 끝이 땅 위에 남는다).
        public static void SagTowardDown(ref float X, ref float Y, ref float Z, float Degrees, float FloorY = -1f)
        {
            if (Degrees <= 0f)
            {
                return;
            }

            float ToDown = (float)Math.Acos(Math.Min(1f, Math.Max(-1f, -Y)));
            float Limit = ToDown - (float)Math.Acos(Math.Min(1f, Math.Max(-1f, -FloorY)));
            if (Limit <= 0f)
            {
                return;
            }

            float Turn = Math.Min(Degrees * DegToRad, Limit);
            float SinTotal = (float)Math.Sin(ToDown);
            if (Turn >= ToDown || SinTotal < 1e-4f)
            {
                if (Turn >= ToDown)
                {
                    X = 0f;
                    Y = -1f;
                    Z = 0f;
                }

                return;
            }

            float Keep = (float)Math.Sin(ToDown - Turn) / SinTotal;
            float Down = (float)Math.Sin(Turn) / SinTotal;
            X *= Keep;
            Y = Y * Keep - Down;
            Z *= Keep;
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

        // 주기가 어긋난 물결을 하나 더 겹쳐 같은 모양이 되풀이되어 보이지 않게 한다
        private const float WaveDetailRate = 1.7f;
        private const float WaveDetailAmount = 0.5f;

        // 뿌리에서 끝으로 흘러가는 물결이 Bone번째 구간을 옆·위로 흔드는 각(도). 시간값만 쓰므로 피어마다 같다.
        public static void WaveAngles(float Time, int Bone, float Amplitude, float Length, float Speed, out float Side, out float Up)
        {
            Side = 0f;
            Up = 0f;
            if (Amplitude <= 0f || Length <= 0f)
            {
                return;
            }

            float Phase = (float)(2.0 * Math.PI) * (Speed * Time - Bone / Length);
            float Scale = Amplitude / (1f + WaveDetailAmount);
            Side = Scale * ((float)Math.Sin(Phase) + WaveDetailAmount * (float)Math.Sin(Phase * WaveDetailRate + 1.3f));
            Up = Scale * ((float)Math.Cos(Phase) + WaveDetailAmount * (float)Math.Cos(Phase * WaveDetailRate + 2.9f));
        }

        public static void AddWave(ref float X, ref float Y, ref float Z, float SideDegrees, float UpDegrees)
        {
            if (SideDegrees == 0f && UpDegrees == 0f)
            {
                return;
            }

            // 옆 = 수직축 × 방향. 방향이 수직에 가까우면 옆을 정할 수 없어 오른쪽(+X)으로 둔다
            float SX = Z, SZ = -X;
            float SLength = (float)Math.Sqrt(SX * SX + SZ * SZ);
            if (SLength < 1e-3f)
            {
                SX = 1f;
                SZ = 0f;
            }
            else
            {
                SX /= SLength;
                SZ /= SLength;
            }

            float UX = Y * SZ;
            float UY = Z * SX - X * SZ;
            float UZ = -Y * SX;

            float TS = (float)Math.Tan(SideDegrees * DegToRad);
            float TU = (float)Math.Tan(UpDegrees * DegToRad);
            X += SX * TS + UX * TU;
            Y += UY * TU;
            Z += SZ * TS + UZ * TU;
            float Length = (float)Math.Sqrt(X * X + Y * Y + Z * Z);
            X /= Length;
            Y /= Length;
            Z /= Length;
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
