using System;

namespace ProjectEXO.Combat.Core
{
    public static class DeathDissolveRules
    {
        // 끝에서 키 1인 조각까지 확실히 잘리도록 경계를 1보다 조금 더 보낸다
        private const float EndMargin = 0.01f;

        public static float GetProgress(float Elapsed, float Duration)
        {
            if (Duration <= 0f) return Elapsed >= 0f ? 1f : 0f;
            float Ratio = Elapsed / Duration;
            return Ratio < 0f ? 0f : Ratio > 1f ? 1f : Ratio;
        }

        public static float GetFront(float Progress, float EdgeWidth)
        {
            return -EdgeWidth + Progress * (1f + EdgeWidth + EndMargin);
        }

        public static float GetKey(float Height01, float Noise01, float NoiseWeight)
        {
            float H = Height01 < 0f ? 0f : Height01 > 1f ? 1f : Height01;
            return H * (1f - NoiseWeight) + Noise01 * NoiseWeight;
        }

        // SH_CH_DissolveCommon.hlsl의 ExoDissolveNoise와 같은 식이어야 입자가 몸이 잘리는 자리에서 나온다
        public static float SmoothNoise(float X, float Y, float Z)
        {
            float A = MathF.Sin(X * 1.7f + MathF.Sin(Z * 1.3f) * 1.1f) * MathF.Sin(Y * 2.1f + MathF.Sin(X * 1.9f) * 0.9f);
            float B = MathF.Sin(Z * 2.3f + Y * 1.1f + MathF.Sin(Y * 2.9f + X * 0.7f));
            return 0.5f + 0.5f * (A * 0.6f + B * 0.4f);
        }

        public static float GetPointDensity(float SurfaceArea, float PointsPerSquareMeter, int MaxPoints)
        {
            if (SurfaceArea <= 0f || PointsPerSquareMeter <= 0f || MaxPoints <= 0) return 0f;
            float Cap = MaxPoints / SurfaceArea;
            return PointsPerSquareMeter < Cap ? PointsPerSquareMeter : Cap;
        }

        public static int GetTrianglePointCount(float TriangleArea, float Density, float Random01)
        {
            float Expected = TriangleArea * Density;
            int Whole = (int)Expected;
            return Random01 < Expected - Whole ? Whole + 1 : Whole;
        }

        public static int AdvanceCursor(float[] SortedKeys, int Count, int Cursor, float Front)
        {
            while (Cursor < Count && SortedKeys[Cursor] <= Front)
            {
                Cursor++;
            }

            return Cursor;
        }
    }
}
