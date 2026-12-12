using ProjectEXO.Combat.Core;
using Unity.Netcode;

namespace ProjectEXO.Networking
{
    // 도입 진행 단계는 호스트가 쓰고 각 클라이언트가 모든 플레이어의 값을 보고 다음 화면으로 간다 (DEC-166).
    public sealed partial class NetworkPlayer
    {
        public readonly NetworkVariable<byte> IntroProgressValue = new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        // 인트로 기획안 8장 같이 보기: 소유자가 보고 싶은 대사 번호와 스킵 요청(장면 번호)을 쓰고, 모두가 가장 앞선 값을 본다. 연출 값이라 호스트 검증이 필요 없다.
        public readonly NetworkVariable<byte> IntroLineValue = new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<byte> IntroSkipValue = new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public EIntroProgress IntroProgress => (EIntroProgress)IntroProgressValue.Value;

        public void RequestIntroProgress(EIntroProgress Step)
        {
            if (!IsSpawned || !IsOwner || Step <= IntroProgress) return;
            ReportIntroProgressRpc((byte)Step);
        }

        public void SetIntroLine(byte Line)
        {
            if (IsSpawned && IsOwner && Line > IntroLineValue.Value) IntroLineValue.Value = Line;
        }

        // 엔딩도 같은 값을 쓰므로 인트로에서 남은 대사 번호를 지운다 (DEC-205)
        public void ResetIntroLine()
        {
            if (IsSpawned && IsOwner) IntroLineValue.Value = 0;
        }

        public void SetIntroSkip(byte Scene)
        {
            if (IsSpawned && IsOwner && IntroSkipValue.Value != Scene) IntroSkipValue.Value = Scene;
        }

        public bool TryGetCurrentSkillMultipliers(out FFiveElementValues Multipliers)
        {
            return TryGetSkillMultipliersWith(Combat.ItemStats.QiLetters, out Multipliers);
        }

        [Rpc(SendTo.Server)]
        private void ReportIntroProgressRpc(byte Step, RpcParams Params = default)
        {
            if (Params.Receive.SenderClientId != OwnerClientId) return;
            if (Step > (byte)EIntroProgress.Finished || Step <= IntroProgressValue.Value) return;
            IntroProgressValue.Value = Step;
        }
    }
}
