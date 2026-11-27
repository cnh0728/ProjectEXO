using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Networking
{
    [Serializable]
    public sealed class InventoryUiStrings
    {
        public string Title = "소지품";

        [Header("헤더 — 플레이어 칩")]
        [Tooltip("{0} = 참가 순서 슬롯 (1·2)")] public string MemberLocalFormat = "P{0} 나";
        [Tooltip("{0} = 참가 순서 슬롯 (1·2)")] public string MemberPartnerFormat = "P{0} 동료";
        [Tooltip("동료가 아직 없을 때 칩에 쓰는 문구")] public string MemberPartnerAbsent = "P2 대기 중";

        [Header("섹션 (왼쪽 패널, 위에서부터)")]
        [Tooltip("{0} = 섹션 제목, {1} = 부제, {2} = 부제 색 HEX (테마 TextMuted)")]
        public string SectionHeaderFormat = "<b>{0}</b>   <size=78%><color=#{2}>· {1}</color></size>";
        public string SectionPotionTitle = "물약";
        [Tooltip("[2026-11-08 변경] 설명조 문구 제거(개발자 지시). 비워 두면 제목만 표시한다.")] public string SectionPotionHint = string.Empty;
        public string SectionEquipmentTitle = "장비";
        [Tooltip("비워 두면 제목만 표시한다.")] public string SectionEquipmentHint = string.Empty;
        public string SectionLootTitle = "획득 아이템";
        [Tooltip("{0} = 획득 아이템 종류 수, {1} = 격자 칸 수")] public string SlotCountFormat = "{0} / {1}";
        [Tooltip("{0} = 현재 수량, {1} = 최대 수량 (물약 줄·효과 줄)")] public string StackFormat = "{0}/{1}";

        [Header("장비 배지")]
        [Tooltip("[2026-11-08 변경] 내가 장착 중인 장비 카드의 배지. 동료 배지는 두지 않는다(개발자 지시: 남은 사본이 없으면 장착 버튼 비활성으로만 표현).")]
        public string BadgeEquipped = "장착 중";
        [Tooltip("[2026-11-08 추가] 장비 카드의 보유 수량. {0} = 수량 (DEC-054: 수량 = 동시에 쓸 수 있는 인원)")] public string EquipCountFormat = "×{0}";

        [Header("상세 패널")]
        public string DetailTabItem = "아이템 정보";
        public string DetailTabSaju = "우리 사주";
        public string ActionUse = "사용하기";
        public string ActionEquip = "장착하기";
        public string ActionEquipped = "장착 중";
        [Tooltip("보유 수량만큼 동료가 장착 중이라 장착할 수 없을 때")] public string ActionLockedByPartner = "동료 사용 중";
        public string ActionUnavailable = "사용 불가";
        public string KindCurrency = "재화";
        public string KindConsumable = "소모품";
        public string KindEquipment = "장비";
        public string NotOwned = "미보유";
        public string NoSelection = "아이템을 선택해 주세요";
        [Tooltip("{0} = 회복량, {1} = 현재 수량, {2} = 최대 수량")] public string EffectHealFormat = "체력 {0} 회복 · 남은 수량 {1}/{2}";
        [Tooltip("[2026-11-08 추가] 장비 상세 줄. {0} = 보유 수량, {1} = 장착 중인 인원")] public string EffectEquipFormat = "보유 {0} · 사용 중 {1}";

        [Header("장신구 (아이템 기획안)")]
        public string KindAccessory = "장신구";
        public string ActionEquipAccessory = "장착하기";
        public string ActionAccessoryNoSlot = "빈 칸 없음";
        public string ActionAccessoryInCombat = "전투 중";
        [Tooltip("{0} = 장착 수, {1} = 열린 칸 수")] public string AccessoryHeaderFormat = "<b>장착</b>  {0} / {1}";
        public string AccessoryCombatLocked = "전투 중 — 장착 변경 불가";
        public string AccessoryNoEffect = "효과 없음";
        public string AccessoryWeaponOff = "무기 불일치";
        [Tooltip("{0} = 적용 비율 (%)")] public string AccessoryRateFormat = "{0}%";
        [Tooltip("{0} = 보유 수, {1} = 장착 수")] public string AccessoryOwnedFormat = "보유 {0} · 장착 {1}";
        [Tooltip("{0} = 항목, {1} = 현재, {2} = 장착 후")] public string StatPreviewFormat = "{0}  {1} → <b>{2}</b>";
        [Tooltip("{0} = 항목, {1} = 변화량")] public string StatDeltaFormat = "{0}  <b>{1}</b>";
        public string CostPrefix = "대가 · ";
        public string WeaponOffDetail = "현재 무기에서 효과 없음";
        public string NoPrimaryConditionNote = "적용 조건: 주스킬 0명 연계";
        [Tooltip("착용자 주스킬이 조건 스킬과 같아 0명 연계가 성립하지 않을 때. {0} = 주스킬 이름")] public string NoPrimaryInactiveFormat = "현재 효과 없음 — 내 주스킬이 {0}";
        [Tooltip("같은 장신구를 1개 장착 중일 때 다음 체감 단계 안내")] public string NextStackHint = "다음 단계까지 1개 더";
        [Tooltip("EItemStatField 순서 25개")]
        public string[] StatFieldNames =
        {
            "사주 기운", "연속 입력 유예", "마지막 타 배율", "백어택 범위", "백어택 배율", "약점 판정 반경", "약점 열림 연장", "약점 피해 배율",
            "활 최대 배율", "반격 창", "반격 배율", "정밀 회피 창", "회피공격 배율", "표시 재사용", "표시 유지", "그로기 시간", "그로기 중 내 피해 배율",
            "0명 연계 태세 감소", "가드·패링 기력", "회피 기력", "최대 HP", "최대 기력", "기력 회복 대기", "초당 기력 회복", "물약 회복량"
        };
        [Tooltip("{0} = 아이템 이름, {1} = 한 줄 효과")] public string PickupNoticeFormat = "획득  <b>{0}</b>   {1}";
        [Tooltip("{0} = 새 칸 수")] public string SlotIncreasedFormat = "장착 칸 +1  (이제 {0}칸)";

        [Header("우리 사주 탭")]
        public string SajuNicknameLabel = "닉네임";
        public string SajuElementLabel = "오행";
        public string SajuSkillLabel = "주스킬";
        [Tooltip("{0} = 항목 이름, {1} = 값")] public string SajuLineFormat = "{0}   <b>{1}</b>";
        [Tooltip("값이 아직 없을 때 (동료 미접속·오행 None)")] public string Unknown = "미정";
        [Tooltip("EFiveElement 순서: None, Wood, Fire, Earth, Metal, Water. None은 Unknown으로 표시")]
        public string[] ElementNames = { "미정", "목(木)", "화(火)", "토(土)", "금(金)", "수(水)" };
        [Tooltip("EPlayerSkill 순서: None, LightAttack, HeavyAttack, Counter, DodgeAttack, Ranged")]
        public string[] SkillNames = { "미정", "일반공격", "강공격", "반격", "회피공격", "원거리" };

        [Header("사주 미리보기 레이더")]
        [Tooltip("{0} = 스킬 이름, {1} = 배율")] public string SajuRadarAxisFormat = "{0}\n{1}";
        [Tooltip("{0} = 스킬 이름, {1} = 지금, {2} = 장착 후")] public string SajuRadarAxisUpFormat = "{0}\n{1} → <b>{2}</b> ▲";
        [Tooltip("{0} = 스킬 이름, {1} = 지금, {2} = 장착 후, {3} = 감소 색 HEX. 색만으로 구분하지 않도록 ▼를 붙인다")] public string SajuRadarAxisDownFormat = "{0}\n{1} → <color=#{3}>{2} ▼</color>";
        [Tooltip("주스킬 축 이름 뒤에 붙는 표식")] public string SajuRadarPrimaryTag = " <size=80%>(주)</size>";
        [Tooltip("{0} = 배율 숫자 형식")] public string SajuRadarNumberFormat = "0.00";
        [Tooltip("장착하면 주스킬이 바뀔 때. {0} = 새 주스킬")] public string PrimarySwitchFormat = "주스킬 → <b>{0}</b>";
        [Tooltip("우리 사주 탭 레이더 아래. {0} = 지금 주스킬")] public string SajuRadarPrimaryFormat = "주스킬  <b>{0}</b>";

        [Header("푸터")]
        [Tooltip("하단 조작 안내. 구현된 키(I, ESC)만 적는다. <b>·<color> 같은 TMP 리치 텍스트를 쓸 수 있다.")]
        public string Controls = "<b><color=#D9B36C>[ I ]</color></b>  열기 / 닫기        <b><color=#D9B36C>[ ESC ]</color></b>  닫기";

        public string FieldName(EItemStatField Field)
        {
            int Index = (int)Field;
            return StatFieldNames != null && Index >= 0 && Index < StatFieldNames.Length ? StatFieldNames[Index] : Field.ToString();
        }

        public string KindName(EItemKind Kind)
        {
            switch (Kind)
            {
                case EItemKind.Currency: return KindCurrency;
                case EItemKind.Consumable: return KindConsumable;
                case EItemKind.Accessory: return KindAccessory;
                default: return KindEquipment;
            }
        }

        public string SectionTitle(EInventorySection Section)
        {
            switch (Section)
            {
                case EInventorySection.Potion: return SectionPotionTitle;
                case EInventorySection.Equipment: return SectionEquipmentTitle;
                default: return SectionLootTitle;
            }
        }

        public string SectionHint(EInventorySection Section)
        {
            switch (Section)
            {
                case EInventorySection.Potion: return SectionPotionHint;
                case EInventorySection.Equipment: return SectionEquipmentHint;
                default: return string.Empty;
            }
        }

        public string ElementName(EFiveElement Element)
        {
            int Index = (int)Element;
            return Element != EFiveElement.None && ElementNames != null && Index >= 0 && Index < ElementNames.Length ? ElementNames[Index] : Unknown;
        }

        public string SkillName(EPlayerSkill Skill)
        {
            int Index = (int)Skill;
            return Skill != EPlayerSkill.None && SkillNames != null && Index >= 0 && Index < SkillNames.Length ? SkillNames[Index] : Unknown;
        }
    }

    [Serializable]
    public sealed class InventoryUiTheme
    {
        public Color Text = new Color32(0xE8, 0xDD, 0xCB, 0xFF);
        public Color TextMuted = new Color32(0xB6, 0xA5, 0x8B, 0xFF);
        [Tooltip("한지 상세 패널 위의 먹색 글씨")] public Color TextInk = new Color32(0x2B, 0x21, 0x1A, 0xFF);
        public Color Selected = new Color32(0xD9, 0xB3, 0x6C, 0xFF);
        [Range(0f, 1f)] public float UnownedAlpha = 0.4f;
        public Color TabTextIdle = new Color32(0xB6, 0xA5, 0x8B, 0xFF);
        public Color TabTextActive = new Color32(0x24, 0x1A, 0x0E, 0xFF);
        [Tooltip("물약 게이지의 채워진 칸 (붉은 먹)")] public Color GaugeFilled = new Color32(0x8E, 0x2E, 0x28, 0xFF);
        [Tooltip("물약 게이지의 빈 칸")] public Color GaugeEmpty = new Color32(0x3A, 0x32, 0x2B, 0xCC);

        [Header("사주 미리보기 레이더 (상세 패널 위 어두운 머리 영역)")]
        [Tooltip("오행 점 색 (목, 화, 토, 금, 수). DA_SajuUi.ElementGlyphColors와 같아야 한다 (EditMode 테스트).")]
        public Color[] RadarElementColors =
        {
            new Color32(0x6F, 0xA2, 0x87, 0xFF), new Color32(0xD0, 0x60, 0x3F, 0xFF), new Color32(0xCF, 0xA2, 0x4A, 0xFF),
            new Color32(0xE4, 0xE0, 0xD6, 0xFF), new Color32(0x7A, 0x92, 0xC4, 0xFF)
        };
        [Tooltip("내려가는 수치 색. DA_SajuUi.SealRed(인장 적색)와 같아야 한다 (금색 금지).")] public Color StatDecrease = new Color32(0x9E, 0x2B, 0x25, 0xFF);
        public Color RadarGrid = new Color(1f, 1f, 1f, 0.12f);
        [Tooltip("지금 배율 다각형 면 (DA_SajuUi.RadarFillColor와 같은 값)")] public Color RadarBeforeFill = new Color32(0xE4, 0xE0, 0xD6, 0x1F);
        [Tooltip("지금 배율 다각형 테두리 (DA_SajuUi.RadarOutlineColor와 같은 값)")] public Color RadarBeforeOutline = new Color32(0xE4, 0xE0, 0xD6, 0x80);
        [Tooltip("장착 후 배율 다각형 테두리 (면 없음). 지금 테두리보다 밝게")] public Color RadarAfterOutline = new Color32(0xE8, 0xDD, 0xCB, 0xFF);
        [Tooltip("레이더 끝(1.0)에 해당하는 배율")] [Min(0.1f)] public float RadarMultiplierMax = 2f;
        [Tooltip("레이더 위젯 왼쪽 위 위치 (인벤토리 루트 기준). 상세 패널 위 머리 영역의 빈 곳. 정식 UI가 오면 프리팹으로 옮긴다.")]
        public Vector2 RadarTopLeft = new Vector2(1130f, -30f);
        [Min(40f)] public float RadarSize = 120f;
        [Min(8f)] public float RadarLabelSize = 15f;
        [Min(20f)] public float RadarLabelWidth = 90f;
        [Min(10f)] public float RadarLabelHeight = 40f;
        [Min(0f)] public float RadarLabelGap = 24f;

        public string MutedHex => ColorUtility.ToHtmlStringRGB(TextMuted);
        public string DecreaseHex => ColorUtility.ToHtmlStringRGB(StatDecrease);
        public Color GetRadarElementColor(EFiveElement Element) => RadarElementColors != null && (int)Element >= 1 && (int)Element <= RadarElementColors.Length ? RadarElementColors[(int)Element - 1] : TextInk;
    }
}
