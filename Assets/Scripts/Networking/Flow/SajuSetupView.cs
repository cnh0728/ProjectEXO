using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    // The birth date is used only to compute the day pillar and is never stored or sent (DEC-059 ⑤).
    public sealed partial class SajuSetupView : MonoBehaviour
    {
        [Serializable]
        public sealed class FGlyphWidgets
        {
            public TMP_Text Hanja;
            public TMP_Text Reading;
        }

        [Serializable]
        public sealed class FPillarWidgets
        {
            public TMP_Text Title;
            public FGlyphWidgets Stem = new FGlyphWidgets();
            public FGlyphWidgets Branch = new FGlyphWidgets();
        }

        [Serializable]
        public sealed class FAxisLabelWidgets
        {
            public TMP_Text Name;
            public TMP_Text Multiplier;
        }

        [Serializable]
        public sealed class FResultBlock
        {
            public RectTransform Root;
            public Vector2 WidePosition;
            public Vector2 NarrowPosition;
        }

        // Charts used to persist across runs; the key is cleared so an old value never comes back (DEC-190).
        private const string PrefLegacyConfirmedChart = "Saju.ConfirmedChart";
        private const int PillarCount = 4;

        [Header("데이터")]
        [SerializeField] private SajuUiData UiData;
        [Tooltip("명식 → 스킬 5종 피해 배율 수치 (DA_SajuStat). 전투가 쓰는 것과 같은 에셋이어야 화면 숫자와 실제 피해가 같다.")]
        [SerializeField] private SajuStatData SajuStat;

        [Header("공통")]
        [SerializeField] private CanvasGroup Group;
        [SerializeField] private AudioSource Sfx;

        [Header("입력 창")]
        [SerializeField] private GameObject InputPage;
        [SerializeField] private TMP_Text InputEyebrowText;
        [SerializeField] private TMP_Text InputTitleText;
        [SerializeField] private TMP_Text InputGuideText;
        [SerializeField] private TMP_Dropdown YearDropdown;
        [SerializeField] private TMP_Dropdown MonthDropdown;
        [SerializeField] private TMP_Dropdown DayDropdown;
        [SerializeField] private TMP_Text YearLabelText;
        [SerializeField] private TMP_Text MonthLabelText;
        [SerializeField] private TMP_Text DayLabelText;
        [SerializeField] private Button SubmitButton;
        [SerializeField] private Button RandomButton;
        [SerializeField] private Button BackButton;

        [Header("결과 창")]
        [SerializeField] private GameObject ResultPage;
        [SerializeField] private TMP_Text ResultEyebrowText;
        [SerializeField] private TMP_Text ResultTitleText;
        [SerializeField] private TMP_Text PillarSectionTitleText;
        [Tooltip("일간 오행 한자 한 글자 (오행 색).")]
        [SerializeField] private TMP_Text DayMasterChipText;
        [SerializeField] private TMP_Text DayMasterText;
        [Tooltip("화면 순서: 시주 / 일주 / 월주 / 연주 (기획안 4-8).")]
        [SerializeField] private FPillarWidgets[] Pillars = new FPillarWidgets[PillarCount];
        [Tooltip("일주 기둥 위의 꼬리표. 생년월일에서 온 일주면 '본명' 문구로 바뀐다.")]
        [SerializeField] private TMP_Text DayPillarTagText;
        [SerializeField] private Button ConfirmButton;
        [SerializeField] private Button ReinputButton;

        // 축 순서 = 목, 화, 토, 금, 수 (위에서 시계 방향, 상생 순서).
        [Header("결과 창 — 오행 분포 차트")]
        [SerializeField] private TMP_Text ChartSectionTitleText;
        [SerializeField] private RadarChartGraphic Radar;
        [SerializeField] private FAxisLabelWidgets[] AxisLabels = new FAxisLabelWidgets[RadarChartGraphic.AxisCount];

        // 16:9보다 좁은 화면에서는 차트를 기둥 아래로 내린다. 그래도 넘치면 페이지를 통째로 줄인다 (겹치지 않게).
        [Header("결과 창 — 배치 (넓은 화면 / 좁은 화면)")]
        [SerializeField] private RectTransform ResultPageRect;
        [SerializeField] private Vector2 WidePageSize;
        [SerializeField] private Vector2 NarrowPageSize;
        [Tooltip("캔버스 너비가 이보다 좁으면 좁은 화면 배치를 쓴다 (캔버스 단위, 1920×1080 기준).")]
        [SerializeField] private float NarrowBelowCanvasWidth = 1680f;
        [Tooltip("페이지와 화면 가장자리 사이에 남길 여백 (캔버스 단위).")]
        [SerializeField] private Vector2 PageMargin = new Vector2(60f, 50f);
        [SerializeField] private FResultBlock[] ResultBlocks = Array.Empty<FResultBlock>();

        public event Action Confirmed;
        public event Action Cancelled;

        private readonly System.Random Random = new System.Random(Guid.NewGuid().GetHashCode());
        private readonly List<string> OptionBuffer = new List<string>(256);
        private ulong PendingChart;
        private bool bBound;
        // 연도 목록의 양 끝 (Bind 때 DA_SajuUi와 현재 연도로 정한다)
        private int MinYearValue;
        private int MaxYearValue;
        // 연출: 타임스탬프 비교만 쓴다 (코루틴 없음). 0보다 작으면 꺼져 있음.
        private float FadeStartedAt = -1f;
        private float FadeFrom;
        private float FadeTo;
        private bool bDeactivateAfterFade;
        private float StampStartedAt = -1f;
        // 레이더 차트: 창이 다 드러난 뒤(페이드 끝) 펼친다
        private bool bRadarPending;
        private float RadarStartedAt = -1f;
        private readonly float[] RadarValues = new float[RadarChartGraphic.AxisCount];
        private readonly Color[] RadarDotColors = new Color[RadarChartGraphic.AxisCount];
        // 축 라벨의 원래 글자 크기 (주스킬 축만 PrimaryLabelScale배로 키웠다가 되돌릴 수 있게 Bind 때 기억한다)
        private readonly float[] AxisNameBaseSizes = new float[RadarChartGraphic.AxisCount];
        private readonly float[] AxisMultiplierBaseSizes = new float[RadarChartGraphic.AxisCount];

        public bool bIsOpen => gameObject.activeSelf;
        public SajuUiData Ui => UiData;

        // Raised once the panel is really gone (after the fade), so callers do not act while it still counts as open.
        public event Action Hidden;

        private void OnDisable()
        {
            Hidden?.Invoke();
        }

        // ---------- 열기·닫기 ----------

        public void Open()
        {
            Bind();
            gameObject.SetActive(true);
            StampStartedAt = -1f;
            SetButtonsInteractable(true);
            if (ConfirmButton != null) ConfirmButton.transform.localScale = Vector3.one;

            LocalPlayerProfile.ConfirmedSajuChart = 0UL;
            PlayerPrefs.DeleteKey(PrefLegacyConfirmedChart);
            ShowInput();

            StartFade(0f, 1f, false);
            PlayClip(UiData != null ? UiData.OpenClip : null);
        }

        public void Close(bool bImmediate)
        {
            if (!gameObject.activeSelf)
            {
                return;
            }

            StampStartedAt = -1f;
            StopSozi();
            if (bImmediate || UiData == null || UiData.FadeSeconds <= 0f)
            {
                FadeStartedAt = -1f;
                gameObject.SetActive(false);
                return;
            }

            StartFade(Group != null ? Group.alpha : 1f, 0f, true);
        }


        // ---------- 바인딩 ----------

        private void Bind()
        {
            if (bBound)
            {
                return;
            }

            bBound = true;
            if (UiData == null || SajuStat == null)
            {
                Debug.LogError($"{nameof(SajuSetupView)}: {nameof(UiData)}(DA_SajuUi) 또는 {nameof(SajuStat)}(DA_SajuStat)가 비어 있다. 명식 화면이 제대로 표시되지 않는다.", this);
            }

            for (int I = 0; I < RadarChartGraphic.AxisCount; I++)
            {
                FAxisLabelWidgets Label = I < AxisLabels.Length ? AxisLabels[I] : null;
                AxisNameBaseSizes[I] = Label != null && Label.Name != null ? Label.Name.fontSize : 0f;
                AxisMultiplierBaseSizes[I] = Label != null && Label.Multiplier != null ? Label.Multiplier.fontSize : 0f;
            }

            SubmitButton.onClick.AddListener(OnSubmitBirthDate);
            RandomButton.onClick.AddListener(OnLeaveToFate);
            BackButton.onClick.AddListener(OnBack);
            ConfirmButton.onClick.AddListener(OnConfirm);
            ReinputButton.onClick.AddListener(ShowInput);
            YearDropdown.onValueChanged.AddListener(_ => RebuildDayOptions());
            MonthDropdown.onValueChanged.AddListener(_ => RebuildDayOptions());

            if (UiData == null)
            {
                return;
            }

            SetText(InputEyebrowText, UiData.InputEyebrow);
            SetText(ResultEyebrowText, UiData.ResultEyebrow);
            SetText(PillarSectionTitleText, UiData.PillarSectionTitle);
            SetText(ChartSectionTitleText, UiData.ChartSectionTitle);
            SetText(InputTitleText, UiData.InputTitle);
            SetText(InputGuideText, UiData.InputGuide);
            SetText(YearLabelText, UiData.YearLabel);
            SetText(MonthLabelText, UiData.MonthLabel);
            SetText(DayLabelText, UiData.DayLabel);
            SetButtonLabel(SubmitButton, UiData.SubmitLabel);
            SetButtonLabel(RandomButton, UiData.RandomLabel);
            SetButtonLabel(BackButton, UiData.BackLabel);
            SetText(ResultTitleText, UiData.ResultTitle);
            SetButtonLabel(ConfirmButton, UiData.ConfirmLabel);
            SetButtonLabel(ReinputButton, UiData.ReinputLabel);
            for (int I = 0; I < Pillars.Length && I < UiData.PillarTitles.Length; I++)
            {
                SetText(Pillars[I].Title, UiData.PillarTitles[I]);
            }

            ApplyTalismanStyle();
            BuildDateOptions();
            BuildSozi();
            BuildPrivacyNotice();
        }

        // On the panel itself, not a page, so it stays through input, ritual and result.
        private void BuildPrivacyNotice()
        {
            Vector2 Box = new Vector2(1200f, UiData.PrivacyNoticeSize * 1.4f);
            TMP_Text Notice = FlowUiParts.Text(transform, "PrivacyNotice", UiData.PrivacyNotice, UiData.PrivacyNoticeSize, UiData.BodyText,
                InputGuideText != null ? InputGuideText.font : null, Box, Vector2.zero);
            if (Notice == null) return;
            RectTransform Rect = Notice.rectTransform;
            Rect.anchorMin = Rect.anchorMax = Rect.pivot = new Vector2(0.5f, 0f);
            Rect.anchoredPosition = new Vector2(0f, UiData.PrivacyNoticeBottom);
        }

        private void BuildDateOptions()
        {
            MinYearValue = UiData.MinYear;
            MaxYearValue = UiData.ResolveMaxYear(DateTime.Now.Year);

            OptionBuffer.Clear();
            for (int Year = MaxYearValue; Year >= MinYearValue; Year--)
            {
                OptionBuffer.Add(Year.ToString());
            }

            YearDropdown.ClearOptions();
            YearDropdown.AddOptions(OptionBuffer);

            OptionBuffer.Clear();
            for (int Month = 1; Month <= 12; Month++)
            {
                OptionBuffer.Add(Month.ToString());
            }

            MonthDropdown.ClearOptions();
            MonthDropdown.AddOptions(OptionBuffer);
            ResetDateSelection();
        }

        private void ResetDateSelection()
        {
            YearDropdown.SetValueWithoutNotify(YearToIndex(UiData.DefaultYear, MinYearValue, MaxYearValue));
            YearDropdown.RefreshShownValue();
            MonthDropdown.SetValueWithoutNotify(0);
            MonthDropdown.RefreshShownValue();
            RebuildDayOptions();
            DayDropdown.SetValueWithoutNotify(0);
            DayDropdown.RefreshShownValue();
        }

        public static int YearToIndex(int Year, int MinYear, int MaxYear)
        {
            return MaxYear - Mathf.Clamp(Year, MinYear, MaxYear);
        }

        public static int IndexToYear(int Index, int MinYear, int MaxYear)
        {
            return Mathf.Clamp(MaxYear - Index, MinYear, MaxYear);
        }

        private int SelectedYear => IndexToYear(YearDropdown.value, MinYearValue, MaxYearValue);
        private int SelectedMonth => MonthDropdown.value + 1;
        private int SelectedDay => DayDropdown.value + 1;

        private void RebuildDayOptions()
        {
            int Days = SajuChartRules.GetDaysInSolarMonth(SelectedYear, SelectedMonth);
            int Previous = DayDropdown.options.Count > 0 ? DayDropdown.value : 0;
            if (DayDropdown.options.Count == Days)
            {
                return;
            }

            OptionBuffer.Clear();
            for (int Day = 1; Day <= Days; Day++)
            {
                OptionBuffer.Add(Day.ToString());
            }

            DayDropdown.ClearOptions();
            DayDropdown.AddOptions(OptionBuffer);
            DayDropdown.SetValueWithoutNotify(Mathf.Clamp(Previous, 0, Days - 1));
        }

        // ---------- 버튼 ----------

        private void ShowInput()
        {
            InputPage.SetActive(true);
            ResultPage.SetActive(false);
            // 생년월일을 기억하지 않으므로 입력 창은 항상 기본 날짜에서 시작한다
            if (bBound && UiData != null)
            {
                ResetDateSelection();
            }

            ResetSozi();
        }

        private void OnSubmitBirthDate()
        {
            if (TrySubmitSozi()) return;
            int Year = SelectedYear;
            int Month = SelectedMonth;
            int Day = SelectedDay;
            if (!SajuChartRules.IsValidSolarDate(Year, Month, Day))
            {
                return; // 드롭다운이 이미 막지만, 규칙으로 한 번 더 본다
            }

            // 생년월일은 여기서 일주 번호로만 바뀌고 저장되지 않는다
            int DayPillar = SajuChartRules.ComputeDaySexagenaryIndex(Year, Month, Day);
            ShowResult(SajuChartRules.Pack(SajuChartRules.GenerateWithDayPillar(Random, DayPillar), true));
        }

        private void OnLeaveToFate()
        {
            if (TryFateSozi()) return;
            ShowResult(SajuChartRules.Pack(SajuChartRules.Generate(Random), false));
        }

        private void OnBack()
        {
            Close(false);
            Cancelled?.Invoke();
        }

        private void OnConfirm()
        {
            if (StampStartedAt >= 0f || !SajuChartRules.TryUnpack(PendingChart, out _, out _))
            {
                return;
            }

            LocalPlayerProfile.ConfirmedSajuChart = PendingChart;

            SetButtonsInteractable(false);
            StampStartedAt = Time.unscaledTime;
            PlayClip(UiData != null ? UiData.ConfirmClip : null);
            if (UiData == null || UiData.StampSeconds <= 0f)
            {
                FinishStamp();
            }
        }

        // ---------- 연출 ----------

        private void Update()
        {
            float Now = Time.unscaledTime;
            TickSozi(Now);
            if (FadeStartedAt >= 0f)
            {
                float Duration = UiData != null ? UiData.FadeSeconds : 0f;
                float T = Duration > 0f ? Mathf.Clamp01((Now - FadeStartedAt) / Duration) : 1f;
                if (Group != null) Group.alpha = Mathf.Lerp(FadeFrom, FadeTo, T);
                if (T >= 1f)
                {
                    FadeStartedAt = -1f;
                    if (bDeactivateAfterFade)
                    {
                        gameObject.SetActive(false);
                        return;
                    }
                }
            }

            // 레이더 차트는 페이드가 끝난 뒤(기둥 글자가 다 드러난 뒤) 중심에서 펼친다
            if (bRadarPending && FadeStartedAt < 0f)
            {
                bRadarPending = false;
                RadarStartedAt = Now;
            }

            if (RadarStartedAt >= 0f && Radar != null && UiData != null)
            {
                float RadarT = UiData.RadarUnfoldSeconds > 0f ? Mathf.Clamp01((Now - RadarStartedAt) / UiData.RadarUnfoldSeconds) : 1f;
                Radar.Progress = 1f - (1f - RadarT) * (1f - RadarT); // 빠르게 나가서 부드럽게 멈춘다
                if (RadarT >= 1f)
                {
                    RadarStartedAt = -1f;
                }
            }

            if (StampStartedAt >= 0f && UiData != null)
            {
                float T = UiData.StampSeconds > 0f ? Mathf.Clamp01((Now - StampStartedAt) / UiData.StampSeconds) : 1f;
                // 크게 떠 있다가 빠르게 내려찍힌다
                float Scale = Mathf.Lerp(UiData.StampStartScale, 1f, T * T);
                ConfirmButton.transform.localScale = new Vector3(Scale, Scale, 1f);
                if (T >= 1f)
                {
                    FinishStamp();
                }
            }
        }

        private void FinishStamp()
        {
            StampStartedAt = -1f;
            if (ConfirmButton != null) ConfirmButton.transform.localScale = Vector3.one;
            Close(false);
            Confirmed?.Invoke();
        }

        private void StartFade(float From, float To, bool bDeactivate)
        {
            FadeFrom = From;
            FadeTo = To;
            bDeactivateAfterFade = bDeactivate;
            bool bInstant = UiData == null || UiData.FadeSeconds <= 0f;
            if (Group != null) Group.alpha = bInstant ? To : From;
            FadeStartedAt = bInstant ? -1f : Time.unscaledTime;
            if (bInstant && bDeactivate)
            {
                gameObject.SetActive(false);
            }
        }

        private void PlayClip(AudioClip Clip)
        {
            if (Clip != null && Sfx != null)
            {
                Sfx.PlayOneShot(Clip);
            }
        }

        private void SetButtonsInteractable(bool bInteractable)
        {
            if (ConfirmButton != null) ConfirmButton.interactable = bInteractable;
            if (ReinputButton != null) ReinputButton.interactable = bInteractable;
        }

        private static void SetText(TMP_Text Target, string Value)
        {
            if (Target != null)
            {
                Target.text = Value ?? string.Empty;
            }
        }

        private static void SetButtonLabel(Button Target, string Value)
        {
            if (Target != null)
            {
                SetText(Target.GetComponentInChildren<TMP_Text>(true), Value);
            }
        }
    }
}
