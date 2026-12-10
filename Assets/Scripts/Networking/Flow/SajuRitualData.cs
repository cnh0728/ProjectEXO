using ProjectEXO.Combat.Core;
using TMPro;
using UnityEngine;

namespace ProjectEXO.Networking.Flow
{
    [CreateAssetMenu(menuName = "ProjectEXO/UI/Saju Ritual Data", fileName = "DA_SajuRitual")]
    public sealed class SajuRitualData : ScriptableObject
    {
        [Header("종이")]
        public Sprite PaperSprite;
        [Tooltip("EXO/UI/PaperBurn 셰이더 머티리얼. 실행 중에는 복제본을 쓴다.")]
        public Material BurnMaterial;
        [Tooltip("종이 그림이 밝아 어둡게 누른다.")]
        public Color PaperTint = new Color(0.70f, 0.66f, 0.62f, 1f);
        [Min(100f)] public float PaperHeight = 640f;
        [Tooltip("화면 가운데 기준 종이 중심 위치 (캔버스 단위).")]
        public Vector2 PaperOffset = new Vector2(0f, 50f);

        [Header("타는 모양 (셰이더와 글자·불티가 같이 쓴다)")]
        [Tooltip("불이 붙는 자리 (종이 UV, 왼쪽 아래 0,0).")]
        public Vector2 Ignition = new Vector2(0.78f, 0.02f);
        [Min(0.1f)] public float NoiseScale = 5f;
        [Range(0f, 1f)] public float NoiseAmount = 0.35f;
        [Range(0.001f, 0.1f)] public float GlowWidth = 0.012f;
        [Range(0.001f, 0.2f)] public float CharWidth = 0.03f;
        [Range(0.001f, 0.4f)] public float ScorchWidth = 0.12f;

        [Header("글꼴")]
        [Tooltip("붓글씨 (숫자·점사). 한자가 없다.")] public TMP_FontAsset BrushFont;
        [Tooltip("한자 (燒紙·戊午).")] public TMP_FontAsset HanjaFont;

        [Header("종이 위 글자 (종이 중심 기준 위치)")]
        public string PaperHeader = "燒 紙";
        public float PaperHeaderSize = 32f;
        public Vector2 PaperHeaderPosition = new Vector2(0f, 256f);
        public string YearSuffix = "년";
        public string MonthSuffix = "월";
        public string DaySuffix = "일 생";
        public string PaperFooter = "이 몸의 명을 고하나이다";
        public float PaperFooterSize = 33f;
        public Vector2 PaperFooterPosition = new Vector2(0f, -201f);
        public float DigitSize = 84f;
        public float SuffixSize = 50f;
        public Vector2 YearFieldPosition = new Vector2(-41f, 87f);
        public Vector2 YearFieldSize = new Vector2(190f, 100f);
        public Vector2 YearSuffixPosition = new Vector2(86f, 80f);
        public Vector2 MonthFieldPosition = new Vector2(-124f, -64f);
        public Vector2 DayFieldPosition = new Vector2(41f, -64f);
        public Vector2 ShortFieldSize = new Vector2(100f, 100f);
        public Vector2 MonthSuffixPosition = new Vector2(-58f, -71f);
        public Vector2 DaySuffixPosition = new Vector2(125f, -71f);
        [Min(1f)] public float UnderlineThickness = 2f;
        [Tooltip("빈칸 커서 높이. 붓 글꼴은 위아래 여백이 커서 기본 커서가 숫자의 두 배가 되어 직접 그린다.")]
        [Min(1f)] public float CaretHeight = 60f;
        [Min(1f)] public float CaretWidth = 2f;
        [Tooltip("빈칸 가운데 기준 커서 높이 보정.")]
        public float CaretOffsetY = 4f;
        [Tooltip("마지막 숫자와 커서 사이 간격.")]
        public float CaretGap = 6f;
        [Tooltip("깜빡임 반 주기(초): 이만큼 보이고 이만큼 숨는다.")]
        [Min(0.05f)] public float CaretBlinkSeconds = 0.5f;

        [Header("먹 색")]
        [Tooltip("적은 숫자 (갓 쓴 먹).")] public Color FreshInk = new Color32(0x2A, 0x09, 0x07, 0xFF);
        [Tooltip("미리 찍혀 있는 글자·밑줄.")] public Color PrintedInk = new Color32(0x2A, 0x1D, 0x10, 0xEB);
        [Tooltip("불이 닿기 직전 달아오른 숫자.")] public Color FreshInkHot = new Color32(0xFF, 0x8C, 0x2E, 0xFF);
        public Color PrintedInkHot = new Color32(0xCC, 0x52, 0x19, 0xFF);
        [Tooltip("불이 닿기 전 글자가 달아오르기 시작하는 진행값 폭.")]
        [Range(0f, 0.2f)] public float FreshInkHeatLead = 0.07f;
        [Range(0f, 0.2f)] public float PrintedInkHeatLead = 0.035f;
        [Tooltip("글자가 사라지는 시점을 불길보다 살짝 늦춘다 (숯 띠 위에서 사라지게).")]
        [Range(0f, 0.1f)] public float InkBurnDelay = 0.012f;

