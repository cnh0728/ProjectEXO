using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using TMPro;
using UnityEngine;

namespace ProjectEXO.Networking.Flow
{
    public sealed partial class SajuSetupView
    {
        private void ShowResult(ulong Packed)
        {
            if (!SajuChartRules.TryUnpack(Packed, out FSajuChart Chart, out bool bBirthDayPillar))
            {
                ShowInput();
                return;
            }

            PendingChart = Packed;
            InputPage.SetActive(false);
            ResultPage.SetActive(true);
            if (UiData == null)
            {
                return;
            }

            EFiveElement DayMaster = Chart.DayMasterElement;
            SetText(DayMasterText, WithWhyLine(string.Format(UiData.DayMasterFormat, UiData.GetStemHanja(Chart.DayStem), UiData.GetStemHangul(Chart.DayStem),
                UiData.GetElementName(DayMaster), UiData.GetSkillName(DayMaster))));

            // 화면 순서: 시주 / 일주 / 월주 / 연주
            FillPillar(0, Chart.HourStem, Chart.HourBranch);
            FillPillar(1, Chart.DayStem, Chart.DayBranch);
            FillPillar(2, Chart.MonthStem, Chart.MonthBranch);
            FillPillar(3, Chart.YearStem, Chart.YearBranch);
            SetText(DayPillarTagText, DayPillarTagFor(bBirthDayPillar));
            if (DayMasterChipText != null)
            {
                DayMasterChipText.text = UiData.GetElementHanja(DayMaster);
                DayMasterChipText.color = UiData.GetGlyphColor(DayMaster);
            }

            FillElementChart(Chart, DayMaster);
            ApplyResultLayout();
        }

        private void FillElementChart(in FSajuChart Chart, EFiveElement DayMaster)
        {
            FFiveElementValues Multipliers = SajuStat != null ? SajuStat.Compute(ESajuStatKind.SkillDamageMultiplier, Chart) : default;
            for (int I = 0; I < RadarChartGraphic.AxisCount; I++)
            {
                EFiveElement Element = (EFiveElement)((int)EFiveElement.Wood + I);
                int Count = SajuChartRules.CountElement(Chart, Element);
                float Multiplier = Multipliers.Get(Element);
                bool bPrimary = Element == DayMaster;
                RadarValues[I] = Mathf.Clamp01((float)Count / Mathf.Max(1, UiData.RadarAxisMax));
                RadarDotColors[I] = UiData.GetGlyphColor(Element);
                FAxisLabelWidgets Label = I < AxisLabels.Length ? AxisLabels[I] : null;
                if (Label == null)
                {
                    continue;
                }

                Color ElementColor = UiData.GetGlyphColor(Element);
                float Scale = bPrimary ? UiData.PrimaryLabelScale : 1f;
                if (Label.Name != null)
                {
                    Label.Name.text = string.Format(UiData.AxisLabelFormat, UiData.GetElementHanja(Element), UiData.GetElementHangul(Element), UiData.GetSkillName(Element), Count);
                    Label.Name.color = WithAlpha(ElementColor, Count == 0 ? UiData.AbsentElementAlpha : 1f);
                    Label.Name.fontStyle = bPrimary ? FontStyles.Bold : FontStyles.Normal;
                    Label.Name.fontSize = AxisNameBaseSizes[I] * Scale;
                }

                if (Label.Multiplier != null)
                {
                    string Number = string.Format(UiData.MultiplierFormat, Multiplier);
                    Label.Multiplier.text = bPrimary ? string.Format(UiData.PrimaryMultiplierFormat, Number) : Number;
                    Label.Multiplier.color = WithAlpha(ElementColor, Multiplier < 1f ? UiData.WeakMultiplierAlpha : 1f);
                    Label.Multiplier.fontStyle = bPrimary ? FontStyles.Bold : FontStyles.Normal;
                    Label.Multiplier.fontSize = AxisMultiplierBaseSizes[I] * Scale;
                }
            }

            if (Radar != null)
            {
                // 면·테두리는 특정 오행 색을 쓰지 않는다. 오행 색은 꼭짓점 점과 라벨에만.
                Radar.SetData(RadarValues, RadarDotColors, UiData.RadarFillColor, UiData.RadarOutlineColor);
                // 플레이 중에는 창이 다 드러난 뒤 펼친다. 편집 모드(렌더 확인·측정)에서는 바로 다 펼친 모습.
                bool bAnimate = Application.isPlaying && UiData.RadarUnfoldSeconds > 0f;
                Radar.Progress = bAnimate ? 0f : 1f;
                bRadarPending = bAnimate;
                RadarStartedAt = -1f;
            }
        }

        private static Color WithAlpha(Color Source, float Alpha)
        {
            return new Color(Source.r, Source.g, Source.b, Source.a * Alpha);
        }

        private void ApplyResultLayout()
        {
            if (ResultPageRect == null || ResultBlocks == null)
            {
                return;
            }

            Rect Canvas = ((RectTransform)transform).rect;
            if (Canvas.width <= 0f || Canvas.height <= 0f)
            {
                return;
            }

            bool bNarrow = Canvas.width < NarrowBelowCanvasWidth;
            Vector2 PageSize = bNarrow ? NarrowPageSize : WidePageSize;
            ResultPageRect.sizeDelta = PageSize;
            for (int I = 0; I < ResultBlocks.Length; I++)
            {
                FResultBlock Block = ResultBlocks[I];
                if (Block != null && Block.Root != null)
                {
                    Block.Root.anchoredPosition = bNarrow ? Block.NarrowPosition : Block.WidePosition;
                }
            }

            float Fit = Mathf.Min(1f, (Canvas.width - PageMargin.x * 2f) / PageSize.x, (Canvas.height - PageMargin.y * 2f) / PageSize.y);
            Fit = Mathf.Max(0.1f, Fit);
            ResultPageRect.localScale = new Vector3(Fit, Fit, 1f);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled && ResultPage != null && ResultPage.activeSelf)
            {
                ApplyResultLayout();
            }
        }

        private void FillPillar(int Index, EHeavenlyStem Stem, EEarthlyBranch Branch)
        {
            if (Index >= Pillars.Length || Pillars[Index] == null)
            {
                return;
            }

            FillGlyph(Pillars[Index].Stem, UiData.GetStemHanja(Stem), UiData.GetStemHangul(Stem), SajuRules.GetElement(Stem));
            FillGlyph(Pillars[Index].Branch, UiData.GetBranchHanja(Branch), UiData.GetBranchHangul(Branch), SajuChartRules.GetElement(Branch));
        }

        private void FillGlyph(FGlyphWidgets Glyph, string Hanja, string Hangul, EFiveElement Element)
        {
            if (Glyph == null)
            {
                return;
            }

            Color ElementColor = UiData.GetGlyphColor(Element);
            if (Glyph.Hanja != null)
            {
                Glyph.Hanja.text = Hanja;
                Glyph.Hanja.color = ElementColor;
            }

            // 색만으로 구분하지 않도록 오행 이름을 항상 같이 적는다
            SetText(Glyph.Reading, string.Format(UiData.GlyphReadingFormat, Hangul, UiData.GetElementName(Element)));
            if (Glyph.Reading != null) Glyph.Reading.color = ElementColor;
        }
    }
}
