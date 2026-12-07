using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    // UI 명세서 10장 [UI_Inventory]. Positions are top-left pixels on the 1920×1080 canvas (down is +).
    [CreateAssetMenu(menuName = "ProjectEXO/UI/Inventory Ui Data", fileName = "DA_InventoryUi")]
    public sealed class InventoryUiData : ScriptableObject
    {
        [Header("바탕 (INV_E01)")]
        [Tooltip("화면 전체 한지·나무 바탕. 비어 있으면 아래 색만.")]
        public Sprite BackgroundSprite;
        public Color BackgroundColor = Color.white;
        [Tooltip("열고 닫는 시간은 DA_UiCommon.WindowFadeSeconds.")]
        public Color TitleColor = new Color32(0xD8, 0xD0, 0xC0, 0xFF);
        public Color BodyColor = new Color32(0xE8, 0xDF, 0xCC, 0xFF);

        [Header("왼쪽 스테이터스 영역 (INV_E02·03·04·07)")]
        public FSajuSummaryLayout StatusLayout = new FSajuSummaryLayout
        {
            GlyphPosition = new Vector2(221f, 220f),
            WeaponPosition = new Vector2(549f, 253f),
            AccessoryPosition = new Vector2(202f, 400f),
            BarsPosition = new Vector2(210f, 636f),
        };
        public FSajuSummaryStyle StatusStyle = new FSajuSummaryStyle();

        [Header("체력 문구 (INV_E05)")]
        public Vector2 HealthLabelPosition = new Vector2(210f, 523f);
        public Vector2 HealthValuePosition = new Vector2(376f, 523f);
        public Vector2 HealthTextSize = new Vector2(160f, 32f);
        public string HealthLabel = "체력";
        [Tooltip("{0} = 현재, {1} = 최대.")]
        public string HealthValueFormat = "{0} / {1}";
        [Min(1f)] public float HealthFontSize = 24f;

        [Header("주스킬 (INV_E06: 얇은 둥근 테두리 꼬리표 + 오행 색 스킬 이름)")]
        public Vector2 PrimaryLabelPosition = new Vector2(210f, 570f);
        public Vector2 PrimaryTagSize = new Vector2(72f, 32f);
        [Tooltip("9분할 둥근 테두리. 바탕은 비운다.")]
        public Sprite PrimaryTagSprite;
        [Tooltip("테두리·글자 모두 본문보다 흐리게 — 강조는 스킬 이름의 오행 색이 맡는다.")]
        public Color PrimaryTagColor = new Color32(0xB6, 0xA5, 0x8B, 0xB3);
        [Min(1f)] public float PrimaryTagFontSize = 18f;
        [Min(0f)] public float PrimaryValueGap = 14f;
        [Min(1f)] public float PrimaryValueWidth = 240f;
        public string PrimaryLabel = "주스킬";

        [Header("무기·물약 칸 (INV_E08: 쌍검·활·물약)")]
        public Vector2 WeaponCellsPosition = new Vector2(825f, 284f);
        [Min(1f)] public float WeaponCellSize = 82f;
        [Min(0f)] public float WeaponCellGap = 12f;
        [Tooltip("무기 칸 수. 카탈로그의 장비(무기) 순서대로 채우고 남는 칸에 물약.")]
        [Min(1)] public int WeaponCellCount = 3;
        [Tooltip("갖고 있지 않은 무기 칸의 불투명도.")]
        [Range(0f, 1f)] public float UnownedAlpha = 0.35f;
        [Tooltip("{0} = 물약 수량.")]
        public string PotionCountFormat = "{0}";
        [Min(1f)] public float CountFontSize = 18f;
        public Color SelectedFrameColor = new Color32(0xB0, 0x3A, 0x32, 0xFF);

        [Header("보관함 (INV_E09)")]
        public Vector2 StoragePosition = new Vector2(736f, 412f);
        [Min(1f)] public float StorageCellSize = 80f;
        [Min(0f)] public float StorageCellGap = 12f;
        [Min(1)] public int StorageColumns = 5;
        [Tooltip("그리는 칸 수. 실제 용량은 PartyInventory.LootSlots (둘이 같아야 한다 — EditMode 테스트).")]
        [Min(1)] public int StorageCellCount = 20;
        [Tooltip("마우스를 올린 칸 테두리 색.")]
        public Color HoverFrameColor = new Color32(0xB0, 0x3A, 0x32, 0xFF);
        public string EquippedMark = "장착";
        public Vector2 EquippedMarkSize = new Vector2(33f, 18f);
        public Color EquippedMarkColor = new Color32(0xB0, 0x3A, 0x32, 0xFF);
        public Color EquippedMarkTextColor = new Color32(0xF2, 0xEC, 0xE0, 0xFF);
        [Min(1f)] public float EquippedMarkFontSize = 12f;

        [Header("아이템 정보 (INV_E10, 마우스를 올린 동안)")]
        public Vector2 InfoNamePosition = new Vector2(1294f, 412f);
        public Vector2 InfoNameSize = new Vector2(285f, 40f);
        [Min(1f)] public float InfoNameFontSize = 30f;
        public Vector2 InfoDescriptionPosition = new Vector2(1294f, 458f);
        public Vector2 InfoDescriptionSize = new Vector2(285f, 126f);
        [Min(1f)] public float InfoBodyFontSize = 18f;
        public Vector2 InfoEffectPosition = new Vector2(1294f, 596f);
        public Vector2 InfoEffectSize = new Vector2(485f, 160f);
        public Color InfoEffectColor = new Color32(0xB6, 0xA5, 0x8B, 0xFF);
        public Vector2 InfoIconPosition = new Vector2(1594f, 400f);
        [Min(1f)] public float InfoIconSize = 185f;

        [Header("안내 (INV_E11)")]
        public Vector2 NoticePosition = new Vector2(660f, 826f);
        public Vector2 NoticeSize = new Vector2(600f, 45f);
        public string SlotsFullText = "장착할 수 있는 최대 아이템 개수를 초과하였습니다.";
        [Min(0f)] public float NoticeSeconds = 3f;
        public Color NoticeBackColor = new Color32(0x14, 0x12, 0x11, 0xCC);
        [Min(1f)] public float NoticeFontSize = 22f;

        [Header("장착 중 버리기 확인 (INV_E12, 기본 선택 = 취소)")]
        public string DropEquippedConfirmText = "장착 중인 아이템입니다. 버리시겠습니까?";

        [Header("돌아가기 (INV_E13, 키 모양은 DA_UiCommon)")]
        public string BackKey = "ESC";
        public string BackLabel = "돌아가기";
        [Tooltip("오른쪽 아래 모서리에서 안쪽으로.")]
        public Vector2 BackMargin = new Vector2(43f, 34f);

        [Header("전투 중 · 공격 중 (INV_S02·S03)")]
        [Range(0f, 1f)] public float CombatAlpha = 0.4f;
        [Tooltip("전투 중 왼쪽 스테이터스 영역 이동 (X202 → X168).")]
        public float CombatStatusOffsetX = -34f;
        [Tooltip("전투 중 무기·보관함 영역 이동 (X736 → X1224).")]
        public float CombatStorageOffsetX = 488f;

        [Header("아이템 효과 문구")]
        public FItemEffectStrings EffectStrings = new FItemEffectStrings();
    }

    [Serializable]
    public sealed class FItemEffectStrings
    {
        [Tooltip("{0} = 항목, {1} = 현재, {2} = 장착 후")] public string StatPreviewFormat = "{0}  {1} → <b>{2}</b>";
        [Tooltip("{0} = 항목, {1} = 변화량")] public string StatDeltaFormat = "{0}  <b>{1}</b>";
        public string CostPrefix = "대가 · ";
        public string WeaponOffDetail = "현재 무기에서 효과 없음";
        public string NoPrimaryConditionNote = "적용 조건: 주스킬 0명 연계";
        [Tooltip("착용자 주스킬이 조건 스킬과 같아 0명 연계가 성립하지 않을 때. {0} = 주스킬 이름")] public string NoPrimaryInactiveFormat = "현재 효과 없음 — 내 주스킬이 {0}";
        [Tooltip("같은 장신구를 1개 장착 중일 때 다음 체감 단계 안내")] public string NextStackHint = "다음 단계까지 1개 더";
        public string Unknown = "미정";
        [Tooltip("EItemStatField 순서 25개")]
        public string[] StatFieldNames =
        {
            "사주 기운", "연속 입력 유예", "마지막 타 배율", "백어택 범위", "백어택 배율", "약점 판정 반경", "약점 열림 연장", "약점 피해 배율",
            "활 최대 배율", "반격 창", "반격 배율", "정밀 회피 창", "회피공격 배율", "표시 재사용", "표시 유지", "그로기 시간", "그로기 중 내 피해 배율",
            "0명 연계 태세 감소", "가드·패링 기력", "회피 기력", "최대 HP", "최대 기력", "기력 회복 대기", "초당 기력 회복", "물약 회복량"
        };
        [Tooltip("EPlayerSkill 순서: None, LightAttack, HeavyAttack, Counter, DodgeAttack, Ranged")]
        public string[] SkillNames = { "미정", "일반공격", "강공격", "반격", "회피공격", "원거리" };

        public string FieldName(EItemStatField Field)
        {
            int Index = (int)Field;
            return StatFieldNames != null && Index >= 0 && Index < StatFieldNames.Length ? StatFieldNames[Index] : Field.ToString();
        }

        public string SkillName(EPlayerSkill Skill)
        {
            int Index = (int)Skill;
            return Skill != EPlayerSkill.None && SkillNames != null && Index >= 0 && Index < SkillNames.Length ? SkillNames[Index] : Unknown;
        }
    }
}