        [Header("화면 글자")]
        public float TitleSize = 40f;
        public Vector2 TitlePosition = new Vector2(0f, 420f);
        public float EyebrowSize = 22f;
        public Vector2 EyebrowPosition = new Vector2(0f, 470f);
        public string Guide = "태어난 날(양력)을 적어 사르면 그날의 일주가 드러난다.  나머지 여섯 글자는 하늘이 정한다.";
        public float GuideSize = 22f;
        public Vector2 GuidePosition = new Vector2(0f, -305f);
        public string InvalidDate = "그런 날은 없다.  다시 적으라.";
        public Color InvalidColor = new Color32(0xB0, 0x3A, 0x30, 0xFF);
        [Min(0f)] public float InvalidFlashSeconds = 0.8f;
        public Vector2 InvalidPosition = new Vector2(0f, -340f);

        [Header("버튼 (화면 가운데 기준)")]
        public Vector2 SubmitPosition = new Vector2(0f, -405f);
        public Vector2 SubmitSize = new Vector2(300f, 90f);
        public Vector2 RandomPosition = new Vector2(-330f, -405f);
        public Vector2 BackPosition = new Vector2(330f, -405f);
        public float SecondaryButtonSize = 24f;
        public Color SecondaryColor = new Color32(0x85, 0x80, 0x7A, 0xFF);
        public Color SecondaryHoverColor = new Color32(0xD8, 0xD4, 0xCC, 0xFF);

        [Header("드러남 — 일주 두 글자와 점사")]
        public float GlyphSize = 180f;
        public Vector2 StemGlyphPosition = new Vector2(-100f, 80f);
        public Vector2 BranchGlyphPosition = new Vector2(100f, 80f);
        [Tooltip("일간을 짚을 때 지지 글자를 낮추는 불투명도.")]
        [Range(0f, 1f)] public float BranchDimAlpha = 0.3f;
        [Min(1f)] public float StemHighlightScale = 1.12f;
        public Color GlyphGlowColor = new Color32(0xE0, 0x66, 0x1E, 0x60);
        public Vector2 GlyphGlowSize = new Vector2(620f, 360f);
        [Tooltip("{0} 일주 한글 읽기 (예: 무오)")]
        public string DayLineFormat = "그대가 난 날은 {0}일이라.";
        [Tooltip("운명에 맡겼을 때. {0} 일주 한글 읽기")]
        public string FateDayLineFormat = "하늘이 정한 날은 {0}일이라.";
        [Tooltip("{0} 일간 한자, {1} 일간 한글, {2} 오행 말 (ElementPhrases)")]
        public string StemLineFormat = "날의 머리 {0}({1}),  {2}의 기운이다.";
        [Tooltip("오행 말 (목, 화, 토, 금, 수 순).")]
        public string[] ElementPhrases = { "나무(木)", "불(火)", "흙(土)", "쇠(金)", "물(水)" };
        [Tooltip("점사 (목, 화, 토, 금, 수 순). 주스킬을 돌려 말한다.")]
        public string[] ElementOmens =
        {
            "나무의 기운이 곧으니 칼을 곧게 휘두르라",
            "불의 기운이 사나우니 힘을 실어 내리치라",
            "흙의 기운이 짙으니 멀리서 쏘라",
            "쇠의 기운이 단단하니 받아서 되치라",
            "물의 기운이 흐르니 흘려 피하며 베라"
        };
        public float LineSize = 34f;
        public float OmenSize = 46f;
        public Vector2 DayLinePosition = new Vector2(0f, -70f);
        public Vector2 StemLinePosition = new Vector2(0f, -130f);
        public Vector2 OmenPosition = new Vector2(0f, -220f);
        public Color LineColor = new Color32(0xA0, 0x9A, 0x93, 0xFF);
        public Color OmenColor = new Color32(0xD8, 0xD4, 0xCC, 0xFF);

        [Header("결과 창 '왜' 한 줄")]
        [Tooltip("{0} 날 (DateFormat 또는 FateDate), {1} 일주 한자, {2} 일간 한자, {3} 오행 한자, {4} 주스킬 이름")]
        public string WhyLineFormat = "{0}  →  {1}日  →  {2}({3})  →  {4}";
        [Tooltip("{0} 년, {1} 월, {2} 일")]
        public string DateFormat = "{0}.{1}.{2}";
        public string FateDate = "하늘이 정한 날";
        [Tooltip("요약 띠 첫 줄 크기 (본문 대비 %).")]
        [Range(30, 100)] public int WhyLineSizePercent = 72;
        public Color WhyLineColor = new Color32(0x85, 0x80, 0x7A, 0xFF);

