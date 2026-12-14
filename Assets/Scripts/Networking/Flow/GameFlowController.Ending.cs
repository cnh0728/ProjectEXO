using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEngine;

namespace ProjectEXO.Networking.Flow
{
    // 최종보스 처치 → 장면 A(근정전) → 흰 화면 → 장면 B~D(그림과 나레이션) → 검은 화면 → 타이틀 (엔딩 기획안, DEC-205).
    // 장면 A는 시간으로, 그림은 인트로와 같은 공유 대사 번호로 넘어간다. 동료가 나가면 남은 사람 혼자 끝까지 본다.
    public sealed partial class GameFlowController
    {
        private enum EEndingPhase : byte
        {
            None,
            SceneA,
            WhiteHold,
            WhiteOut,
            Line,
            CrossFade,
            FadeDown,
            FadeUp,
            LastImage,
            Black,
        }

        // 인트로 장면 번호(1~3)보다 커서 남아 있던 스킵 값과 섞이지 않는다
        private const byte SceneEnding = 4;

        private EEndingPhase EndingPhase;
        private EndingStage EndingSet;
        private IntroCameraDirector EndingCamera;
        private float EndingPhaseAt;
        private float EndingPhaseSeconds;
        private float EndingElapsedBefore;
        private int EndingImage;
        private bool bEndingLockHeld;
        private bool bEndingCutSoundPlayed;
        private bool bEndingWhitening;

        private void BeginEnding()
        {
            EndingCutData Cuts = View.Ending;
            if (Cuts == null || View.EndingImages == null || View.DialogueScreen == null) return;

            float Now = Time.unscaledTime;
            GameplayInputLock.Acquire();
            CinematicScreen.Begin(Cuts.Screen);
            bEndingLockHeld = true;
            SetCursorLocked(true);
            LocalLineRequest = 0;
            LocalSkip = 0;
            NetworkPlayer Local = SpawnedLocal();
            if (Local != null)
            {
                Local.ResetIntroLine();
                Local.SetIntroSkip(0);
            }

            HideActors();
            SpawnEndingStage(Cuts, Local);
            View.DialogueScreen.Begin();
            if (Cuts.TextShade != null) View.DialogueScreen.OverrideBackground(Cuts.TextShade, Cuts.TextShadeColor);
            CutIndex = -1;
            bEndingWhitening = false;
            EndingElapsedBefore = 0f;
            if (EndingSet != null && Cuts.SceneA.Length > 0)
            {
                EndingCamera = new IntroCameraDirector(View.Intro);
                EndingCamera.SetFaces(EndingSet.transform, null, null, null);
                EndingCamera.Begin();
                EndingSet.BlendAudio(0f, Cuts.HallAmbience, Cuts.HallVolume, Cuts.AudioBlendSeconds);
                SetEndingPhase(EEndingPhase.SceneA, 0f, Now);
                StartEndingCut(Cuts, 0, Now);
            }
            else
            {
                BeginWhiteHold(Cuts, Now);
            }
        }

        private void SpawnEndingStage(EndingCutData Cuts, NetworkPlayer Local)
        {
            if (Cuts.StagePrefab == null) return;
            GameObject Instance = Instantiate(Cuts.StagePrefab, Cuts.StagePosition, Quaternion.Euler(0f, Cuts.StageYaw, 0f));
            EndingSet = Instance.GetComponent<EndingStage>();
            if (EndingSet == null)
            {
                Debug.LogError($"{Cuts.StagePrefab.name}: EndingStage 컴포넌트가 없다", Cuts);
                Destroy(Instance);
                return;
            }

            // 인트로와 같이 호스트가 형이다
            Color Mine = Local != null ? Local.ElementColor : Color.white;
            NetworkPlayer Partner = FindPartner(Local);
            Color Other = Partner != null ? Partner.ElementColor : Color.white;
            bool bElder = Local == null || Local.IsServer;
            EndingSet.Begin(bElder ? Mine : Other, bElder ? Other : Mine);
        }

