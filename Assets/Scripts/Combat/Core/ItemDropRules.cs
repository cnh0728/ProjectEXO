using System;
using System.Collections.Generic;

namespace ProjectEXO.Combat.Core
{
    public static class ItemDropRules
    {
        public static int ResolveMobDropCount(int KillsSoFar, int GuaranteedKillCount, int ItemsPerGuaranteedKill, float PostGuaranteeChance, int PostGuaranteeItems, float Roll01)
        {
            if (KillsSoFar < GuaranteedKillCount)
            {
                return ItemsPerGuaranteedKill > 0 ? ItemsPerGuaranteedKill : 0;
            }

            return Roll01 < PostGuaranteeChance && PostGuaranteeItems > 0 ? PostGuaranteeItems : 0;
        }

        public static int PickWeighted<T>(IReadOnlyList<T> Candidates, Func<T, float> Weight, float TotalWeight, float Roll01)
        {
            if (Candidates == null || Candidates.Count == 0 || TotalWeight <= 0f)
            {
                return -1;
            }

            float Target = Roll01 * TotalWeight;
            float Sum = 0f;
            for (int I = 0; I < Candidates.Count; I++)
            {
                Sum += Weight(Candidates[I]);
                if (Target < Sum)
                {
                    return I;
                }
            }

            return Candidates.Count - 1;
        }
    }
}
