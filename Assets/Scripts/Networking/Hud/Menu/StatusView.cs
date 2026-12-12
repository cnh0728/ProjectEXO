using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    // Esc menu → 스테이터스 (UI 명세서 11장): my panel and the partner's panel side by side, partner glyphs and weapon mirrored.
    public sealed class StatusView
    {
        public readonly RectTransform Root;
        private readonly GameMenuData Data;
        private readonly CanvasGroup Group;
        private readonly Image Dim;
        private readonly StatusPanel Mine;
        private readonly StatusPanel Partner;

        public StatusView(RectTransform Parent, GameMenuData InData, SajuUiData SajuUi, TMP_FontAsset Font)
        {
            Data = InData;
            Root = HudWidgets.CreateStretchRect(Parent, "Status");
            Group = Root.gameObject.AddComponent<CanvasGroup>();
            Dim = HudWidgets.AddImage(HudWidgets.CreateStretchRect(Root, "Dim"), Data.StatusDimColor);
            Dim.raycastTarget = true;
            Mine = new StatusPanel(Root, "Mine", Data.MyPanelPosition, false, Data.MyTitle, Data, SajuUi, Font);
            Partner = new StatusPanel(Root, "Partner", Data.PartnerPanelPosition, true, Data.PartnerTitle, Data, SajuUi, Font);
            Root.gameObject.SetActive(false);
        }

        public bool bOpen => Root.gameObject.activeSelf;
        public RectTransform PartnerColumn => Partner.Root;

        public void SetOpen(bool bOpen)
        {
            if (Root.gameObject.activeSelf != bOpen) Root.gameObject.SetActive(bOpen);
        }

        // In combat the screen stays see-through so the fight is still readable (UI 명세서 11-1 STS_S02).
        public void SetCombat(bool bCombat)
        {
            if (Dim.enabled == bCombat) Dim.enabled = !bCombat;
            Group.alpha = bCombat ? Data.StatusCombatAlpha : 1f;
        }

        public void Refresh(NetworkPlayer Local, NetworkPlayer PartnerPlayer, float Now)
        {
            Mine.Refresh(Local, Now);
            Partner.Refresh(PartnerPlayer, Now);
        }

        public void Tick(float Now)
        {
            Mine.Tick(Now);
            Partner.Tick(Now);
        }

        private sealed class StatusPanel
        {
            public readonly RectTransform Root;
            private readonly GameMenuData Data;
            private readonly SajuUiData SajuUi;
            private readonly CanvasGroup BodyGroup;
            private readonly TextMeshProUGUI Header;
            private readonly TextMeshProUGUI DownedTag;
            private readonly TextMeshProUGUI EmptyText;
            private readonly SajuSummaryWidget Summary;
            private readonly RectTransform HealthFill;
            private readonly RectTransform StaminaFill;
            private readonly TextMeshProUGUI HealthValue;
            private readonly TextMeshProUGUI StaminaValue;
            private FBrushBarStyle Brush => Data.PanelStyle.Brush;
            private bool bHadPlayer;

            public StatusPanel(RectTransform Parent, string Name, Vector2 Position, bool bMirror, string Title, GameMenuData InData, SajuUiData InSajuUi, TMP_FontAsset Font)
            {
                Data = InData;
                SajuUi = InSajuUi;
                Vector2 Size = Data.PanelSize;
                Root = HudWidgets.CreateTopLeftRect(Parent, Name, new Vector2(Position.x, -Position.y), Size);
                TextAlignmentOptions Align = bMirror ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;

                TextMeshProUGUI TitleText = Text(Root, "Title", 0f, Size.x, Data.TitleHeight, Data.TitleFontSize, Data.TitleColor, Align, Font);
                Set(TitleText, Title);
                DownedTag = Text(Root, "DownedTag", 0f, Size.x, Data.TitleHeight, Data.BodyFontSize, Data.DownedTagColor, bMirror ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.MidlineRight, Font);
                Set(DownedTag, Data.DownedTag);
                Show(DownedTag, false);

                RectTransform Body = HudWidgets.CreateStretchRect(Root, "Body");
                BodyGroup = Body.gameObject.AddComponent<CanvasGroup>();
                Header = Text(Body, "Header", Data.HeaderTop, Size.x, Data.HeaderHeight, Data.BodyFontSize, Data.BodyColor, Align, Font);
                Summary = new SajuSummaryWidget(Body, Data.PanelLayout, Data.PanelStyle, SajuUi, Font, bMirror, Size.x);

                RectTransform Box = HudWidgets.CreateTopLeftRect(Body, "Gauges", new Vector2(Data.GaugeBoxPosition.x, -Data.GaugeBoxPosition.y), Data.GaugeBoxSize);
                HudWidgets.AddImage(Box, Data.GaugeBoxColor);
                HealthFill = Gauge(Box, "Health", Data.HealthBarTop, Data.HealthBarSize, Data.HealthLabel, Data.HealthColor, Font, out HealthValue);
                StaminaFill = Gauge(Box, "Stamina", Data.StaminaBarTop, Data.StaminaBarSize, Data.StaminaLabel, Data.StaminaColor, Font, out StaminaValue);

                EmptyText = HudWidgets.CreateLabel(Root, "Empty", Data.BodyFontSize, Data.BodyColor, TextAlignmentOptions.Center, 0f);
                if (EmptyText != null && Font != null) EmptyText.font = Font;
                Set(EmptyText, Data.NoPartnerText);
            }

            public void Tick(float Now) => Summary.Tick(Now);

            public void Refresh(NetworkPlayer Player, float Now)
            {
                bool bPresent = Player != null && Player.IsSpawned;
                // UI 명세서 11-4 [TBD]: a partner who left keeps the last values greyed out (임시 결정).
                bool bShowBody = bPresent || bHadPlayer;
                bHadPlayer |= bPresent;
                Show(EmptyText, !bShowBody);
                if (BodyGroup.gameObject.activeSelf != bShowBody) BodyGroup.gameObject.SetActive(bShowBody);
                bool bDowned = bPresent && Player.bIsDead;
                Show(DownedTag, bDowned);
                BodyGroup.alpha = bPresent && !bDowned ? 1f : Data.DownedPanelAlpha;
                if (!bPresent) return;

                Summary.Refresh(Player, Now);
                if (SajuUi != null && Player.TryGetSajuChart(out FSajuChart Chart, out _))
                {
                    EFiveElement Day = Chart.DayMasterElement;
                    EFiveElement Primary = Summary.PrimaryElement;
                    string ElementText = Colored(SajuUi.GetElementHanja(Day), SajuUi.GetGlyphColor(Day));
                    string SkillText = Colored(SajuUi.GetSkillName(Primary), SajuUi.GetGlyphColor(Primary));
                    Set(Header, string.Format(Data.HeaderFormat, ElementText, SkillText));
                }

                if (Player.CombatController == null) return;
                FPlayerCombatConfig Config = Player.CombatController.CombatConfig;
                float Health = Mathf.Max(0f, Player.Health.Value);
                SetGauge(HealthFill, HealthValue, Data.HealthBarSize.x, Health, Config.MaxHealth);
                SetGauge(StaminaFill, StaminaValue, Data.StaminaBarSize.x, Player.StaminaRatio * Config.MaxStamina, Config.MaxStamina);
            }

            private void SetGauge(RectTransform Fill, TextMeshProUGUI Value, float BarWidth, float Current, float Max)
            {
                float Ratio = Max > 0f ? Mathf.Clamp01(Current / Max) : 0f;
                if (Brush.bEnabled) BrushBar.SetEnd(Fill, Ratio, BarWidth, Brush);
                else Fill.anchorMax = new Vector2(Ratio, 1f);
                Set(Value, string.Format(Data.GaugeValueFormat, Mathf.CeilToInt(Current), Mathf.RoundToInt(Max)));
            }

            private RectTransform Gauge(RectTransform Box, string Name, float Top, Vector2 BarSize, string Label, Color FillColor, TMP_FontAsset Font, out TextMeshProUGUI Value)
            {
                float LabelHeight = Mathf.Max(BarSize.y, Data.BodyFontSize * 1.3f);
                float LabelTop = Top + (BarSize.y - LabelHeight) * 0.5f;
                RectTransform LabelRect = HudWidgets.CreateTopLeftRect(Box, Name + "Label", new Vector2(0f, -LabelTop), new Vector2(Data.GaugeLabelWidth, LabelHeight));
                TextMeshProUGUI LabelText = HudWidgets.AddText(LabelRect, Data.BodyFontSize, Data.BodyColor, TextAlignmentOptions.Center, 0f);
                if (LabelText != null && Font != null) LabelText.font = Font;
                Set(LabelText, Label);

                RectTransform Track = HudWidgets.CreateTopLeftRect(Box, Name, new Vector2(Data.GaugeLabelWidth, -Top), BarSize);
                BrushBar.AddTrack(Track, Data.BarBackColor, Brush);
                RectTransform Fill = HudWidgets.CreateStretchRect(Track, "Fill");
                BrushBar.AddSliced(Fill, FillColor, Brush.FillSprite);
                Value = HudWidgets.CreateLabel(Track, "Value", Data.GaugeValueFontSize, Data.GaugeValueColor, TextAlignmentOptions.Center, 0f);
                if (Value != null && Font != null) Value.font = Font;
                return Fill;
            }

            private static TextMeshProUGUI Text(RectTransform Parent, string Name, float Top, float Width, float Height, float FontSize, Color Tint, TextAlignmentOptions Align, TMP_FontAsset Font)
            {
                RectTransform Rect = HudWidgets.CreateTopLeftRect(Parent, Name, new Vector2(0f, -Top), new Vector2(Width, Height));
                TextMeshProUGUI Result = HudWidgets.AddText(Rect, FontSize, Tint, Align, 0f);
                if (Result != null && Font != null) Result.font = Font;
                return Result;
            }

            private static string Colored(string Value, Color Tint) => "<color=#" + ColorUtility.ToHtmlStringRGBA(Tint) + ">" + Value + "</color>";

            private static void Set(TextMeshProUGUI Target, string Value)
            {
                if (Target != null && Target.text != Value) Target.text = Value;
            }

            private static void Show(TextMeshProUGUI Target, bool bShow)
            {
                if (Target != null && Target.enabled != bShow) Target.enabled = bShow;
            }
        }
    }
}
