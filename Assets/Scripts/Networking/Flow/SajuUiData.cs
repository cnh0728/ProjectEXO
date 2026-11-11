using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Networking.Flow
{
    /// <summary>
    /// [2026-11-11 추가] 명식 입력·결과 화면의 색·문구·수치 (DEC-059 ⑧, DEC-027). 에셋: Assets/Data/UI/DA_SajuUi.asset.
    /// 색은 채도를 낮춘 오방색 토큰을 한 곳에서 관리한다 (작업 요청 7번). 오행은 색만으로 구분하지 않도록 화면이 항상 오행 이름을 같이 적는다 (기획안 9장).
    /// 문구·글자 표기·입력 연도 범위를 바꾸려면 이 에셋만 고친다. 배율 수치는 여기가 아니라 DA_SajuStat.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectEXO/UI/Saju Ui Data", fileName = "DA_SajuUi")]
    public sealed class SajuUiData : ScriptableObject
    {
        // [2026-11-11 변경] 색 토큰 확정 (개발자 지시). 사주 화면의 모든 색은 이 에셋 한 곳에서만 온다.
        // 규칙: ① 오행 색은 어떤 상황에서도 다른 색으로 덮어쓰지 않는다 (주스킬이어도 그 오행 색, 강조는 굵기·크기·"주스킬" 태그로).
        //       ② 약한 표시는 색을 바꾸지 않고 같은 색의 불투명도를 낮춘다 (글자 수 0, 배율 1 미만).
        //       ③ 금색 UI 포인트는 쓰지 않는다 — 土 색과 헷갈린다. 강조가 필요하면 인장 적색만.
        [Header("오행 색 (순서: 목, 화, 토, 금, 수)")]
        [Tooltip("木 녹청 #6FA287 · 火 주홍 #D0603F · 土 황토 #CFA24A · 金 백 #E4E0D6 · 水 쪽빛 #7A92C4 (흑은 어두운 바탕에서 보이지 않아 현(玄)색 계열로 대체). 8글자 기둥·오행 분포 차트·일간/주스킬 줄이 모두 이 값을 쓴다.")]
        public Color[] ElementGlyphColors =
        {
            new Color32(0x6F, 0xA2, 0x87, 0xFF), new Color32(0xD0, 0x60, 0x3F, 0xFF), new Color32(0xCF, 0xA2, 0x4A, 0xFF),
            new Color32(0xE4, 0xE0, 0xD6, 0xFF), new Color32(0x7A, 0x92, 0xC4, 0xFF)
        };
        [Tooltip("명식에 글자가 하나도 없는 오행의 라벨 불투명도 (색은 그대로).")]
        [Range(0f, 1f)] public float AbsentElementAlpha = 0.35f;
        [Tooltip("1.0 미만인 배율 숫자의 불투명도 (색은 그 오행 색 그대로).")]
        [Range(0f, 1f)] public float WeakMultiplierAlpha = 0.55f;
        [Tooltip("주스킬 축 라벨의 글자 크기 배율 (굵게 + 이 배율 + '주스킬' 태그로 강조한다. 색은 바꾸지 않는다).")]
        [Min(1f)] public float PrimaryLabelScale = 1.15f;

        [Header("오행이 아닌 UI 색 (오행 색과 겹치지 않게)")]
        [Tooltip("화면 바탕의 먹빛 (펼친 드롭다운 목록 등).")] public Color InkBlack = new Color32(0x1B, 0x1A, 0x18, 0xFF);
        [Tooltip("제목 글자, 버튼·드롭다운·꼬리표 위의 글자.")] public Color TitleText = new Color32(0xD8, 0xD0, 0xC0, 0xFF);
        [Tooltip("본문·보조 글자. 金의 백색과 구분되도록 낮춘 따뜻한 회색.")] public Color BodyText = new Color32(0x9C, 0x93, 0x85, 0xFF);
        [Tooltip("테두리·구분선·차트 그리드.")] public Color LineColor = new Color32(0x4A, 0x44, 0x3B, 0xFF);
        [Tooltip("인장 적색. 금색 대신 쓰는 유일한 강조 색 (일주 기둥 테두리 등).")] public Color SealRed = new Color32(0x9E, 0x2B, 0x25, 0xFF);
        [Tooltip("오행 분포 차트의 다각형 면 (특정 오행 색을 쓰지 않는다).")] public Color RadarFillColor = new Color32(0xE4, 0xE0, 0xD6, 0x1F);
        [Tooltip("오행 분포 차트의 다각형 테두리.")] public Color RadarOutlineColor = new Color32(0xE4, 0xE0, 0xD6, 0x80);

        [Header("오행 표기")]
        [Tooltip("오행 한자 한 글자 (주스킬 요약 줄의 표식).")]
        public string[] ElementHanja = { "木", "火", "土", "金", "水" };
        public string[] ElementNames = { "목(木)", "화(火)", "토(土)", "금(金)", "수(水)" };
        [Tooltip("오행에 대응하는 스킬 이름 (기획안 5-1). 대응 자체는 DA_SajuStat가 정하고 여기는 표시 이름만.")]
        public string[] ElementSkillNames = { "일반공격", "강공격", "원거리 공격", "반격", "회피공격" };

        [Header("글자 표기 (천간 10, 지지 12 — EHeavenlyStem·EEarthlyBranch 순서)")]
        public string[] StemHanja = { "甲", "乙", "丙", "丁", "戊", "己", "庚", "辛", "壬", "癸" };
        public string[] StemHangul = { "갑", "을", "병", "정", "무", "기", "경", "신", "임", "계" };
        public string[] BranchHanja = { "子", "丑", "寅", "卯", "辰", "巳", "午", "未", "申", "酉", "戌", "亥" };
        public string[] BranchHangul = { "자", "축", "인", "묘", "진", "사", "오", "미", "신", "유", "술", "해" };

        [Header("입력 창")]
        [Tooltip("제목 위의 작은 글자.")] public string InputEyebrow = "命式";
        public string InputTitle = "명식을 고하라";
        public string InputGuide = "태어난 날(양력)을 고하면 그대의 일주(日柱)가 정해진다.\n나머지 여섯 글자는 하늘이 정한다.";
        public string YearLabel = "년";
        public string MonthLabel = "월";
        public string DayLabel = "일";
        public string SubmitLabel = "고한다";
        public string RandomLabel = "운명에 맡긴다";
        public string BackLabel = "돌아간다";
        // [2026-11-11 변경] 연도 범위 = 1900 ~ 현재 연도 (개발자 지시). 미래 연도는 생년으로 고를 수 없다. 목록은 최신순으로 보여 준다.
        [Tooltip("입력할 수 있는 가장 이른 양력 연도. 일주 계산 기준일(1900-01-01 = 甲戌)과 같은 해.")]
        public int MinYear = 1900;
        [Tooltip("입력할 수 있는 가장 늦은 연도. 0 이하면 실행 시점의 현재 연도.")]
        public int MaxYear = 0;
        [Tooltip("입력 창이 열릴 때 고르는 연도. 생년월일은 저장하지 않으므로 다시 입력할 때도 여기서 시작한다.")]
        public int DefaultYear = 2000;

        /// <summary>실제로 쓸 가장 늦은 연도. <see cref="MaxYear"/>가 0 이하면 넘겨받은 현재 연도, 어느 쪽이든 <see cref="MinYear"/>보다 이르지 않다.</summary>
        public int ResolveMaxYear(int CurrentYear)
        {
            return Mathf.Max(MinYear, MaxYear > 0 ? MaxYear : CurrentYear);
        }

        [Header("결과 창")]
        [Tooltip("제목 위의 작은 글자.")] public string ResultEyebrow = "四柱八字";
        public string PillarSectionTitle = "명식표";
        public string ResultTitle = "그대의 명(命)";
        [Tooltip("{0} 일간 한자, {1} 일간 한글, {2} 오행 이름, {3} 주스킬 이름")]
        public string DayMasterFormat = "일간 {0}({1}) · {2}  →  주스킬 {3}";
        [Tooltip("기둥 제목. 화면 순서 = 왼쪽부터 시주 / 일주 / 월주 / 연주 (기획안 4-8).")]
        public string[] PillarTitles = { "시주(時柱)", "일주(日柱)", "월주(月柱)", "연주(年柱)" };
        [Tooltip("일주 기둥 위의 꼬리표 (일주가 무작위일 때).")]
        public string DayPillarTag = "나 · 일주";
        [Tooltip("일주가 생년월일에서 왔을 때의 꼬리표.")]
        public string BirthDayPillarBadge = "본명(本命) · 일주";
        [Tooltip("{0} 한글 읽기, {1} 오행 이름")]
        public string GlyphReadingFormat = "{0} · {1}";
        // [2026-11-11 변경] 오행 분포 레이더 차트 (개발자 지시). 배율 5줄 목록 대신 차트의 축 라벨이 오행별 글자 수와 스킬 배율을 함께 보여 준다
        // — 기획안 9장의 "스킬 5종 배율 표시"를 이것으로 대신한다. 해석 문구(공격 성향 등)는 넣지 않는다: 명식은 스킬 배율에만 영향을 준다(기획안 2-1).
        [Header("결과 창 — 오행 분포 차트")]
        public string ChartSectionTitle = "오행 분포";
        [Tooltip("오행 한글 한 글자 (축 라벨·결핍 범례).")]
        public string[] ElementHangul = { "목", "화", "토", "금", "수" };
        [Tooltip("축 라벨 첫 줄. {0} 오행 한자, {1} 오행 한글, {2} 대응 스킬 이름, {3} 명식 8글자 중 이 오행 글자 수")]
        public string AxisLabelFormat = "{0} {1}({2})  {3}";
        [Tooltip("축 라벨 둘째 줄의 배율 숫자 (기획안 9장: 소수점 둘째 자리).")]
        public string MultiplierFormat = "×{0:0.00}";
        [Tooltip("주스킬 축의 배율 줄. {0} 배율 숫자")]
        public string PrimaryMultiplierFormat = "{0}  주스킬";
        [Tooltip("글자 수 축의 최대값. 이보다 많으면 끝에 붙인다 (숫자 라벨은 실제 개수). 8로 두면 그래프가 너무 작아진다.")]
        [Min(1)] public int RadarAxisMax = 4;
        [Tooltip("결과 창이 다 드러난 뒤 다각형이 중심에서 펼쳐지는 시간(초).")]
        [Min(0f)] public float RadarUnfoldSeconds = 0.4f;
        public string ConfirmLabel = "확인";
        public string ReinputLabel = "다시 입력";
        // [2026-11-11 변경] 로비의 일주 표시 줄(LobbySummaryFormat)과 차트 범례 문구(AbsenceLegendFormat·AbsenceJoiner) 제거 (개발자 지시).

        [Header("연출")]
        [Tooltip("먹이 번지듯 화면이 열리고 닫히는 시간(초).")]
        [Min(0f)] public float FadeSeconds = 0.5f;
        [Tooltip("확인(낙관)을 눌렀을 때 도장이 찍히는 시간(초). 끝나면 로비로 넘어간다.")]
        [Min(0f)] public float StampSeconds = 0.35f;
        [Tooltip("도장이 찍히기 시작할 때의 크기 배율 (1로 줄어든다).")]
        [Min(1f)] public float StampStartScale = 1.6f;

        [Header("효과음 자리 (비워 두면 소리 없음)")]
        [Tooltip("창이 열릴 때 (붓 소리).")] public AudioClip OpenClip;
        [Tooltip("확인 도장을 찍을 때 (종소리).")] public AudioClip ConfirmClip;

        public string GetElementHanja(EFiveElement Element) => Pick(ElementHanja, Element, string.Empty);
        public string GetElementHangul(EFiveElement Element) => Pick(ElementHangul, Element, string.Empty);
        public Color GetGlyphColor(EFiveElement Element) => Pick(ElementGlyphColors, Element, TitleText);
        public string GetElementName(EFiveElement Element) => Pick(ElementNames, Element, string.Empty);
        public string GetSkillName(EFiveElement Element) => Pick(ElementSkillNames, Element, string.Empty);

        public string GetStemHanja(EHeavenlyStem Stem) => At(StemHanja, (int)Stem);
        public string GetStemHangul(EHeavenlyStem Stem) => At(StemHangul, (int)Stem);
        public string GetBranchHanja(EEarthlyBranch Branch) => At(BranchHanja, (int)Branch);
        public string GetBranchHangul(EEarthlyBranch Branch) => At(BranchHangul, (int)Branch);

        /// <summary>오행 배열(목~수 5칸)에서 값을 꺼낸다. 범위를 벗어나면 대체값.</summary>
        private static T Pick<T>(T[] Values, EFiveElement Element, T Fallback)
        {
            int Index = (int)Element - (int)EFiveElement.Wood;
            return Values != null && Index >= 0 && Index < Values.Length ? Values[Index] : Fallback;
        }

        private static string At(string[] Values, int Index)
        {
            return Values != null && Index >= 0 && Index < Values.Length ? Values[Index] : string.Empty;
        }
    }
}
