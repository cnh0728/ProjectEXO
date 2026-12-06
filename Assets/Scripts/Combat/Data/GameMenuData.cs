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
        [Tooltip("첫 버튼의 왼쪽 위 (화면 왼쪽 위 기준, 아래로 +).")]
        public Vector2 FirstButtonPosition = new Vector2(162f, 248f);
        public Vector2 ButtonSize = new Vector2(278f, 62f);
        [Tooltip("버튼 윗변 사이 간격.")]
        [Min(0f)] public float ButtonSpacing = 174f;
        [Min(1f)] public float ButtonFontSize = 32f;
        public Color ButtonColor = new Color32(0x2A, 0x27, 0x23, 0xE6);
        public Color ButtonHoverColor = new Color32(0x4A, 0x44, 0x3B, 0xF2);
        public Color ButtonTextColor = new Color32(0xD8, 0xD0, 0xC0, 0xFF);
        public Color ButtonDisabledTextColor = new Color32(0x6A, 0x64, 0x5B, 0xFF);
        public string InventoryLabel = "인벤토리";
        public string StatusLabel = "스테이터스";
        public string SettingsLabel = "설정";
        public string QuitLabel = "게임 종료";

        [Header("ESC 돌아가기")]
        public string BackKey = "ESC";
        public string BackLabel = "돌아가기";
        [Tooltip("메뉴: 왼쪽 아래 기준 여백. 스테이터스: 오른쪽 아래 기준 여백.")]
        public Vector2 BackMargin = new Vector2(43f, 34f);
        [Min(1f)] public float BackKeySize = 64f;
        [Min(1f)] public float BackFontSize = 30f;
        public Color BackKeyColor = new Color32(0xE4, 0xE0, 0xD6, 0xFF);
        public Color BackKeyTextColor = new Color32(0x1B, 0x1A, 0x18, 0xFF);

        [Header("스테이터스 (UI 명세서 11장: 내 사주 / 상대 사주 나란히)")]
        public Color StatusBackColor = new Color32(0x1B, 0x1A, 0x18, 0xF5);
        [Tooltip("두 칸의 가운데가 화면 가운데에서 떨어진 거리.")]
        [Min(0f)] public float ColumnCenterOffset = 336f;
        public Vector2 ColumnSize = new Vector2(470f, 800f);
        [Tooltip("칸 윗변 (화면 위에서 아래로).")]
        [Min(0f)] public float ColumnTop = 140f;
        public string MyTitle = "내 사주";
        public string PartnerTitle = "상대 사주";
        public string NoPartnerText = "동료 없음";
        [Tooltip("{0} = 오행 한자, {1} = 주스킬 이름. 서식 태그는 TMP 리치 텍스트.")]
        public string HeaderFormat = "속성 <b>{0}</b>     주스킬 <b>{1}</b>";
        public string HealthLabel = "체력";
        public string StaminaLabel = "기력";
        [Min(1f)] public float TitleFontSize = 40f;
        [Min(1f)] public float BodyFontSize = 22f;
        [Min(1f)] public float GlyphFontSize = 38f;
        [Min(1f)] public float GlyphReadingFontSize = 14f;
        [Min(1f)] public float GlyphSize = 66f;
        [Min(1f)] public float SlotSize = 76f;
        public Color TitleColor = new Color32(0xD8, 0xD0, 0xC0, 0xFF);
        public Color BodyColor = new Color32(0x9C, 0x93, 0x85, 0xFF);
        public Color LineColor = new Color32(0x4A, 0x44, 0x3B, 0xFF);
        public Color SlotBackColor = new Color32(0x26, 0x24, 0x21, 0xFF);
        public Color HealthColor = new Color32(0xC0, 0x4A, 0x45, 0xFF);
        public Color StaminaColor = new Color32(0x4B, 0x8D, 0xBD, 0xFF);
        public Color BarBackColor = new Color32(0x3A, 0x37, 0x33, 0xFF);

        [Header("오행 배율 막대")]
        [Tooltip("위에서부터 그릴 순서 (피그마: 火 水 木 土 金).")]
        public EFiveElement[] RowOrder = { EFiveElement.Fire, EFiveElement.Water, EFiveElement.Wood, EFiveElement.Earth, EFiveElement.Metal };
        [Tooltip("막대가 꽉 차는 배율.")]
        [Min(0.1f)] public float MultiplierBarMax = 2.5f;
        public string MultiplierFormat = "0.00";
        [Tooltip("장신구로 더해진 부분의 색 = 오행 색에 이 불투명도.")]
        [Range(0f, 1f)] public float BonusAlpha = 0.45f;
        [Tooltip("주스킬 줄의 테두리 색 (튜토리얼 주스킬 표시와 같은 노랑).")]
        public Color PrimaryOutlineColor = new Color32(0xF2, 0xC9, 0x4C, 0xFF);
        [Min(1f)] public float RowHeight = 50f;
        [Min(1f)] public float BarHeight = 20f;
    }
}
