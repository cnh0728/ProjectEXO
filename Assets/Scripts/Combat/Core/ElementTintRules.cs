using System;

namespace ProjectEXO.Combat.Core
{
    public static class ElementTintRules
    {
        private const int ElementCount = 5;
        private const float TieTolerance = 0.0001f;

        // 가장 높은 오행은 1, 나머지는 최저값~최고값 사이 위치를 Exponent 제곱해 Strength만큼. 합이 1이 되게 나눈다.
        public static FFiveElementValues ComputeWeights(in FFiveElementValues Values, float SecondaryStrength, float SecondaryExponent)
        {
            float Min = float.MaxValue;
            float Max = float.MinValue;
            for (int E = 1; E <= ElementCount; E++)
            {
                float V = Values.Get((EFiveElement)E);
                Min = Math.Min(Min, V);
                Max = Math.Max(Max, V);
            }

            float Range = Max - Min;
            FFiveElementValues Weights = default;
            float Sum = 0f;
            for (int E = 1; E <= ElementCount; E++)
            {
                float V = Values.Get((EFiveElement)E);
                float W = V >= Max - TieTolerance
                    ? 1f
                    : Math.Max(0f, SecondaryStrength) * (float)Math.Pow((V - Min) / Range, Math.Max(0.01f, SecondaryExponent));
                Weights.Set((EFiveElement)E, W);
                Sum += W;
            }

            for (int E = 1; E <= ElementCount; E++)
            {
                Weights.Set((EFiveElement)E, Weights.Get((EFiveElement)E) / Sum);
            }

            return Weights;
        }
    }
}
