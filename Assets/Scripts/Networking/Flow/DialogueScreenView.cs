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
        private static readonly Vector2 SpecSize = new Vector2(1920f, 1080f);

        private readonly IntroUiData Data;
        private readonly GameObject Root;
        private readonly CanvasGroup Group;
        private readonly TextMeshProUGUI Speaker;
        private readonly TextMeshProUGUI Line;
        private readonly GameObject Background;
        private readonly Image BackgroundImage;
        private readonly GameObject Divider;
        private readonly SkipHintWidget SkipHint;
        private readonly InputAction AdvanceAction;
        private readonly InputAction SkipAction;
        private float ShownAt;
        private float FadeOutAt = -1f;
        private float FadeOutSeconds;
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

            Image Back = HudWidgets.AddImage(PlaceFromBottom(HudWidgets.CreateStretchRect(RootRect, "Background"), Data.BackgroundRect), Data.BackgroundColor);
            Back.sprite = Data.BackgroundSprite;
            Back.rectTransform.anchorMax = new Vector2(1f, 0f);
            Back.rectTransform.sizeDelta = new Vector2(Data.BackgroundRect.width - SpecSize.x, Data.BackgroundRect.height);
            BackgroundImage = Back;
            Background = Back.gameObject;

            Speaker = AddText(RootRect, "Speaker", Data.SpeakerRect, Data.SpeakerFontSize, Data.SpeakerColor, Font);
            RectTransform DividerRect = PlaceFromBottom(HudWidgets.CreateStretchRect(RootRect, "Divider"), Data.DividerRect);
            Image DividerImage = HudWidgets.AddImage(DividerRect, Data.DividerColor);
            DividerImage.sprite = Data.DividerSprite;
            Divider = DividerRect.gameObject;
            Line = AddText(RootRect, "Line", Data.TextRect, Data.TextFontSize, Data.TextColor, Font);
            if (Line != null) Line.textWrappingMode = TextWrappingModes.Normal;

            SkipHint = new SkipHintWidget(RootRect, Data, Common, Font);

            AdvanceAction = CreateAction("IntroDialogueAdvance", Data.AdvanceBindings);
            SkipAction = CreateAction("IntroDialogueSkip", Data.SkipBindings);
            Root.SetActive(false);
        }

        // The intro drives which line is shown (인트로 기획안 8장: both screens show the same line), so the view only draws and reports keys.
        public void Begin()
        {
            bVisible = true;
            bWaiting = false;
            FadeOutAt = -1f;
            OverrideBackground(Data.BackgroundSprite, Data.BackgroundColor);
            Root.SetActive(false);
            SetSkipWaiting(false);
            AdvanceAction.Enable();
            SkipAction.Enable();
        }

        // 밝은 그림 위에서는 기본 그라데이션이 옅어 글자가 묻힌다. 다음 Begin이 기본으로 되돌린다
        public void OverrideBackground(Sprite Shade, Color Tint)
        {
            BackgroundImage.sprite = Shade;
            BackgroundImage.color = Tint;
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
            Background.SetActive(true);
            // 나레이션은 발화자가 없어 이름 칸을 숨긴다 (엔딩 기획안 7-3)
            Divider.SetActive(!string.IsNullOrEmpty(Value.Speaker));
            if (Speaker != null) Speaker.text = Value.Speaker;
            if (Line != null) Line.text = Value.Text;
        }

        // 대사 없는 장면에서 스킵 안내만 남긴다 (인트로 장면 E).
        public void ShowSkipHintOnly()
        {
            Root.SetActive(true);
            Group.alpha = 1f;
            Background.SetActive(false);
            Divider.SetActive(false);
            if (Speaker != null) Speaker.text = string.Empty;
            if (Line != null) Line.text = string.Empty;
        }

        public void HideBox()
        {
            Root.SetActive(false);
        }

        public void FadeOutBox(float Seconds, float Now)
        {
            FadeOutAt = Now;
            FadeOutSeconds = Seconds;
        }

        public void SetSkipWaiting(bool bWaitingForPartner)
        {
            SkipHint.Show(bWaitingForPartner);
        }

        public void ShowWaiting()
        {
            bWaiting = true;
            Root.SetActive(true);
            Group.alpha = 1f;
            SkipHint.Hide();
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
            if (!bVisible) return;
            if (FadeOutAt >= 0f)
            {
                Group.alpha = FadeOutSeconds > 0f ? 1f - Mathf.Clamp01((Now - FadeOutAt) / FadeOutSeconds) : 0f;
                return;
            }

            if (Group.alpha >= 1f) return;
            Group.alpha = Data.FadeInSeconds > 0f ? Mathf.Clamp01((Now - ShownAt) / Data.FadeInSeconds) : 1f;
        }

        // The spec is in 1920×1080 top-left coordinates; measuring the height from the bottom keeps the box on screen at other aspect ratios.
        private static RectTransform PlaceFromBottom(RectTransform Rect, Rect Spec)
        {
            Rect.anchorMin = Rect.anchorMax = Vector2.zero;
            Rect.pivot = new Vector2(0f, 1f);
            Rect.anchoredPosition = new Vector2(Spec.x, SpecSize.y - Spec.y);
            Rect.sizeDelta = Spec.size;
            return Rect;
        }

        private static TextMeshProUGUI AddText(RectTransform Parent, string Name, Rect Spec, float Size, Color Color, TMP_FontAsset Font)
        {
            RectTransform Rect = PlaceFromBottom(HudWidgets.CreateStretchRect(Parent, Name), Spec);
            TextMeshProUGUI Text = HudWidgets.AddText(Rect, Size, Color, TextAlignmentOptions.TopLeft, 0f);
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
