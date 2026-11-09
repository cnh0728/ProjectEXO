using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// [2026-11-04 추가] 아이템 정의 수치 (DESIGN-GAMEPLAY-INV-001, DEC-017 패턴: F*Config + *Data).
    /// 기존 WorldItem 인라인 <c>FItemDefinition</c>을 대체한다. 무기 공격 수치는 여기에 두지 않는다(DA_Weapon_* 에만).
    /// </summary>
    [Serializable]
    public sealed class FItemConfig
    {
        [Tooltip("안정적인 아이템 ID (1 이상, 카탈로그 안에서 유일). 에셋·프리팹 이름과 무관하다. 저장 파일·네트워크가 이 값으로 아이템을 가리킨다.")]
        public int Id = 0;
        public string DisplayName = "Item";
        [TextArea(2, 4)] public string Description = string.Empty;
        // [2026-11-08 추가] 목록 행(물약 줄)에 쓰는 한 줄 설명. 비어 있으면 UI가 Description을 쓴다 — 문구는 에셋(DA_Item_*)에만 둔다.
        [Tooltip("인벤토리 목록 한 줄 설명 (예: 부활하면 최대치까지 다시 채워짐). 비어 있으면 Description을 쓴다.")]
        public string ShortDescription = string.Empty;
        public EItemKind Kind = EItemKind.Currency;
        [Tooltip("인벤토리 슬롯 아이콘. 비어 있으면 이름 앞 글자를 임시로 보여 준다.")]
        public Sprite Icon;
        [Tooltip("한 칸에 쌓이는 최대 수량. 무기는 2 (두 플레이어가 하나씩, 그 이상은 획득 거부 — DEC-054).")]
        public int MaxStack = 1;
        [Tooltip("인벤토리/단축키로 사용할 수 있는가 (회복약).")]
        public bool bUsable = false;
        [Tooltip("사용 시 회복하는 HP [임시]. 회복약 기본 40 — 이 값이 유일한 출처다 (DefaultConsumableHeal 50은 폐기).")]
        public float HealAmount = 0f;
        // [2026-11-09 추가] 인벤토리 드롭: 이 아이템을 월드에 떨굴 때 스폰할 프리팹 (NetworkObject + WorldItem이 붙은 PF_Item_*). 비어 있으면 드롭 불가.
        [Tooltip("드롭 시 스폰할 월드 아이템 프리팹 (PF_Item_*, NetworkObject + WorldItem + NetworkWorldItem, DefaultNetworkPrefabs에 등록). 비어 있으면 드롭할 수 없다.")]
        public GameObject DropPrefab;
        // [2026-11-08 변경] DEC-054: 장비 점유는 플래그가 아니라 보유 수량(MaxStack 2 = 두 명이 하나씩)으로 정한다. bExclusiveEquip 필드(DEC-053) 제거.
    }
}
