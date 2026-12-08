using ProjectEXO.Combat.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    // UI 명세서 3-4 공통 부품. Built in code like the rest of the HUD (DEC-021) so a scene button and a code button look the same.
    public static class UiWidgets
    {
        public static Button CreateButton01(Transform Parent, string Name, string Label, UiCommonData Data, TMP_FontAsset Font)
        {
            RectTransform Rect = HudWidgets.CreateRect(Parent, Name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Data.ButtonSize);
            Image Back = Rect.gameObject.AddComponent<Image>();
            Button Result = Rect.gameObject.AddComponent<Button>();
            Result.targetGraphic = Back;
            TextMeshProUGUI Text = HudWidgets.CreateLabel(Rect, "Label", Data.ButtonFontSize, Data.ButtonTextColor, TextAlignmentOptions.Center, 0f);
            if (Text != null) Text.text = Label;
            StyleButton01(Result, Data, Font);
            return Result;
        }

        // Restyles an existing button (scene buttons on the title screen) without touching its layout or listeners.
        public static void StyleButton01(Button Target, UiCommonData Data, TMP_FontAsset Font)
        {
            if (Target == null || Data == null) return;
            if (Target.targetGraphic is Image Back)
            {
                Back.sprite = Data.ButtonSprite;
                Back.type = Data.ButtonSprite != null && Data.ButtonSprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
                Back.color = Color.white;
                Back.raycastTarget = true;
            }

            ColorBlock Colors = Target.colors;
            Colors.normalColor = Data.ButtonNormalColor;
            Colors.highlightedColor = Data.ButtonHoverColor;
            Colors.selectedColor = Data.ButtonHoverColor;
            Colors.pressedColor = Data.ButtonPressedColor;
            Colors.disabledColor = Data.ButtonDisabledColor;
            Colors.colorMultiplier = 1f;
            Colors.fadeDuration = Data.ButtonFadeSeconds;
            Target.colors = Colors;
            Target.transition = Selectable.Transition.ColorTint;

            TMP_Text Text = Target.GetComponentInChildren<TMP_Text>(true);
            if (Text == null) return;
            if (Font != null) Text.font = Font;
            Text.fontSize = Data.ButtonFontSize;
            Text.color = Target.interactable ? Data.ButtonTextColor : Data.ButtonDisabledTextColor;
        }

        // The colour block only tints the brush, so the label colour follows here.
        public static void SetButtonInteractable(Button Target, bool bInteractable, UiCommonData Data)
        {
            if (Target == null) return;
            Target.interactable = bInteractable;
            TMP_Text Text = Target.GetComponentInChildren<TMP_Text>(true);
            if (Text != null && Data != null) Text.color = bInteractable ? Data.ButtonTextColor : Data.ButtonDisabledTextColor;
        }

        public static void SetButtonLabel(Button Target, string Label)
        {
            TMP_Text Text = Target != null ? Target.GetComponentInChildren<TMP_Text>(true) : null;
            if (Text != null) Text.text = Label;
        }

        // Key icon + label (e.g. "ESC 돌아가기"). Anchored at a screen corner; bRight mirrors it for right-side hints.
        public static RectTransform CreateKeyHint(Transform Parent, string Name, string Key, string Label, Vector2 Anchor, Vector2 Offset, bool bRight, UiCommonData Data, TMP_FontAsset Font)
        {
            float KeySize = Data.KeySize;
            float LabelWidth = KeySize * 3f;
            RectTransform Root = HudWidgets.CreateRect(Parent, Name, Anchor, Anchor, Anchor, Offset, new Vector2(KeySize + Data.HintGap + LabelWidth, KeySize));

            Vector2 Side = bRight ? new Vector2(1f, 0.5f) : new Vector2(0f, 0.5f);
            RectTransform KeyRect = HudWidgets.CreateRect(Root, "Key", Side, Side, Side, Vector2.zero, new Vector2(KeySize, KeySize));
            TextMeshProUGUI KeyText = AddKeyFace(KeyRect, Data.KeyFontSize, Data, null);

            float LabelX = (KeySize + Data.HintGap) * (bRight ? -1f : 1f);
            RectTransform LabelRect = HudWidgets.CreateRect(Root, "Label", Side, Side, Side, new Vector2(LabelX, 0f), new Vector2(LabelWidth, KeySize));
            TextMeshProUGUI LabelText = HudWidgets.AddText(LabelRect, Data.HintFontSize, Data.HintTextColor, bRight ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft, 0f);

            if (KeyText != null)
            {
                KeyText.text = Key;
                if (Font != null) KeyText.font = Font;
            }

            if (LabelText != null)
            {
                LabelText.text = Label;
                if (Font != null) LabelText.font = Font;
            }

            return Root;
        }

        // Key cap background + label on an existing rect, so every key box (ESC hint, tutorial) shares one look.
        public static TextMeshProUGUI AddKeyFace(RectTransform KeyRect, float FontSize, UiCommonData Data, TMP_FontAsset Font)
        {
            Image KeyImage = HudWidgets.AddImage(KeyRect, Data.KeyColor);
            KeyImage.sprite = Data.KeySprite;
            KeyImage.type = Data.KeySprite != null && Data.KeySprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            TextMeshProUGUI KeyText = HudWidgets.CreateLabel(KeyRect, "Text", FontSize, Data.KeyTextColor, TextAlignmentOptions.Center, 0f);
            if (KeyText != null && Font != null) KeyText.font = Font;
            return KeyText;
        }
    }
}
