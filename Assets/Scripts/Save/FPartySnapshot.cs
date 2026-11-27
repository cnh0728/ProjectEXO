using System;

namespace ProjectEXO.Save
{
    [Serializable]
    public struct FItemStackSnapshot
    {
        public int ItemId;
        public int Count;
        public int OwnerSlot;
    }

    [Serializable]
    public struct FPartySnapshot
    {
        public FItemStackSnapshot[] Items;
        public int ZoneIndex;
        public int ZoneKillCount;
        public string[] GrantedBossRewards;

        public int ItemCount => Items != null ? Items.Length : 0;

        public int GetCount(int ItemId)
        {
            if (Items == null)
            {
                return 0;
            }

            int Total = 0;
            for (int I = 0; I < Items.Length; I++)
            {
                if (Items[I].ItemId == ItemId && Items[I].Count > 0)
                {
                    Total += Items[I].Count;
                }
            }

            return Total;
        }
    }
}
