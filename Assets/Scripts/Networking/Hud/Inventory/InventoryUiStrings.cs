using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Networking
{
    /// <summary>
    /// [2026-11-04 추가] 인벤토리 UI 표시 문자열을 한 곳에 모은 인스펙터 블록 (DESIGN-GAMEPLAY-INV-001 §9.3).
    /// [2026-11-04 변경] 한글 TMP 폰트(Noto KR) 연결에 맞춰 기본값을 한국어로 바꿨다. 내부 ID·enum·네트워크 값과 분리돼 있어
    /// 이 값만 바꿔도 게임 로직에 영향이 없다. 아이템 이름·설명은 DA_Item_* 에셋(ItemData)이 가진다.
    /// </summary>
    [Serializable]
    public sealed class InventoryUiStrings
    {
        public string Title = "소지품";
        public string Subtitle = "인벤토리";
        public string SharedLabel = "공유";
        public string TabAll = "전체";
        public string TabConsumable = "소모품";
        public string TabEquipment = "장비";
        public string ActionUse = "사용하기";
        public string ActionEquip = "장착하기";
        public string ActionEquipped = "장착 중";
        public string ActionUnavailable = "사용 불가";
        public string KindCurrency = "재화";
        public string KindConsumable = "소모품";
        public string KindEquipment = "장비";
        [Tooltip("{0} = 보유 수량")] public string CountFormat = "보유 수량   {0}";
        public string NotOwned = "미보유";
        public string NoSelection = "아이템을 선택해 주세요";
        [Tooltip("{0} = 회복량")] public string EffectHealFormat = "체력 {0} 회복";
        [Tooltip("{0} = 엽전 수량")] public string CurrencyFormat = "엽전   {0}";
        [Tooltip("{0} = 보유 종류 수, {1} = 전체 칸 수")] public string SlotCountFormat = "수량   {0} / {1}";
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
    }

    /// <summary>
    /// [2026-11-04 추가] 인벤토리 UI 색 (한국풍 소울라이크 팔레트). 슬롯·패널 형태와 질감은 스프라이트가 가지므로
    /// 여기서는 텍스트 색과 탭 상태 색, 미보유 투명도만 다룬다.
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
    }
}
