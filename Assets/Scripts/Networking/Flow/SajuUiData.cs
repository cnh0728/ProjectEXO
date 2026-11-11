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
        [Header("색 토큰 (오방색, 채도 낮춤)")]
        [Tooltip("흑(水) — 화면 배경")] public Color InkBlack = new Color32(0x1B, 0x1A, 0x18, 0xFF);
        [Tooltip("먹 회색 — 족자 패널")] public Color InkGray = new Color32(0x3A, 0x37, 0x33, 0xFF);
        [Tooltip("백(金) — 본문 글자")] public Color PaperWhite = new Color32(0xE8, 0xE1, 0xD3, 0xFF);
        [Tooltip("적(火) — 인장·확인 버튼·강조")] public Color SealRed = new Color32(0x9E, 0x2B, 0x25, 0xFF);
        [Tooltip("청(木) — 선택 상태")] public Color SelectBlue = new Color32(0x2F, 0x5D, 0x62, 0xFF);
        [Tooltip("황(土) — 금박 테두리·포인트")] public Color GoldYellow = new Color32(0xB8, 0x89, 0x2E, 0xFF);

        [Header("오행 표시 (순서: 목, 화, 토, 금, 수)")]
        [Tooltip("글자 판 바탕색. 水(흑)는 어두운 배경에 묻히므로 판마다 테두리를 두른다.")]
        public Color[] ElementPlateColors =
        {
            new Color32(0x2F, 0x5D, 0x62, 0xFF), new Color32(0x9E, 0x2B, 0x25, 0xFF), new Color32(0xB8, 0x89, 0x2E, 0xFF),
            new Color32(0xE8, 0xE1, 0xD3, 0xFF), new Color32(0x1B, 0x1A, 0x18, 0xFF)
        };
        [Tooltip("판 위 글자색. 金(백) 판은 어두운 글자, 나머지는 밝은 글자.")]
        public Color[] ElementGlyphColors =
        {
            new Color32(0xE8, 0xE1, 0xD3, 0xFF), new Color32(0xE8, 0xE1, 0xD3, 0xFF), new Color32(0x1B, 0x1A, 0x18, 0xFF),
            new Color32(0x1B, 0x1A, 0x18, 0xFF), new Color32(0xE8, 0xE1, 0xD3, 0xFF)
        };
        public string[] ElementNames = { "목(木)", "화(火)", "토(土)", "금(金)", "수(水)" };
        [Tooltip("오행에 대응하는 스킬 이름 (기획안 5-1). 대응 자체는 DA_SajuStat가 정하고 여기는 표시 이름만.")]
        public string[] ElementSkillNames = { "일반공격", "강공격", "원거리 공격", "반격", "회피공격" };

        [Header("글자 표기 (천간 10, 지지 12 — EHeavenlyStem·EEarthlyBranch 순서)")]
        public string[] StemHanja = { "甲", "乙", "丙", "丁", "戊", "己", "庚", "辛", "壬", "癸" };
        public string[] StemHangul = { "갑", "을", "병", "정", "무", "기", "경", "신", "임", "계" };
        public string[] BranchHanja = { "子", "丑", "寅", "卯", "辰", "巳", "午", "未", "申", "酉", "戌", "亥" };
        public string[] BranchHangul = { "자", "축", "인", "묘", "진", "사", "오", "미", "신", "유", "술", "해" };

        [Header("입력 창")]
        public string InputTitle = "명식(命式)을 고하라";
        public string InputGuide = "태어난 날(양력)을 고하면 그대의 일주(日柱)가 정해진다.\n나머지 여섯 글자는 하늘이 정한다.";
        public string YearLabel = "년";
        public string MonthLabel = "월";
        public string DayLabel = "일";
        public string SubmitLabel = "고한다";
        public string RandomLabel = "운명에 맡긴다";
        public string BackLabel = "돌아간다";
        [Tooltip("입력할 수 있는 양력 연도 범위와 처음 고르는 연도.")]
        public int MinYear = 1900;
        public int MaxYear = 2100;
        public int DefaultYear = 2000;

        [Header("결과 창")]
        public string ResultTitle = "사주팔자(四柱八字)";
        [Tooltip("{0} 일간 한자, {1} 일간 한글, {2} 오행 이름, {3} 주스킬 이름")]
        public string DayMasterFormat = "일간 {0}({1}) · {2}  →  주스킬 {3}";
        [Tooltip("기둥 제목. 화면 순서 = 왼쪽부터 시주 / 일주 / 월주 / 연주 (기획안 4-8).")]
        public string[] PillarTitles = { "시주(時柱)", "일주(日柱)", "월주(月柱)", "연주(年柱)" };
        [Tooltip("일주가 생년월일에서 왔을 때 일주 기둥에 붙는 표시.")]
        public string BirthDayPillarBadge = "본명(本命)";
        [Tooltip("{0} 한글 읽기, {1} 오행 이름")]
        public string GlyphReadingFormat = "{0} · {1}";
        public string SkillSectionTitle = "스킬 피해 배율";
        [Tooltip("배율 숫자 형식 (기획안 9장: 소수점 둘째 자리).")]
        public string MultiplierFormat = "×{0:0.00}";
        [Tooltip("주스킬 줄에 붙는 표시.")]
        public string PrimarySkillMark = "주스킬";
        public string ConfirmLabel = "확인";
        public string ReinputLabel = "다시 입력";
        [Tooltip("로비 상단 표시. {0} 일주 한자 두 글자, {1} 일주 한글, {2} 일간 오행 이름, {3} 주스킬 이름")]
        public string LobbySummaryFormat = "나의 일주  {0}({1})  ·  {2}  ·  주스킬 {3}";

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

        public Color GetPlateColor(EFiveElement Element) => Pick(ElementPlateColors, Element, InkGray);
        public Color GetGlyphColor(EFiveElement Element) => Pick(ElementGlyphColors, Element, PaperWhite);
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