        // 대역이 대신 서므로 실제 캐릭터·무기와 남은 적의 몸은 레벨을 나갈 때까지 숨긴다. 쓰러진 사람도 함께 처리된다
        private static void HideActors()
        {
            foreach (NetworkPlayer Player in FindObjectsByType<NetworkPlayer>(FindObjectsSortMode.None))
            {
                foreach (Renderer Each in Player.GetComponentsInChildren<Renderer>(true)) Each.forceRenderingOff = true;
            }

            foreach (NetworkEnemy Enemy in FindObjectsByType<NetworkEnemy>(FindObjectsSortMode.None))
            {
                foreach (Renderer Each in Enemy.GetComponentsInChildren<Renderer>(true)) Each.forceRenderingOff = true;
            }
        }

        private void TickEnding()
        {
            EndingCutData Cuts = View.Ending;
            if (EndingPhase == EEndingPhase.None || bReturning) return;

            float Now = Time.unscaledTime;
            float Elapsed = Now - EndingPhaseAt;
            bool bDone = Elapsed >= EndingPhaseSeconds;
            View.DialogueScreen.Tick(Now);
            View.EndingImages.Tick(Now);
            View.EndingCredit.Tick(Now);
            if (EndingPhase == EEndingPhase.Black)
            {
                if (bDone)
                {
                    EndingPhase = EEndingPhase.None;
                    ReturnToMainMenu(null, true);
                }

                return;
            }

            NetworkPlayer Local = SpawnedLocal();
            int Count = CollectEndingSync(Local);
            EDialogueKey Key = View.DialogueScreen.ReadInput();
            bool bSkipped = IntroCutRules.IsEveryoneSkipping(IntroSkipBuffer, Count, SceneEnding);
            if (Key == EDialogueKey.Skip)
            {
                LocalSkip = IntroCutRules.ToggleSkip(LocalSkip, SceneEnding);
                if (Local != null) Local.SetIntroSkip(LocalSkip);
            }

            View.DialogueScreen.SetSkipWaiting(LocalSkip >= SceneEnding && !bSkipped);
            if (bSkipped)
            {
                BeginBlack(Cuts, Cuts.SkipFadeSeconds, Now);
                return;
            }

            int SharedLine = IntroCutRules.ResolveSharedLine(IntroLineBuffer, Count, LocalLineRequest);
            switch (EndingPhase)
            {
                case EEndingPhase.SceneA:
                    TickEndingSceneA(Cuts, Now);
                    break;
                case EEndingPhase.WhiteHold:
                    if (bDone) BeginFirstImage(Cuts, Now);
                    break;
                case EEndingPhase.FadeDown:
                    if (!bDone) break;
                    ShowEndingImage(Cuts, 0f, Now);
                    View.IntroFade.FadeTo(Cuts.FadeColor, 0f, EndingPhaseSeconds, Now);
                    SetEndingPhase(EEndingPhase.FadeUp, EndingPhaseSeconds, Now);
                    break;
                case EEndingPhase.WhiteOut:
                case EEndingPhase.CrossFade:
                case EEndingPhase.FadeUp:
                    if (!bDone) break;
                    SetEndingPhase(EEndingPhase.Line, 0f, Now);
                    View.EndingCredit.Show(Cuts.CreditForCut(Cuts.Images[EndingImage].Id), Now);
                    break;
                case EEndingPhase.Line:
                    TickEndingLine(Cuts, Local, SharedLine, Key, Now);
                    break;
                case EEndingPhase.LastImage:
                    if (bDone) BeginBlack(Cuts, Cuts.EndFadeSeconds, Now);
                    break;
            }
        }

        private void StartEndingCut(EndingCutData Cuts, int Index, float Now)
        {
            if (CutIndex >= 0) EndingElapsedBefore += Cuts.SceneA[CutIndex].Camera.Seconds;
            CutIndex = Index;
            CutStartedAt = Now;
            bEndingCutSoundPlayed = false;
            PlaceEndingCut(Cuts, Cuts.SceneA[Index], 0f, Now);
            View.EndingCredit.Show(Cuts.CreditForCut(Cuts.SceneA[Index].Camera.Id), Now);
        }

