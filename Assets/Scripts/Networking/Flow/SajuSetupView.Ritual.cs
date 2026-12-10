using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    // Sozi ritual on the input page: the date is written on paper that burns into the day pillar (DEC-191).
    // Built at runtime over the scene's input page so LV_MainMenu is not edited; without DA_SajuRitual the old dropdowns stay.
    public sealed partial class SajuSetupView
    {
        private SajuSoziPaper Sozi;
        private SajuEmberField SoziEmbers;
        private SajuRitualSequence Ritual;
        private TMP_Text SoziInvalidText;
        private ulong RitualChart;
        private string PendingWhyLine = string.Empty;
        private IntroUiData SkipHintSource;
        private UiCommonData SkipHintCommon;
        private TMP_FontAsset SkipHintFont;

        private SajuRitualData RitualData => UiData != null ? UiData.Ritual : null;

        // The skip hint matches the intro dialogue's, so it reads the intro's spot and wording (DEC-194).
        public void UseSkipHint(IntroUiData Source, UiCommonData Common, TMP_FontAsset Font)
        {
            SkipHintSource = Source;
            SkipHintCommon = Common;
            SkipHintFont = Font;
        }

        private void BuildSozi()
        {
            SajuRitualData Data = RitualData;
            if (Data == null || InputPage == null || Sozi != null) return;

            RectTransform Stage = (RectTransform)InputPage.transform;
            if (YearDropdown != null && YearDropdown.transform.parent != null) YearDropdown.transform.parent.gameObject.SetActive(false);
            // The header divider would run behind the paper.
            Transform Divider = Stage.Find("Divider");
            if (Divider != null) Divider.gameObject.SetActive(false);
            CenterText(InputEyebrowText, Data.EyebrowSize, Data.EyebrowPosition);
            CenterText(InputTitleText, Data.TitleSize, Data.TitlePosition);
            CenterText(InputGuideText, Data.GuideSize, Data.GuidePosition);
            SetText(InputGuideText, Data.Guide);
            SoziInvalidText = FlowUiParts.Text(Stage, "SoziInvalid", Data.InvalidDate, Data.GuideSize, Data.InvalidColor, Data.HanjaFont,
                new Vector2(Data.PaperHeight * 1.6f, Data.GuideSize * 1.6f), Data.InvalidPosition);

            if (SubmitButton != null) FlowUiParts.PlaceCentered((RectTransform)SubmitButton.transform, Data.SubmitSize, Data.SubmitPosition);
            PlaceTextButton(RandomButton, Data, Data.RandomPosition);
            PlaceTextButton(BackButton, Data, Data.BackPosition);

            Sozi = new SajuSoziPaper(Stage, Data, OnSubmitBirthDate);
            SoziEmbers = new SajuEmberField(Stage, Data, Random.Next());
            // On the panel itself, not the fitted input page, so it sits in the screen corner like the intro's.
            SkipHintWidget SkipHint = SkipHintSource != null ? new SkipHintWidget((RectTransform)transform, SkipHintSource, SkipHintCommon, SkipHintFont) : null;
            Ritual = new SajuRitualSequence(Stage, Data, UiData, Sozi, SoziEmbers, Sfx, SkipHint, OnRitualFinished);
            ResetSozi();
        }

        private void ResetSozi()
        {
            PendingWhyLine = string.Empty;
            if (Sozi == null) return;
            Ritual.Stop();
            Sozi.ResetPaper();
            SetSoziControlsVisible(true);
            if (SoziInvalidText != null) SoziInvalidText.gameObject.SetActive(false);
            if (Application.isPlaying && isActiveAndEnabled) Sozi.Focus(ESoziField.Year);
        }

        private void StopSozi()
        {
            if (Ritual != null) Ritual.Stop();
        }

        private void TickSozi(float Now)
        {
            if (Sozi == null) return;
            if (Ritual.bRunning) Ritual.Tick(Now, Time.unscaledDeltaTime);
            else Sozi.Tick(Now);
        }

        private bool TrySubmitSozi()
        {
            if (Sozi == null) return false;
            if (Ritual.bRunning) return true;

            ESoziField Invalid = Sozi.Validate(MinYearValue, MaxYearValue, out int Year, out int Month, out int Day);
            if (Invalid != ESoziField.None)
            {
                if (SoziInvalidText != null) SoziInvalidText.gameObject.SetActive(true);
                if (InputGuideText != null) InputGuideText.gameObject.SetActive(false);
                Sozi.FlashInvalid(Invalid, Time.unscaledTime);
                PlayClip(RitualData.InvalidClip);
                return true;
            }

            // The date only becomes the day pillar and one line of text on this screen; it is not stored (DEC-059 ⑤).
            int DayPillar = SajuChartRules.ComputeDaySexagenaryIndex(Year, Month, Day);
            FSajuChart Chart = SajuChartRules.GenerateWithDayPillar(Random, DayPillar);
            StartRitual(Chart, false, string.Format(RitualData.DateFormat, Year, Month, Day));
            return true;
        }

        private bool TryFateSozi()
        {
            if (Sozi == null) return false;
            if (Ritual.bRunning) return true;
            Sozi.ClearDigits();
            StartRitual(SajuChartRules.Generate(Random), true, RitualData.FateDate);
            return true;
        }

        private void StartRitual(in FSajuChart Chart, bool bFate, string DateText)
        {
            RitualChart = SajuChartRules.Pack(Chart, !bFate);
            PendingWhyLine = BuildWhyLine(Chart, DateText);
            SetSoziControlsVisible(false);
            if (SoziInvalidText != null) SoziInvalidText.gameObject.SetActive(false);
            Ritual.Play(Chart, bFate, Time.unscaledTime);
        }

        private void OnRitualFinished()
        {
            ShowResult(RitualChart);
        }

        private string BuildWhyLine(in FSajuChart Chart, string DateText)
        {
            SajuRitualData Data = RitualData;
            EFiveElement DayMaster = Chart.DayMasterElement;
            string Line = string.Format(Data.WhyLineFormat, DateText, UiData.GetStemHanja(Chart.DayStem) + UiData.GetBranchHanja(Chart.DayBranch),
                UiData.GetStemHanja(Chart.DayStem), UiData.GetElementHanja(DayMaster), UiData.GetSkillName(DayMaster));
            return $"<size={Data.WhyLineSizePercent}%><color=#{ColorUtility.ToHtmlStringRGBA(Data.WhyLineColor)}>{Line}</color></size>\n";
        }

        private string WithWhyLine(string Body)
        {
            return string.IsNullOrEmpty(PendingWhyLine) ? Body : PendingWhyLine + Body;
        }

        private void SetSoziControlsVisible(bool bVisible)
        {
            if (SubmitButton != null) SubmitButton.gameObject.SetActive(bVisible);
            if (RandomButton != null) RandomButton.gameObject.SetActive(bVisible);
            if (BackButton != null) BackButton.gameObject.SetActive(bVisible);
            if (InputGuideText != null) InputGuideText.gameObject.SetActive(bVisible);
            Sozi.SetInputEnabled(bVisible);
        }

        private static void CenterText(TMP_Text Target, float Size, Vector2 Position)
        {
            if (Target == null) return;
            Target.fontSize = Size;
            Target.alignment = TextAlignmentOptions.Center;
            Target.textWrappingMode = TextWrappingModes.NoWrap;
            FlowUiParts.PlaceCentered(Target.rectTransform, new Vector2(1600f, Size * 1.6f), Position);
        }

        private static void PlaceTextButton(Button Target, SajuRitualData Data, Vector2 Position)
        {
            if (Target == null) return;
            FlowUiParts.TextButton(Target, null, null, Data.SecondaryButtonSize, Data.SecondaryColor, Data.SecondaryHoverColor, Data.SecondaryColor * 0.5f);
            TMP_Text Label = Target.GetComponentInChildren<TMP_Text>(true);
            float Width = Label != null ? Label.GetPreferredValues(Label.text).x + Data.SecondaryButtonSize : 200f;
            FlowUiParts.PlaceCentered((RectTransform)Target.transform, new Vector2(Width, Data.SecondaryButtonSize * 1.8f), Position);
        }

        private void OnDestroy()
        {
            if (Sozi != null) Sozi.Dispose();
        }
    }
}
