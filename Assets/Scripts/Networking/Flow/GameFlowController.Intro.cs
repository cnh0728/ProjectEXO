using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking.Flow
{
    // 로딩 → 다이얼로그 → 사주 확인 → 게임 (UI 명세서 5·6장, DEC-166). 각 클라이언트가 자기 화면을 돌리고, 넘어갈지는 모든 플레이어의 IntroProgress로 정한다.
    public sealed partial class GameFlowController
    {
        private const int MaxIntroPlayers = 4;

        private readonly EIntroProgress[] IntroProgressBuffer = new EIntroProgress[MaxIntroPlayers];
        private EIntroPhase IntroPhase;
        private float IntroEnteredAt;
        private EIntroProgress LocalIntroRequested;
        private bool bIntroLockHeld;
        private IntroCameraDirector IntroCamera;
        private NetworkPlayer IntroPartner;
        private bool bShowingMyChart;
        private bool bSwitchingChart;
        private float SajuPanelShownAt;
        private bool bSwitchRequested;
        private bool bReadyRequested;

        private void EnterGameAfterLoading()
        {
            IntroUiData Data = View.Intro;
            if (Data == null || View.DialogueScreen == null || View.SajuCheckScreen == null)
            {
                EnterGame();
                return;
            }

            IntroPhase = EIntroPhase.None;
            LocalIntroRequested = EIntroProgress.None;
            IntroEnteredAt = Time.unscaledTime;
            SetState(EGameFlowState.Intro);
        }

        private void EnterGame()
        {
            SetState(EGameFlowState.InGame);
            SetCursorLocked(true);
        }

        private void TickIntro()
        {
            IntroUiData Data = View.Intro;
            float Now = Time.unscaledTime;
            NetworkPlayer Local = NetworkPlayer.Local;
            if (IntroPhase == EIntroPhase.None)
            {
                TryStartIntro(Data, Local, Now);
                return;
            }

            if (Local == null || !Local.IsSpawned)
            {
                FinishIntro();
                EnterGame();
                return;
            }

            IntroPartner = FindPartner(Local);
            View.DialogueScreen.Tick(Now);
            View.SajuCheckScreen.Tick(Now);

            bool bLocalStepDone = false;
            if (IntroPhase == EIntroPhase.Dialogue)
            {
                View.DialogueScreen.ReadInput(Now, Time.frameCount);
                if (View.DialogueScreen.bIsFinished)
                {
                    RequestLocalIntro(Local, EIntroProgress.DialogueDone);
                    bLocalStepDone = true;
                }
            }
            else if (IntroPhase == EIntroPhase.SajuCheck)
            {
                TickSajuCheck(Data, Local, Now);
                bLocalStepDone = LocalIntroRequested >= EIntroProgress.Ready;
            }

            int Count = CollectIntroProgress(Local);
            bool bEveryoneDialogue = IntroFlowRules.IsEveryoneAtLeast(IntroProgressBuffer, Count, EIntroProgress.DialogueDone);
            bool bEveryoneReady = IntroFlowRules.IsEveryoneAtLeast(IntroProgressBuffer, Count, EIntroProgress.Ready);
            EIntroPhase Next = IntroFlowRules.Next(IntroPhase, bLocalStepDone, bEveryoneDialogue, bEveryoneReady);
            if (Next != IntroPhase) EnterIntroPhase(Next, Data, Local, Now);
            if (IntroPhase == EIntroPhase.ReadyWaiting) TickSajuCheck(Data, Local, Now);

            if (IntroPhase != EIntroPhase.Done) IntroCamera?.Tick(Now, Local, IntroPartner);
        }

        private void TryStartIntro(IntroUiData Data, NetworkPlayer Local, float Now)
        {
            PartyRespawnManager Party = PartyRespawnManager.Instance;
            if (Local == null || !Local.IsSpawned || Party == null || !Party.IsSpawned)
            {
                if (Now - IntroEnteredAt >= Data.PlayerWaitSeconds) EnterGame();
                return;
            }

            int Others = 0;
            NetworkManager Net = Local.NetworkManager;
            IReadOnlyList<NetworkObject> Players = Net != null && Net.SpawnManager != null ? Net.SpawnManager.PlayerObjects : null;
            for (int I = 0; Players != null && I < Players.Count && Others < MaxIntroPlayers; I++)
            {
                if (Players[I] != null && Players[I].TryGetComponent(out NetworkPlayer Player) && Player != Local) IntroProgressBuffer[Others++] = Player.IntroProgress;
            }

            if (!IntroFlowRules.ShouldPlayIntro(Party.ActiveCheckpointIndex.Value, Data.MaxIntroCheckpointIndex)
                || IntroFlowRules.ShouldSkipForLateJoin(IntroProgressBuffer, Others))
            {
                RequestLocalIntro(Local, EIntroProgress.Ready);
                EnterGame();
                return;
            }

            GameplayInputLock.Acquire();
            CinematicScreen.Begin(Data.Screen);
            bIntroLockHeld = true;
            IntroPartner = FindPartner(Local);
            IntroCamera ??= new IntroCameraDirector(Data);
            IntroCamera.Begin(Local, IntroPartner);
            View.SajuCheckScreen.SwitchClicked -= OnSajuSwitchClicked;
            View.SajuCheckScreen.ReadyClicked -= OnSajuReadyClicked;
            View.SajuCheckScreen.SwitchClicked += OnSajuSwitchClicked;
            View.SajuCheckScreen.ReadyClicked += OnSajuReadyClicked;
            View.DialogueScreen.Show(Data.Dialogue, Now);
            IntroPhase = EIntroPhase.Dialogue;
        }

        private void EnterIntroPhase(EIntroPhase Next, IntroUiData Data, NetworkPlayer Local, float Now)
        {
            IntroPhase = Next;
            switch (Next)
            {
                case EIntroPhase.DialogueWaiting:
                    View.DialogueScreen.ShowWaiting();
                    break;
                case EIntroPhase.SajuCheck:
                    View.DialogueScreen.Hide();
                    bShowingMyChart = true;
                    bSwitchRequested = false;
                    bReadyRequested = false;
                    View.SajuCheckScreen.Show();
                    ApplyChart(Local, Now);
                    BeginChartMove(EIntroShot.MyFace, Data.EnterSeconds, Now);
                    break;
                case EIntroPhase.Done:
                    FinishIntro();
                    EnterGame();
                    break;
            }
        }

        private void TickSajuCheck(IntroUiData Data, NetworkPlayer Local, float Now)
        {
            SajuCheckView Screen = View.SajuCheckScreen;
            if (bSwitchingChart && IntroCamera != null && IntroCamera.bArrived(Now))
            {
                bSwitchingChart = false;
                Screen.SetPanelVisible(true, Now);
                Screen.RestartFill(Now);
                SajuPanelShownAt = Now;
            }

            // Guard measured from the end of the dialogue too, so a fast double click cannot press a button (명세 5-7).
            float GuardFrom = Mathf.Max(SajuPanelShownAt, View.DialogueScreen.FinishedAt);
            bool bCanPress = IntroFlowRules.CanPressButtons(Now, GuardFrom, Data.EndInputGuardSeconds, bSwitchingChart);
            bool bCanSwitch = IntroPartner != null && IntroPartner.TryGetSajuChart(out _, out _);
            bool bReadyDone = LocalIntroRequested >= EIntroProgress.Ready;

            if (bReadyRequested)
            {
                bReadyRequested = false;
                if (bCanPress && !bReadyDone) { RequestLocalIntro(Local, EIntroProgress.Ready); bReadyDone = true; }
            }

            if (bSwitchRequested)
            {
                bSwitchRequested = false;
                if (bCanPress && bCanSwitch)
                {
                    bShowingMyChart = !bShowingMyChart;
                    BeginChartMove(bShowingMyChart ? EIntroShot.MyFace : EIntroShot.PartnerFace, Data.SwitchSeconds, Now);
                    ApplyChart(bShowingMyChart ? Local : IntroPartner, Now);
                    bCanPress = false;
                }
            }

            Screen.SetButtons(bCanPress, bCanSwitch, bReadyDone);
        }

        private void BeginChartMove(EIntroShot Shot, float Seconds, float Now)
        {
            bSwitchingChart = true;
            View.SajuCheckScreen.SetPanelVisible(false, Now);
            IntroCamera?.MoveTo(Shot, Now, Seconds);
        }

        private void ApplyChart(NetworkPlayer Owner, float Now)
        {
            SajuCheckView Screen = View.SajuCheckScreen;
            Screen.SetSide(bShowingMyChart);
            if (Owner == null || !Owner.TryGetSajuChart(out FSajuChart Chart, out _))
            {
                Screen.SetChart(default, false, default, Now);
                return;
            }

            bool bHasMultipliers = Owner.TryGetCurrentSkillMultipliers(out FFiveElementValues Multipliers);
            Screen.SetChart(Chart, bHasMultipliers, Multipliers, Now);
        }

        private void OnSajuSwitchClicked() => bSwitchRequested = true;

        private void OnSajuReadyClicked() => bReadyRequested = true;

        private void RequestLocalIntro(NetworkPlayer Local, EIntroProgress Step)
        {
            if (Step <= LocalIntroRequested) return;
            LocalIntroRequested = Step;
            Local.RequestIntroProgress(Step);
        }

        // The local value counts as soon as it is requested, so the host round trip does not flash a waiting line.
        private int CollectIntroProgress(NetworkPlayer Local)
        {
            int Count = 0;
            NetworkManager Net = Local.NetworkManager;
            IReadOnlyList<NetworkObject> Players = Net != null && Net.SpawnManager != null ? Net.SpawnManager.PlayerObjects : null;
            for (int I = 0; Players != null && I < Players.Count && Count < MaxIntroPlayers; I++)
            {
                if (Players[I] == null || !Players[I].TryGetComponent(out NetworkPlayer Player)) continue;
                EIntroProgress Value = Player.IntroProgress;
                if (Player == Local && LocalIntroRequested > Value) Value = LocalIntroRequested;
                IntroProgressBuffer[Count++] = Value;
            }

            return Count;
        }

        private static NetworkPlayer FindPartner(NetworkPlayer Local)
        {
            NetworkManager Net = Local != null ? Local.NetworkManager : null;
            IReadOnlyList<NetworkObject> Players = Net != null && Net.SpawnManager != null ? Net.SpawnManager.PlayerObjects : null;
            for (int I = 0; Players != null && I < Players.Count; I++)
            {
                if (Players[I] != null && Players[I].TryGetComponent(out NetworkPlayer Player) && Player != Local) return Player;
            }

            return null;
        }

        // Every way out of the intro (done, disconnect, ending, back to menu) comes through here.
        private void FinishIntro()
        {
            if (View.DialogueScreen != null) View.DialogueScreen.Hide();
            if (View.SajuCheckScreen != null)
            {
                View.SajuCheckScreen.Hide();
                View.SajuCheckScreen.SwitchClicked -= OnSajuSwitchClicked;
                View.SajuCheckScreen.ReadyClicked -= OnSajuReadyClicked;
            }

            IntroCamera?.Release(NetworkPlayer.Local);
            if (bIntroLockHeld)
            {
                bIntroLockHeld = false;
                GameplayInputLock.Release();
                CinematicScreen.End();
            }

            bSwitchingChart = false;
            IntroPhase = EIntroPhase.Done;
        }
    }
}
