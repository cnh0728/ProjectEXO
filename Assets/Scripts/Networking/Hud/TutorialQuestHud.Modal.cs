using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectEXO.Networking.Hud
{
    // Local only, once per session per boss (DEC-197).
    public sealed partial class TutorialQuestHud
    {
        private BossGuideWindow GuideWindow;
        private InputAction ModalConfirmAction;
        private InputAction ModalPreviousAction;
        private InputAction ModalNextAction;
        private bool[] bGuideDone;
        private int PendingGuide = -1;
        private int GuidePage;
        private bool bCoopHintDone;
        private float CoopHintUntil = -1f;

        private void InitModal()
        {
            ModalConfirmAction = CreateModalAction("BossGuideConfirm", Data.ModalConfirmBindings);
            ModalPreviousAction = CreateModalAction("BossGuidePrevious", Data.ModalPreviousBindings);
            ModalNextAction = CreateModalAction("BossGuideNext", Data.ModalNextBindings);
            bGuideDone = new bool[Data.BossGuides.Length];
            GuideWindow = new BossGuideWindow(transform, Data, TitleFont, BodyFont, () => TurnPage(-1), () => TurnPage(1), ConfirmPage);
        }

        private static InputAction CreateModalAction(string Name, string[] Bindings)
        {
            InputAction Result = new InputAction(Name, InputActionType.Button);
            foreach (string Binding in Bindings) Result.AddBinding(Binding);
            return Result;
        }

        // Boss guides stay on in a continued run: they depend on whether that boss is still alive, not on the checkpoint.
        private void SkipFirstTimeHints()
        {
            bCoopHintDone = true;
            bReviveHintDone = true;
        }

        private void TickBossModal(int Slot, Vector3 Position)
        {
            if (PendingGuide < 0) PendingGuide = FindGuideToShow(Slot, Position);
            if (PendingGuide < 0) return;

            // Spectating has no death-screen flag, so the local down state is checked directly.
            bool bLocalDown = BoundPlayer != null && BoundPlayer.bIsDead;
            if (!LocalUiFocus.bModalOpen)
            {
                // Waits for the inventory or menu to close and for any cutscene to end.
                if (bLocalDown || LocalUiFocus.bAnyPanelOpen || GameplayInputLock.bLocked) return;
                LocalUiFocus.SetModalOpen(true);
                SetModalActions(true);
                GuidePage = 0;
                GuideWindow.Show(Data.BossGuides[PendingGuide], GuidePage);
            }

            // Hidden, not closed, while down so the guide comes back after the restart.
            GuideWindow.bVisible = !GameplayInputLock.bLocked && !bLocalDown;
            if (!GuideWindow.bVisible) return;
            if (ModalConfirmAction.WasPressedThisFrame()) ConfirmPage();
            else if (ModalNextAction.WasPressedThisFrame()) TurnPage(1);
            else if (ModalPreviousAction.WasPressedThisFrame()) TurnPage(-1);
        }

        private int FindGuideToShow(int Slot, Vector3 Position)
        {
            for (int I = 0; I < bGuideDone.Length; I++)
            {
                if (!bGuideDone[I] && InArea(Data.BossGuides[I].Area, Slot, Position) && IsBossAlive(Data.BossGuides[I].Boss)) return I;
            }

            return -1;
        }

        private static bool IsBossAlive(EnemyCombatData Boss)
        {
            foreach (NetworkEnemy Enemy in NetworkEnemy.Registry)
            {
                if (Enemy != null && ReferenceEquals(Enemy.Config, Boss.Config)) return Enemy.State != EEnemyState.Dead;
            }

            return false;
        }

        private void TurnPage(int Direction)
        {
            if (PendingGuide < 0) return;
            int Target = Mathf.Clamp(GuidePage + Direction, 0, Data.BossGuides[PendingGuide].Pages.Length - 1);
            if (Target == GuidePage) return;
            GuidePage = Target;
            GuideWindow.Show(Data.BossGuides[PendingGuide], GuidePage);
        }

        private void ConfirmPage()
        {
            if (PendingGuide < 0) return;
            if (GuidePage < Data.BossGuides[PendingGuide].Pages.Length - 1)
            {
                TurnPage(1);
                return;
            }

            bGuideDone[PendingGuide] = true;
            PendingGuide = -1;
            ReleaseModal();
        }

        // Also runs on session end or teardown while the guide is up, so the cursor and input come back.
        private void ReleaseModal()
        {
            if (GuideWindow == null || !LocalUiFocus.bModalOpen) return;
            GuideWindow.bVisible = false;
            SetModalActions(false);
            LocalUiFocus.SetModalOpen(false);
        }

        private void SetModalActions(bool bEnabled)
        {
            if (bEnabled)
            {
                ModalConfirmAction.Enable();
                ModalPreviousAction.Enable();
                ModalNextAction.Enable();
                return;
            }

            ModalConfirmAction.Disable();
            ModalPreviousAction.Disable();
            ModalNextAction.Disable();
        }

        private void DisposeModal()
        {
            ModalConfirmAction?.Dispose();
            ModalPreviousAction?.Dispose();
            ModalNextAction?.Dispose();
        }

        private void TickCoopHint(float Now)
        {
            if (CoopHintUntil >= 0f && Now >= CoopHintUntil)
            {
                CoopHintUntil = -1f;
                Panel.Hide();
            }

            if (bCoopHintDone || ReviveHintUntil >= 0f) return;
            NetworkEnemy Boss = FindMarkedBoss();
            if (Boss == null) return;

            bCoopHintDone = true;
            bool bMine = Boss.MarkOwner.Value == (long)NetworkManager.Singleton.LocalClientId;
            FinishUntil = -1f;
            Panel.Show(Data.CoopHintTitle, null, 0, 0, null, bMine ? Data.CoopHintMakerText : Data.CoopHintPartnerText, null);
            CoopHintUntil = Now + Data.CoopHintSeconds;
            PlayClip(Data.AppearClip, Data.AppearVolume);
        }

        private static NetworkEnemy FindMarkedBoss()
        {
            foreach (NetworkEnemy Enemy in NetworkEnemy.Registry)
            {
                if (Enemy != null && Enemy.bHasMark && Enemy.TryGetComponent(out BossHealthBarSource _)) return Enemy;
            }

            return null;
        }
    }
}
