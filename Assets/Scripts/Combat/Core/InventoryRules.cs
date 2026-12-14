namespace ProjectEXO.Combat.Core
{
    public static class ItemIds
    {
        public const int Currency = 1;
        public const int Potion = 2;
        public const int Sword = 10;
        public const int Bow = 11;
    }

    public static class InventoryRules
    {
        public static bool CanAdd(int Current, int Amount, int MaxStack)
        {
            return Amount > 0 && MaxStack > 0 && Current < MaxStack;
        }

        public static bool TryAdd(int Current, int Amount, int MaxStack, out int NewCount)
        {
            if (Current < 0) Current = 0;
            if (!CanAdd(Current, Amount, MaxStack))
            {
                NewCount = Current;
                return false;
            }

            long Sum = (long)Current + Amount;
            NewCount = Sum > MaxStack ? MaxStack : (int)Sum;
            return true;
        }

        public static bool CanConsume(int Current, int Amount)
        {
            return Amount > 0 && Current >= Amount;
        }

        public static bool TryConsume(int Current, int Amount, out int NewCount)
        {
            if (Current < 0) Current = 0;
            if (!CanConsume(Current, Amount))
            {
                NewCount = Current;
                return false;
            }

            NewCount = Current - Amount;
            return true;
        }

        public static bool IsOwned(int Count)
        {
            return Count > 0;
        }

        public static int ResolveRefill(int Current, int MaxStack, bool bRefill)
        {
            if (!bRefill) return Current < 0 ? 0 : Current;
            return MaxStack < 0 ? 0 : MaxStack;
        }

        public static int ClampLoaded(int Count, int MaxStack)
        {
            if (Count < 0) return 0;
            if (MaxStack >= 0 && Count > MaxStack) return MaxStack;
            return Count;
        }

        public static bool TryGetSection(EItemKind Kind, out EInventorySection Section)
        {
            switch (Kind)
            {
                case EItemKind.Currency:
                    Section = EInventorySection.Loot;
                    return false;
                case EItemKind.Consumable:
                    Section = EInventorySection.Potion;
                    return true;
                case EItemKind.Equipment:
                    Section = EInventorySection.Equipment;
                    return true;
                default:
                    Section = EInventorySection.Loot;
                    return true;
            }
        }

        public static bool IsEquipLocked(int OwnedCount, int OtherHolders, bool bEquippedByLocal)
        {
            return !bEquippedByLocal && OtherHolders >= OwnedCount;
        }

        // The host checks after the equip value changed, so IsEquipLocked would exempt the player itself.
        public static bool IsEquipOverOccupied(int OwnedCount, int HoldersIncludingSelf)
        {
            return HoldersIncludingSelf > OwnedCount;
        }

        public static bool CanAddLootKind(int CurrentKinds, int Capacity)
        {
            return Capacity <= 0 || CurrentKinds < Capacity;
        }

        public static int ResolveDropAmount(int Owned, int EquippedHolders, bool bEquippable, int Requested)
        {
            if (Owned <= 0 || Requested <= 0)
            {
                return 0;
            }

            int Available = bEquippable ? Owned - (EquippedHolders < 0 ? 0 : EquippedHolders) : Owned;
            if (Available <= 0)
            {
                return 0;
            }

            return Requested < Available ? Requested : Available;
        }

        public static bool IsHealWasted(float Health, float MaxHealth, float HealAmount) => HealAmount > 0f && Health >= MaxHealth;

        public static float ApplyHeal(float Health, float MaxHealth, float HealAmount)
        {
            float Healed = Health + (HealAmount < 0f ? 0f : HealAmount);
            return Healed > MaxHealth ? MaxHealth : Healed;
        }
    }
}
