using ProjectEXO.Combat.Core;
using Unity.Netcode;

namespace ProjectEXO.Networking
{
    // 동료 근접 부활 (DEC-176). 게이지는 호스트(PartyRespawnManager)가 채운다.
    public sealed partial class NetworkPlayer
    {
        public readonly NetworkVariable<byte> RevivePercent = new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public float ServerReviveProgress { get; private set; }

        public void ServerSetReviveProgress(float Progress)
        {
            if (!IsServer) return;
            ServerReviveProgress = Progress;
            byte Percent = ReviveRules.ToPercent(Progress);
            if (RevivePercent.Value != Percent) RevivePercent.Value = Percent;
        }

        // 쓰러진 자리에서 일어난다. 소유자는 OnHealthChanged(0 → 양수)에서 RespawnPosition(= 지금 자리)으로 정리한다.
        public void ServerReviveInPlace(float HealthRatio)
        {
            if (!IsServer || !bIsDead) return;
            ServerSetReviveProgress(0f);
            RespawnPosition.Value = transform.position;
            Health.Value = ReviveRules.ReviveHealth(Combat.CombatConfig.MaxHealth, HealthRatio);
        }
    }
}
