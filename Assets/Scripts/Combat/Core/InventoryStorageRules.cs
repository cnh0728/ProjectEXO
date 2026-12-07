using System.Collections.Generic;

namespace ProjectEXO.Combat.Core
{
    public struct FStorageKind
    {
        public int ItemId;
        public int Count;
        public int EquippedCount;
    }

    public struct FStorageCell
    {
        public int ItemId;
        public bool bEquipped;
    }

    // UI 명세서 10-4 INV_E09: one cell holds one item; stacks are stored as counts, so the screen expands them.
    public static class InventoryStorageRules
    {
        public static bool CanAddItems(int CurrentItems, int Amount, int Capacity)
        {
            if (Amount <= 0) return false;
            return Capacity <= 0 || CurrentItems + Amount <= Capacity;
        }

        // shortcut: copies of one kind stay together in acquisition order of the kind, not of each copy; per-copy order needs per-item entries.
        public static void ExpandCells(IReadOnlyList<FStorageKind> Kinds, List<FStorageCell> Result)
        {
            Result.Clear();
            if (Kinds == null) return;
            for (int K = 0; K < Kinds.Count; K++)
            {
                FStorageKind Kind = Kinds[K];
                int Equipped = Kind.EquippedCount < 0 ? 0 : (Kind.EquippedCount > Kind.Count ? Kind.Count : Kind.EquippedCount);
                for (int I = 0; I < Kind.Count; I++)
                {
                    Result.Add(new FStorageCell { ItemId = Kind.ItemId, bEquipped = I < Equipped });
                }
            }
        }

        // An equipped copy may be dropped only through the confirm popup, which unequips it first (명세 INV_E12).
        public static bool CanDropEquippedCopy(int Owned, int EquippedCount)
        {
            return Owned > 0 && EquippedCount > 0 && EquippedCount <= Owned;
        }
    }
}
