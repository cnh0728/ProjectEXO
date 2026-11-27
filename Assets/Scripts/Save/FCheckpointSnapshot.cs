using System;

namespace ProjectEXO.Save
{
    [Serializable]
    public struct FPlayerSnapshot
    {
        public int Element;
        public long SajuChart;
        public int EquippedSlot;
        public int[] Accessories;
        public int UnlockedWeaponMask;
        public int Currency;
        public float ConsumableHealAmount;
    }

    [Serializable]
    public struct FCheckpointSnapshot
    {
        public int Version;
        public int CheckpointIndex;
        public long SavedAtUtcTicks;
        public FPartySnapshot Party;
        public FPlayerSnapshot[] Players;

        public int PlayerCount => Players != null ? Players.Length : 0;

        public bool TryGetPlayer(int Slot, out FPlayerSnapshot Player)
        {
            if (Players != null && Slot >= 0 && Slot < Players.Length)
            {
                Player = Players[Slot];
                return true;
            }

            Player = default;
            return false;
        }
    }
}
