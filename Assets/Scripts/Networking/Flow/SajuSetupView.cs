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
    /// - 결과 (기획안 9장): 일간·주스킬 → 스킬 5종 배율(소수 둘째 자리, 주스킬 표시) → 8글자(왼쪽부터 시/일/월/연).
    ///   음양·계산 과정은 보여 주지 않는다. 오행은 색과 함께 항상 이름을 적는다.
    /// - 확인(낙관)을 누르면 명식이 확정된다: <see cref="LocalPlayerProfile.ConfirmedSajuChart"/> + PlayerPrefs(8글자 값만).
    ///   <b>생년월일은 어디에도 남기지 않는다</b> — 일주 계산에 쓰고 버린다. 네트워크 전송·호스트 검증은 <c>NetworkPlayer</c>가 맡는다.
    /// - 이미 확정된 명식이 있으면 결과 창을 바로 띄우고 "다시 입력"을 준다.
    /// 계층은 에디터 메뉴 ProjectEXO/Flow/Add Saju Panel To Main Menu 가 만든다. 색·문구는 <see cref="SajuUiData"/>, 배율 수치는 <see cref="SajuStatData"/>.
    /// </summary>
    public sealed class SajuSetupView : MonoBehaviour
    {
        /// <summary>글자 하나 = 색 판 + 큰 한자 + 작은 읽기(한글 · 오행 이름).</summary>
        [Serializable]
        public sealed class FGlyphWidgets
        {
            public Image Plate;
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

        /// <summary>스킬 한 줄 = 이름(오행) + 배율 + 주스킬 표시.</summary>
        [Serializable]
        public sealed class FSkillRowWidgets
        {
            public TMP_Text Name;
            public TMP_Text Value;
            public TMP_Text PrimaryMark;
        }

        private const string PrefConfirmedChart = "Saju.ConfirmedChart";
        private const int PillarCount = 4;
        private const int ElementCount = 5;

        [Header("데이터")]
        [SerializeField] private SajuUiData UiData;
        [Tooltip("명식 → 스킬 5종 피해 배율 수치 (DA_SajuStat). 전투가 쓰는 것과 같은 에셋이어야 화면 숫자와 실제 피해가 같다.")]
        [SerializeField] private SajuStatData SajuStat;

        [Header("공통")]
        [SerializeField] private CanvasGroup Group;
        [SerializeField] private AudioSource Sfx;

        [Header("입력 창")]
        [SerializeField] private GameObject InputPage;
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
        [SerializeField] private TMP_Text ResultTitleText;
        [SerializeField] private TMP_Text DayMasterText;
        [Tooltip("화면 순서: 시주 / 일주 / 월주 / 연주 (기획안 4-8).")]
        [SerializeField] private FPillarWidgets[] Pillars = new FPillarWidgets[PillarCount];
        [Tooltip("일주가 생년월일에서 왔을 때만 켜는 '본명' 표시.")]
        [SerializeField] private TMP_Text BirthDayPillarBadge;
        [SerializeField] private TMP_Text SkillSectionTitleText;
        [Tooltip("순서: 목, 화, 토, 금, 수 (기획안 5-1).")]
        [SerializeField] private FSkillRowWidgets[] SkillRows = new FSkillRowWidgets[ElementCount];
        [SerializeField] private Button ConfirmButton;
        [SerializeField] private Button ReinputButton;

        /// <summary>확인(낙관) 연출이 끝나 명식이 확정됐다 → 로비로.</summary>
        public event Action Confirmed;
        /// <summary>입력 창에서 돌아가기를 눌렀다 → 메인 화면 그대로.</summary>
        public event Action Cancelled;

        private readonly System.Random Random = new System.Random(Guid.NewGuid().GetHashCode());
        private readonly List<string> OptionBuffer = new List<string>(256);
        private ulong PendingChart;
        private bool bBound;
        // 연출: 타임스탬프 비교만 쓴다 (코루틴 없음). 0보다 작으면 꺼져 있음.
        private float FadeStartedAt = -1f;
        private float FadeFrom;
        private float FadeTo;
        private bool bDeactivateAfterFade;
        private float StampStartedAt = -1f;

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

        /// <summary>로비 상단에 보여 줄 한 줄 (일주·일간 오행·주스킬). 확정된 명식이 없으면 빈 문자열.</summary>
        public string BuildLobbySummary()
        {
            if (UiData == null || !TryGetConfirmedChart(out ulong Packed) || !SajuChartRules.TryUnpack(Packed, out FSajuChart Chart, out _))
            {
                return string.Empty;
            }

            EFiveElement Element = Chart.DayMasterElement;
            return string.Format(UiData.LobbySummaryFormat,
                UiData.GetStemHanja(Chart.DayStem) + UiData.GetBranchHanja(Chart.DayBranch),
                UiData.GetStemHangul(Chart.DayStem) + UiData.GetBranchHangul(Chart.DayBranch),
                UiData.GetElementName(Element), UiData.GetSkillName(Element));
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

            SetText(InputTitleText, UiData.InputTitle);
            SetText(InputGuideText, UiData.InputGuide);
            SetText(YearLabelText, UiData.YearLabel);
            SetText(MonthLabelText, UiData.MonthLabel);
            SetText(DayLabelText, UiData.DayLabel);
            SetButtonLabel(SubmitButton, UiData.SubmitLabel);
            SetButtonLabel(RandomButton, UiData.RandomLabel);
            SetButtonLabel(BackButton, UiData.BackLabel);
            SetText(ResultTitleText, UiData.ResultTitle);
            SetText(SkillSectionTitleText, UiData.SkillSectionTitle);
            SetText(BirthDayPillarBadge, UiData.BirthDayPillarBadge);
            SetButtonLabel(ConfirmButton, UiData.ConfirmLabel);
            SetButtonLabel(ReinputButton, UiData.ReinputLabel);
            for (int I = 0; I < Pillars.Length && I < UiData.PillarTitles.Length; I++)
            {
                SetText(Pillars[I].Title, UiData.PillarTitles[I]);
            }

            BuildDateOptions();
        }

        private void BuildDateOptions()
        {
            int MinYear = Mathf.Min(UiData.MinYear, UiData.MaxYear);
            int MaxYear = Mathf.Max(UiData.MinYear, UiData.MaxYear);

            OptionBuffer.Clear();
            for (int Year = MinYear; Year <= MaxYear; Year++)
            {
                OptionBuffer.Add(Year.ToString());
            }

            YearDropdown.ClearOptions();
            YearDropdown.AddOptions(OptionBuffer);
            YearDropdown.SetValueWithoutNotify(Mathf.Clamp(UiData.DefaultYear, MinYear, MaxYear) - MinYear);

            OptionBuffer.Clear();
            for (int Month = 1; Month <= 12; Month++)
            {
                OptionBuffer.Add(Month.ToString());
            }

            MonthDropdown.ClearOptions();
            MonthDropdown.AddOptions(OptionBuffer);
            MonthDropdown.SetValueWithoutNotify(0);
            RebuildDayOptions();
        }

        private int SelectedYear => Mathf.Min(UiData.MinYear, UiData.MaxYear) + YearDropdown.value;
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
            if (BirthDayPillarBadge != null)
            {
                BirthDayPillarBadge.gameObject.SetActive(bBirthDayPillar);
            }

            FFiveElementValues Multipliers = SajuStat != null ? SajuStat.Compute(ESajuStatKind.SkillDamageMultiplier, Chart) : default;
            for (int I = 0; I < SkillRows.Length && I < ElementCount; I++)
            {
                FSkillRowWidgets Row = SkillRows[I];
                if (Row == null)
                {
                    continue;
                }

                EFiveElement Element = (EFiveElement)((int)EFiveElement.Wood + I);
                bool bPrimary = Element == DayMaster;
                SetText(Row.Name, $"{UiData.GetSkillName(Element)}  {UiData.GetElementName(Element)}");
                SetText(Row.Value, string.Format(UiData.MultiplierFormat, Multipliers.Get(Element)));
                if (Row.PrimaryMark != null)
                {
                    Row.PrimaryMark.text = bPrimary ? UiData.PrimarySkillMark : string.Empty;
                }

                Color RowColor = bPrimary ? UiData.GoldYellow : UiData.PaperWhite;
                if (Row.Name != null) Row.Name.color = RowColor;
                if (Row.Value != null) Row.Value.color = RowColor;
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

            if (Glyph.Plate != null) Glyph.Plate.color = UiData.GetPlateColor(Element);
            if (Glyph.Hanja != null)
            {
                Glyph.Hanja.text = Hanja;
                Glyph.Hanja.color = UiData.GetGlyphColor(Element);
            }

            // 색만으로 구분하지 않도록 오행 이름을 항상 같이 적는다
            SetText(Glyph.Reading, string.Format(UiData.GlyphReadingFormat, Hangul, UiData.GetElementName(Element)));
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
