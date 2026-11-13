using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    /// <summary>공격자 클라이언트 → 호스트: "내 공격 인스턴스가 이 적에 닿았다". 피해량은 없다 (Networking/README §3).</summary>
    public struct FMeleeHitReportMessage : INetworkSerializable
    {
        public ulong TargetNetworkObjectId;
        public uint AttackInstanceId;
        public byte Skill;
        public byte ComboIndex;
        public bool bMarkCondition;
        /// <summary>[2026-10-30 추가] 홀드 충전 비율 0~100 (강공격·원거리). 호스트가 배율 보간에 쓴다.</summary>
        public byte ChargePercent;
        public Vector3 Point;
        /// <summary>[2026-11-13 추가] 패링 성공 뒤 강화된 공격. 호스트가 반격 배율·'반격' 표식 조건·금 주스킬 보너스를 적용한다 (bMarkCondition처럼 소유자 보고를 믿는다).</summary>
        public bool bEmpowered;

        public void NetworkSerialize<T>(BufferSerializer<T> Serializer) where T : IReaderWriter
        {
            Serializer.SerializeValue(ref TargetNetworkObjectId);
            Serializer.SerializeValue(ref AttackInstanceId);
            Serializer.SerializeValue(ref Skill);
            Serializer.SerializeValue(ref ComboIndex);
            Serializer.SerializeValue(ref bMarkCondition);
            Serializer.SerializeValue(ref ChargePercent);
            Serializer.SerializeValue(ref Point);
            Serializer.SerializeValue(ref bEmpowered);
        }
    }

    /// <summary>피해자 클라이언트 → 호스트: "적 공격 인스턴스를 이렇게 처리했다" (피격/패링/회피).</summary>
    public struct FIncomingAttackReportMessage : INetworkSerializable
    {
        public ulong AttackerNetworkObjectId;
        public uint AttackInstanceId;
        public byte Result;
        public bool bPreciseDodge;
        /// <summary>[2026-11-13 추가] Result = Guarded일 때 막기 직전 기력. 호스트가 자기 공격 데이터와 ParryRules.ResolveGuard로 HP 피해를 계산한다 (피해량은 보내지 않는다).</summary>
        public float GuardStamina;

        public void NetworkSerialize<T>(BufferSerializer<T> Serializer) where T : IReaderWriter
        {
            Serializer.SerializeValue(ref AttackerNetworkObjectId);
            Serializer.SerializeValue(ref AttackInstanceId);
            Serializer.SerializeValue(ref Result);
            Serializer.SerializeValue(ref bPreciseDodge);
            Serializer.SerializeValue(ref GuardStamina);
        }
    }

    /// <summary>[2026-11-02 추가] 소유자 → 다른 피어: 연출 큐(사운드·이펙트) 복제. 판정과 무관한 표시용.</summary>
    public struct FFeedbackCueMessage : INetworkSerializable
    {
        public byte Cue;
        public Vector3 Position;

        public void NetworkSerialize<T>(BufferSerializer<T> Serializer) where T : IReaderWriter
        {
            Serializer.SerializeValue(ref Cue);
            Serializer.SerializeValue(ref Position);
        }
    }

    /// <summary>[2026-10-30 추가] 소유자 → 다른 피어: 투사체 발사 연출 (판정은 발사자만).</summary>
    public struct FProjectileLaunchMessage : INetworkSerializable
    {
        public uint AttackInstanceId;
        public Vector3 Origin;
        public Vector3 Velocity;

        public void NetworkSerialize<T>(BufferSerializer<T> Serializer) where T : IReaderWriter
        {
            Serializer.SerializeValue(ref AttackInstanceId);
            Serializer.SerializeValue(ref Origin);
            Serializer.SerializeValue(ref Velocity);
        }
    }
}
