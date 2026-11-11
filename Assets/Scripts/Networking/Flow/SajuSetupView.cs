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
    /// <summary>
    /// [2026-11-11 추가] 명식 입력 창 + 사주팔자 결과 창 (DEC-059 ⑧). 메인 화면의 "게임 시작"과 로비 사이에 뜬다.
    /// - 입력: 양력 연/월/일 드롭다운만 (없는 날짜는 일 목록에서 빠진다). 태어난 시·성별·음력은 받지 않는다.
    ///   "고한다" = 일주는 생년월일, 나머지는 무작위. "운명에 맡긴다" = 전부 무작위 (기획안 원안).
    /// - 결과: 8글자 명식표(왼쪽부터 시/일/월/연) + 일간·주스킬 한 줄.
    ///   [2026-11-11 변경] 스킬 5종 배율은 5줄 목록 대신 오행 분포 레이더 차트의 축 라벨(오행·대응 스킬·글자 수·배율)로 보여 준다 (개발자 지시, DEC-059).
    ///   음양·계산 과정은 보여 주지 않는다. 오행은 색과 함께 항상 이름을 적는다.
    ///   [2026-11-11 변경] 개발자 시안 톤: 왼쪽 명식표(일주 기둥 강조·꼬리표) + 오른쪽 배율 목록, 어두운 판 위의 색 글자.
    /// - 확인(낙관)을 누르면 명식이 확정된다: <see cref="LocalPlayerProfile.ConfirmedSajuChart"/> + PlayerPrefs(8글자 값만).
    ///   <b>생년월일은 어디에도 남기지 않는다</b> — 일주 계산에 쓰고 버린다. 네트워크 전송·호스트 검증은 <c>NetworkPlayer</c>가 맡는다.
    /// - 이미 확정된 명식이 있으면 결과 창을 바로 띄우고 "다시 입력"을 준다.
    /// 계층은 에디터 메뉴 ProjectEXO/Flow/Add Saju Panel To Main Menu 가 만든다. 색·문구는 <see cref="SajuUiData"/>.
    /// </summary>
    public sealed class SajuSetupView : MonoBehaviour
    {
        /// <summary>글자 하나 = 오행 색의 큰 한자 + 작은 읽기(한글 · 오행 이름). [2026-11-11 변경] 색 판 제거 — 어두운 판 위의 색 글자 (개발자 시안).</summary>
        [Serializable]
        public sealed class FGlyphWidgets
        {
            public TMP_Text Hanja;
            public TMP_Text Reading;
        }

        /// <summary>기둥 하나 = 제목 + 천간(위) + 지지(아래).</summary>
        [Serializable]
        public sealed class FPillarWidgets
        {
            public TMP_Text Title;
            public FGlyphWidgets Stem = new FGlyphWidgets();
            public FGlyphWidgets Branch = new FGlyphWidgets();
        }

        /// <summary>[2026-11-11 추가] 레이더 차트 축 하나의 라벨 = 첫 줄 "火 화(강공격) 2" + 둘째 줄 배율 "×1.17".</summary>
        [Serializable]
        public sealed class FAxisLabelWidgets
        {
            public TMP_Text Name;
            public TMP_Text Multiplier;
        }

        /// <summary>[2026-11-11 추가] 결과 창 묶음 하나의 자리 (페이지 왼쪽 위 기준, 넓은 화면 / 좁은 화면).</summary>
        [Serializable]
        public sealed class FResultBlock
        {
            public RectTransform Root;
            public Vector2 WidePosition;
            public Vector2 NarrowPosition;
        }

        private const string PrefConfirmedChart = "Saju.ConfirmedChart";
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

        // [2026-11-11 추가] 오행 분포 레이더 차트 (개발자 지시). 축 순서 = 목, 화, 토, 금, 수 (위에서 시계 방향, 상생 순서).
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

        /// <summary>확인(낙관) 연출이 끝나 명식이 확정됐다 → 로비로.</summary>
        public event Action Confirmed;
        /// <summary>입력 창에서 돌아가기를 눌렀다 → 메인 화면 그대로.</summary>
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

        // ---------- 열기·닫기 ----------

        /// <summary>창을 연다. 확정된 명식이 있으면 결과 창, 없으면 입력 창.</summary>
        public void Open()
        {
            Bind();
            gameObject.SetActive(true);
            StampStartedAt = -1f;
            SetButtonsInteractable(true);
            if (ConfirmButton != null) ConfirmButton.transform.localScale = Vector3.one;

            if (TryGetConfirmedChart(out ulong Confirmed))
            {
                ShowResult(Confirmed);
            }
            else
            {
                ShowInput();
            }

            StartFade(0f, 1f, false);
            PlayClip(UiData != null ? UiData.OpenClip : null);
        }

        /// <summary>창을 닫는다. <paramref name="bImmediate"/>가 아니면 먹이 걷히듯 사라진다.</summary>
        public void Close(bool bImmediate)
        {
            if (!gameObject.activeSelf)
            {
                return;
            }

            StampStartedAt = -1f;
            if (bImmediate || UiData == null || UiData.FadeSeconds <= 0f)
            {
                FadeStartedAt = -1f;
                gameObject.SetActive(false);
                return;
            }

            StartFade(Group != null ? Group.alpha : 1f, 0f, true);
        }

        /// <summary>
        /// 확정된 명식. 이번 실행에서 정한 값이 없으면 PlayerPrefs에 남은 8글자 값을 읽는다. 깨진 값이면 없는 것으로 본다.
        /// </summary>
        public static bool TryGetConfirmedChart(out ulong Packed)
        {
            Packed = LocalPlayerProfile.ConfirmedSajuChart;
            if (SajuChartRules.TryUnpack(Packed, out _, out _))
            {
                return true;
            }

            // PlayerPrefs에는 ulong이 없어 문자열로 둔다
            if (ulong.TryParse(PlayerPrefs.GetString(PrefConfirmedChart, string.Empty), out Packed) && SajuChartRules.TryUnpack(Packed, out _, out _))
            {
                LocalPlayerProfile.ConfirmedSajuChart = Packed;
                return true;
            }

            Packed = 0UL;
            return false;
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

            BuildDateOptions();
        }

        /// <summary>
        /// [2026-11-11 변경] 연도 목록 = 현재 연도 → 최소 연도(1900)의 최신순 (개발자 지시). 미래 연도는 없다.
        /// 목록 번호 0이 가장 늦은 연도이므로 연도 ↔ 번호 변환은 <see cref="YearToIndex"/>·<see cref="IndexToYear"/> 한 곳에서 한다.
        /// </summary>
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

        /// <summary>
        /// [2026-11-11 추가] 날짜 선택을 기본값(기본 연도 1월 1일)으로 되돌린다. 생년월일은 어디에도 저장하지 않으므로
        /// 입력 창은 처음 열 때도, 확정된 명식에서 "다시 입력"으로 올 때도 항상 여기서 시작한다.
        /// </summary>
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

        /// <summary>연도 → 최신순 목록 번호 (0 = 가장 늦은 연도). 범위를 벗어난 연도는 가까운 끝으로 맞춘다.</summary>
        public static int YearToIndex(int Year, int MinYear, int MaxYear)
        {
            return MaxYear - Mathf.Clamp(Year, MinYear, MaxYear);
        }

        /// <summary>최신순 목록 번호 → 연도.</summary>
        public static int IndexToYear(int Index, int MinYear, int MaxYear)
        {
            return Mathf.Clamp(MaxYear - Index, MinYear, MaxYear);
        }

        private int SelectedYear => IndexToYear(YearDropdown.value, MinYearValue, MaxYearValue);
        private int SelectedMonth => MonthDropdown.value + 1;
        private int SelectedDay => DayDropdown.value + 1;

        /// <summary>그 해 그 달에 있는 날만 목록에 둔다 (2/30, 평년 2/29 차단). 고른 날이 사라지면 말일로 옮긴다.</summary>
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
            // [2026-11-11 추가] 입력 창은 항상 기본 날짜에서 시작한다 (생년월일을 기억하지 않는다)
            if (bBound && UiData != null)
            {
                ResetDateSelection();
            }
        }

        private void OnSubmitBirthDate()
        {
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
            PlayerPrefs.SetString(PrefConfirmedChart, PendingChart.ToString());
            PlayerPrefs.Save();

            SetButtonsInteractable(false);
            StampStartedAt = Time.unscaledTime;
            PlayClip(UiData != null ? UiData.ConfirmClip : null);
            if (UiData == null || UiData.StampSeconds <= 0f)
            {
                FinishStamp();
            }
        }

        // ---------- 결과 표시 ----------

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
            SetText(DayMasterText, string.Format(UiData.DayMasterFormat, UiData.GetStemHanja(Chart.DayStem), UiData.GetStemHangul(Chart.DayStem),
                UiData.GetElementName(DayMaster), UiData.GetSkillName(DayMaster)));

            // 화면 순서: 시주 / 일주 / 월주 / 연주
            FillPillar(0, Chart.HourStem, Chart.HourBranch);
            FillPillar(1, Chart.DayStem, Chart.DayBranch);
            FillPillar(2, Chart.MonthStem, Chart.MonthBranch);
            FillPillar(3, Chart.YearStem, Chart.YearBranch);
            SetText(DayPillarTagText, bBirthDayPillar ? UiData.BirthDayPillarBadge : UiData.DayPillarTag);
            if (DayMasterChipText != null)
            {
                DayMasterChipText.text = UiData.GetElementHanja(DayMaster);
                DayMasterChipText.color = UiData.GetGlyphColor(DayMaster);
            }

            FillElementChart(Chart, DayMaster);
            ApplyResultLayout();
        }

        /// <summary>
        /// [2026-11-11 추가] 오행 분포 차트. 축마다 "오행 한자 + 한글(대응 스킬) + 글자 수"와 그 스킬의 피해 배율을 적는다.
        /// 글자 수는 명식 8글자(일간 포함)에서 센 실제 값이고, 그래프는 <see cref="SajuUiData.RadarAxisMax"/>에서 끝에 붙는다.
        /// [2026-11-11 변경] 색 규칙 (개발자 지시): 라벨은 항상 그 오행의 색이다. 글자 수 0이면 같은 색의 불투명도를 낮추고,
        /// 1 미만인 배율 숫자도 같은 색의 불투명도를 낮춘다(회색으로 바꾸지 않는다). 주스킬은 색이 아니라 굵게 + 크기 + "주스킬" 태그로 강조한다.
        /// 범례는 없다 — 결핍 오행은 라벨이 흐려지는 것으로만 드러난다.
        /// </summary>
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

        /// <summary>
        /// [2026-11-11 추가] 결과 창 묶음을 캔버스 너비에 맞게 놓는다. 넓으면 기둥 왼쪽·차트 오른쪽, 좁으면 차트를 기둥 아래로.
        /// 그래도 화면보다 크면 페이지를 통째로 줄여 어떤 해상도에서도 겹치거나 잘리지 않게 한다.
        /// </summary>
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

        /// <summary>해상도·창 크기가 바뀌면 배치를 다시 고른다.</summary>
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

        // ---------- 연출 ----------

        private void Update()
        {
            float Now = Time.unscaledTime;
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

            // [2026-11-11 추가] 레이더 차트: 페이드가 끝난 뒤(= 기둥 글자가 다 드러난 뒤) 중심에서 펼친다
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
