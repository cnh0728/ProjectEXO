using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public struct FEnemyProjectileFireMessage : INetworkSerializable
    {
        public uint InstanceId;
        public byte AttackIndex;
        public byte HitIndex;
        public Vector3 Origin;
        public Vector3 Velocity;
        public bool bHasTarget;
        public ulong TargetObjectId;
        public float TargetDistance;
        public double FireServerTime;

        public void NetworkSerialize<T>(BufferSerializer<T> Serializer) where T : IReaderWriter
        {
            Serializer.SerializeValue(ref InstanceId);
            Serializer.SerializeValue(ref AttackIndex);
            Serializer.SerializeValue(ref HitIndex);
            Serializer.SerializeValue(ref Origin);
            Serializer.SerializeValue(ref Velocity);
            Serializer.SerializeValue(ref bHasTarget);
            if (bHasTarget)
            {
                Serializer.SerializeValue(ref TargetObjectId);
            }

            Serializer.SerializeValue(ref TargetDistance);
            Serializer.SerializeValue(ref FireServerTime);
        }
    }
}
