namespace ProjectEXO.Combat.Core
{
    public readonly struct FItemModifierSet
    {
        public readonly FItemModifier[] Effects;
        public readonly FItemModifier[] Costs;
        public readonly EItemTier Tier;
        public readonly EFiveElement Element;

        public FItemModifierSet(FItemModifier[] InEffects, FItemModifier[] InCosts, EItemTier InTier, EFiveElement InElement)
        {
            Effects = InEffects;
            Costs = InCosts;
            Tier = InTier;
            Element = InElement;
        }
    }
}
