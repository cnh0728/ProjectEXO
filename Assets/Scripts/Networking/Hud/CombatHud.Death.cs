using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using TMPro;
using UnityEngine;

namespace ProjectEXO.Networking.Hud
{
    // UI 명세서 12 사망 · 13 전멸 · 14 보스 격파 (DEC-161), 동료 부활 게이지 (DEC-176). 판정은 호스트(PartyRespawnManager), 여기서는 보여 주기만 한다.
    public sealed partial class CombatHud
    {
        [Header("사망·전멸·보스 격파 (12~14장)")]
        [Tooltip("잠식·전멸·퇴마 성공 큰 글자 (덕온공주체 KR_Deogon SDF). 비면 TextFont.")]
        [SerializeField] private TMP_FontAsset TitleFont;

        private DeathScreenView DeathView;
        private EDeathScreen ShownScreen;
        private float ScreenShownAt;
        private float OverlayAlpha;
        private float LoadingAlpha;
        private bool bSpectateRequested;
        private bool bReadySent;
        private bool bDeathModal;
        private bool bDefeatPending;
        private float DefeatStartedAt = float.NegativeInfinity;

        private DeathScreenData DeathData => Data.DeathScreen;

        private void SubscribeDeath()
        {
            NetworkEnemy.ClientDied += OnEnemyDied;
        }

        private void UnsubscribeDeath()
        {
            NetworkEnemy.ClientDied -= OnEnemyDied;
            SetDeathModal(false);
            // The flow screen outlives this HUD, so a cover left mid-restart must be lifted here.
            if (ProjectEXO.Networking.Flow.GameFlowController.Instance != null) ProjectEXO.Networking.Flow.GameFlowController.Instance.SetRestartCover(0f);
        }

        private void BuildDeathScreens()
        {
            DeathView = new DeathScreenView(transform, ReferenceResolution, DeathData, UiCommon, TitleFont, TextFont, OnDeathAction);
        }

        // 14-1: 미니보스 1·2·최종보스 모두. 보스 체력바가 붙은 적만 보스로 본다 (연계 표식과 같은 기준).
        private void OnEnemyDied(NetworkEnemy Enemy, bool bFinisher)
        {
            if (Enemy == null || !Enemy.TryGetComponent(out BossHealthBarSource _)) return;
            bDefeatPending = true;
        }

        private void OnDeathAction()
        {
            if (ShownScreen == EDeathScreen.Death)
            {
                bSpectateRequested = true;
                return;
            }

            // 13-7: 첫 입력만 보낸다. 취소는 없다.
            if (ShownScreen == EDeathScreen.Wipe && !bReadySent && Local != null)
            {
                bReadySent = true;
                Local.RequestWipeReady();
            }
        }

        private void HideDeathScreens()
        {
            ShownScreen = EDeathScreen.None;
            OverlayAlpha = 0f;
            bDefeatPending = false;
            DefeatStartedAt = float.NegativeInfinity;
            SetDeathModal(false);
            if (Local != null) Local.RestoreCameraToSelf();
            DeathView.Hide();
        }

        private void TickDeathScreens(bool bCinematic)
        {
            DeathScreenData D = DeathData;
            float Delta = Mathf.Min(Time.unscaledDeltaTime, Time.maximumDeltaTime);
            PartyRespawnManager Party = PartyRespawnManager.Instance;
            bool bLocalDead = Local != null && Local.bIsDead;
            if (!bLocalDead)
            {
                bSpectateRequested = false;
                bReadySent = false;
            }

            float Fall = Party != null ? Party.Config.FallSeconds : 0f;
            EDeathScreen Screen = PartyDeathRules.ResolveScreen(bLocalDead, bLocalDead ? Now - Local.LocalDownTime : 0f, Fall,
                Party != null && Party.bWipeDeclared, Party != null && Party.bWipeShown, bSpectateRequested);
            if (bCinematic) Screen = EDeathScreen.None;

            if (Screen != ShownScreen)
            {
                if (Screen == EDeathScreen.Death) DeathView.SetKillerName(Local.ResolveKillerName(D.UnknownKillerName));
                ShownScreen = Screen;
                ScreenShownAt = Now;
            }

            if (Local != null)
            {
                if (Screen == EDeathScreen.Spectate) { if (!Local.bSpectating) Local.SpectateCamera(Partner); }
                else if (Local.bSpectating) Local.RestoreCameraToSelf();
            }

            bool bButtonScreen = Screen == EDeathScreen.Death || Screen == EDeathScreen.Wipe;
            SetDeathModal(bButtonScreen);

            bool bDark = bButtonScreen || Screen == EDeathScreen.WipePending;
            OverlayAlpha = ScreenFade.Toward(OverlayAlpha, bDark ? 1f : 0f, Delta, D.OverlayFadeSeconds);

            if (bDefeatPending && !CinematicScreen.bActive)
            {
                bDefeatPending = false;
                DefeatStartedAt = Now;
            }

            bool bRestarting = Party != null && Party.bRestarting;
            float LoadingSeconds = bRestarting ? (Party != null ? Party.Config.RestartFadeSeconds : 0f) : D.LoadingRevealSeconds;
            LoadingAlpha = ScreenFade.Toward(LoadingAlpha, bRestarting ? 1f : 0f, Delta, LoadingSeconds);
            // The start-flow loading screen (UI 명세서 7장) covers the restart when the game came through the main menu.
            bool bFlowCover = ProjectEXO.Networking.Flow.GameFlowController.Instance != null
                && ProjectEXO.Networking.Flow.GameFlowController.Instance.SetRestartCover(LoadingAlpha);

            byte Mask = Party != null ? Party.WipeReadyMask.Value : (byte)0;
            bool bReviver = !bLocalDead && Partner != null && Partner.bIsDead;
            byte RevivePercent = bCinematic ? (byte)0 : (bLocalDead ? Local.RevivePercent.Value : (bReviver ? Partner.RevivePercent.Value : (byte)0));
            FDeathScreenFrame Frame = new FDeathScreenFrame
            {
                Screen = Screen,
                OverlayAlpha = OverlayAlpha,
                bButtonVisible = bButtonScreen && Now - ScreenShownAt >= D.ButtonDelaySeconds,
                bMineReady = bReadySent || (Local != null && PartyDeathRules.IsReady(Mask, Local.Slot)),
                bPartnerReady = Partner != null && PartyDeathRules.IsReady(Mask, Partner.Slot),
                DefeatAlpha = ScreenFade.Alpha(Now - DefeatStartedAt, D.DefeatSeconds, D.DefeatFadeSeconds),
                LoadingAlpha = bFlowCover ? 0f : LoadingAlpha,
                RevivePercent = RevivePercent,
                bReviver = bReviver,
            };
            DeathView.Apply(in Frame);
        }

        // 버튼을 누를 수 있게 커서를 푼다. 쓰러진 동안이라 조작 차단은 이미 걸려 있다.
        private void SetDeathModal(bool bOpen)
        {
            if (bDeathModal == bOpen) return;
            bDeathModal = bOpen;
            LocalUiFocus.SetDeathScreenOpen(bOpen);
        }

        // 12-5 관전: HUD 게이지는 동료 HP·기력을 보여 준다.
        private NetworkPlayer GaugeOwner => ShownScreen == EDeathScreen.Spectate && Partner != null ? Partner : Local;
    }
}
