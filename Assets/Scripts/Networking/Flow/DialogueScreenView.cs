using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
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
        private readonly InputAction AdvanceAction;
        private readonly InputAction SkipAction;
        private FDialogueLine[] Lines = System.Array.Empty<FDialogueLine>();
        private FDialogueCursor Cursor;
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
            }

            AdvanceAction = CreateAction("IntroDialogueAdvance", Data.AdvanceBindings);
            SkipAction = CreateAction("IntroDialogueSkip", Data.SkipBindings);
            Root.SetActive(false);
        }

        public bool bIsFinished => Cursor.bFinished;
        public float FinishedAt { get; private set; } = -1f;

        public void Show(IntroDialogueData Dialogue, float Now)
        {
            Lines = Dialogue != null && Dialogue.Lines != null ? Dialogue.Lines : System.Array.Empty<FDialogueLine>();
            Cursor = IntroFlowRules.StartDialogue(Lines.Length);
            FinishedAt = Cursor.bFinished ? Now : -1f;
            ShownAt = Now;
            bVisible = true;
            bWaiting = false;
            Root.SetActive(true);
            Group.alpha = Data.FadeInSeconds > 0f ? 0f : 1f;
            SkipHint.SetActive(true);
            Divider.SetActive(true);
            ApplyLine();
            AdvanceAction.Enable();
            SkipAction.Enable();
        }

        public void ShowWaiting()
        {
            bWaiting = true;
            SkipHint.SetActive(false);
            if (Speaker != null) Speaker.text = string.Empty;
            Divider.SetActive(false);
            if (Line != null) Line.text = Data.WaitingText;
            AdvanceAction.Disable();
            SkipAction.Disable();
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

        // One result per frame; skip wins over advance when both arrive together.
        public EDialogueInputResult ReadInput(float Now, int Frame)
        {
            if (!bVisible || bWaiting || Cursor.bFinished) return EDialogueInputResult.Ignored;
            EDialogueInputResult Result = EDialogueInputResult.Ignored;
            if (SkipAction.WasPressedThisFrame()) Result = IntroFlowRules.Skip(ref Cursor, Frame);
            else if (AdvanceAction.WasPressedThisFrame()) Result = IntroFlowRules.Advance(ref Cursor, Frame);

            if (Result == EDialogueInputResult.NextLine) ApplyLine();
            else if (Result == EDialogueInputResult.Finished) FinishedAt = Now;
            return Result;
        }

        public void Tick(float Now)
        {
            if (!bVisible || Group.alpha >= 1f) return;
            Group.alpha = Data.FadeInSeconds > 0f ? Mathf.Clamp01((Now - ShownAt) / Data.FadeInSeconds) : 1f;
        }

        private void ApplyLine()
        {
            bool bHasLine = Cursor.Index >= 0 && Cursor.Index < Lines.Length;
            if (Speaker != null) Speaker.text = bHasLine ? Lines[Cursor.Index].Speaker : string.Empty;
            if (Line != null) Line.text = bHasLine ? Lines[Cursor.Index].Text : string.Empty;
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
