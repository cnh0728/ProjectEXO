using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public struct FEnemyHitPointMessage : INetworkSerializable
    {
        public Vector3 Point;
        public bool bCoopCompleted;

        public void NetworkSerialize<T>(BufferSerializer<T> Serializer) where T : IReaderWriter
        {
            Serializer.SerializeValue(ref Point);
            Serializer.SerializeValue(ref bCoopCompleted);
        }
    }
}
