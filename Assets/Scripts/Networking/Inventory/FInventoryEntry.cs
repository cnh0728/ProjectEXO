using System;
using Unity.Netcode;

namespace ProjectEXO.Networking
{
    public struct FInventoryEntry : INetworkSerializable, IEquatable<FInventoryEntry>
    {
        public byte OwnerSlot;
        public ushort ItemId;
        public int Count;

        public void NetworkSerialize<T>(BufferSerializer<T> Serializer) where T : IReaderWriter
        {
            Serializer.SerializeValue(ref OwnerSlot);
            Serializer.SerializeValue(ref ItemId);
            Serializer.SerializeValue(ref Count);
        }

        public bool Equals(FInventoryEntry Other)
        {
            return OwnerSlot == Other.OwnerSlot && ItemId == Other.ItemId && Count == Other.Count;
        }

        public override bool Equals(object Obj)
        {
            return Obj is FInventoryEntry Other && Equals(Other);
        }

        public override int GetHashCode()
        {
            return ((OwnerSlot * 397) ^ ItemId) * 397 ^ Count;
        }
    }
}
