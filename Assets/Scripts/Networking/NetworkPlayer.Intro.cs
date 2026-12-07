using ProjectEXO.Combat.Core;
using Unity.Netcode;

namespace ProjectEXO.Networking
{
    // 도입(다이얼로그·사주 확인) 진행 단계. 호스트가 쓰고 각 클라이언트가 모든 플레이어의 값을 보고 다음 화면으로 간다 (DEC-166).
    public sealed partial class NetworkPlayer
    {
        public readonly NetworkVariable<byte> IntroProgressValue = new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public EIntroProgress IntroProgress => (EIntroProgress)IntroProgressValue.Value;

        public void RequestIntroProgress(EIntroProgress Step)
        {
            if (!IsSpawned || !IsOwner || Step <= IntroProgress) return;
            ReportIntroProgressRpc((byte)Step);
        }

        public bool TryGetCurrentSkillMultipliers(out FFiveElementValues Multipliers)
        {
            return TryGetSkillMultipliersWith(Combat.ItemStats.QiLetters, out Multipliers);
        }

        [Rpc(SendTo.Server)]
        private void ReportIntroProgressRpc(byte Step, RpcParams Params = default)
        {
            if (Params.Receive.SenderClientId != OwnerClientId) return;
            if (Step > (byte)EIntroProgress.Ready || Step <= IntroProgressValue.Value) return;
            IntroProgressValue.Value = Step;
        }
    }
}
