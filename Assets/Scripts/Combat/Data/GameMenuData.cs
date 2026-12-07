using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [CreateAssetMenu(fileName = "DA_GameMenu", menuName = "ProjectEXO/UI/Game Menu")]
    public sealed class GameMenuData : ScriptableObject
    {
        [Header("캔버스")]
        [Tooltip("HUD(3)보다 위, 인벤토리(10)·튜토리얼 말풍선(11)보다 아래.")]
        public int SortingOrder = 8;
        public Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

        [Header("ESC 메뉴 (UI 명세서 9장: 왼쪽 881을 덮는 그라데이션)")]
        [Min(1f)] public float OverlayWidth = 881f;
        public Color OverlayLeftColor = new Color32(0x0E, 0x0D, 0x0C, 0xF0);
        public Color OverlayRightColor = new Color32(0x0E, 0x0D, 0x0C, 0x00);
        [Tooltip("첫 버튼의 왼쪽 위 (화면 왼쪽 위 기준, 아래로 +). 버튼 모양·크기는 DA_UiCommon.")]
        public Vector2 FirstButtonPosition = new Vector2(162f, 248f);
        [Tooltip("버튼 윗변 사이 간격 (버튼 높이 62 + 명세 간격 112).")]
        [Min(0f)] public float ButtonSpacing = 174f;
        public string InventoryLabel = "인벤토리";
        public string StatusLabel = "스테이터스";
        public string SettingsLabel = "설정";
        public string QuitLabel = "게임 종료";
        [Tooltip("게임 종료를 눌렀을 때 확인 팝업 문구 (ESC_E07).")]
        public string QuitConfirmText = "시작 화면으로 돌아가시겠습니까?";

        [Header("ESC 돌아가기 (키 모양·글자 크기는 DA_UiCommon)")]
        public string BackKey = "ESC";
        public string BackLabel = "돌아가기";
        [Tooltip("메뉴: 왼쪽 아래 기준 여백. 스테이터스: 오른쪽 아래 기준 여백.")]
        public Vector2 BackMargin = new Vector2(43f, 34f);

        [Header("스테이터스 (UI 명세서 11장: 내 사주 / 상대 사주 나란히)")]
        [Tooltip("배경 이미지 없이 화면 전체를 덮는 반투명 덮개 (명세 UI_Status_Dim, 불투명도 [TBD] — 75% 임시). 전투 중에는 덮개 없음.")]
        public Color StatusDimColor = new Color32(0x0E, 0x0D, 0x0C, 0xBF);
        [Tooltip("전투 중 UI 불투명도 (명세 11-5).")]
        [Range(0f, 1f)] public float StatusCombatAlpha = 0.4f;
        [Tooltip("내 패널 왼쪽 위 (피그마 X 400, Y 149).")]
        public Vector2 MyPanelPosition = new Vector2(400f, 149f);
        [Tooltip("동료 패널 왼쪽 위 (피그마 X 1072, Y 149).")]
        public Vector2 PartnerPanelPosition = new Vector2(1072f, 149f);
        public Vector2 PanelSize = new Vector2(448f, 782f);
        public FSajuSummaryLayout PanelLayout = new FSajuSummaryLayout();
        public FSajuSummaryStyle PanelStyle = new FSajuSummaryStyle();
        public string MyTitle = "내 사주";
        public string PartnerTitle = "상대 사주";
        public string NoPartnerText = "동료 없음";
        [Tooltip("쓰러진 플레이어 패널 제목 옆 표시 (명세 STS_E06 사망 상태).")]
        public string DownedTag = "잠식";
        [Tooltip("쓰러진 플레이어 패널 전체 불투명도 (회색 처리와 함께).")]
        [Range(0f, 1f)] public float DownedPanelAlpha = 0.5f;
        [Tooltip("{0} = 일간 오행 한자, {1} = 주스킬 이름. 서식 태그는 TMP 리치 텍스트.")]
        public string HeaderFormat = "속성 <b>{0}</b>     주스킬 <b>{1}</b>";
        public float TitleHeight = 48f;
        public float HeaderTop = 56f;
        public float HeaderHeight = 29f;
        [Min(1f)] public float TitleFontSize = 40f;
        [Min(1f)] public float BodyFontSize = 22f;
        public Color TitleColor = new Color32(0xD8, 0xD0, 0xC0, 0xFF);
        public Color BodyColor = new Color32(0x9C, 0x93, 0x85, 0xFF);
        public Color DownedTagColor = new Color32(0xB0, 0x3A, 0x32, 0xFF);

        [Header("스테이터스 체력·기력 (STS_E06: 상자 432 × 94, 막대 363 × 24 / 361 × 16)")]
        public Vector2 GaugeBoxPosition = new Vector2(8f, 419f);
        public Vector2 GaugeBoxSize = new Vector2(432f, 94f);
        [Min(1f)] public float GaugeLabelWidth = 64f;
        public Vector2 HealthBarSize = new Vector2(363f, 24f);
        public Vector2 StaminaBarSize = new Vector2(361f, 16f);
        public float HealthBarTop = 14f;
        public float StaminaBarTop = 60f;
        public string HealthLabel = "체력";
        public string StaminaLabel = "기력";
        [Tooltip("{0} = 현재, {1} = 최대.")]
        public string GaugeValueFormat = "{0} / {1}";
        [Min(1f)] public float GaugeValueFontSize = 16f;
        public Color GaugeBoxColor = new Color32(0x14, 0x12, 0x11, 0x99);
        public Color HealthColor = new Color32(0xC0, 0x4A, 0x45, 0xFF);
        public Color StaminaColor = new Color32(0x4B, 0x8D, 0xBD, 0xFF);
        public Color BarBackColor = new Color32(0x3A, 0x37, 0x33, 0xFF);
        public Color GaugeValueColor = new Color32(0xF2, 0xEC, 0xE0, 0xFF);
    }
}
