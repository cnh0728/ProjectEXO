using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    public enum EDialogueKey : byte
    {
        None,
        Advance,
        Skip,
    }

    // UI 명세서 5장 다이얼로그 (DEC-166). 게임 장면 위 아래쪽 그라데이션에 발화자·대사·스킵 안내.
    public sealed class DialogueScreenView
    {
        private readonly IntroUiData Data;
        private readonly GameObject Root;
        private readonly CanvasGroup Group;
        private readonly TextMeshProUGUI Speaker;
        private readonly TextMeshProUGUI Line;
        private readonly GameObject Divider;
        private readonly GameObject SkipHint;
        private readonly GameObject SkipWaitingHint;
        private readonly InputAction AdvanceAction;
        private readonly InputAction SkipAction;
        private float ShownAt;
        private bool bVisible;
        private bool bWaiting;

        public DialogueScreenView(Transform Parent, IntroUiData InData, UiCommonData Common, TMP_FontAsset Font)
        {
            Data = InData;
            RectTransform RootRect = HudWidgets.CreateStretchRect(Parent, "IntroDialogue");
            Root = RootRect.gameObject;
            Canvas Own = Root.AddComponent<Canvas>();
            Own.overrideSorting = true;
            Own.sortingOrder = Data.SortingOrder;
            Root.AddComponent<GraphicRaycaster>();
            Group = Root.AddComponent<CanvasGroup>();

            // Clicks anywhere advance the line, so nothing underneath may take them.
            Image Blocker = HudWidgets.AddImage(HudWidgets.CreateStretchRect(RootRect, "Blocker"), Color.clear);
            Blocker.raycastTarget = true;

            Image Back = HudWidgets.AddImage(TitleScreenView.PlaceTopLeft(HudWidgets.CreateStretchRect(RootRect, "Background"), Data.BackgroundRect), Data.BackgroundColor);
            Back.sprite = Data.BackgroundSprite;

            Speaker = AddText(RootRect, "Speaker", Data.SpeakerRect, Data.SpeakerFontSize, Data.SpeakerColor, Font);
            RectTransform DividerRect = TitleScreenView.PlaceTopLeft(HudWidgets.CreateStretchRect(RootRect, "Divider"), Data.DividerRect);
            Image DividerImage = HudWidgets.AddImage(DividerRect, Data.DividerColor);
            DividerImage.sprite = Data.DividerSprite;
            Divider = DividerRect.gameObject;
            Line = AddText(RootRect, "Line", Data.TextRect, Data.TextFontSize, Data.TextColor, Font);
            if (Line != null)
            {
                Line.textWrappingMode = TextWrappingModes.Normal;
                Line.alignment = TextAlignmentOptions.Top;
            }

            RectTransform HintBox = TitleScreenView.PlaceTopLeft(HudWidgets.CreateStretchRect(RootRect, "SkipHintBox"), Data.SkipHintRect);
            SkipHint = HintBox.gameObject;
            if (Common != null)
            {
                UiWidgets.CreateKeyHint(HintBox, "SkipHint", Data.SkipKey, Data.SkipText, new Vector2(0f, 0.5f), Vector2.zero, false, Common, Font);
                RectTransform WaitBox = TitleScreenView.PlaceTopLeft(HudWidgets.CreateStretchRect(RootRect, "SkipWaitingHintBox"), Data.SkipHintRect);
                UiWidgets.CreateKeyHint(WaitBox, "SkipWaitingHint", Data.SkipKey, Data.SkipWaitingText, new Vector2(1f, 0.5f), Vector2.zero, true, Common, Font);
                SkipWaitingHint = WaitBox.gameObject;
                SkipWaitingHint.SetActive(false);
            }

            AdvanceAction = CreateAction("IntroDialogueAdvance", Data.AdvanceBindings);
            SkipAction = CreateAction("IntroDialogueSkip", Data.SkipBindings);
            Root.SetActive(false);
        }

        // The intro drives which line is shown (인트로 기획안 8장: both screens show the same line), so the view only draws and reports keys.
        public void Begin()
        {
            bVisible = true;
            bWaiting = false;
            Root.SetActive(false);
            SetSkipWaiting(false);
            AdvanceAction.Enable();
            SkipAction.Enable();
        }

        public void SetLine(in FDialogueLine Value, float Now)
        {
            if (!Root.activeSelf || bWaiting)
            {
                ShownAt = Now;
                Group.alpha = Data.FadeInSeconds > 0f ? 0f : 1f;
            }

            bWaiting = false;
            Root.SetActive(true);
            Divider.SetActive(true);
            if (Speaker != null) Speaker.text = Value.Speaker;
            if (Line != null) Line.text = Value.Text;
        }

        public void HideBox()
        {
            Root.SetActive(false);
        }

        public void SetSkipWaiting(bool bWaitingForPartner)
        {
            SkipHint.SetActive(!bWaitingForPartner);
            if (SkipWaitingHint != null) SkipWaitingHint.SetActive(bWaitingForPartner);
        }

        public void ShowWaiting()
        {
            bWaiting = true;
            Root.SetActive(true);
            Group.alpha = 1f;
            SkipHint.SetActive(false);
            if (SkipWaitingHint != null) SkipWaitingHint.SetActive(false);
            if (Speaker != null) Speaker.text = string.Empty;
            Divider.SetActive(false);
            if (Line != null) Line.text = Data.WaitingText;
        }

        public void Hide()
        {
            bVisible = false;
            Root.SetActive(false);
            AdvanceAction.Disable();
            SkipAction.Disable();
        }

        public void Dispose()
        {
            AdvanceAction.Dispose();
            SkipAction.Dispose();
        }

        // Skip wins over advance when both arrive together. Skip works on cuts without a line too (the box is hidden then).
        public EDialogueKey ReadInput()
        {
            if (!bVisible || bWaiting) return EDialogueKey.None;
            if (SkipAction.WasPressedThisFrame()) return EDialogueKey.Skip;
            if (Root.activeSelf && AdvanceAction.WasPressedThisFrame()) return EDialogueKey.Advance;
            return EDialogueKey.None;
        }

        public void Tick(float Now)
        {
            if (!bVisible || Group.alpha >= 1f) return;
            Group.alpha = Data.FadeInSeconds > 0f ? Mathf.Clamp01((Now - ShownAt) / Data.FadeInSeconds) : 1f;
        }

        private static TextMeshProUGUI AddText(RectTransform Parent, string Name, Rect Spec, float Size, Color Color, TMP_FontAsset Font)
        {
            RectTransform Rect = TitleScreenView.PlaceTopLeft(HudWidgets.CreateStretchRect(Parent, Name), Spec);
            TextMeshProUGUI Text = HudWidgets.AddText(Rect, Size, Color, TextAlignmentOptions.Center, 0f);
            if (Text != null && Font != null) Text.font = Font;
            return Text;
        }

        private static InputAction CreateAction(string Name, string[] Bindings)
        {
            InputAction Action = new InputAction(Name, InputActionType.Button);
            if (Bindings != null)
            {
                foreach (string Binding in Bindings) Action.AddBinding(Binding);
            }

            return Action;
        }
    }
}
