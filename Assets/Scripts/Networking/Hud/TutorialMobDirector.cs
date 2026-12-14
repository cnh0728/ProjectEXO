using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using Unity.Netcode;

namespace ProjectEXO.Networking.Hud
{
    // Host: each tutorial mob follows its own player's current step; TUT03 waiters are released together (기획 3-5).
    internal static class TutorialMobDirector
    {
        private static readonly List<NetworkPlayer> Players = new List<NetworkPlayer>(2);

        public static void ServerTick(TutorialQuestData Data, FTutorialStep[] Steps)
        {
            NetworkManager Manager = NetworkManager.Singleton;
            if (Manager == null || !Manager.IsServer || Steps == null || Steps.Length == 0)
            {
                return;
            }

            Players.Clear();
            for (int I = 0; I < Manager.ConnectedClientsList.Count; I++)
            {
                NetworkClient Client = Manager.ConnectedClientsList[I];
                if (Client.PlayerObject != null && Client.PlayerObject.TryGetComponent(out NetworkPlayer Player) && Player.IsSpawned)
                {
                    Players.Add(Player);
                }
            }

            foreach (TutorialArea Area in TutorialArea.All)
            {
                if (Area.AreaKind != ETutorialArea.Cover || Area.Mob == null || !Area.Mob.IsSpawned)
                {
                    continue;
                }

                NetworkPlayer Owner = FindOwner(Area);
                if (Owner == null)
                {
                    Area.Mob.ServerReleaseTutorial(false);
                    continue;
                }

                int Step = Owner.ServerTutorialStep;
                if (Step == NetworkPlayer.TutorialStepFinished)
                {
                    Area.Mob.ServerReleaseTutorial(true);
                }
                else
                {
                    Area.Mob.ServerSetTutorial(Steps[Step >= 0 && Step < Steps.Length ? Step : 0].Mob, Owner.transform, Area.transform.position, Data);
                }
            }

            bool bAnyWaiting = false;
            bool bAllReady = Players.Count > 0;
            int CoopStep = System.Array.FindIndex(Steps, S => S.Mob.bCoopDone);
            for (int I = 0; I < Players.Count; I++)
            {
                bool bWaiting = IsWaiting(Players[I], Steps);
                bAnyWaiting |= bWaiting;
                bAllReady &= Players[I].ServerTutorialStep >= CoopStep;
            }

            if (!bAnyWaiting || !bAllReady)
            {
                return;
            }

            for (int I = 0; I < Players.Count; I++)
            {
                if (IsWaiting(Players[I], Steps))
                {
                    Players[I].ServerNotifyTutorialPartnerReady();
                }
            }
        }

        private static bool IsWaiting(NetworkPlayer Player, FTutorialStep[] Steps)
        {
            int Step = Player.ServerTutorialStep;
            return Step >= 0 && Step < Steps.Length && Steps[Step].Mob.bCoopDone;
        }

        private static NetworkPlayer FindOwner(TutorialArea Area)
        {
            for (int I = 0; I < Players.Count; I++)
            {
                if (Area.IsOwnedBy(Players[I].Slot))
                {
                    return Players[I];
                }
            }

            return null;
        }
    }
}
