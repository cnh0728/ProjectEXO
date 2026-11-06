using System;
using ProjectEXO.Gameplay;
using Unity.Netcode;

namespace ProjectEXO.Networking
{
    /// <summary>
    /// [2026-11-06 추가] DEC-045: 충전 자세 시작·끝 동기화 값. 소유자가 충전을 시작·끝낼 때만 쓴다 (충전 1회 = 전송 2회).
    /// 진행 중의 충전 비율·클립 위치는 보내지 않고, 받는 피어가 받은 시각부터 지난 시간으로 스스로 진행한다.
    /// <see cref="Sequence"/>는 한 네트워크 틱 안에 끝→재시작이 겹쳐 값이 같아 보여도 새 충전으로 인식하게 한다.
    /// </summary>
    public struct FChargePoseSync : INetworkSerializable, IEquatable<FChargePoseSync>
    {
        public bool bCharging;
        public float FullChargeSeconds;
        public float StartRatio;
        public byte Sequence;

        public void NetworkSerialize<T>(BufferSerializer<T> Serializer) where T : IReaderWriter
        {
            Serializer.SerializeValue(ref bCharging);
            Serializer.SerializeValue(ref FullChargeSeconds);
            Serializer.SerializeValue(ref StartRatio);
            Serializer.SerializeValue(ref Sequence);
        }

        public bool Equals(FChargePoseSync Other)
        {
            return bCharging == Other.bCharging && FullChargeSeconds.Equals(Other.FullChargeSeconds)
                   && StartRatio.Equals(Other.StartRatio) && Sequence == Other.Sequence;
        }

        public override bool Equals(object Obj) => Obj is FChargePoseSync Other && Equals(Other);

        public override int GetHashCode() => HashCode.Combine(bCharging, FullChargeSeconds, StartRatio, Sequence);

        public static FChargePoseSync From(in FChargePoseState Pose, byte InSequence)
        {
            return new FChargePoseSync
            {
                bCharging = Pose.bCharging,
                FullChargeSeconds = Pose.FullChargeSeconds,
                StartRatio = Pose.StartRatio,
                Sequence = InSequence,
            };
        }
    }
}
