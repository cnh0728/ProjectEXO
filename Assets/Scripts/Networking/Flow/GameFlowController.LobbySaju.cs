using ProjectEXO.Combat.Core;
using ProjectEXO.Gameplay;
using UnityEngine;

namespace ProjectEXO.Networking.Flow
{
    // Charts are written in the lobby once both players are in, and the host can start only when everyone has confirmed (DEC-192).
    public sealed partial class GameFlowController
    {
        private LobbySajuRelay SajuRelay;
        private bool bSajuAutoOpened;

        private void BindLobbySaju()
        {
            SajuRelay = new LobbySajuRelay(Manager);
            SajuRelay.Changed += RefreshLobby;
            View.SajuRequested += OnSajuRequested;
            if (View.Saju == null) return;
            View.Saju.Confirmed += OnSajuConfirmed;
            View.Saju.Hidden += RefreshLobby;
        }

        private void ResetLobbySaju()
        {
            bSajuAutoOpened = false;
            LocalPlayerProfile.ConfirmedSajuChart = 0UL;
        }

        private bool bUsesLobbySaju => View.Saju != null;

        private int LobbyMemberCount => Manager != null && Manager.IsServer ? ConnectedCount : SajuRelay.Roster.Count;

        private bool bLobbyGathered => Service != null && Service.bIsInSession && LobbyMemberCount >= MinPlayersToStart;

        private bool bAllSajuConfirmed => !bUsesLobbySaju || LobbySajuRelay.AllConfirmed(SajuRelay.Roster, MinPlayersToStart);

        private void OnSajuConfirmed()
        {
            SajuRelay.SubmitLocal(LocalPlayerProfile.ConfirmedSajuChart);
            RefreshLobby();
        }

        private void OnSajuRequested()
        {
            if (StateValue != EGameFlowState.Lobby || !bLobbyGathered || View.Saju == null || View.Saju.bIsOpen) return;
            // Rewriting withdraws the old chart first so the host cannot start on it meanwhile.
            SajuRelay.SubmitLocal(0UL);
            View.Saju.Open();
        }

        private void RefreshLobbySaju()
        {
            if (!bUsesLobbySaju)
            {
                View.SetLobbySaju(null, null, false);
                return;
            }

            if (bLobbyGathered && !bSajuAutoOpened && SajuRelay.LocalChart == 0UL && !View.Saju.bIsOpen)
            {
                bSajuAutoOpened = true;
                View.Saju.Open();
            }

            bool bShowButton = bLobbyGathered && !View.Saju.bIsOpen;
            string Label = SajuRelay.LocalChart != 0UL ? View.LobbyText.SajuRewriteLabel : View.LobbyText.SajuWriteLabel;
            View.SetLobbySaju(bLobbyGathered ? PartnerSajuLine() : null, Label, bShowButton);
        }

        private string LobbySajuStatus(string SessionStatus)
        {
            if (!bUsesLobbySaju || !bLobbyGathered || bAllSajuConfirmed) return SessionStatus;
            return SajuRelay.LocalChart == 0UL ? View.LobbyText.OwnSajuPendingStatus : View.LobbyText.PartnerSajuPendingStatus;
        }

        private string PartnerSajuLine()
        {
            SajuUiData Ui = View.Saju.Ui;
            if (Ui == null || !SajuRelay.TryGetPartner(out ulong Packed) || !SajuChartRules.TryUnpack(Packed, out FSajuChart Chart, out _)) return null;
            string Stem = Colored(Ui.GetStemHanja(Chart.DayStem), Ui.GetGlyphColor(Chart.DayMasterElement));
            string Branch = Colored(Ui.GetBranchHanja(Chart.DayBranch), Ui.GetGlyphColor(SajuChartRules.GetElement(Chart.DayBranch)));
            return string.Format(View.LobbyText.PartnerSajuFormat, Stem + Branch);
        }

        private static string Colored(string Text, Color Tint)
        {
            return $"<color=#{ColorUtility.ToHtmlStringRGBA(Tint)}>{Text}</color>";
        }
    }
}
