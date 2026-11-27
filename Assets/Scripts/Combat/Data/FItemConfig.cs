using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FItemConfig
    {
        [Tooltip("안정적인 아이템 ID (1 이상, 카탈로그 안에서 유일). 에셋·프리팹 이름과 무관하다. 저장 파일·네트워크가 이 값으로 아이템을 가리킨다.")]
        public int Id = 0;
        public string DisplayName = "Item";
        [TextArea(2, 4)] public string Description = string.Empty;
        [Tooltip("인벤토리 목록 한 줄 설명 (예: 부활하면 최대치까지 다시 채워짐). 비어 있으면 Description을 쓴다.")]
        public string ShortDescription = string.Empty;
        public EItemKind Kind = EItemKind.Currency;
        [Tooltip("인벤토리 슬롯 아이콘. 비어 있으면 이름 앞 글자를 임시로 보여 준다.")]
        public Sprite Icon;
        [Tooltip("한 칸에 쌓이는 최대 수량. 장신구는 999 (사실상 무제한).")]
        public int MaxStack = 1;
        [Tooltip("인벤토리/단축키로 사용할 수 있는가 (회복약).")]
        public bool bUsable = false;
        [Tooltip("사용 시 회복하는 HP. 회복약 기본 40 — 이 값이 유일한 출처다.")]
        public float HealAmount = 0f;
        [Tooltip("드롭 시 스폰할 월드 아이템 프리팹 (PF_Item_*, NetworkObject + WorldItem + NetworkWorldItem, DefaultNetworkPrefabs에 등록). 비어 있으면 드롭할 수 없다.")]
        public GameObject DropPrefab;

        [Header("장신구 (아이템 기획안 8장)")]
        public EItemCategory Category = EItemCategory.None;
        public EItemType Type = EItemType.None;
        [Tooltip("오행 아이템의 색. HP/기력 아이템은 None.")]
        public EFiveElement Element = EFiveElement.None;
        public EItemTier Tier = EItemTier.Normal;
        [Tooltip("효과. 연산은 Add(현재 값에 더함). 같은 필드는 체감 중첩(DA_ItemProgression StackRates)이 코드에서 적용된다.")]
        public FItemModifier[] Effects = Array.Empty<FItemModifier>();
        [Tooltip("대가. 상급은 비어 있다. 그 아이템이 효과에서 받은 체감 비율을 그대로 따른다.")]
        public FItemModifier[] Costs = Array.Empty<FItemModifier>();
        [Tooltip("일반몹 드랍 가중치. 0 = 드랍 표 제외 (상급).")]
        public float DropWeight = 0f;
        [Tooltip("드랍 모델·줍기 외곽 빛·아이콘 바탕 색 (오행색 = DA_SajuUi ElementGlyphColors, HP/기력 6색 = 기획안 7-2).")]
        public Color TintColor = Color.white;
    }
}
