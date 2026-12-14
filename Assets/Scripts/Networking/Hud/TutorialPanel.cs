using System.Collections.Generic;
using ProjectEXO.Combat.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    internal sealed class TutorialPanel
    {
        private const float HeaderHeight = 24f;
        private const float RowGap = 12f;
        private const float KeyGap = 8f;
        private const float KeyPadding = 12f;
        private const float DotGap = 5f;
        private const float CheckHeight = 28f;
        private const float CheckIconSize = 20f;
        private const float HintHeight = 22f;

        private readonly TutorialQuestData Data;
        private readonly TMP_FontAsset Font;
        private readonly RectTransform Root;
        private readonly TextMeshProUGUI Title;
        private readonly TextMeshProUGUI Subtitle;
        private readonly RectTransform DotRow;
        private readonly TextMeshProUGUI Body;
        private readonly RectTransform CheckRow;
        private readonly TextMeshProUGUI CheckText;
        private readonly TextMeshProUGUI Hint;
        private readonly List<Image> Dots = new List<Image>();
        private readonly List<RectTransform> KeyBoxes = new List<RectTransform>();
        private readonly List<TextMeshProUGUI> KeyTexts = new List<TextMeshProUGUI>();

        private int KeyCount;

        public bool bVisible => Root.gameObject.activeSelf;

        public TutorialPanel(RectTransform Canvas, TutorialQuestData InData, TMP_FontAsset TitleFont, TMP_FontAsset InFont)
        {
            Data = InData;
            Font = InFont;
            Vector2 LeftMiddle = new Vector2(0f, 0.5f);
            Root = HudWidgets.CreateRect(Canvas, "TutorialPanel", LeftMiddle, LeftMiddle, LeftMiddle, new Vector2(Data.PanelLeft, 0f), new Vector2(Data.PanelWidth, 100f));
            AddBackground(Root, Data);

            Title = AddText(Root, "Title", TitleFont, Data.TitleFontSize, Data.TitleColor, false);
            Subtitle = AddText(Root, "Subtitle", TitleFont, Data.TitleFontSize, Data.PrimaryColor, false);
            DotRow = HudWidgets.CreateRect(Root, "Dots", Vector2.one, Vector2.one, Vector2.one, Vector2.zero, Vector2.zero);
            Body = AddText(Root, "Body", Font, Data.BodyFontSize, Data.BodyColor, Data.bBoldBody);
            Body.textWrappingMode = TextWrappingModes.Normal;

            CheckRow = HudWidgets.CreateTopLeftRect(Root, "Check", Vector2.zero, Vector2.zero);
            RectTransform Icon = HudWidgets.CreateRect(CheckRow, "Icon", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(CheckIconSize, CheckIconSize));
            Image IconImage = HudWidgets.AddImage(Icon, Data.CheckColor);
            IconImage.sprite = Data.CheckSprite;
            IconImage.preserveAspect = true;
            CheckText = AddText(CheckRow, "Text", Font, Data.BodyFontSize * 0.85f, Data.CheckColor, Data.bBoldBody);
            RectTransform CheckTextRect = CheckText.rectTransform;
            CheckTextRect.anchorMin = Vector2.zero;
            CheckTextRect.anchorMax = Vector2.one;
            CheckTextRect.offsetMin = new Vector2(CheckIconSize + 8f, 0f);
            CheckTextRect.offsetMax = Vector2.zero;

            Hint = AddText(Root, "Hint", Font, Data.BodyFontSize * 0.85f, Data.TitleColor, false);
            Hint.alignment = TextAlignmentOptions.MidlineRight;

            Hide();
        }

        internal static void AddBackground(RectTransform Parent, TutorialQuestData Data)
        {
            Image Back = HudWidgets.AddImage(HudWidgets.CreateStretchRect(Parent, "Background"), Data.PanelColor);
            Back.sprite = Data.PanelSprite;
            Back.type = Data.PanelSprite != null && Data.PanelSprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
        }

        private static TextMeshProUGUI AddText(RectTransform Parent, string Name, TMP_FontAsset TextFont, float Size, Color Color, bool bBold)
        {
            TextMeshProUGUI Result = HudWidgets.AddText(HudWidgets.CreateTopLeftRect(Parent, Name, Vector2.zero, Vector2.zero), Size, Color, TextAlignmentOptions.MidlineLeft, 0f);
            if (TextFont != null) Result.font = TextFont;
            if (bBold) Result.fontStyle = FontStyles.Bold;
            return Result;
        }

        public void Show(string InTitle, string InSubtitle, int DotCount, int Filled, string[] Keys, string InBody, string InHint)
        {
            Title.text = InTitle;
            Subtitle.text = InSubtitle ?? string.Empty;
            Subtitle.gameObject.SetActive(!string.IsNullOrEmpty(InSubtitle));
            SetDots(DotCount, Filled);
            SetKeys(Keys);
            Body.text = InBody;
            Hint.text = InHint ?? string.Empty;
            Hint.gameObject.SetActive(!string.IsNullOrEmpty(InHint));
            CheckRow.gameObject.SetActive(false);
            Root.gameObject.SetActive(true);
            Layout();
        }

        public void SetBody(string InBody)
        {
            if (Body.text == InBody) return;
            Body.text = InBody;
            Layout();
        }

        public void ShowCheck(string Text, int Filled)
        {
            SetDots(Dots.Count, Filled);
            CheckText.text = Text;
            CheckRow.gameObject.SetActive(true);
            Layout();
        }

        public void Hide() => Root.gameObject.SetActive(false);

        private void SetDots(int Count, int Filled)
        {
            while (Dots.Count < Count)
            {
                RectTransform Dot = HudWidgets.CreateRect(DotRow, "Dot", Vector2.one, Vector2.one, Vector2.one, Vector2.zero, new Vector2(Data.DotSize, Data.DotSize));
                Dots.Add(HudWidgets.AddImage(Dot, Color.white));
            }

            for (int I = 0; I < Dots.Count; I++)
            {
                bool bUsed = I < Count;
                Dots[I].gameObject.SetActive(bUsed);
                if (!bUsed) continue;
                Dots[I].sprite = I < Filled ? Data.DotFilled : Data.DotEmpty;
                Dots[I].rectTransform.anchoredPosition = new Vector2(-(Count - 1 - I) * (Data.DotSize + DotGap), 0f);
            }

            for (int I = Dots.Count - 1; I >= Count; I--)
            {
                Object.Destroy(Dots[I].gameObject);
                Dots.RemoveAt(I);
            }
        }

        private void SetKeys(string[] Keys)
        {
            KeyCount = Keys != null ? Keys.Length : 0;
            while (KeyBoxes.Count < KeyCount)
            {
                RectTransform Box = HudWidgets.CreateTopLeftRect(Root, "Key", Vector2.zero, Vector2.zero);
                TextMeshProUGUI Text = UiWidgets.AddKeyFace(Box, Data.KeyFontSize, Data.UiCommon, Font);
                Text.fontStyle = FontStyles.Bold;
                KeyBoxes.Add(Box);
                KeyTexts.Add(Text);
            }

            for (int I = 0; I < KeyBoxes.Count; I++)
            {
                bool bUsed = I < KeyCount;
                KeyBoxes[I].gameObject.SetActive(bUsed);
                if (bUsed) KeyTexts[I].text = Keys[I];
            }
        }

        private void Layout()
        {
            float Width = Data.PanelWidth;
            float Inner = Width - Data.Padding.x * 2f;
            float Y = Data.Padding.y;

            Place(Title.rectTransform, Data.Padding.x, Y, Inner, HeaderHeight);
            DotRow.anchoredPosition = new Vector2(-Data.Padding.x, -Y - (HeaderHeight - Data.DotSize) * 0.5f);
            Y += HeaderHeight + RowGap;
            if (Subtitle.gameObject.activeSelf)
            {
                Place(Subtitle.rectTransform, Data.Padding.x, Y - RowGap * 0.5f, Inner, HeaderHeight);
                Y += HeaderHeight + RowGap * 0.5f;
            }

            float X = Data.Padding.x;
            for (int I = 0; I < KeyCount; I++)
            {
                float KeyWidth = KeyTexts[I].GetPreferredValues(KeyTexts[I].text).x + KeyPadding * 2f;
                Place(KeyBoxes[I], X, Y, KeyWidth, Data.KeyHeight);
                X += KeyWidth + KeyGap;
            }

            if (KeyCount == 1)
            {
                float BodyWidth = Inner - (X - Data.Padding.x);
                float BodyHeight = Mathf.Max(Data.KeyHeight, Body.GetPreferredValues(Body.text, BodyWidth, 0f).y);
                Place(Body.rectTransform, X, Y, BodyWidth, BodyHeight);
                Y += BodyHeight;
            }
            else
            {
                if (KeyCount > 1) Y += Data.KeyHeight + RowGap;
                float BodyHeight = Body.GetPreferredValues(Body.text, Inner, 0f).y;
                Place(Body.rectTransform, Data.Padding.x, Y, Inner, BodyHeight);
                Y += BodyHeight;
            }

            if (CheckRow.gameObject.activeSelf)
            {
                Y += RowGap * 0.5f;
                Place(CheckRow, Data.Padding.x, Y, Inner, CheckHeight);
                Y += CheckHeight;
            }

            if (Hint.gameObject.activeSelf)
            {
                Y += RowGap * 0.5f;
                Place(Hint.rectTransform, Data.Padding.x, Y, Inner, HintHeight);
                Y += HintHeight;
            }

            Root.sizeDelta = new Vector2(Width, Y + Data.Padding.y);
        }

        private static void Place(RectTransform Rect, float Left, float Top, float Width, float Height)
        {
            Rect.anchoredPosition = new Vector2(Left, -Top);
            Rect.sizeDelta = new Vector2(Width, Height);
        }
    }
}
