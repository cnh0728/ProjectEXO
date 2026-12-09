using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public struct FSpiritSummonMessage : INetworkSerializable
    {
        public byte KindIndex;
        public ushort AttackIndex;
        public uint InstanceId;
        public Vector3 Position;
        public float Yaw;
        public ulong VictimObjectId;

        public void NetworkSerialize<T>(BufferSerializer<T> Serializer) where T : IReaderWriter
        {
            Serializer.SerializeValue(ref KindIndex);
            Serializer.SerializeValue(ref AttackIndex);
            Serializer.SerializeValue(ref InstanceId);
            Serializer.SerializeValue(ref Position);
            Serializer.SerializeValue(ref Yaw);
            Serializer.SerializeValue(ref VictimObjectId);
        }
    }

    // 넋 소환(최종보스 FB_S01): 호스트가 대상·종류·공격을 정해 알리고, 각 피어가 소환체를 로컬로 띄운다.
    public sealed partial class NetworkEnemy
    {
        private readonly List<ulong> SummonCandidateIds = new List<ulong>(2);
        private BossSpirit LocalSpirit;
        // shortcut: 소환체는 한 번에 하나만 추적한다(쿨타임 15초 > 소환체 수명), 쿨타임을 수명보다 짧게 잡으면 목록으로 바꾼다
        private bool bServerSpiritAppearing;
        private NetworkPlayer ServerSpiritVictim;
        private float ServerSpiritAppearUntil;

        private void OnBossSummonRequested()
        {
            FEnemySpiritConfig Spirit = Config.Spirit;
            if (Spirit == null || !Spirit.bEnabled)
            {
                return;
            }

            CollectAlivePlayers();
            SummonCandidateIds.Clear();
            for (int I = 0; I < PlayerCache.Count; I++)
            {
                SummonCandidateIds.Add(PlayerCache[I].OwnerClientId);
            }

            int VictimIndex = BossSummonRules.PickVictimIndex(SummonCandidateIds, BossTarget != null, BossTarget != null ? BossTarget.OwnerClientId : 0);
            int KindIndex = BossSummonRules.PickUniform(Spirit.Kinds.Length, Random.value);
            FEnemySpiritDefinition Kind = KindIndex >= 0 ? Spirit.Kinds[KindIndex] : null;
            int Pick = Kind != null && Kind.AttackIndices != null ? BossSummonRules.PickUniform(Kind.AttackIndices.Length, Random.value) : -1;
            int AttackIndex = Pick >= 0 ? Kind.AttackIndices[Pick] : -1;
            if (VictimIndex < 0 || Kind == null || Kind.Prefab == null || AttackIndex < 0 || AttackIndex >= Config.Attacks.Length)
            {
                if (Kind != null && (Kind.Prefab == null || AttackIndex < 0 || AttackIndex >= Config.Attacks.Length))
                {
                    Debug.LogError($"[NetworkEnemy] {name}: 넋 '{Kind.Name}' 데이터(프리팹·공격 번호)가 잘못되어 소환하지 않습니다.", this);
                }

                return;
            }

            NetworkPlayer Victim = PlayerCache[VictimIndex];
            Vector3 Forward = Victim.transform.forward;
            Forward.y = 0f;
            Forward = Forward.sqrMagnitude > 0.0001f ? Forward.normalized : Vector3.forward;
            Vector3 Position = Victim.transform.position + Forward * Spirit.SpawnDistance;

            ServerSpiritVictim = Victim;
            ServerSpiritAppearUntil = Time.time + Spirit.AppearSeconds;
            bServerSpiritAppearing = true;
            SummonSpiritRpc(new FSpiritSummonMessage
            {
                KindIndex = (byte)KindIndex,
                AttackIndex = (ushort)AttackIndex,
                InstanceId = ReserveAttackInstance(AttackIndex),
                Position = Position,
                Yaw = Quaternion.LookRotation(-Forward, Vector3.up).eulerAngles.y,
                VictimObjectId = Victim.NetworkObjectId
            });
        }

        // 나타나는 중에 대상이 쓰러지거나 끊기면 판정 없이 흩어진다. 나타난 뒤에는 공격을 끝까지 한다.
        private void ServerTickSummon(float Now)
        {
            if (!bServerSpiritAppearing)
            {
                return;
            }

            if (Now >= ServerSpiritAppearUntil)
            {
                bServerSpiritAppearing = false;
                return;
            }

            if (ServerSpiritVictim == null || !ServerSpiritVictim.IsSpawned || ServerSpiritVictim.bIsDead)
            {
                ServerDismissSpirits();
            }
        }

        private void ServerDismissSpirits()
        {
            if (Config.Spirit == null || !Config.Spirit.bEnabled)
            {
                return; // 소환하지 않는 적은 전멸 리셋 때마다 RPC를 보내지 않는다
            }

            bServerSpiritAppearing = false;
            ServerSpiritVictim = null;
            DismissSpiritRpc();
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SummonSpiritRpc(FSpiritSummonMessage Msg)
        {
            FEnemySpiritConfig Spirit = Config.Spirit;
            if (Spirit == null || Msg.KindIndex >= Spirit.Kinds.Length || Spirit.Kinds[Msg.KindIndex] == null || Spirit.Kinds[Msg.KindIndex].Prefab == null)
            {
                return;
            }

            DismissLocalSpirit();
            GameObject Spawned = Instantiate(Spirit.Kinds[Msg.KindIndex].Prefab, Msg.Position, Quaternion.Euler(0f, Msg.Yaw, 0f));
            if (!Spawned.TryGetComponent(out LocalSpirit))
            {
                Debug.LogError($"[NetworkEnemy] {name}: 넋 프리팹 '{Spawned.name}'에 BossSpirit이 없습니다.", this);
                Destroy(Spawned);
                return;
            }

            Transform Victim = Spirit.bFollowWhileAppearing && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(Msg.VictimObjectId, out NetworkObject VictimObject) ? VictimObject.transform : null;
            LocalSpirit.Begin(Config.GetAttack(Msg.AttackIndex), Msg.InstanceId, Spirit.AppearSeconds, transform, Time.time, Victim, Spirit.SpawnDistance);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void DismissSpiritRpc()
        {
            DismissLocalSpirit();
        }

        private void DismissLocalSpirit()
        {
            if (LocalSpirit != null)
            {
                LocalSpirit.Dismiss();
            }

            LocalSpirit = null;
        }

        // 한 공격의 타(체인 판정이면 타 × 접촉 × 부위)마다 번호를 잡아 두고 첫 번호를 돌려준다. 호스트가 맞은 보고를 이 번호로 공격 데이터와 잇는다.
        private uint ReserveAttackInstance(int AttackIndex)
        {
            uint First = NextInstanceId;
            int Count = Config.GetAttack(AttackIndex)?.InstanceCount ?? 1;
            for (int I = 0; I < Count; I++)
            {
                RememberAttack(NextInstanceId++, AttackIndex, First);
            }

            return First;
        }
    }
}
