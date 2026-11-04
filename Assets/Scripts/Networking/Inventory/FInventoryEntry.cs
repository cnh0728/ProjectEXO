using System;
using Unity.Netcode;

namespace ProjectEXO.Networking
{
    /// <summary>
    /// [2026-11-04 추가] 공유 인벤토리 항목 하나 = 아이템 ID + 수량 (DESIGN-GAMEPLAY-INV-001 §4).
    /// NetworkList 원소라서 unmanaged + IEquatable. 아이템이 늘어도 필드가 늘지 않고 항목만 늘어난다.
    /// </summary>
    public struct FInventoryEntry : INetworkSerializable, IEquatable<FInventoryEntry>
    {
        public ushort ItemId;
        public int Count;

        public void NetworkSerialize<T>(BufferSerializer<T> Serializer) where T : IReaderWriter
        {
            Serializer.SerializeValue(ref ItemId);
            Serializer.SerializeValue(ref Count);
        }

        public bool Equals(FInventoryEntry Other)
        {
            return ItemId == Other.ItemId && Count == Other.Count;
        }

        public override bool Equals(object Obj)
        {
            return Obj is FInventoryEntry Other && Equals(Other);
        }

        public override int GetHashCode()
        {
            return (ItemId * 397) ^ Count;
        }
    }
}
