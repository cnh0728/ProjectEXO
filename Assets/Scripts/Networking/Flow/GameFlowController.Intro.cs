using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking.Flow
{
    // 로딩 → 장면 A(침전 컷·대사) → 사주 확인 → 장면 D(당부) → 장면 E(어좌의 왕) → 검은 페이드 → 게임 (인트로 기획안, DEC-166·183).
    // 컷·카메라는 각 클라이언트가 돌리고, 대사 번호·스킵은 모두의 값 중 가장 앞선 값, 다음 장면은 모든 플레이어의 IntroProgress로 정한다.
    public sealed partial class GameFlowController
    {
        private const int MaxIntroPlayers = 4;
        private const byte SceneA = 1;
        private const byte SceneD = 2;

        private readonly EIntroProgress[] IntroProgressBuffer = new EIntroProgress[MaxIntroPlayers];
        private readonly byte[] IntroLineBuffer = new byte[MaxIntroPlayers];
        private readonly byte[] IntroSkipBuffer = new byte[MaxIntroPlayers];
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

        private IntroStage Stage;
        private IntroGaze Gaze;
        private FIntroCut[] SceneCuts;
        private byte SceneNumber;
        private int CutIndex;
        private float CutStartedAt;
        private FIntroCutTiming CutTiming;
        private bool bCutLinking;
        private int ShownLine = -1;
        private byte LocalLineRequest;
        private byte LocalSkip;
        private float DialogueFinishedAt;
        private bool bBlackOut;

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
                EnterGame();
                return;
            }

            IntroPartner = FindPartner(Local);
            View.DialogueScreen.Tick(Now);
            View.SajuCheckScreen.Tick(Now);

            bool bLocalStepDone = false;
            if (IntroPhase == EIntroPhase.Dialogue)
            {
                if (TickCuts(Data, Local, Now))
                {
                    DialogueFinishedAt = Now;
                    RequestLocalIntro(Local, EIntroProgress.DialogueDone);
                    bLocalStepDone = true;
                }
            }
            else if (IntroPhase == EIntroPhase.SajuCheck)
            {
                TickSajuCheck(Data, Local, Now);
                bLocalStepDone = LocalIntroRequested >= EIntroProgress.Ready;
            }
            else if (IntroPhase == EIntroPhase.Outro)
            {
                bLocalStepDone = TickCuts(Data, Local, Now);
                if (bLocalStepDone) RequestLocalIntro(Local, EIntroProgress.OutroDone);
            }
            else if (IntroPhase == EIntroPhase.MindScene)
            {
                bLocalStepDone = TickMindScene(Data, Local, Now);
                if (bLocalStepDone) RequestLocalIntro(Local, EIntroProgress.Finished);
            }

            int Count = CollectIntroProgress(Local);
            bool bEveryoneDialogue = IntroFlowRules.IsEveryoneAtLeast(IntroProgressBuffer, Count, EIntroProgress.DialogueDone);
            bool bEveryoneReady = IntroFlowRules.IsEveryoneAtLeast(IntroProgressBuffer, Count, EIntroProgress.Ready);
            EIntroPhase Next = IntroFlowRules.Next(IntroPhase, bLocalStepDone, bEveryoneDialogue, bEveryoneReady,
                IntroFlowRules.IsEveryoneAtLeast(IntroProgressBuffer, Count, EIntroProgress.OutroDone),
                IntroFlowRules.IsEveryoneAtLeast(IntroProgressBuffer, Count, EIntroProgress.Finished));
            if (Next != IntroPhase) EnterIntroPhase(Next, Data, Local, Now);
            if (IntroPhase == EIntroPhase.ReadyWaiting) TickSajuCheck(Data, Local, Now);

            if (IntroPhase != EIntroPhase.Done) IntroCamera?.Tick(Now);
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
                // Finished, not Ready: a partner still inside the intro would otherwise wait for this player on a black screen.
                RequestLocalIntro(Local, EIntroProgress.Finished);
                EnterGame();
                return;
            }

            GameplayInputLock.Acquire();
            CinematicScreen.Begin(Data.Screen);
            bIntroLockHeld = true;
            IntroPartner = FindPartner(Local);
            SpawnStage(Data.Cuts, Local);
            IntroCamera ??= new IntroCameraDirector(Data);
            // Host sits in the elder's place (head side), the guest in the younger's (인트로 기획안 8장: 배정은 개발 재량).
            bool bElder = Local.IsServer;
            if (Stage != null) IntroCamera.SetFaces(Stage.GetBody(bElder), Stage.GetHead(bElder), Stage.GetBody(!bElder), Stage.GetHead(!bElder));
            else IntroCamera.SetFaces(Local.transform, null, IntroPartner != null ? IntroPartner.transform : null, null);
            IntroCamera.Begin();
            View.SajuCheckScreen.SwitchClicked -= OnSajuSwitchClicked;
            View.SajuCheckScreen.ReadyClicked -= OnSajuReadyClicked;
            View.SajuCheckScreen.SwitchClicked += OnSajuSwitchClicked;
            View.SajuCheckScreen.ReadyClicked += OnSajuReadyClicked;
            IntroPhase = EIntroPhase.Dialogue;
            BeginScene(Data, SceneA, Data.Cuts != null ? Data.Cuts.SceneA : null, Now, false);
        }

        private void SpawnStage(IntroCutData Cuts, NetworkPlayer Local)
        {
            if (Cuts == null || Cuts.StagePrefab == null) return;
            GameObject Instance = Instantiate(Cuts.StagePrefab, Cuts.StagePosition, Quaternion.identity);
            Stage = Instance.GetComponent<IntroStage>();
            if (Stage == null)
            {
                Debug.LogError($"{Cuts.StagePrefab.name}: IntroStage 컴포넌트가 없다", Cuts);
                Destroy(Instance);
                return;
            }

            Stage.Begin(Cuts);
            Gaze = Instance.GetComponent<IntroGaze>();
            if (Gaze != null) Gaze.Begin(Cuts.Gaze);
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
                    if (Gaze != null) Gaze.Look(EIntroGaze.Front, Now);
                    bShowingMyChart = true;
                    bSwitchRequested = false;
                    bReadyRequested = false;
                    View.SajuCheckScreen.Show();
                    ApplyChart(Local, Now);
                    BeginChartMove(EIntroShot.MyFace, Data.EnterSeconds, Now);
                    break;
                case EIntroPhase.Outro:
                    View.SajuCheckScreen.Hide();
                    bSwitchingChart = false;
                    BeginScene(Data, SceneD, Data.Cuts != null ? Data.Cuts.SceneD : null, Now, true);
                    break;
                case EIntroPhase.MindScene:
                    BeginMindScene(Data, Local, Now);
                    break;
                case EIntroPhase.Done:
                    // SetState calls FinishIntro; a second call would hide the black cover before it clears.
                    EnterGame();
                    break;
            }
        }

        private void BeginScene(IntroUiData Data, byte Scene, FIntroCut[] Cuts, float Now, bool bLinkIn)
        {
            SceneNumber = Scene;
            // No cut data: the whole dialogue plays on one wide shot, as before the plan.
            SceneCuts = Cuts ?? (Scene == SceneA ? FallbackCut : System.Array.Empty<FIntroCut>());
            CutIndex = 0;
            ShownLine = -1;
            View.DialogueScreen.Begin();
            if (SceneCuts.Length == 0) return;
            if (bLinkIn && Stage != null && Data.Cuts != null)
            {
                bCutLinking = true;
                if (Gaze != null) Gaze.Look(EIntroGaze.Speaker, Now);
                IntroCamera?.MoveToFixed(CutStartPose(SceneCuts[0]), Now, Data.Cuts.OutroLinkSeconds);
                return;
            }

            StartCut(Data, Now);
        }

        private static readonly FIntroCut[] FallbackCut = { new FIntroCut { Id = string.Empty } };

        private void StartCut(IntroUiData Data, float Now)
        {
            bCutLinking = false;
            FIntroCut Cut = SceneCuts[CutIndex];
            CutStartedAt = Now;
            CutTiming = BuildTiming(Data.Dialogue, Cut);
            if (Stage == null || string.IsNullOrEmpty(Cut.Id))
            {
                IntroCamera?.MoveTo(EIntroShot.Wide, Now, 0f);
                return;
            }

            PlayCutCamera(Stage.transform, Cut, Cut.Seconds, Now);
        }

        private void PlayCutCamera(Transform Origin, in FIntroCut Cut, float Seconds, float Now)
        {
            FCameraPose Start = IntroCameraDirector.StagePose(Origin, Cut.Position, Cut.LookAt, Cut.FieldOfView);
            FCameraPose End = Start;
            End.Position += Start.Rotation * Vector3.forward * Cut.PushDistance;
            End.Rotation = Quaternion.AngleAxis(Cut.TurnDegrees, Vector3.up) * Start.Rotation;
            IntroCamera?.CutTo(Start, End, Seconds, Now);
        }

        private FCameraPose CutStartPose(in FIntroCut Cut)
        {
            return IntroCameraDirector.StagePose(Stage.transform, Cut.Position, Cut.LookAt, Cut.FieldOfView);
        }

        private static FIntroCutTiming BuildTiming(IntroDialogueData Dialogue, in FIntroCut Cut)
        {
            FIntroCutTiming Timing = new FIntroCutTiming { FirstLine = 0, LineCount = 0, Seconds = Cut.Seconds, bPlayAfterSkip = Cut.bPlayAfterSkip };
            FDialogueLine[] Lines = Dialogue != null ? Dialogue.Lines : null;
            bool bAll = string.IsNullOrEmpty(Cut.Id);
            for (int I = 0; Lines != null && I < Lines.Length; I++)
            {
                if (!bAll && Lines[I].Cut != Cut.Id) continue;
                if (Timing.LineCount == 0) Timing.FirstLine = I;
                Timing.LineCount++;
            }

            return Timing;
        }

        // Returns true once the last cut of the scene has ended.
        private bool TickCuts(IntroUiData Data, NetworkPlayer Local, float Now)
        {
            if (SceneCuts == null || CutIndex >= SceneCuts.Length) return true;
            if (bCutLinking)
            {
                // 연결 무빙 중 입력은 무시한다 (인트로 기획안 9장).
                if (IntroCamera != null && !IntroCamera.bArrived(Now)) return false;
                StartCut(Data, Now);
            }

            int Count = CollectIntroSync(Local);
            int SharedLine = IntroCutRules.ResolveSharedLine(IntroLineBuffer, Count, LocalLineRequest);
            bool bSkipped = IntroCutRules.IsEveryoneSkipping(IntroSkipBuffer, Count, SceneNumber);
            ShowCutLine(Data, SharedLine, Now);

            EDialogueKey Key = View.DialogueScreen.ReadInput();
            if (Key == EDialogueKey.Advance && ShownLine >= 0)
            {
                LocalLineRequest = IntroCutRules.NextLineRequest(ShownLine);
                Local.SetIntroLine(LocalLineRequest);
            }

            TickSkipKey(Key, Local, bSkipped);
            TickCandles(Data, Now);

            int Guard = SceneCuts.Length;
            while (CutIndex < SceneCuts.Length && Guard-- > 0)
            {
                if (!IntroCutRules.IsCutDone(CutTiming, Now - CutStartedAt, SharedLine, bSkipped)) return false;
                CutIndex++;
                if (CutIndex >= SceneCuts.Length) break;
                StartCut(Data, Now);
                ShowCutLine(Data, SharedLine, Now);
            }

            View.DialogueScreen.HideBox();
            return true;
        }

        private void TickSkipKey(EDialogueKey Key, NetworkPlayer Local, bool bSkipped)
        {
            if (Key == EDialogueKey.Skip)
            {
                LocalSkip = IntroCutRules.ToggleSkip(LocalSkip, SceneNumber);
                Local.SetIntroSkip(LocalSkip);
            }

            View.DialogueScreen.SetSkipWaiting(LocalSkip >= SceneNumber && !bSkipped);
        }

        private void ShowCutLine(IntroUiData Data, int SharedLine, float Now)
        {
            if (CutTiming.LineCount <= 0 || Data.Dialogue == null)
            {
                ShownLine = -1;
                View.DialogueScreen.HideBox();
                if (Gaze != null) Gaze.Look(IsLineCutSoon(Data, Now) ? EIntroGaze.Speaker : EIntroGaze.Rest, Now);
                return;
            }

            int Line = Mathf.Clamp(SharedLine, CutTiming.FirstLine, CutTiming.FirstLine + CutTiming.LineCount - 1);
            if (Line == ShownLine) return;
            ShownLine = Line;
            View.DialogueScreen.SetLine(Data.Dialogue.Lines[Line], Now);
            if (Gaze == null) return;
            Gaze.Look(EIntroGaze.Speaker, Now);
            if (Data.Dialogue.Lines[Line].bNod) Gaze.Nod(Now);
        }

        private bool IsLineCutSoon(IntroUiData Data, float Now)
        {
            if (Data.Cuts == null || CutIndex + 1 >= SceneCuts.Length) return false;
            return CutTiming.Seconds - (Now - CutStartedAt) <= Data.Cuts.Gaze.LeadSeconds
                && BuildTiming(Data.Dialogue, SceneCuts[CutIndex + 1]).LineCount > 0;
        }

        private void TickCandles(IntroUiData Data, float Now)
        {
            IntroCutData Cuts = Data.Cuts;
            if (Stage == null || Cuts == null || CutIndex >= SceneCuts.Length) return;
            FIntroCut Cut = SceneCuts[CutIndex];
            if (!Cut.bCandlesOut || bCutLinking)
            {
                Stage.SetCandles(1f, 1f);
                return;
            }

            float Elapsed = Now - CutStartedAt;
            float Ratio = Cut.Seconds > 0f ? Mathf.Clamp01(Elapsed / Cut.Seconds) : 1f;
            Stage.SetCandles(Cuts.CandleOutCurve.Evaluate(Ratio), Cuts.CandleOutFlicker.Evaluate(Ratio));
            if (!bBlackOut && Elapsed >= Cut.Seconds - Cuts.WhiteFadeSeconds)
            {
                bBlackOut = true;
                View.IntroFade?.FadeTo(Cuts.FadeColor, 1f, Cuts.WhiteFadeSeconds, Now);
                Stage.FadeSound(0f, Cuts.WhiteFadeSeconds);
                Stage.PlayOneShot(Cuts.EnterMindSound, Cuts.EnterMindVolume);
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
            float GuardFrom = Mathf.Max(SajuPanelShownAt, DialogueFinishedAt);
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

        private int CollectIntroSync(NetworkPlayer Local)
        {
            int Count = 0;
            NetworkManager Net = Local.NetworkManager;
            IReadOnlyList<NetworkObject> Players = Net != null && Net.SpawnManager != null ? Net.SpawnManager.PlayerObjects : null;
            for (int I = 0; Players != null && I < Players.Count && Count < MaxIntroPlayers; I++)
            {
                if (Players[I] == null || !Players[I].TryGetComponent(out NetworkPlayer Player)) continue;
                bool bMine = Player == Local;
                IntroLineBuffer[Count] = bMine ? LocalLineRequest : Player.IntroLineValue.Value;
                IntroSkipBuffer[Count] = bMine ? LocalSkip : Player.IntroSkipValue.Value;
                Count++;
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

            IntroCutData Cuts = View.Intro != null ? View.Intro.Cuts : null;
            // Behind a black screen the camera jumps home and the black clears over it (인트로 기획안 8-4).
            IntroCamera?.Release(NetworkPlayer.Local != null ? NetworkPlayer.Local.transform : null, bBlackOut ? 0f : View.Intro != null ? View.Intro.ReleaseSeconds : 0f);
            if (bBlackOut && Cuts != null) View.IntroFade?.FadeTo(Cuts.FadeColor, 0f, Cuts.WhiteClearSeconds, Time.unscaledTime);
            else View.IntroFade?.Hide();
            bBlackOut = false;

            EndMindScene();
            DestroyStage();

            if (bIntroLockHeld)
            {
                bIntroLockHeld = false;
                GameplayInputLock.Release();
                CinematicScreen.End();
            }

            NetworkPlayer Local = NetworkPlayer.Local;
            if (Local != null)
            {
                Local.SetIntroSkip(0);
            }

            LocalLineRequest = 0;
            LocalSkip = 0;
            SceneCuts = null;
            bCutLinking = false;
            bSwitchingChart = false;
            IntroPhase = EIntroPhase.Done;
        }

        private void DestroyStage()
        {
            if (Stage == null) return;
            IntroCutData Cuts = View.Intro != null ? View.Intro.Cuts : null;
            Stage.ReleaseSound(Cuts != null ? Cuts.AbortFadeSeconds : 0f);
            // Destroy waits for the end of the frame; switching off now restores ambient and fog before the next mood captures them.
            Stage.gameObject.SetActive(false);
            Destroy(Stage.gameObject);
            Stage = null;
        }
    }
}
