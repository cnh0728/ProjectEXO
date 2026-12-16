using System;

namespace ProjectEXO.Combat.Core
{
    [Serializable]
    public struct FBellSwingConfig
    {
        public float SwingsPerSecond;
        public float Damping;
        public float AttackKickDegrees;
        public float HitKickDegrees;
        public float MaxDegrees;
        public float StopDegrees;

        public static FBellSwingConfig Default => new FBellSwingConfig
        {
            SwingsPerSecond = 1.6f,
            Damping = 1.5f,
            AttackKickDegrees = 13f,
            HitKickDegrees = 26f,
            MaxDegrees = 35f,
            StopDegrees = 0.3f,
        };
    }

    public sealed class BellSwing
    {
        private FBellSwingConfig Config = FBellSwingConfig.Default;
        private float Omega = 1f;
        private float Velocity;

        public float Angle { get; private set; }
        public bool bIsSwinging { get; private set; }

        public void Configure(FBellSwingConfig InConfig)
        {
            Config = InConfig;
            Omega = 2f * MathF.PI * MathF.Max(0.01f, InConfig.SwingsPerSecond);
            Reset();
        }

        public void Reset()
        {
            Angle = 0f;
            Velocity = 0f;
            bIsSwinging = false;
        }

        public void Kick(float Degrees)
        {
            if (Degrees <= 0f || Config.MaxDegrees <= 0f)
            {
                return;
            }

            // 움직이던 방향으로 밀어야 연속 피격에서 흔들림이 상쇄돼 멈추지 않는다
            Velocity += (Velocity < 0f ? -Degrees : Degrees) * Omega;
            float Reach = GetAmplitude();
            if (Reach > Config.MaxDegrees)
            {
                float Scale = Config.MaxDegrees / Reach;
                Angle *= Scale;
                Velocity *= Scale;
            }

            bIsSwinging = true;
        }

        public bool Tick(float DeltaSeconds)
        {
            if (!bIsSwinging || DeltaSeconds <= 0f)
            {
                return bIsSwinging;
            }

            // 프레임이 튀어도 발산하지 않게 적분 대신 감쇠 진동의 정확한 해를 쓴다
            float Damping = MathF.Max(0.01f, Config.Damping);
            float Decay = MathF.Exp(-Damping * DeltaSeconds);
            float Cos = MathF.Cos(Omega * DeltaSeconds);
            float Sin = MathF.Sin(Omega * DeltaSeconds);
            float Slope = (Velocity + Damping * Angle) / Omega;
            float NextAngle = Decay * (Angle * Cos + Slope * Sin);
            Velocity = Decay * Omega * (Slope * Cos - Angle * Sin) - Damping * NextAngle;
            Angle = NextAngle;

            if (GetAmplitude() <= MathF.Max(0.01f, Config.StopDegrees))
            {
                Reset();
            }

            return bIsSwinging;
        }

        private float GetAmplitude()
        {
            float Speed = Velocity / Omega;
            return MathF.Sqrt(Angle * Angle + Speed * Speed);
        }
    }
}
