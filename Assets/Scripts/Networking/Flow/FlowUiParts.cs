using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    internal static class FlowUiParts
    {
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        public static RectTransform Rect(Transform Parent, string Name, Vector2 Size, Vector2 Position)
        {
            return HudWidgets.CreateRect(Parent, Name, Center, Center, Center, Position, Size);
        }

        // Children taken out of a layout group keep its top-left anchors, so they must be re-anchored before positioning.
        public static void PlaceCentered(RectTransform Target, Vector2 Size, Vector2 Position)
        {
            Target.anchorMin = Center;
            Target.anchorMax = Center;
            Target.pivot = Center;
            Target.sizeDelta = Size;
            Target.anchoredPosition = Position;
        }

        public static void Layout(Component Target, float Width, float Height)
        {
            if (!Target.TryGetComponent(out LayoutElement Element)) Element = Target.gameObject.AddComponent<LayoutElement>();
            Element.preferredWidth = Width;
            Element.preferredHeight = Height;
            // The layout group clamps to the column width unless the minimum asks for more.
            Element.minWidth = Width;
        }

        public static void PrepareColumn(Transform Column, float Width)
        {
            RectTransform ColumnRect = (RectTransform)Column;
            ColumnRect.sizeDelta = new Vector2(Width, ColumnRect.sizeDelta.y);
            if (!Column.TryGetComponent(out VerticalLayoutGroup Group)) return;
            // Buttons keep the Button01 width, so children are no longer stretched to the column.
            Group.childForceExpandWidth = false;
            Group.childAlignment = TextAnchor.UpperCenter;
            foreach (Transform Child in Column)
            {
                if (!Child.TryGetComponent(out LayoutElement Element)) Element = Child.gameObject.AddComponent<LayoutElement>();
                if (Element.preferredWidth <= 0f) Element.preferredWidth = Width;
            }
        }

        public static TMP_Text Text(Transform Parent, string Name, string Content, float Size, Color Color, TMP_FontAsset Font, Vector2 Box, Vector2 Position)
        {
            RectTransform TextRect = Rect(Parent, Name, Box, Position);
            TMP_Text Result = HudWidgets.AddText(TextRect, Size, Color, TextAlignmentOptions.Center, 0f);
            if (Result == null) return null;
            Result.text = Content;
            if (Font != null) Result.font = Font;
            return Result;
        }

        public static TMP_Text ColumnText(Transform Column, string Name, string Content, float Size, Color Color, TMP_FontAsset Font)
        {
            float Width = ((RectTransform)Column).sizeDelta.x;
            TMP_Text Result = Text(Column, Name, Content, Size, Color, Font, new Vector2(Width, Size * 1.4f), Vector2.zero);
            Layout(Result != null ? (Component)Result : Column.Find(Name), Width, Size * 1.4f);
            return Result;
        }

        public static void StyleText(TMP_Text Target, string Content, float Size, Color Color, TMP_FontAsset Font)
        {
            if (Target == null) return;
            if (Content != null) Target.text = Content;
            Target.fontSize = Size;
            Target.color = Color;
            if (Font != null) Target.font = Font;
            if (Target.TryGetComponent(out LayoutElement Element)) Element.preferredHeight = Mathf.Max(Element.preferredHeight, Size * 1.4f);
        }

        public static RectTransform Ornament(Transform Column, LobbyUiData Data)
        {
            float Height = Mathf.Max(Data.OrnamentSize.y, Data.AccentSize * 1.5f);
            RectTransform Root = Rect(Column, "Ornament", new Vector2(Data.OrnamentSize.x, Height), Vector2.zero);
            Layout(Root, Data.OrnamentSize.x, Height);
            HudWidgets.AddImage(Rect(Root, "Line", Data.OrnamentSize, Vector2.zero), Data.OrnamentColor).sprite = Data.OrnamentLine;
            RectTransform Mark = Rect(Root, "Accent", Vector2.one * Data.AccentSize, Vector2.zero);
            Mark.localRotation = Quaternion.Euler(0f, 0f, 45f);
            HudWidgets.AddImage(Mark, Data.AccentColor);
            return Root;
        }

        public static void BrushButton(Button Target, UiCommonData Common, TMP_FontAsset Font, string Label)
        {
            if (Target == null) return;
            UiWidgets.StyleButton01(Target, Common, Font);
            ((RectTransform)Target.transform).sizeDelta = Common.ButtonSize;
            if (Target.TryGetComponent(out LayoutElement Element))
            {
                Element.preferredWidth = Common.ButtonSize.x;
                Element.preferredHeight = Common.ButtonSize.y;
            }

            SetLabel(Target, Label);
        }

        // A plain text link: the button graphic stays for clicks but is invisible, and the tint moves to the label.
        public static void TextButton(Button Target, TMP_FontAsset Font, string Label, float Size, Color Normal, Color Hover, Color Disabled)
        {
            if (Target == null) return;
            TMP_Text Text = Target.GetComponentInChildren<TMP_Text>(true);
            if (Target.targetGraphic is Image Back)
            {
                Back.sprite = null;
                Back.color = Color.clear;
            }

            if (Text != null)
            {
                Text.fontSize = Size;
                Text.color = Color.white;
                if (Font != null) Text.font = Font;
                Target.targetGraphic = Text;
            }

            ColorBlock Colors = Target.colors;
            Colors.normalColor = Normal;
            Colors.highlightedColor = Hover;
            Colors.selectedColor = Normal;
            Colors.pressedColor = Hover;
            Colors.disabledColor = Disabled;
            Colors.colorMultiplier = 1f;
            Target.colors = Colors;
            Target.transition = Selectable.Transition.ColorTint;
            SetLabel(Target, Label);
            if (Text == null || !Target.TryGetComponent(out LayoutElement Element)) return;
            // Only the words should take clicks, not the whole column row.
            float Width = Text.GetPreferredValues(Text.text).x + Size;
            Element.preferredWidth = Width;
            Element.minWidth = Width;
            Element.preferredHeight = Size * 1.8f;
        }

        public static void UnderlineInput(TMP_InputField Field, LobbyUiData Data, TMP_FontAsset Font, string Placeholder, float Width)
        {
            if (Field == null) return;
            // Kept transparent rather than removed so the whole field still takes clicks.
            if (Field.TryGetComponent(out Image Back))
            {
                Back.sprite = null;
                Back.color = Color.clear;
            }

            RectTransform Line = HudWidgets.CreateRect(Field.transform, "Underline", Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, Data.InputLineThickness));
            HudWidgets.AddImage(Line, Data.InputLineColor).sprite = Data.OrnamentLine;

            Field.pointSize = Data.InputFontSize;
            Field.customCaretColor = true;
            Field.caretColor = Data.InputTextColor;
            if (Field.textComponent != null)
            {
                Field.textComponent.color = Data.InputTextColor;
                Field.textComponent.alignment = TextAlignmentOptions.Center;
                if (Font != null) Field.textComponent.font = Font;
            }

            if (Field.placeholder is TMP_Text Hint)
            {
                Hint.text = Placeholder;
                Hint.fontStyle = FontStyles.Normal;
                Hint.fontSize = Data.PlaceholderFontSize;
                Hint.color = Data.InputPlaceholderColor;
                Hint.alignment = TextAlignmentOptions.Center;
                if (Font != null) Hint.font = Font;
            }

            float Height = Data.InputFontSize * 1.8f;
            ((RectTransform)Field.transform).sizeDelta = new Vector2(Width, Height);
            if (Field.TryGetComponent(out LayoutElement Element))
            {
                Element.preferredWidth = Width;
                Element.minWidth = Width;
                Element.preferredHeight = Height;
            }
        }

        private static void SetLabel(Button Target, string Label)
        {
            if (Label == null) return;
            TMP_Text Text = Target.GetComponentInChildren<TMP_Text>(true);
            if (Text != null) Text.text = Label;
        }
    }
}
