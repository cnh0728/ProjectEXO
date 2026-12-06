using ProjectEXO.Gameplay;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    // TUT06 (기획 9장): the boss rules modal at the first G02 pass and the first co-op mark line during the boss fight. Local only, once per session.
    public sealed partial class TutorialQuestHud
    {
        private Canvas ModalCanvas;
        private InputAction ModalConfirmAction;
        private bool bModalPending;
        private bool bModalDone;
        private bool bCoopHintDone;
        private float CoopHintUntil = -1f;

        private void InitModal()
        {
            ModalConfirmAction = new InputAction("TutorialModalConfirm", InputActionType.Button);
            foreach (string Binding in Data.ModalConfirmBindings) ModalConfirmAction.AddBinding(Binding);
            BuildModal();
            ModalCanvas.enabled = false;
        }

        // A continued run (checkpoint past the start) skips the boss guides as it skips the rest of the tutorial.
        private void SkipBossGuides()
        {
            bModalDone = true;
            bCoopHintDone = true;
        }

        private void TickBossModal(int Slot, Vector3 Position)
        {
            if (bModalDone) return;
            if (!bModalPending && InArea(Data.CancelArea, Slot, Position)) bModalPending = true;

            // Spectating has no death-screen flag, so the local down state is checked directly.
            bool bLocalDown = BoundPlayer != null && BoundPlayer.bIsDead;
            if (!LocalUiFocus.bModalOpen)
            {
                // Waits for the inventory or menu to close and for any cutscene to end.
                if (!bModalPending || bLocalDown || LocalUiFocus.bAnyPanelOpen || GameplayInputLock.bLocked) return;
                LocalUiFocus.SetModalOpen(true);
                ModalConfirmAction.Enable();
            }

            // Hidden, not closed, while down so the guide comes back after the restart.
            ModalCanvas.enabled = !GameplayInputLock.bLocked && !bLocalDown;
            if (ModalCanvas.enabled && ModalConfirmAction.WasPressedThisFrame()) CloseModal();
        }

        private void CloseModal()
        {
            if (!LocalUiFocus.bModalOpen) return;
            bModalDone = true;
            ModalCanvas.enabled = false;
            ModalConfirmAction.Disable();
            LocalUiFocus.SetModalOpen(false);
        }

        // Session end or teardown while the modal is up: release the shared panel state so the cursor and input come back.
        private void ReleaseModal()
        {
            if (ModalCanvas == null || !LocalUiFocus.bModalOpen) return;
            ModalCanvas.enabled = false;
            ModalConfirmAction.Disable();
            LocalUiFocus.SetModalOpen(false);
        }

        private void TickCoopHint(float Now)
        {
            if (CoopHintUntil >= 0f && Now >= CoopHintUntil)
            {
                CoopHintUntil = -1f;
                Panel.Hide();
            }

            if (bCoopHintDone) return;
            NetworkEnemy Boss = FindMarkedBoss();
            if (Boss == null) return;

            bCoopHintDone = true;
            bool bMine = Boss.MarkOwner.Value == (long)NetworkManager.Singleton.LocalClientId;
            FinishUntil = -1f;
            Panel.Show(Data.CoopHintTitle, null, 0, 0, null, bMine ? Data.CoopHintMakerText : Data.CoopHintPartnerText);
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

        private void BuildModal()
        {
            ModalCanvas = HudWidgets.CreateOverlayCanvas(transform, "TutorialModalCanvas", new Vector2(1920f, 1080f), Data.ModalSortingOrder);
            ModalCanvas.gameObject.AddComponent<GraphicRaycaster>();
            RectTransform CanvasRect = (RectTransform)ModalCanvas.transform;
            HudWidgets.AddImage(HudWidgets.CreateStretchRect(CanvasRect, "Dim"), Data.ModalDimColor).raycastTarget = true;

            Vector2 Center = new Vector2(0.5f, 0.5f);
            RectTransform Window = HudWidgets.CreateRect(CanvasRect, "Window", Center, Center, Center, Vector2.zero, Vector2.zero);
            HudWidgets.AddImage(Window, Data.ModalColor).raycastTarget = true;

            float Inner = Data.ModalWidth - Data.ModalPadding.x * 2f;
            float Y = Data.ModalPadding.y;
            float TitleHeight = Data.ModalTitleFontSize * 1.4f;
            TextMeshProUGUI Title = AddModalText(Window, "Title", Data.ModalTitleFontSize, Data.ModalTitleColor, TextAlignmentOptions.Center, Y, Inner, TitleHeight);
            Title.text = Data.ModalTitle;
            Title.fontStyle = FontStyles.Bold;
            Y += TitleHeight + Data.ModalGap;

            if (Data.ModalImage != null)
            {
                RectTransform Picture = HudWidgets.CreateRect(Window, "Picture", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -Y), Data.ModalImageSize);
                Image PictureImage = HudWidgets.AddImage(Picture, Color.white);
                PictureImage.sprite = Data.ModalImage;
                PictureImage.preserveAspect = true;
                Y += Data.ModalImageSize.y + Data.ModalGap;
            }

            TextMeshProUGUI Body = AddModalText(Window, "Body", Data.ModalBodyFontSize, Data.ModalBodyColor, TextAlignmentOptions.TopLeft, Y, Inner, 0f);
            Body.textWrappingMode = TextWrappingModes.Normal;
            Body.lineSpacing = Data.ModalBodyLineSpacing;
            Body.text = Data.ModalBody;
            float BodyHeight = Body.GetPreferredValues(Body.text, Inner, 0f).y;
            Body.rectTransform.sizeDelta = new Vector2(Inner, BodyHeight);
            Y += BodyHeight + Data.ModalGap;

            RectTransform ButtonRect = HudWidgets.CreateRect(Window, "Confirm", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -Y), Data.ModalButtonSize);
            Image ButtonBack = HudWidgets.AddImage(ButtonRect, Color.white);
            ButtonBack.raycastTarget = true;
            Button Confirm = ButtonRect.gameObject.AddComponent<Button>();
            Confirm.targetGraphic = ButtonBack;
            ColorBlock Colors = Confirm.colors;
            Colors.normalColor = Data.ModalButtonColor;
            Colors.highlightedColor = Data.ModalButtonHoverColor;
            Colors.pressedColor = Data.ModalButtonHoverColor;
            Colors.selectedColor = Data.ModalButtonColor;
            Colors.colorMultiplier = 1f;
            Confirm.colors = Colors;
            Confirm.onClick.AddListener(CloseModal);
            TextMeshProUGUI Label = HudWidgets.CreateLabel(ButtonRect, "Label", Data.ModalButtonFontSize, Data.ModalButtonTextColor, TextAlignmentOptions.Center, 0f);
            if (BodyFont != null) Label.font = BodyFont;
            Label.text = Data.ModalConfirmLabel;
            Y += Data.ModalButtonSize.y + Data.ModalPadding.y;

            Window.sizeDelta = new Vector2(Data.ModalWidth, Y);
        }

        private TextMeshProUGUI AddModalText(RectTransform Window, string Name, float Size, Color Color, TextAlignmentOptions Alignment, float Top, float Width, float Height)
        {
            Vector2 TopCenter = new Vector2(0.5f, 1f);
            RectTransform Rect = HudWidgets.CreateRect(Window, Name, TopCenter, TopCenter, TopCenter, new Vector2(0f, -Top), new Vector2(Width, Height));
            TextMeshProUGUI Result = HudWidgets.AddText(Rect, Size, Color, Alignment, 0f);
            if (BodyFont != null) Result.font = BodyFont;
            return Result;
        }
    }
}
