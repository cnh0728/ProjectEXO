using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Networking
{
    /// <summary>
    /// [2026-11-04 추가] 인벤토리 UI 표시 문자열을 한 곳에 모은 인스펙터 블록 (DESIGN-GAMEPLAY-INV-001 §9.3).
    /// [2026-11-04 변경] 한글 TMP 폰트(Noto KR) 연결에 맞춰 기본값을 한국어로 바꿨다. 내부 ID·enum·네트워크 값과 분리돼 있어
    /// 이 값만 바꿔도 게임 로직에 영향이 없다. 아이템 이름·설명은 DA_Item_* 에셋(ItemData)이 가진다.
    /// [2026-11-08 변경] 탭(전체/소모품/장비)·엽전 문구 제거, 섹션 제목·P1/P2 칩·장비 배지·물약 효과 줄·상세 패널 탭(아이템 정보/우리 사주)·사주 문구 추가.
    /// </summary>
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

        [Header("푸터")]
        [Tooltip("하단 조작 안내. 구현된 키(I, ESC)만 적는다. <b>·<color> 같은 TMP 리치 텍스트를 쓸 수 있다.")]
        public string Controls = "<b><color=#D9B36C>[ I ]</color></b>  열기 / 닫기        <b><color=#D9B36C>[ ESC ]</color></b>  닫기";

        public string KindName(EItemKind Kind)
        {
            switch (Kind)
            {
                case EItemKind.Currency: return KindCurrency;
                case EItemKind.Consumable: return KindConsumable;
                default: return KindEquipment;
            }
        }

        /// <summary>[2026-11-08 추가] 섹션 제목 (섹션별 제목·부제는 인스펙터 값).</summary>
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

    /// <summary>
    /// [2026-11-04 추가] 인벤토리 UI 색 (한국풍 소울라이크 팔레트). 슬롯·패널 형태와 질감은 스프라이트가 가지므로
    /// 여기서는 텍스트 색과 탭 상태 색, 미보유 투명도만 다룬다.
    /// [2026-11-08 변경] 물약 게이지 칸 색·배지 글씨 색 추가 (엽전 제거와 함께 탭 색은 상세 패널 탭에 쓴다).
    /// </summary>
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

        /// <summary>리치 텍스트용 HEX (알파 제외).</summary>
        public string MutedHex => ColorUtility.ToHtmlStringRGB(TextMuted);
    }
}
