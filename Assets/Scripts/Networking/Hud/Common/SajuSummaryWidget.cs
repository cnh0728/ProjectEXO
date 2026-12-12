using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    // Chart glyphs, weapon slot, accessory slots and element bars shared by the inventory (INV_E02·03·04·07) and both status panels (STS_E03·04·05·07).
    public sealed class SajuSummaryWidget
    {
        private readonly FSajuSummaryLayout Layout;
        private readonly FSajuSummaryStyle Style;
        private readonly SajuUiData SajuUi;
        private readonly FCell[] Glyphs = new FCell[8];
        private readonly FSlot Weapon;
        private readonly FSlot[] Accessories;
        private readonly FBar[] Bars = new FBar[5];

        public RectTransform WeaponRect => Weapon.Root;
        public int AccessoryCellCount => Accessories.Length;
        public RectTransform GetAccessoryRect(int Index) => Index >= 0 && Index < Accessories.Length ? Accessories[Index].Root : null;
        public EFiveElement PrimaryElement { get; private set; }

        private struct FCell
        {
            public Image Frame;
            public TextMeshProUGUI Hanja;
            public TextMeshProUGUI Reading;
        }

        private struct FSlot
        {
            public RectTransform Root;
            public Image Frame;
            public Image Icon;
            public Image Lock;
            public TextMeshProUGUI Name;
        }

        private struct FBar
        {
            public TextMeshProUGUI Hanja;
            public RectTransform Base;
            public RectTransform Bonus;
            public RectTransform Loss;
            public Image BaseImage;
            public Image BonusImage;
            public Image LossImage;
            public GameObject Outline;
            public TextMeshProUGUI Value;
            public FElementBarSegments Shown;
            public FElementBarSegments From;
            public FElementBarSegments Target;
        }

        private float TweenStartedAt = float.NegativeInfinity;

        public SajuSummaryWidget(RectTransform Parent, FSajuSummaryLayout InLayout, FSajuSummaryStyle InStyle, SajuUiData InSajuUi, TMP_FontAsset Font, bool bMirror, float BlockWidth)
        {
            Layout = InLayout;
            Style = InStyle;
            SajuUi = InSajuUi;

            float G = Layout.GlyphCellSize;
            float GlyphsWidth = G * 4f + Layout.GlyphGap.x * 3f;
            float GlyphX = bMirror ? BlockWidth - Layout.GlyphPosition.x - GlyphsWidth : Layout.GlyphPosition.x;
            for (int I = 0; I < 8; I++)
            {
                RectTransform Cell = CreateCell(Parent, "Glyph" + I, new Vector2(GlyphX + (I % 4) * (G + Layout.GlyphGap.x), Layout.GlyphPosition.y + (I / 4) * (G + Layout.GlyphGap.y)), new Vector2(G, G), out Image Frame);
                Glyphs[I] = new FCell
                {
                    Frame = Frame,
                    Hanja = Label(Cell, "Hanja", Layout.GlyphFontSize, Color.white, TextAlignmentOptions.Center, 0f, Font),
                    Reading = Label(Cell, "Reading", Layout.GlyphReadingFontSize, Style.GlyphReadingColor, TextAlignmentOptions.BottomRight, 4f, Font),
                };
            }

            float WeaponX = bMirror ? BlockWidth - Layout.WeaponPosition.x - Layout.WeaponSize : Layout.WeaponPosition.x;
            Weapon = CreateSlot(Parent, "Weapon", new Vector2(WeaponX, Layout.WeaponPosition.y), Layout.WeaponSize, Font);

            Accessories = new FSlot[Mathf.Max(1, Layout.AccessoryCount)];
            for (int I = 0; I < Accessories.Length; I++)
            {
                Vector2 Position = Layout.AccessoryPosition + new Vector2(I * (Layout.AccessoryCellSize + Layout.AccessoryGap), 0f);
                Accessories[I] = CreateSlot(Parent, "Accessory" + I, Position, Layout.AccessoryCellSize, Font);
            }

            for (int I = 0; I < Bars.Length; I++) Bars[I] = CreateBar(Parent, I, Font);
        }

        public void Refresh(NetworkPlayer Player, float Now)
        {
            if (Player == null || !Player.TryGetSajuChart(out FSajuChart Chart, out _)) return;

            for (int I = 0; I < Glyphs.Length; I++)
            {
                ESajuPosition Position = IntroFlowRules.CellOrder[I];
                Color GlyphColor = ElementColor(Chart.GetElementAt(Position));
                FCell Cell = Glyphs[I];
                Cell.Frame.color = I == IntroFlowRules.DayStemCellIndex ? GlyphColor : Style.CellFrameColor;
                SetText(Cell.Hanja, GetHanja(Chart, Position), GlyphColor);
                SetText(Cell.Reading, GetHangul(Chart, Position), Style.GlyphReadingColor);
            }

            PartyInventory Inventory = PartyInventory.Instance;
            ItemData WeaponItem = null;
            if (Inventory != null) Inventory.TryGetItem(Player.EquippedItemId, out WeaponItem);
            BindSlot(Weapon, WeaponItem, false);

            int Open = Player.AccessorySlotCount;
            for (int I = 0; I < Accessories.Length; I++)
            {
                ItemData Item = null;
                int Id = I < Open ? Player.GetAccessoryAt(I) : 0;
                if (Id > 0 && Inventory != null) Inventory.TryGetItem(Id, out Item);
                BindSlot(Accessories[I], Item, I >= Open);
            }

            RefreshBars(Player, Now);
        }

        public void Tick(float Now)
        {
            float Duration = Style.BarTweenSeconds;
            float T = Duration > 0f ? Mathf.Clamp01((Now - TweenStartedAt) / Duration) : 1f;
            float Eased = 1f - (1f - T) * (1f - T);
            for (int I = 0; I < Bars.Length; I++)
            {
                FBar Bar = Bars[I];
                Bar.Shown = new FElementBarSegments
                {
                    BaseEnd = Mathf.Lerp(Bar.From.BaseEnd, Bar.Target.BaseEnd, Eased),
                    BonusEnd = Mathf.Lerp(Bar.From.BonusEnd, Bar.Target.BonusEnd, Eased),
                    LossEnd = Mathf.Lerp(Bar.From.LossEnd, Bar.Target.LossEnd, Eased),
                };
                Bars[I] = Bar;
                ApplyBar(I);
            }
        }

        private void RefreshBars(NetworkPlayer Player, float Now)
        {
            if (Player.CombatController == null) return;
            if (!Player.TryGetSkillMultipliersWith(default, out FFiveElementValues Base)) return;
            if (!Player.TryGetSkillMultipliersWith(Player.CombatController.ItemStats.QiLetters, out FFiveElementValues Total)) return;

            PrimaryElement = FindElement(Player.PrimarySkill);
            float Max = SajuUi != null ? SajuUi.MultiplierBarMax : 1f;
            string Format = SajuUi != null ? SajuUi.BarValueFormat : "0.00";
            bool bChanged = false;
            for (int I = 0; I < Bars.Length; I++)
            {
                EFiveElement Element = ElementBarRules.RowOrder[I];
                bChanged |= SetBar(I, Base.Get(Element), Total.Get(Element), Max, Format);
            }

            if (bChanged) TweenStartedAt = Now;
        }

        private bool SetBar(int Index, float Base, float Total, float Max, string Format)
        {
            EFiveElement Element = ElementBarRules.RowOrder[Index];
            FBar Bar = Bars[Index];
            FElementBarSegments Target = ElementBarRules.Split(Base, Total, Max);
            bool bChanged = !Same(Target, Bar.Target);
            if (bChanged)
            {
                Bar.From = Bar.Shown;
                Bar.Target = Target;
            }

            Color ElementTint = ElementColor(Element);
            SetText(Bar.Hanja, SajuUi != null ? SajuUi.GetElementHanja(Element) : Element.ToString(), ElementTint);
            SetText(Bar.Value, Total.ToString(Format), ElementTint);
            Bar.BaseImage.color = ElementTint;
            Bar.BonusImage.color = Faded(ElementTint, Style.BonusAlpha);
            if (Style.Brush.bEnabled) Bar.LossImage.color = Faded(ElementTint, Style.Brush.LossAlpha);
            if (Bar.Outline.activeSelf != (Element == PrimaryElement)) Bar.Outline.SetActive(Element == PrimaryElement);
            Bars[Index] = Bar;
            return bChanged;
        }

        private static Color Faded(Color Tint, float Alpha) => new Color(Tint.r, Tint.g, Tint.b, Tint.a * Alpha);

        private void ApplyBar(int Index)
        {
            FBar Bar = Bars[Index];
            if (Style.Brush.bEnabled)
            {
                float Width = Layout.BarSize.x;
                BrushBar.SetEnd(Bar.Base, Bar.Shown.BaseEnd, Width, Style.Brush);
                BrushBar.SetEnd(Bar.Bonus, Bar.Shown.BonusEnd > Bar.Shown.BaseEnd ? Bar.Shown.BonusEnd : 0f, Width, Style.Brush);
                BrushBar.SetEnd(Bar.Loss, Bar.Shown.LossEnd > Bar.Shown.BonusEnd ? Bar.Shown.LossEnd : 0f, Width, Style.Brush);
                return;
            }

            SetSpan(Bar.Base, 0f, Bar.Shown.BaseEnd);
            SetSpan(Bar.Bonus, Bar.Shown.BaseEnd, Bar.Shown.BonusEnd);
            SetSpan(Bar.Loss, Bar.Shown.BonusEnd, Bar.Shown.LossEnd);
        }

        private static void SetSpan(RectTransform Rect, float From, float To)
        {
            Rect.anchorMin = new Vector2(From, 0f);
            Rect.anchorMax = new Vector2(Mathf.Max(From, To), 1f);
        }

        private static bool Same(in FElementBarSegments A, in FElementBarSegments B)
        {
            return Mathf.Approximately(A.BaseEnd, B.BaseEnd) && Mathf.Approximately(A.BonusEnd, B.BonusEnd) && Mathf.Approximately(A.LossEnd, B.LossEnd);
        }

        private void BindSlot(in FSlot Slot, ItemData Item, bool bLocked)
        {
            Slot.Lock.enabled = bLocked;
            Slot.Icon.enabled = !bLocked && Item != null && Item.Icon != null;
            Slot.Icon.sprite = Item != null ? Item.Icon : null;
            if (Slot.Name != null) Slot.Name.text = !bLocked && Item != null && Item.Icon == null ? Item.DisplayName : string.Empty;
        }

        private RectTransform CreateCell(RectTransform Parent, string Name, Vector2 TopLeft, Vector2 Size, out Image Frame)
        {
            RectTransform Cell = HudWidgets.CreateTopLeftRect(Parent, Name, new Vector2(TopLeft.x, -TopLeft.y), Size);
            HudWidgets.AddImage(Cell, Style.CellBackColor);
            Frame = HudWidgets.AddImage(HudWidgets.CreateStretchRect(Cell, "Frame"), Style.CellFrameColor);
            if (Style.CellSprite != null)
            {
                Frame.sprite = Style.CellSprite;
                Frame.type = Image.Type.Sliced;
            }

            return Cell;
        }

        private FSlot CreateSlot(RectTransform Parent, string Name, Vector2 TopLeft, float Size, TMP_FontAsset Font)
        {
            RectTransform Root = CreateCell(Parent, Name, TopLeft, new Vector2(Size, Size), out Image Frame);
            RectTransform IconRect = HudWidgets.CreateStretchRect(Root, "Icon");
            IconRect.offsetMin = new Vector2(Size * 0.12f, Size * 0.12f);
            IconRect.offsetMax = -IconRect.offsetMin;
            Image Icon = HudWidgets.AddImage(IconRect, Color.white);
            Icon.preserveAspect = true;
            Icon.enabled = false;
            RectTransform LockRect = HudWidgets.CreateRect(Root, "Lock", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Style.LockSize);
            Image Lock = HudWidgets.AddImage(LockRect, Style.LockColor);
            Lock.sprite = Style.LockSprite;
            Lock.preserveAspect = true;
            Lock.enabled = false;
            TextMeshProUGUI ItemName = Label(Root, "Name", Style.EmptyFontSize, Style.EmptyTextColor, TextAlignmentOptions.Center, 4f, Font);
            if (ItemName != null) ItemName.textWrappingMode = TextWrappingModes.Normal;
            return new FSlot { Root = Root, Frame = Frame, Icon = Icon, Lock = Lock, Name = ItemName };
        }

        private FBar CreateBar(RectTransform Parent, int Row, TMP_FontAsset Font)
        {
            float Y = Layout.BarsPosition.y + Row * Layout.BarRowStep;
            float RowHeight = Mathf.Max(Layout.BarSize.y, Layout.HanjaFontSize * 1.3f);
            RectTransform HanjaRect = HudWidgets.CreateTopLeftRect(Parent, "ElementHanja" + Row, new Vector2(Layout.BarsPosition.x, -Y), new Vector2(Layout.HanjaWidth, RowHeight));
            TextMeshProUGUI Hanja = HudWidgets.AddText(HanjaRect, Layout.HanjaFontSize, Color.white, TextAlignmentOptions.MidlineLeft, 0f);
            SetFont(Hanja, Font);

            float BarY = Y + (RowHeight - Layout.BarSize.y) * 0.5f;
            float BarX = Layout.BarsPosition.x + Layout.BarOffsetX;
            FBrushBarStyle Brush = Style.Brush;
            RectTransform OutlineRoot = CreateOutline(Parent, Row, new Vector2(BarX, BarY));

            RectTransform Track = HudWidgets.CreateTopLeftRect(Parent, "Bar" + Row, new Vector2(BarX, -BarY), Layout.BarSize);
            BrushBar.AddTrack(Track, Style.BarTrackColor, Brush);
            RectTransform Loss = Span(Track, "Loss", out Image LossImage, Style.LossColor);
            if (Brush.bEnabled)
            {
                BrushBar.SetSliced(LossImage, Brush.DrySprite != null ? Brush.DrySprite : Brush.FillSprite);
            }
            else if (Style.LossHatchSprite != null)
            {
                LossImage.sprite = Style.LossHatchSprite;
                LossImage.type = Image.Type.Tiled;
            }

            RectTransform Bonus = Span(Track, "Bonus", out Image BonusImage, Color.white);
            RectTransform Base = Span(Track, "Base", out Image BaseImage, Color.white);
            BrushBar.SetSliced(BonusImage, Brush.FillSprite);
            BrushBar.SetSliced(BaseImage, Brush.FillSprite);

            RectTransform ValueRect = HudWidgets.CreateTopLeftRect(Parent, "Value" + Row, new Vector2(Layout.BarsPosition.x + Layout.ValueOffsetX, -Y), new Vector2(Layout.ValueWidth, RowHeight));
            TextMeshProUGUI Value = HudWidgets.AddText(ValueRect, Layout.ValueFontSize, Color.white, TextAlignmentOptions.MidlineLeft, 0f);
            SetFont(Value, Font);
            return new FBar { Hanja = Hanja, Base = Base, Bonus = Bonus, Loss = Loss, BaseImage = BaseImage, BonusImage = BonusImage, LossImage = LossImage, Outline = OutlineRoot.gameObject, Value = Value };
        }

        private RectTransform CreateOutline(RectTransform Parent, int Row, Vector2 BarTopLeft)
        {
            bool bBrush = Style.Brush.bEnabled && Style.Brush.FrameSprite != null;
            float W = Style.PrimaryOutlineWidth;
            Vector2 Padding = bBrush ? Style.Brush.FramePadding : new Vector2(W, W);
            RectTransform Root = HudWidgets.CreateTopLeftRect(Parent, "Primary" + Row, new Vector2(BarTopLeft.x - Padding.x, -(BarTopLeft.y - Padding.y)), Layout.BarSize + Padding * 2f);
            if (bBrush)
            {
                BrushBar.AddSliced(Root, Style.PrimaryOutlineColor, Style.Brush.FrameSprite);
            }
            else
            {
                Edge(Root, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, W));
                Edge(Root, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, W));
                Edge(Root, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(W, 0f));
                Edge(Root, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(W, 0f));
            }

            Root.gameObject.SetActive(false);
            return Root;
        }

        private void Edge(RectTransform Parent, Vector2 AnchorMin, Vector2 AnchorMax, Vector2 Size)
        {
            RectTransform Rect = HudWidgets.CreateRect(Parent, "Edge", AnchorMin, AnchorMax, AnchorMin, Vector2.zero, Size);
            HudWidgets.AddImage(Rect, Style.PrimaryOutlineColor);
        }

        private static RectTransform Span(RectTransform Track, string Name, out Image SpanImage, Color Tint)
        {
            RectTransform Rect = HudWidgets.CreateStretchRect(Track, Name);
            Rect.anchorMax = new Vector2(0f, 1f);
            SpanImage = HudWidgets.AddImage(Rect, Tint);
            return Rect;
        }

        private static TextMeshProUGUI Label(RectTransform Parent, string Name, float Size, Color Tint, TextAlignmentOptions Align, float Margin, TMP_FontAsset Font)
        {
            TextMeshProUGUI Result = HudWidgets.CreateLabel(Parent, Name, Size, Tint, Align, Margin);
            SetFont(Result, Font);
            return Result;
        }

        private static void SetFont(TextMeshProUGUI Target, TMP_FontAsset Font)
        {
            if (Target != null && Font != null) Target.font = Font;
        }

        private static void SetText(TextMeshProUGUI Target, string Value, Color Tint)
        {
            if (Target == null) return;
            if (Target.text != Value) Target.text = Value;
            Target.color = Tint;
        }

        private Color ElementColor(EFiveElement Element) => SajuUi != null ? SajuUi.GetGlyphColor(Element) : Color.white;

        public static EFiveElement FindElement(EPlayerSkill Skill)
        {
            for (EFiveElement E = EFiveElement.Wood; E <= EFiveElement.Water; E++)
            {
                if (SajuRules.GetPrimarySkill(E) == Skill) return E;
            }

            return EFiveElement.None;
        }

        private string GetHanja(in FSajuChart Chart, ESajuPosition Position)
        {
            if (SajuUi == null) return string.Empty;
            switch (Position)
            {
                case ESajuPosition.YearStem: return SajuUi.GetStemHanja(Chart.YearStem);
                case ESajuPosition.MonthStem: return SajuUi.GetStemHanja(Chart.MonthStem);
                case ESajuPosition.DayStem: return SajuUi.GetStemHanja(Chart.DayStem);
                case ESajuPosition.HourStem: return SajuUi.GetStemHanja(Chart.HourStem);
                case ESajuPosition.YearBranch: return SajuUi.GetBranchHanja(Chart.YearBranch);
                case ESajuPosition.MonthBranch: return SajuUi.GetBranchHanja(Chart.MonthBranch);
                case ESajuPosition.DayBranch: return SajuUi.GetBranchHanja(Chart.DayBranch);
                default: return SajuUi.GetBranchHanja(Chart.HourBranch);
            }
        }

        private string GetHangul(in FSajuChart Chart, ESajuPosition Position)
        {
            if (SajuUi == null) return string.Empty;
            switch (Position)
            {
                case ESajuPosition.YearStem: return SajuUi.GetStemHangul(Chart.YearStem);
                case ESajuPosition.MonthStem: return SajuUi.GetStemHangul(Chart.MonthStem);
                case ESajuPosition.DayStem: return SajuUi.GetStemHangul(Chart.DayStem);
                case ESajuPosition.HourStem: return SajuUi.GetStemHangul(Chart.HourStem);
                case ESajuPosition.YearBranch: return SajuUi.GetBranchHangul(Chart.YearBranch);
                case ESajuPosition.MonthBranch: return SajuUi.GetBranchHangul(Chart.MonthBranch);
                case ESajuPosition.DayBranch: return SajuUi.GetBranchHangul(Chart.DayBranch);
                default: return SajuUi.GetBranchHangul(Chart.HourBranch);
            }
        }
    }
}
