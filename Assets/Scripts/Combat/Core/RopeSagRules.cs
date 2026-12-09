using System;

namespace ProjectEXO.Combat.Core
{
    public static class RopeSagRules
    {
        // 발바닥이 줄보다 내려간 깊이. 줄 옆으로 벗어났거나 줄 위에 떠 있으면 0
        public static float FootDepth(float RopeHeight, float SoleHeight, float SideDistance, float SideRadius, float MaxDepth)
        {
            if (Math.Abs(SideDistance) > SideRadius)
            {
                return 0f;
            }

            return Math.Min(Math.Max(0f, RopeHeight - SoleHeight), Math.Max(0f, MaxDepth));
        }

        // 조절 뼈 사이는 직선으로 이어지므로, 발 자리에서 줄이 Depth만큼 내려가도록 양옆 뼈가 나눠 내린다 (가까운 뼈가 더 많이)
        public static void SplitDepth(float Depth, float Fraction, out float Near, out float Far)
        {
            float F = Math.Min(1f, Math.Max(0f, Fraction));
            float A = 1f - F;
            float Norm = A * A + F * F;
            Near = Depth * A / Norm;
            Far = Depth * F / Norm;
        }

        // Offset·Target은 아래로 내려간 깊이(양수). 밟힌 동안은 발을 뚫지 않게 바로 따라 내려가고, 발이 떠나면 쉬는 높이 위로도 넘어가며 출렁인다
        public static void Step(ref float Offset, ref float Velocity, float Target, float Stiffness, float Damping, float DeltaTime)
        {
            Velocity += (-(Offset - Target) * Stiffness - Velocity * Damping) * DeltaTime;
            Offset += Velocity * DeltaTime;
            if (Target > 0f && Offset < Target)
            {
                Offset = Target;
                Velocity = Math.Max(0f, Velocity);
            }
        }

        public static bool IsAtRest(float Offset, float Velocity, float Epsilon)
        {
            return Math.Abs(Offset) < Epsilon && Math.Abs(Velocity) < Epsilon;
        }
    }
}
