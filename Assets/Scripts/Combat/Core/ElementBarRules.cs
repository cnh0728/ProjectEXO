namespace ProjectEXO.Combat.Core
{
    public struct FElementBarSegments
    {
        public float BaseEnd;
        public float BonusEnd;
        public float LossEnd;
    }

    // UI 명세서 10-4 INV_E07, 11-4 STS_E07: dark = chart base, light = raised by equipment, hatched = lowered by equipment, all cut at one shared max.
    public static class ElementBarRules
    {
        public static readonly EFiveElement[] RowOrder =
        {
            EFiveElement.Wood, EFiveElement.Fire, EFiveElement.Earth, EFiveElement.Metal, EFiveElement.Water,
        };

        public static FElementBarSegments Split(float Base, float Total, float Max)
        {
            float SafeMax = Max > 0f ? Max : 1f;
            float B = Clamp01(Base / SafeMax);
            float T = Clamp01(Total / SafeMax);
            if (T >= B) return new FElementBarSegments { BaseEnd = B, BonusEnd = T, LossEnd = T };
            return new FElementBarSegments { BaseEnd = T, BonusEnd = T, LossEnd = B };
        }

        private static float Clamp01(float Value)
        {
            if (float.IsNaN(Value) || Value < 0f) return 0f;
            return Value > 1f ? 1f : Value;
        }
    }
}
