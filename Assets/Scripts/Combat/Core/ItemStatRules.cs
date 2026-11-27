using System.Collections.Generic;

namespace ProjectEXO.Combat.Core
{
    public static class ItemStatRules
    {
        public static void Build(ItemStatSheet Sheet, IReadOnlyList<FItemModifierSet> Items, EWeaponType Weapon, float[] StackRates)
        {
            Sheet.Clear();
            if (Items == null)
            {
                return;
            }

            for (int I = 0; I < Items.Count; I++)
            {
                FItemModifierSet Item = Items[I];
                bool bActive = IsActive(Item, Weapon);
                float Rate = bActive ? ComputeItemRate(Items, I, Weapon, StackRates) : 0f;
                Sheet.AddItem(Rate, bActive);
                if (!bActive)
                {
                    continue;
                }

                if (Item.Effects != null)
                {
                    for (int E = 0; E < Item.Effects.Length; E++)
                    {
                        Sheet.Accumulate(Item.Effects[E], Rate, Item.Element);
                    }
                }

                if (Item.Costs != null)
                {
                    for (int C = 0; C < Item.Costs.Length; C++)
                    {
                        Sheet.Accumulate(Item.Costs[C], Rate, Item.Element);
                    }
                }
            }
        }

        public static bool IsActive(in FItemModifierSet Item, EWeaponType Weapon)
        {
            return AllMatchWeapon(Item.Effects, Weapon) && AllMatchWeapon(Item.Costs, Weapon);
        }

        public static float GetRate(float[] StackRates, int Rank)
        {
            if (StackRates == null || StackRates.Length == 0)
            {
                return 1f;
            }

            return StackRates[Rank < StackRates.Length ? Rank : StackRates.Length - 1];
        }

        public static float StackSum(List<float> Values, float[] StackRates)
        {
            Values.Sort(CompareDescending);
            float Sum = 0f;
            for (int I = 0; I < Values.Count; I++)
            {
                Sum += Values[I] * GetRate(StackRates, I);
            }

            return Sum;
        }

        public static float Clamp(EItemStatField Field, float Value, FItemStatBound[] Bounds)
        {
            if (Bounds == null)
            {
                return Value;
            }

            for (int I = 0; I < Bounds.Length; I++)
            {
                if (Bounds[I].Field != Field)
                {
                    continue;
                }

                if (Bounds[I].bHasMin && Value < Bounds[I].Min) Value = Bounds[I].Min;
                if (Bounds[I].bHasMax && Value > Bounds[I].Max) Value = Bounds[I].Max;
            }

            return Value;
        }

        private static float ComputeItemRate(IReadOnlyList<FItemModifierSet> Items, int Index, EWeaponType Weapon, float[] StackRates)
        {
            return GetRate(StackRates, ComputeRank(Items, Index, Weapon));
        }

        public static int ComputeRank(IReadOnlyList<FItemModifierSet> Items, int Index, EWeaponType Weapon)
        {
            FItemModifierSet Item = Items[Index];
            if (Item.Effects == null || Item.Effects.Length == 0)
            {
                return 0;
            }

            int Rank = 0;
            for (int J = 0; J < Items.Count; J++)
            {
                if (J != Index && Items[J].Effects != null && Items[J].Effects.Length > 0 && IsActive(Items[J], Weapon)
                    && IsSameGroup(Item.Effects[0], Item.Element, Items[J].Effects[0], Items[J].Element)
                    && IsRankedBefore(Items[J].Effects[0], Items[J].Tier, J, Item.Effects[0], Item.Tier, Index))
                {
                    Rank++;
                }
            }

            return Rank;
        }

        private static bool IsSameGroup(in FItemModifier A, EFiveElement ElementA, in FItemModifier B, EFiveElement ElementB)
        {
            if (A.Field != B.Field || A.Condition != B.Condition || A.ConditionSkill != B.ConditionSkill)
            {
                return false;
            }

            return A.Field != EItemStatField.SajuQi || ElementA == ElementB;
        }

        private static bool IsRankedBefore(in FItemModifier Other, EItemTier OtherTier, int OtherIndex, in FItemModifier Self, EItemTier SelfTier, int SelfIndex)
        {
            float OtherMagnitude = System.Math.Abs(Other.Value);
            float SelfMagnitude = System.Math.Abs(Self.Value);
            if (OtherMagnitude != SelfMagnitude)
            {
                return OtherMagnitude > SelfMagnitude;
            }

            if (OtherTier != SelfTier)
            {
                return OtherTier == EItemTier.Superior;
            }

            return OtherIndex < SelfIndex;
        }

        private static bool AllMatchWeapon(FItemModifier[] Modifiers, EWeaponType Weapon)
        {
            if (Modifiers == null)
            {
                return true;
            }

            for (int I = 0; I < Modifiers.Length; I++)
            {
                if (Modifiers[I].Condition == EItemCondition.WeaponMelee && Weapon != EWeaponType.Melee) return false;
                if (Modifiers[I].Condition == EItemCondition.WeaponRanged && Weapon != EWeaponType.Ranged) return false;
            }

            return true;
        }

        private static int CompareDescending(float A, float B)
        {
            return System.Math.Abs(B).CompareTo(System.Math.Abs(A));
        }
    }
}
