using System.Collections.Generic;

namespace ProjectEXO.Combat.Core
{
    public readonly struct FBossRewardPick
    {
        public readonly EFiveElement Element;
        public readonly EItemType Type;

        public FBossRewardPick(EFiveElement InElement, EItemType InType)
        {
            Element = InElement;
            Type = InType;
        }
    }

    public static class BossRewardRules
    {
        private const int ElementCount = 5;

        public static void Pick(IReadOnlyList<EFiveElement> PlayerDayElements, int PerPlayerCount, bool bUseDayStemElement, IReadOnlyList<EItemType> TypePool,
            System.Random Random, List<FBossRewardPick> Out)
        {
            Out.Clear();
            if (PlayerDayElements == null || TypePool == null || TypePool.Count == 0 || Random == null || PerPlayerCount <= 0)
            {
                return;
            }

            for (int P = 0; P < PlayerDayElements.Count; P++)
            {
                for (int N = 0; N < PerPlayerCount; N++)
                {
                    EFiveElement Element = bUseDayStemElement && PlayerDayElements[P] != EFiveElement.None ? PlayerDayElements[P] : PickUnusedElement(Out, Random);
                    Out.Add(new FBossRewardPick(Element, PickUnusedType(Out, Element, TypePool, Random)));
                }
            }
        }

        private static EFiveElement PickUnusedElement(List<FBossRewardPick> Picked, System.Random Random)
        {
            int Free = 0;
            for (int E = 1; E <= ElementCount; E++)
            {
                if (!HasElement(Picked, (EFiveElement)E)) Free++;
            }

            if (Free == 0)
            {
                return (EFiveElement)(Random.Next(ElementCount) + 1);
            }

            int Target = Random.Next(Free);
            for (int E = 1; E <= ElementCount; E++)
            {
                if (HasElement(Picked, (EFiveElement)E)) continue;
                if (Target-- == 0) return (EFiveElement)E;
            }

            return EFiveElement.Wood;
        }

        private static EItemType PickUnusedType(List<FBossRewardPick> Picked, EFiveElement Element, IReadOnlyList<EItemType> Pool, System.Random Random)
        {
            int Free = 0;
            for (int I = 0; I < Pool.Count; I++)
            {
                if (!HasPair(Picked, Element, Pool[I])) Free++;
            }

            if (Free == 0)
            {
                return Pool[Random.Next(Pool.Count)];
            }

            int Target = Random.Next(Free);
            for (int I = 0; I < Pool.Count; I++)
            {
                if (HasPair(Picked, Element, Pool[I])) continue;
                if (Target-- == 0) return Pool[I];
            }

            return Pool[0];
        }

        private static bool HasElement(List<FBossRewardPick> Picked, EFiveElement Element)
        {
            for (int I = 0; I < Picked.Count; I++)
            {
                if (Picked[I].Element == Element) return true;
            }

            return false;
        }

        private static bool HasPair(List<FBossRewardPick> Picked, EFiveElement Element, EItemType Type)
        {
            for (int I = 0; I < Picked.Count; I++)
            {
                if (Picked[I].Element == Element && Picked[I].Type == Type) return true;
            }

            return false;
        }
    }
}
