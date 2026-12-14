namespace ProjectEXO.Networking.Hud
{
    // Partner revive guide (DEC-176 proximity revive): nobody can fall in the tutorial area, so it is taught the first time the partner goes down.
    public sealed partial class TutorialQuestHud
    {
        private bool bReviveHintDone;
        private float ReviveHintUntil = -1f;

        private void TickReviveHint(float Now)
        {
            if (ReviveHintUntil >= 0f && Now >= ReviveHintUntil)
            {
                ReviveHintUntil = -1f;
                Panel.Hide();
            }

            if (bReviveHintDone || CoopHintUntil >= 0f || BoundPlayer == null || BoundPlayer.bIsDead) return;
            NetworkPlayer Partner = FindDownedPartner();
            PartyRespawnManager Party = PartyRespawnManager.Instance;
            if (Partner == null || Party == null) return;

            bReviveHintDone = true;
            FinishUntil = -1f;
            Panel.Show(Data.ReviveHintTitle, null, 0, 0, null, string.Format(Data.ReviveHintFormat, Party.Config.ReviveRadius, Party.Config.ReviveSeconds), null);
            ReviveHintUntil = Now + Data.ReviveHintSeconds;
            PlayClip(Data.AppearClip, Data.AppearVolume);
        }

        private NetworkPlayer FindDownedPartner()
        {
            Unity.Netcode.NetworkSpawnManager Spawns = BoundPlayer.NetworkManager != null ? BoundPlayer.NetworkManager.SpawnManager : null;
            if (Spawns == null) return null;
            foreach (Unity.Netcode.NetworkObject Object in Spawns.PlayerObjects)
            {
                if (Object != null && Object.TryGetComponent(out NetworkPlayer Player) && Player != BoundPlayer && Player.bIsDead) return Player;
            }

            return null;
        }
    }
}