        // 카메라와 형제를 같은 비율로 옮겨 따라 걷는 컷(C02)의 간격이 변하지 않는다
        private void PlaceEndingCut(EndingCutData Cuts, in FEndingStageCut Cut, float Elapsed, float Now)
        {
            FIntroCut Shot = Cut.Camera;
            float T = Shot.Seconds > 0f ? Mathf.Clamp01(Elapsed / Shot.Seconds) : 1f;
            Vector3 Follow = Cut.bFollow ? (Cut.ElderTo - Cut.ElderFrom) * T : Vector3.zero;
            FCameraPose Pose = IntroCameraDirector.StagePose(EndingSet.transform, Shot.Position + Follow, Shot.LookAt + Follow, Shot.FieldOfView);
            Pose.Position += Pose.Rotation * Vector3.forward * (Shot.PushDistance * T);
            EndingCamera.CutTo(Pose, Pose, 0f, Now);
            EndingSet.SetCut(Cut, Cuts.Walk, Elapsed);
        }

        private void TickEndingSceneA(EndingCutData Cuts, float Now)
        {
            float Elapsed = Now - CutStartedAt;
            FEndingStageCut Cut = Cuts.SceneA[CutIndex];
            bool bLast = CutIndex == Cuts.SceneA.Length - 1;
            if (!bEndingCutSoundPlayed && Elapsed >= Cut.SoundDelay)
            {
                bEndingCutSoundPlayed = true;
                EndingSet.PlayOneShot(Cut.Sound, Cut.SoundVolume);
            }

            float Total = Cuts.SceneASeconds;
            EndingSet.SetBrightness(Cuts.Brighten.Evaluate(Total > 0f ? (EndingElapsedBefore + Elapsed) / Total : 1f));
            if (bLast)
            {
                float WhiteFrom = Cut.Camera.Seconds - Cuts.WhiteInSeconds;
                EndingSet.SetTouchLight(Cuts.WhiteInSeconds > 0f ? Mathf.Clamp01((Elapsed - WhiteFrom) / Cuts.WhiteInSeconds) : 0f);
                if (!bEndingWhitening && Elapsed >= WhiteFrom)
                {
                    bEndingWhitening = true;
                    View.IntroFade.FadeTo(Cuts.WhiteColor, 1f, Cuts.WhiteInSeconds, Now);
                    EndingSet.BlendAudio(0f, null, 0f, Cuts.WhiteInSeconds);
                }
            }

            if (Elapsed >= Cut.Camera.Seconds)
            {
                if (bLast)
                {
                    BeginWhiteHold(Cuts, Now);
                    return;
                }

                StartEndingCut(Cuts, CutIndex + 1, Now);
                return;
            }

            PlaceEndingCut(Cuts, Cut, Elapsed, Now);
        }

        private void BeginWhiteHold(EndingCutData Cuts, float Now)
        {
            View.IntroFade.FadeTo(Cuts.WhiteColor, 1f, 0f, Now);
            View.EndingCredit.Hide();
            if (EndingSet != null)
            {
                EndingSet.HideBodies();
                EndingSet.PlayOneShot(Cuts.ReturnSound, Cuts.ReturnVolume);
            }

            SetEndingPhase(EEndingPhase.WhiteHold, Cuts.WhiteHoldSeconds, Now);
        }

        private void BeginFirstImage(EndingCutData Cuts, float Now)
        {
            if (Cuts.ImageForLine(0) < 0)
            {
                BeginBlack(Cuts, Cuts.EndFadeSeconds, Now);
                return;
            }

            EndingImage = Cuts.ImageForLine(0);
            ShownLine = -1;
            if (EndingSet != null) EndingSet.StartMusic(Cuts.Music);
            ShowEndingImage(Cuts, 0f, Now);
            View.IntroFade.FadeTo(Cuts.WhiteColor, 0f, Cuts.WhiteOutSeconds, Now);
            SetEndingPhase(EEndingPhase.WhiteOut, Cuts.WhiteOutSeconds, Now);
        }

