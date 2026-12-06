using Unity.Netcode;

namespace ProjectEXO.Networking
{
    // Tutorial progress is judged on each owner; the host only needs the current step to drive that player's tutorial mob (DEC-145).
    public sealed partial class NetworkPlayer
    {
        public const int TutorialStepUnknown = -1;
        public const int TutorialStepFinished = byte.MaxValue;

        public static event System.Action LocalTutorialPartnerReady;

        public int ServerTutorialStep { get; private set; } = TutorialStepUnknown;
        private int ServerPartnerNotifiedStep = TutorialStepUnknown;
        private int LastReportedTutorialStep = TutorialStepUnknown;

        public void ReportTutorialStep(int Step)
        {
            if (!IsSpawned || !IsOwner || Step == LastReportedTutorialStep)
            {
                return;
            }

            LastReportedTutorialStep = Step;
            ReportTutorialStepRpc((byte)(Step < 0 ? 0 : Step > TutorialStepFinished ? TutorialStepFinished : Step));
        }

        [Rpc(SendTo.Server)]
        private void ReportTutorialStepRpc(byte Step)
        {
            ServerTutorialStep = Step;
        }

        public void ServerNotifyTutorialPartnerReady()
        {
            if (!IsServer || ServerPartnerNotifiedStep == ServerTutorialStep)
            {
                return;
            }

            ServerPartnerNotifiedStep = ServerTutorialStep;
            TutorialPartnerReadyRpc();
        }

        [Rpc(SendTo.Owner)]
        private void TutorialPartnerReadyRpc()
        {
            LocalTutorialPartnerReady?.Invoke();
        }
    }
}
