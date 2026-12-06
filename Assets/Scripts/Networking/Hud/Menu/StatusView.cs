using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    // Esc menu → 스테이터스 (UI 명세서 11장): my chart and the partner's side by side; partner stamina is hidden (2026-12-06 decision).
    public sealed class StatusView
    {
        public readonly RectTransform Root;
        private readonly StatusColumn Mine;
        private readonly StatusColumn Partner;

        public StatusView(RectTransform Parent, GameMenuData Data, SajuUiData SajuUi, TMP_FontAsset Font)
        {
            Root = HudWidgets.CreateStretchRect(Parent, "Status");
            HudWidgets.AddImage(Root, Data.StatusBackColor).raycastTarget = true;
            Mine = new StatusColumn(Root, "Mine", -Data.ColumnCenterOffset, false, Data.MyTitle, true, Data, SajuUi, Font);
            Partner = new StatusColumn(Root, "Partner", Data.ColumnCenterOffset, true, Data.PartnerTitle, false, Data, SajuUi, Font);
            Root.gameObject.SetActive(false);
        }

        public bool bOpen => Root.gameObject.activeSelf;
        public RectTransform PartnerColumn => Partner.Root;

        public void SetOpen(bool bOpen)
        {
            if (Root.gameObject.activeSelf != bOpen) Root.gameObject.SetActive(bOpen);
        }

        public void Refresh(NetworkPlayer Local, NetworkPlayer PartnerPlayer)
        {
            Mine.Refresh(Local);
            Partner.Refresh(PartnerPlayer);
        }

        // Dark part = multiplier without accessories, light part = what accessories add; a loss just shortens the dark part.
        public static void SplitBar(float Base, float Total, float Max, out float BaseRatio, out float TotalRatio)
        {
            float SafeMax = Max > 0f ? Max : 1f;
            BaseRatio = Mathf.Clamp01(Mathf.Min(Base, Total) / SafeMax);
            TotalRatio = Mathf.Clamp01(Total / SafeMax);
            if (TotalRatio < BaseRatio) TotalRatio = BaseRatio;
        }

        private sealed class StatusColumn
        {
            private const float HeaderTop = 58f;
            private const float GlyphTop = 110f;
            private const float GlyphGap = 12f;
            private const float WeaponGap = 28f;
            private const float SlotTop = 290f;
            private const float HealthTop = 410f;
            private const float StaminaTop = 455f;
            private const float RowsTop = 520f;
            private const float LabelWidth = 64f;
            private const float ValueWidth = 72f;
            private const float Outline = 3f;
            private static readonly ESajuPosition[] GlyphOrder =
            {
                ESajuPosition.HourStem, ESajuPosition.DayStem, ESajuPosition.MonthStem, ESajuPosition.YearStem,
                ESajuPosition.HourBranch, ESajuPosition.DayBranch, ESajuPosition.MonthBranch, ESajuPosition.YearBranch
            };

            public readonly RectTransform Root;
            private readonly GameMenuData Data;
            private readonly SajuUiData SajuUi;
            private readonly bool bMirror;
            private readonly bool bShowStamina;
            private readonly float Width;
            private readonly RectTransform Body;
            private readonly TextMeshProUGUI Header;
            private readonly TextMeshProUGUI EmptyText;
            private readonly TextMeshProUGUI[] Glyphs = new TextMeshProUGUI[8];
            private readonly TextMeshProUGUI[] Readings = new TextMeshProUGUI[8];
            private readonly TextMeshProUGUI WeaponText;
            private readonly Image[] SlotIcons = new Image[5];
            private readonly TextMeshProUGUI[] SlotTexts = new TextMeshProUGUI[5];
            private readonly RectTransform HealthFill;
            private readonly RectTransform StaminaFill;
            private readonly RectTransform[] BaseFills;
            private readonly RectTransform[] BonusFills;
            private readonly GameObject[] Outlines;
            private readonly TextMeshProUGUI[] Values;

            public StatusColumn(RectTransform Parent, string Name, float CenterX, bool bInMirror, string Title, bool bInShowStamina,
                GameMenuData InData, SajuUiData InSajuUi, TMP_FontAsset Font)
            {
                Data = InData;
                SajuUi = InSajuUi;
                bMirror = bInMirror;
                bShowStamina = bInShowStamina;
                Width = Data.ColumnSize.x;
                Vector2 Top = new Vector2(0.5f, 1f);
                Root = HudWidgets.CreateRect(Parent, Name, Top, Top, Top, new Vector2(CenterX, -Data.ColumnTop), Data.ColumnSize);

                TextAlignmentOptions Align = bMirror ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;
                Set(Text(Root, "Title", 0f, 0f, Width, 50f, Data.TitleFontSize, Data.TitleColor, Align, Font, true), Title);
                EmptyText = Text(Root, "Empty", 0f, 300f, Width, 60f, Data.BodyFontSize, Data.BodyColor, TextAlignmentOptions.Center, Font, false);
                Set(EmptyText, Data.NoPartnerText);

                Body = HudWidgets.CreateStretchRect(Root, "Body");
                Header = Text(Body, "Header", 0f, HeaderTop, Width, 30f, Data.BodyFontSize, Data.BodyColor, Align, Font, false);

                float G = Data.GlyphSize;
                float GlyphsWidth = G * 4f + GlyphGap * 3f;
                float WeaponSize = Data.SlotSize + 6f;
                float GlyphX = bMirror ? Width - GlyphsWidth : 0f;
                for (int I = 0; I < 8; I++)
                {
                    RectTransform Cell = Box(Body, "Glyph" + I, GlyphX + (I % 4) * (G + GlyphGap), GlyphTop + (I / 4) * (G + GlyphGap), G, G);
                    Glyphs[I] = HudWidgets.CreateLabel(Cell, "Hanja", Data.GlyphFontSize, Data.TitleColor, TextAlignmentOptions.Center, 0f);
                    Readings[I] = HudWidgets.CreateLabel(Cell, "Reading", Data.GlyphReadingFontSize, Data.BodyColor, TextAlignmentOptions.BottomRight, 4f);
                    SetFont(Glyphs[I], Font);
                    SetFont(Readings[I], Font);
                }

                float WeaponX = bMirror ? GlyphX - WeaponGap - WeaponSize : GlyphX + GlyphsWidth + WeaponGap;
                RectTransform Weapon = Box(Body, "Weapon", WeaponX, GlyphTop + (G * 2f + GlyphGap - WeaponSize) * 0.5f, WeaponSize, WeaponSize);
                WeaponText = HudWidgets.CreateLabel(Weapon, "Name", Data.BodyFontSize * 0.8f, Data.TitleColor, TextAlignmentOptions.Center, 4f);
                SetFont(WeaponText, Font);

                float SlotGap = (Width - Data.SlotSize * 5f) / 4f;
                for (int I = 0; I < 5; I++)
                {
                    RectTransform Slot = Box(Body, "Accessory" + I, I * (Data.SlotSize + SlotGap), SlotTop, Data.SlotSize, Data.SlotSize);
                    SlotIcons[I] = HudWidgets.AddImage(HudWidgets.CreateStretchRect(Slot, "Icon"), Color.white);
                    SlotIcons[I].preserveAspect = true;
                    SlotTexts[I] = HudWidgets.CreateLabel(Slot, "Name", Data.GlyphReadingFontSize, Data.BodyColor, TextAlignmentOptions.Center, 4f);
                    if (SlotTexts[I] != null) SlotTexts[I].textWrappingMode = TextWrappingModes.Normal;
                    SetFont(SlotTexts[I], Font);
                }

                HealthFill = Gauge(Body, "Health", HealthTop, Data.HealthLabel, Data.HealthColor, Font);
                StaminaFill = bShowStamina ? Gauge(Body, "Stamina", StaminaTop, Data.StaminaLabel, Data.StaminaColor, Font) : null;

                int Rows = Data.RowOrder != null ? Data.RowOrder.Length : 0;
                BaseFills = new RectTransform[Rows];
                BonusFills = new RectTransform[Rows];
                Outlines = new GameObject[Rows];
                Values = new TextMeshProUGUI[Rows];
                float BarX = LabelWidth;
                float BarWidth = Width - LabelWidth - ValueWidth;
                for (int I = 0; I < Rows; I++)
                {
                    EFiveElement Element = Data.RowOrder[I];
                    Color ElementColor = SajuUi != null ? SajuUi.GetGlyphColor(Element) : Data.TitleColor;
                    float Y = RowsTop + I * Data.RowHeight;
                    float BarY = Y + (Data.RowHeight - Data.BarHeight) * 0.5f;
                    TextMeshProUGUI Label = Text(Body, "Element" + I, 0f, Y, LabelWidth, Data.RowHeight, Data.BodyFontSize, ElementColor, TextAlignmentOptions.MidlineLeft, Font, true);
                    Set(Label, SajuUi != null ? SajuUi.GetElementHanja(Element) : Element.ToString());

                    RectTransform OutlineRect = HudWidgets.CreateTopLeftRect(Body, "Primary" + I, new Vector2(BarX - Outline, -(BarY - Outline)), new Vector2(BarWidth + Outline * 2f, Data.BarHeight + Outline * 2f));
                    HudWidgets.AddImage(OutlineRect, Data.PrimaryOutlineColor);
                    Outlines[I] = OutlineRect.gameObject;

                    RectTransform Bar = HudWidgets.CreateTopLeftRect(Body, "Bar" + I, new Vector2(BarX, -BarY), new Vector2(BarWidth, Data.BarHeight));
                    HudWidgets.AddImage(Bar, Data.BarBackColor);
                    BonusFills[I] = Fill(Bar, "Bonus", new Color(ElementColor.r, ElementColor.g, ElementColor.b, Data.BonusAlpha));
                    BaseFills[I] = Fill(Bar, "Base", ElementColor);
                    Values[I] = Text(Body, "Value" + I, Width - ValueWidth + 8f, Y, ValueWidth - 8f, Data.RowHeight, Data.BodyFontSize, ElementColor, TextAlignmentOptions.MidlineLeft, Font, false);
                }
            }

            public void Refresh(NetworkPlayer Player)
            {
                bool bPresent = Player != null && Player.IsSpawned && Player.CombatController != null && Player.TryGetSajuChart(out _, out _);
                if (Body.gameObject.activeSelf != bPresent) Body.gameObject.SetActive(bPresent);
                if (EmptyText != null && EmptyText.gameObject.activeSelf == bPresent) EmptyText.gameObject.SetActive(!bPresent);
                if (!bPresent) return;

                Player.TryGetSajuChart(out FSajuChart Chart, out _);
                EPlayerSkill Primary = Player.PrimarySkill;
                EFiveElement PrimaryElement = FindElement(Primary);
                if (SajuUi != null)
                {
                    string Element = Colored(SajuUi.GetElementHanja(Chart.DayMasterElement), SajuUi.GetGlyphColor(Chart.DayMasterElement));
                    string Skill = Colored(SajuUi.GetSkillName(PrimaryElement), SajuUi.GetGlyphColor(PrimaryElement));
                    Set(Header, string.Format(Data.HeaderFormat, Element, Skill));
                }

                for (int I = 0; I < 8; I++) FillGlyph(I, Chart, GlyphOrder[I]);

                PartyInventory Inventory = PartyInventory.Instance;
                ItemData Weapon = null;
                if (Inventory != null) Inventory.TryGetItem(Player.EquippedItemId, out Weapon);
                Set(WeaponText, Weapon != null ? Weapon.DisplayName : string.Empty);
                for (int I = 0; I < 5; I++)
                {
                    ItemData Item = null;
                    int Id = Player.GetAccessoryAt(I);
                    if (Id > 0 && Inventory != null) Inventory.TryGetItem(Id, out Item);
                    SlotIcons[I].sprite = Item != null ? Item.Icon : null;
                    SlotIcons[I].enabled = Item != null && Item.Icon != null;
                    Set(SlotTexts[I], Item != null && Item.Icon == null ? Item.DisplayName : string.Empty);
                }

                FPlayerCombatConfig Config = Player.CombatController.CombatConfig;
                SetRatio(HealthFill, Config.MaxHealth > 0f ? Player.Health.Value / Config.MaxHealth : 0f);
                if (StaminaFill != null) SetRatio(StaminaFill, Config.MaxStamina > 0f ? Player.CombatController.Stamina / Config.MaxStamina : 0f);

                Player.TryGetSkillMultipliersWith(default, out FFiveElementValues Base);
                Player.TryGetSkillMultipliersWith(Player.CombatController.ItemStats.QiLetters, out FFiveElementValues Total);
                for (int I = 0; I < Values.Length; I++)
                {
                    EFiveElement Element = Data.RowOrder[I];
                    float B = Base.Get(Element);
                    float T = Total.Get(Element);
                    SplitBar(B, T, Data.MultiplierBarMax, out float BaseRatio, out float TotalRatio);
                    BaseFills[I].anchorMax = new Vector2(BaseRatio, 1f);
                    BonusFills[I].anchorMin = new Vector2(BaseRatio, 0f);
                    BonusFills[I].anchorMax = new Vector2(TotalRatio, 1f);
                    Outlines[I].SetActive(Element == PrimaryElement);
                    Set(Values[I], T.ToString(Data.MultiplierFormat));
                }
            }

            private void FillGlyph(int Index, in FSajuChart Chart, ESajuPosition Position)
            {
                if (Glyphs[Index] == null || SajuUi == null) return;
                string Hanja;
                string Hangul;
                switch (Position)
                {
                    case ESajuPosition.YearStem: Hanja = SajuUi.GetStemHanja(Chart.YearStem); Hangul = SajuUi.GetStemHangul(Chart.YearStem); break;
                    case ESajuPosition.MonthStem: Hanja = SajuUi.GetStemHanja(Chart.MonthStem); Hangul = SajuUi.GetStemHangul(Chart.MonthStem); break;
                    case ESajuPosition.DayStem: Hanja = SajuUi.GetStemHanja(Chart.DayStem); Hangul = SajuUi.GetStemHangul(Chart.DayStem); break;
                    case ESajuPosition.HourStem: Hanja = SajuUi.GetStemHanja(Chart.HourStem); Hangul = SajuUi.GetStemHangul(Chart.HourStem); break;
                    case ESajuPosition.YearBranch: Hanja = SajuUi.GetBranchHanja(Chart.YearBranch); Hangul = SajuUi.GetBranchHangul(Chart.YearBranch); break;
                    case ESajuPosition.MonthBranch: Hanja = SajuUi.GetBranchHanja(Chart.MonthBranch); Hangul = SajuUi.GetBranchHangul(Chart.MonthBranch); break;
                    case ESajuPosition.DayBranch: Hanja = SajuUi.GetBranchHanja(Chart.DayBranch); Hangul = SajuUi.GetBranchHangul(Chart.DayBranch); break;
                    default: Hanja = SajuUi.GetBranchHanja(Chart.HourBranch); Hangul = SajuUi.GetBranchHangul(Chart.HourBranch); break;
                }

                Glyphs[Index].text = Hanja;
                Glyphs[Index].color = SajuUi.GetGlyphColor(Chart.GetElementAt(Position));
                Set(Readings[Index], Hangul);
            }

            private static EFiveElement FindElement(EPlayerSkill Skill)
            {
                for (EFiveElement E = EFiveElement.Wood; E <= EFiveElement.Water; E++)
                {
                    if (SajuRules.GetPrimarySkill(E) == Skill) return E;
                }

                return EFiveElement.None;
            }

            private static string Colored(string Value, Color InColor) => "<color=#" + ColorUtility.ToHtmlStringRGB(InColor) + ">" + Value + "</color>";

            private static void SetRatio(RectTransform FillRect, float Ratio) => FillRect.anchorMax = new Vector2(Mathf.Clamp01(Ratio), 1f);

            private RectTransform Gauge(RectTransform Parent, string Name, float Y, string Label, Color FillColor, TMP_FontAsset Font)
            {
                Set(Text(Parent, Name + "Label", 0f, Y, LabelWidth, Data.BarHeight + 8f, Data.BodyFontSize, Data.TitleColor, TextAlignmentOptions.MidlineLeft, Font, false), Label);
                RectTransform Bar = HudWidgets.CreateTopLeftRect(Parent, Name, new Vector2(LabelWidth, -(Y + 4f)), new Vector2(Width - LabelWidth - ValueWidth, Data.BarHeight));
                HudWidgets.AddImage(Bar, Data.BarBackColor);
                return Fill(Bar, "Fill", FillColor);
            }

            private static RectTransform Fill(RectTransform Bar, string Name, Color FillColor)
            {
                RectTransform Rect = HudWidgets.CreateStretchRect(Bar, Name);
                Rect.anchorMax = new Vector2(0f, 1f);
                HudWidgets.AddImage(Rect, FillColor);
                return Rect;
            }

            private RectTransform Box(RectTransform Parent, string Name, float X, float Y, float W, float H)
            {
                RectTransform Frame = HudWidgets.CreateTopLeftRect(Parent, Name, new Vector2(X, -Y), new Vector2(W, H));
                HudWidgets.AddImage(Frame, Data.LineColor);
                RectTransform Inner = HudWidgets.CreateStretchRect(Frame, "Inner");
                Inner.offsetMin = new Vector2(2f, 2f);
                Inner.offsetMax = new Vector2(-2f, -2f);
                HudWidgets.AddImage(Inner, Data.SlotBackColor);
                return Inner;
            }

            private static TextMeshProUGUI Text(RectTransform Parent, string Name, float X, float Y, float W, float H, float Size, Color InColor,
                TextAlignmentOptions Align, TMP_FontAsset Font, bool bBold)
            {
                TextMeshProUGUI Label = HudWidgets.AddText(HudWidgets.CreateTopLeftRect(Parent, Name, new Vector2(X, -Y), new Vector2(W, H)), Size, InColor, Align, 0f);
                SetFont(Label, Font);
                if (Label != null && bBold) Label.fontStyle = FontStyles.Bold;
                return Label;
            }

            private static void Set(TextMeshProUGUI Label, string Value)
            {
                if (Label != null) Label.text = Value;
            }

            private static void SetFont(TextMeshProUGUI Label, TMP_FontAsset Font)
            {
                if (Label != null && Font != null) Label.font = Font;
            }
        }
    }
}
