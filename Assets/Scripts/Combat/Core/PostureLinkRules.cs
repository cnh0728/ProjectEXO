using System;
using System.Collections.Generic;

namespace ProjectEXO.Combat.Core
{
    public static class PostureLinkRules
    {
        private const float CeilEpsilon = 0.0001f;

        public static int CountLinksToGroggy(float MaxPosture, float Reduction, float Bonus)
        {
            float PerLink = Reduction * (1f + Bonus);
            if (MaxPosture <= 0f || PerLink <= 0f)
            {
                return 0;
            }

            return (int)Math.Ceiling(MaxPosture / PerLink - CeilEpsilon);
        }

        public static bool IsAddedStackWasted(float MaxPosture, float Reduction, List<float> EquippedValues, float Candidate, float[] StackRates)
        {
            float Without = ItemStatRules.StackSum(EquippedValues, StackRates);
            EquippedValues.Add(Candidate);
            float With = ItemStatRules.StackSum(EquippedValues, StackRates);
            EquippedValues.Remove(Candidate);
            return CountLinksToGroggy(MaxPosture, Reduction, With) == CountLinksToGroggy(MaxPosture, Reduction, Without);
        }
    }
}
