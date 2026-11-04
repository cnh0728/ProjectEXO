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
        public EItemKind Kind = EItemKind.Currency;
        [Tooltip("인벤토리 슬롯 아이콘. 비어 있으면 이름 앞 글자를 임시로 보여 준다.")]
        public Sprite Icon;
        [Tooltip("한 칸에 쌓이는 최대 수량. 무기는 1 (중복 획득 거부).")]
        public int MaxStack = 1;
        [Tooltip("인벤토리/단축키로 사용할 수 있는가 (회복약).")]
        public bool bUsable = false;
        [Tooltip("사용 시 회복하는 HP [임시]. 회복약 기본 40 — 이 값이 유일한 출처다 (DefaultConsumableHeal 50은 폐기).")]
        public float HealAmount = 0f;
    }
}
