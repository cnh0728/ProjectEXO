using System;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    // UI 명세서 6장 사주 확인 (DEC-166). 패널 하나를 내 사주는 오른쪽, 상대 사주는 왼쪽에 둔다.
    public sealed class SajuCheckView
    {
        private struct FCell
        {
            public Image Frame;
            public TextMeshProUGUI Hanja;
            public TextMeshProUGUI Reading;
        }

        private struct FBar
        {
            public TextMeshProUGUI Hanja;
            public RectTransform Fill;
            public Image FillImage;
            public RectTransform Glow;
            public Image GlowImage;
        }

        private readonly IntroUiData Data;
        private readonly SajuUiData SajuUi;
        private readonly UiCommonData Common;
        private readonly GameObject Root;
        private readonly RectTransform Shade;
        private readonly CanvasGroup ShadeGroup;
        private readonly RectTransform Panel;
        private readonly CanvasGroup PanelGroup;
        private readonly TextMeshProUGUI Title;
        private readonly TextMeshProUGUI ElementText;
        private readonly TextMeshProUGUI SkillText;
        private readonly FCell[] Cells = new FCell[8];
        private readonly FBar[] Bars = new FBar[5];
        private readonly float[] BarTargets = new float[5];
        private readonly Button SwitchButton;
        private readonly Button ReadyButton;
        private float FillStartedAt;
        private bool bFilling;
        private bool bPanelVisible;
        private float ShadeChangedAt;

        public event Action SwitchClicked;
        public event Action ReadyClicked;

        public SajuCheckView(Transform Parent, IntroUiData InData, SajuUiData InSajuUi, UiCommonData InCommon, TMP_FontAsset Font)
        {
            Data = InData;
            SajuUi = InSajuUi;
            Common = InCommon;
            RectTransform RootRect = HudWidgets.CreateStretchRect(Parent, "IntroSajuCheck");
            Root = RootRect.gameObject;
            Canvas Own = Root.AddComponent<Canvas>();
            Own.overrideSorting = true;
            Own.sortingOrder = Data.SortingOrder;
            Root.AddComponent<GraphicRaycaster>();

            Image Blocker = HudWidgets.AddImage(HudWidgets.CreateStretchRect(RootRect, "Blocker"), Color.clear);
            Blocker.raycastTarget = true;

            Shade = HudWidgets.CreateRect(RootRect, "Shade", new Vector2(1f, 0f), Vector2.one, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(Data.ShadeWidth, 0f));
            Image ShadeImage = HudWidgets.AddImage(Shade, Data.ShadeColor);
            ShadeImage.sprite = Data.ShadeSprite;
            ShadeGroup = Shade.gameObject.AddComponent<CanvasGroup>();
            ShadeGroup.blocksRaycasts = false;

            Panel = HudWidgets.CreateTopLeftRect(RootRect, "Panel", Vector2.zero, Data.PanelSize);
            PanelGroup = Panel.gameObject.AddComponent<CanvasGroup>();

            Title = AddText(Panel, "Title", Data.TitleRect, Data.TitleFontSize, Data.TitleColor, TextAlignmentOptions.MidlineLeft, Font);
            if (Title != null) Title.fontStyle = FontStyles.Bold;
            ElementText = AddText(Panel, "Element", Data.ElementRect, Data.InfoFontSize, Data.InfoLabelColor, TextAlignmentOptions.MidlineLeft, Font);
            SkillText = AddText(Panel, "Skill", Data.SkillRect, Data.InfoFontSize, Data.InfoLabelColor, TextAlignmentOptions.MidlineLeft, Font);

            for (int I = 0; I < Cells.Length; I++) Cells[I] = BuildCell(I, Font);
            for (int I = 0; I < Bars.Length; I++) Bars[I] = BuildBar(I, Font);

            SwitchButton = BuildButton("Switch", Data.SwitchButtonPosition, Data.SwitchToPartnerLabel, Font);
            ReadyButton = BuildButton("Ready", Data.ReadyButtonPosition, Data.ReadyLabel, Font);
            if (SwitchButton != null) SwitchButton.onClick.AddListener(() => SwitchClicked?.Invoke());
            if (ReadyButton != null) ReadyButton.onClick.AddListener(() => ReadyClicked?.Invoke());

            Root.SetActive(false);
        }

        public bool bIsShown => Root.activeSelf;

        public void Show()
        {
            Root.SetActive(true);
            ShadeGroup.alpha = 0f;
            SetPanelVisible(false, Time.unscaledTime);
        }

        public void Hide()
        {
            Root.SetActive(false);
            bFilling = false;
        }

        public void SetSide(bool bMine)
        {
            Vector2 Position = bMine ? Data.MyPanelPosition : Data.PartnerPanelPosition;
            Panel.anchoredPosition = new Vector2(Position.x, -Position.y);
            // The shade sits under the panel side; mirrored for the left panel so its dark edge stays at the screen border.
            Vector2 Anchor = bMine ? new Vector2(1f, 0f) : Vector2.zero;
            Shade.anchorMin = Anchor;
            Shade.anchorMax = new Vector2(Anchor.x, 1f);
            // Pivot on the dark edge: unflipped it grows inward from the right border, flipped from the left border.
            Shade.pivot = new Vector2(1f, 0.5f);
            Shade.localScale = new Vector3(bMine ? 1f : -1f, 1f, 1f);
            if (Title != null) Title.text = bMine ? Data.MyTitle : Data.PartnerTitle;
            UiWidgets.SetButtonLabel(SwitchButton, bMine ? Data.SwitchToPartnerLabel : Data.SwitchToMineLabel);
        }

        public void SetPanelVisible(bool bVisible, float Now)
        {
            if (bPanelVisible == bVisible && PanelGroup.alpha == (bVisible ? 1f : 0f)) return;
            bPanelVisible = bVisible;
            PanelGroup.alpha = bVisible ? 1f : 0f;
            PanelGroup.interactable = bVisible;
            PanelGroup.blocksRaycasts = bVisible;
            ShadeChangedAt = Now;
        }

        public void SetChart(in FSajuChart Chart, bool bHasMultipliers, in FFiveElementValues Multipliers, float Now)
        {
            EFiveElement Day = Chart.DayMasterElement;
            string DayHex = ColorUtility.ToHtmlStringRGB(ElementColor(Day));
            string LabelHex = ColorUtility.ToHtmlStringRGB(Data.InfoLabelColor);
            if (ElementText != null) ElementText.text = $"<color=#{LabelHex}>{Data.ElementLabel}</color> <color=#{DayHex}><b>{ElementHanja(Day)}</b></color>";
            if (SkillText != null) SkillText.text = $"<color=#{LabelHex}>{Data.SkillLabel}</color> <color=#{DayHex}><b>{SkillName(Day)}</b></color>";

            for (int I = 0; I < Cells.Length; I++)
            {
                ESajuPosition Position = IntroFlowRules.CellOrder[I];
                EFiveElement Element = Chart.GetElementAt(Position);
                Color Glyph = ElementColor(Element);
                FCell Cell = Cells[I];
                bool bDay = I == IntroFlowRules.DayStemCellIndex;
                Cell.Frame.color = bDay ? Glyph : Data.CellFrameColor;
                if (Cell.Hanja != null) { Cell.Hanja.text = GetHanja(Chart, Position); Cell.Hanja.color = Glyph; }
                if (Cell.Reading != null) { Cell.Reading.text = GetHangul(Chart, Position); Cell.Reading.color = Glyph; }
            }

            for (int I = 0; I < Bars.Length; I++)
            {
                EFiveElement Element = IntroFlowRules.BarOrder[I];
                Color Bar = ElementColor(Element);
                FBar Row = Bars[I];
                if (Row.Hanja != null) { Row.Hanja.text = ElementHanja(Element); Row.Hanja.color = Bar; }
                Row.FillImage.color = Bar;
                bool bPrimary = Element == Day;
                Row.Glow.gameObject.SetActive(bPrimary);
                Row.GlowImage.color = new Color(Bar.r, Bar.g, Bar.b, Data.GlowAlpha);
                BarTargets[I] = bHasMultipliers ? IntroFlowRules.BarRatio(Multipliers.Get(Element), SajuUi != null ? SajuUi.MultiplierBarMax : 1f) : 0f;
                SetBarWidth(I, 0f);
            }

            FillStartedAt = Now;
            bFilling = true;
        }

        // Called once the panel reappears so the bars fill in view (명세 6-4: 들어오거나 전환할 때 0.4초).
        public void RestartFill(float Now)
        {
            for (int I = 0; I < Bars.Length; I++) SetBarWidth(I, 0f);
            FillStartedAt = Now;
            bFilling = true;
        }

        public void SetButtons(bool bCanPress, bool bCanSwitch, bool bReadyDone)
        {
            UiWidgets.SetButtonInteractable(SwitchButton, bCanPress && bCanSwitch, Common);
            UiWidgets.SetButtonInteractable(ReadyButton, bCanPress && !bReadyDone, Common);
            UiWidgets.SetButtonLabel(ReadyButton, bReadyDone ? Data.WaitingText : Data.ReadyLabel);
        }

        public void Tick(float Now)
        {
            if (!Root.activeSelf) return;
            float ShadeTarget = bPanelVisible ? 1f : 0f;
            if (ShadeGroup.alpha != ShadeTarget)
            {
                float T = Data.ShadeFadeSeconds > 0f ? Mathf.Clamp01((Now - ShadeChangedAt) / Data.ShadeFadeSeconds) : 1f;
                ShadeGroup.alpha = bPanelVisible ? T : 1f - T;
            }

            if (!bFilling || !bPanelVisible) return;
            float Progress = IntroFlowRules.FillProgress(Now - FillStartedAt, Data.BarFillSeconds);
            for (int I = 0; I < Bars.Length; I++) SetBarWidth(I, BarTargets[I] * Progress);
            if (Progress >= 1f) bFilling = false;
        }

        private void SetBarWidth(int Index, float Ratio)
        {
            FBar Row = Bars[Index];
            Row.Fill.anchorMax = new Vector2(Ratio, 1f);
            Row.Glow.anchorMax = new Vector2(Ratio, 1f);
        }

        private FCell BuildCell(int Index, TMP_FontAsset Font)
        {
            int Column = Index % 4;
            int Row = Index / 4;
            Vector2 Position = Data.CellOrigin + new Vector2(Column * (Data.CellSize.x + Data.CellGap.x), Row * (Data.CellSize.y + Data.CellGap.y));
            RectTransform Rect = HudWidgets.CreateTopLeftRect(Panel, "Cell" + Index, new Vector2(Position.x, -Position.y), Data.CellSize);
            HudWidgets.AddImage(HudWidgets.CreateStretchRect(Rect, "Fill"), Data.CellFillColor);
            Image Frame = HudWidgets.AddImage(HudWidgets.CreateStretchRect(Rect, "Frame"), Data.CellFrameColor);
            Frame.sprite = Data.CellSprite;
            if (Data.CellSprite != null && Data.CellSprite.border.sqrMagnitude > 0f)
            {
                Frame.type = Image.Type.Sliced;
                Frame.fillCenter = false;
                if (Index == IntroFlowRules.DayStemCellIndex) Frame.pixelsPerUnitMultiplier = Data.DayStemFrameScale;
            }
            if (Index == IntroFlowRules.DayStemCellIndex)
            {
                Frame.rectTransform.offsetMin = new Vector2(-Data.DayStemFrameOutset, -Data.DayStemFrameOutset);
                Frame.rectTransform.offsetMax = new Vector2(Data.DayStemFrameOutset, Data.DayStemFrameOutset);
            }

            TextMeshProUGUI Hanja = HudWidgets.CreateLabel(Rect, "Hanja", Data.HanjaFontSize, Color.white, TextAlignmentOptions.Center, 0f);
            if (Hanja != null && Font != null) Hanja.font = Font;
            RectTransform ReadingRect = HudWidgets.CreateStretchRect(Rect, "Reading");
            ReadingRect.offsetMin = new Vector2(0f, Data.ReadingInset.y);
            ReadingRect.offsetMax = new Vector2(-Data.ReadingInset.x, 0f);
            TextMeshProUGUI Reading = HudWidgets.AddText(ReadingRect, Data.ReadingFontSize, Color.white, TextAlignmentOptions.BottomRight, 0f);
            if (Reading != null && Font != null) Reading.font = Font;
            return new FCell { Frame = Frame, Hanja = Hanja, Reading = Reading };
        }

        private FBar BuildBar(int Index, TMP_FontAsset Font)
        {
            float Y = Data.BarOrigin.y + Index * Data.BarRowStep;
            RectTransform HanjaRect = HudWidgets.CreateTopLeftRect(Panel, "BarHanja" + Index, new Vector2(Data.BarOrigin.x, -Y), new Vector2(Data.BarX, Data.BarRowHeight));
            TextMeshProUGUI Hanja = HudWidgets.AddText(HanjaRect, Data.BarHanjaFontSize, Color.white, TextAlignmentOptions.MidlineLeft, 0f);
            if (Hanja != null && Font != null) Hanja.font = Font;

            float BarY = Y + (Data.BarRowHeight - Data.BarSize.y) * 0.5f;
            RectTransform Track = HudWidgets.CreateTopLeftRect(Panel, "Bar" + Index, new Vector2(Data.BarOrigin.x + Data.BarX, -BarY), Data.BarSize);
            HudWidgets.AddImage(Track, Data.BarTrackColor);

            RectTransform Glow = HudWidgets.CreateRect(Track, "Glow", Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            Glow.offsetMin = new Vector2(-Data.GlowPadding, -Data.GlowPadding);
            Glow.offsetMax = new Vector2(Data.GlowPadding, Data.GlowPadding);
            Image GlowImage = HudWidgets.AddImage(Glow, Color.white);
            GlowImage.sprite = Data.BarGlowSprite;
            if (Data.BarGlowSprite != null && Data.BarGlowSprite.border.sqrMagnitude > 0f) GlowImage.type = Image.Type.Sliced;
            Glow.gameObject.SetActive(false);

            RectTransform Fill = HudWidgets.CreateRect(Track, "Fill", Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            Image FillImage = HudWidgets.AddImage(Fill, Color.white);
            return new FBar { Hanja = Hanja, Fill = Fill, FillImage = FillImage, Glow = Glow, GlowImage = GlowImage };
        }

        private Button BuildButton(string Name, Vector2 Position, string Label, TMP_FontAsset Font)
        {
            if (Common == null) return null;
            Button Result = UiWidgets.CreateButton01(Panel, Name, Label, Common, Font);
            RectTransform Rect = (RectTransform)Result.transform;
            Rect.anchorMin = Rect.anchorMax = Rect.pivot = new Vector2(0f, 1f);
            Rect.anchoredPosition = new Vector2(Position.x, -Position.y);
            return Result;
        }

        private Color ElementColor(EFiveElement Element) => SajuUi != null ? SajuUi.GetGlyphColor(Element) : Data.TitleColor;
        private string ElementHanja(EFiveElement Element) => SajuUi != null ? SajuUi.GetElementHanja(Element) : string.Empty;
        private string SkillName(EFiveElement Element) => SajuUi != null ? SajuUi.GetSkillName(Element) : string.Empty;

        private string GetHanja(in FSajuChart Chart, ESajuPosition Position)
        {
            if (SajuUi == null) return string.Empty;
            return IsStem(Position) ? SajuUi.GetStemHanja(GetStem(Chart, Position)) : SajuUi.GetBranchHanja(GetBranch(Chart, Position));
        }

        private string GetHangul(in FSajuChart Chart, ESajuPosition Position)
        {
            if (SajuUi == null) return string.Empty;
            return IsStem(Position) ? SajuUi.GetStemHangul(GetStem(Chart, Position)) : SajuUi.GetBranchHangul(GetBranch(Chart, Position));
        }

        private static bool IsStem(ESajuPosition Position) => ((int)Position & 1) == 0;

        private static EHeavenlyStem GetStem(in FSajuChart Chart, ESajuPosition Position)
        {
            switch (Position)
            {
                case ESajuPosition.YearStem: return Chart.YearStem;
                case ESajuPosition.MonthStem: return Chart.MonthStem;
                case ESajuPosition.DayStem: return Chart.DayStem;
                default: return Chart.HourStem;
            }
        }

        private static EEarthlyBranch GetBranch(in FSajuChart Chart, ESajuPosition Position)
        {
            switch (Position)
            {
                case ESajuPosition.YearBranch: return Chart.YearBranch;
                case ESajuPosition.MonthBranch: return Chart.MonthBranch;
                case ESajuPosition.DayBranch: return Chart.DayBranch;
                default: return Chart.HourBranch;
            }
        }

        private static TextMeshProUGUI AddText(RectTransform Parent, string Name, Rect Spec, float Size, Color Color, TextAlignmentOptions Alignment, TMP_FontAsset Font)
        {
            RectTransform Rect = TitleScreenView.PlaceTopLeft(HudWidgets.CreateStretchRect(Parent, Name), Spec);
            TextMeshProUGUI Text = HudWidgets.AddText(Rect, Size, Color, Alignment, 0f);
            if (Text != null && Font != null) Text.font = Font;
            return Text;
        }
    }
}