        [Header("시간 (초)")]
        [Tooltip("불이 붙어 천천히 번지는 시간.")] [Min(0f)] public float IgniteSeconds = 0.5f;
        [Tooltip("이 진행값까지가 불붙는 구간.")] [Range(0f, 0.5f)] public float IgniteProgress = 0.12f;
        [Min(0.1f)] public float BurnSeconds = 2.4f;
        [Tooltip("다 탄 뒤 불티가 모이기 시작할 때까지.")] [Min(0f)] public float AfterBurnSeconds = 0.25f;
        [Min(0.01f)] public float GlyphRevealSeconds = 0.9f;
        [Min(0f)] public float DayLineDelay = 0.3f;
        [Min(0f)] public float StemLineDelay = 1.3f;
        [Min(0f)] public float OmenDelay = 1.3f;
        [Min(0.01f)] public float LineFadeSeconds = 0.45f;
        [Tooltip("점사가 다 나온 뒤 결과 창으로 넘어갈 때까지. 누르면 바로 넘어간다.")]
        [Min(0f)] public float HoldSeconds = 2.2f;

        [Header("불티·재·연기 (개수 상한)")]
        public Sprite EmberSprite;
        public Sprite AshSprite;
        public Sprite SmokeSprite;
        [Range(0, 128)] public int MaxEmbers = 64;
        [Range(0, 32)] public int MaxAsh = 16;
        [Range(0, 12)] public int MaxSmoke = 6;
        [Tooltip("종이 위에 미리 뿌려 두는 불티 시작점 수. 불길이 지나가면 하나씩 날린다.")]
        [Range(0, 400)] public int EmberSeeds = 160;
        [Tooltip("시작점 몇 개마다 하나를 재로 날린다.")]
        [Min(1)] public int AshEvery = 5;
        public Vector2 EmberLife = new Vector2(0.8f, 1.4f);
        public Vector2 EmberRise = new Vector2(120f, 230f);
        public Vector2 EmberSize = new Vector2(6f, 13f);
        public float EmberSway = 18f;
        public Color EmberCore = new Color32(0xFF, 0xD0, 0x8A, 0xFF);
        public Color EmberGlow = new Color32(0xE0, 0x66, 0x1E, 0xFF);
        public Vector2 AshLife = new Vector2(1.4f, 2.0f);
        public Vector2 AshRise = new Vector2(50f, 95f);
        public Vector2 AshSize = new Vector2(10f, 17f);
        public Color AshColor = new Color32(0x17, 0x10, 0x0A, 0xD8);
        [Min(0.05f)] public float SmokeInterval = 0.35f;
        [Min(0.1f)] public float SmokeLife = 2.5f;
        public Vector2 SmokeSize = new Vector2(120f, 280f);
        public float SmokeRise = 45f;
        public Color SmokeColor = new Color32(0x4A, 0x44, 0x3E, 0x30);
        [Tooltip("드러남 때 남은 불티가 글자 쪽으로 끌려가는 세기 (1초에 남은 거리의 비율).")]
        [Min(0f)] public float GatherStrength = 3.5f;
        [Tooltip("드러남 때 글자 둘레에서 새로 피어오르는 불티 수.")]
        [Range(0, 64)] public int GatherBurst = 28;

        [Header("화면 열빛")]
        public Color HeatGlowColor = new Color32(0xD2, 0x60, 0x1E, 0x5F);
        public Vector2 HeatGlowSize = new Vector2(1520f, 1280f);

        [Header("효과음 자리 (비워 두면 소리 없음)")]
        [Tooltip("불이 붙을 때.")] public AudioClip IgniteClip;
        [Tooltip("타오를 때.")] public AudioClip BurnClip;
        [Tooltip("일주 글자가 드러날 때.")] public AudioClip RevealClip;
        [Tooltip("점사가 나올 때.")] public AudioClip OmenClip;
        [Tooltip("날을 잘못 적었을 때.")] public AudioClip InvalidClip;

        public FPaperBurnShape BuildShape(float Aspect)
        {
            return new FPaperBurnShape
            {
                Ignition = Ignition, Aspect = Aspect, NoiseScale = NoiseScale, NoiseAmount = NoiseAmount,
                GlowWidth = GlowWidth, CharWidth = CharWidth, ScorchWidth = ScorchWidth
            };
        }

        public string GetElementPhrase(EFiveElement Element) => Pick(ElementPhrases, Element);
        public string GetElementOmen(EFiveElement Element) => Pick(ElementOmens, Element);

        private static string Pick(string[] Values, EFiveElement Element)
        {
            int Index = (int)Element - (int)EFiveElement.Wood;
            return Values != null && Index >= 0 && Index < Values.Length ? Values[Index] : string.Empty;
        }
    }
}