        private void TickEndingLine(EndingCutData Cuts, NetworkPlayer Local, int SharedLine, EDialogueKey Key, float Now)
        {
            int Image = Cuts.ImageForLine(SharedLine);
            if (Image < 0)
            {
                View.DialogueScreen.FadeOutBox(Cuts.BoxFadeOutSeconds, Now);
                SetEndingPhase(EEndingPhase.LastImage, Cuts.BoxFadeOutSeconds + Cuts.LastImageSeconds, Now);
                return;
            }

            if (Image != EndingImage)
            {
                EndingImage = Image;
                View.DialogueScreen.HideBox();
                View.EndingCredit.FadeOut(Now);
                FEndingImage Next = Cuts.Images[Image];
                if (Next.Transition == EEndingTransition.CrossFade)
                {
                    ShowEndingImage(Cuts, Next.TransitionSeconds, Now);
                    SetEndingPhase(EEndingPhase.CrossFade, Next.TransitionSeconds, Now);
                    return;
                }

                View.IntroFade.FadeTo(Cuts.FadeColor, 1f, Next.TransitionSeconds * 0.5f, Now);
                SetEndingPhase(EEndingPhase.FadeDown, Next.TransitionSeconds * 0.5f, Now);
                return;
            }

            if (SharedLine != ShownLine)
            {
                ShownLine = SharedLine;
                View.DialogueScreen.SetLine(Cuts.Dialogue.Lines[SharedLine], Now);
                FEndingImage Current = Cuts.Images[Image];
                if (EndingSet != null && Cuts.IsLastLineOfImage(SharedLine)) EndingSet.PlayOneShot(Current.LastLineSound, Current.LastLineVolume);
            }

            if (Key != EDialogueKey.Advance) return;
            LocalLineRequest = IntroCutRules.NextLineRequest(ShownLine);
            if (Local != null) Local.SetIntroLine(LocalLineRequest);
        }

        private void ShowEndingImage(EndingCutData Cuts, float CrossFadeSeconds, float Now)
        {
            FEndingImage Image = Cuts.Images[EndingImage];
            View.EndingImages.Show(Image, CrossFadeSeconds, Now);
            if (EndingSet != null) EndingSet.BlendAudio(Image.MusicVolume, Image.Ambience, Image.AmbienceVolume, Cuts.AudioBlendSeconds);
        }

        private void BeginBlack(EndingCutData Cuts, float Seconds, float Now)
        {
            View.DialogueScreen.Hide();
            View.IntroFade.FadeTo(Cuts.FadeColor, 1f, Seconds, Now);
            if (EndingSet != null) EndingSet.BlendAudio(0f, null, 0f, Seconds);
            SetEndingPhase(EEndingPhase.Black, Seconds, Now);
        }

        private void SetEndingPhase(EEndingPhase Phase, float Seconds, float Now)
        {
            EndingPhase = Phase;
            EndingPhaseSeconds = Seconds;
            EndingPhaseAt = Now;
        }

        private static NetworkPlayer SpawnedLocal()
        {
            NetworkPlayer Local = NetworkPlayer.Local;
            return Local != null && Local.IsSpawned ? Local : null;
        }

        private int CollectEndingSync(NetworkPlayer Local)
        {
            if (Local != null) return CollectIntroSync(Local);
            IntroLineBuffer[0] = LocalLineRequest;
            IntroSkipBuffer[0] = LocalSkip;
            return 1;
        }

        // 검은 화면은 남겨 두고, 타이틀이 준비되면 ClearEndingCover가 걷는다
        private void FinishEnding()
        {
            if (!bEndingLockHeld) return;
            bEndingLockHeld = false;
            // 끝까지 본 경우(None)가 아니면 걷어 줄 사람이 없으므로 덮개를 바로 치운다
            if (EndingPhase != EEndingPhase.None) View.IntroFade.Hide();
            EndingPhase = EEndingPhase.None;
            View.DialogueScreen.Hide();
            View.EndingImages.Hide();
            View.EndingCredit.Hide();
            EndingCamera = null;
            EndingSet = null;
            LocalLineRequest = 0;
            LocalSkip = 0;
            GameplayInputLock.Release();
            CinematicScreen.End();
        }

        private void ClearEndingCover()
        {
            if (View.Ending != null) View.IntroFade?.FadeTo(View.Ending.FadeColor, 0f, View.Ending.TitleClearSeconds, Time.unscaledTime);
        }
    }
}
