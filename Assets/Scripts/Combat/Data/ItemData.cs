using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// [2026-11-04 추가] 아이템 정의 ScriptableObject (DA_Item_*). 월드 아이템·인벤토리·UI가 이 에셋을 참조한다 (DESIGN-GAMEPLAY-INV-001).
    /// 무기 아이템이 어떤 무기 프리팹인지는 여기서 가리키지 않는다: Combat.Data는 Gameplay를 참조할 수 없어서,
    /// PF_Player의 무기 슬롯(FWeaponSlot.Item)이 이 에셋을 가리키는 방향으로 연결한다.
    /// </summary>
    [CreateAssetMenu(fileName = "DA_Item_New", menuName = "ProjectEXO/Items/Item Data")]
    public sealed class ItemData : ScriptableObject
    {
        [SerializeField] private FItemConfig Values = new FItemConfig();

        public FItemConfig Config => Values;
        public int Id => Values.Id;
        public string DisplayName => Values.DisplayName;
        public string Description => Values.Description;
        /// <summary>[2026-11-08 추가] 목록 한 줄 설명. 비어 있으면 <see cref="Description"/>.</summary>
        public string ShortDescription => string.IsNullOrEmpty(Values.ShortDescription) ? Values.Description : Values.ShortDescription;
        public EItemKind Kind => Values.Kind;
        public Sprite Icon => Values.Icon;
        public int MaxStack => Values.MaxStack;
        public bool bUsable => Values.bUsable;
        public float HealAmount => Values.HealAmount;
        /// <summary>[2026-11-09 추가] 드롭 시 스폰할 월드 아이템 프리팹.</summary>
        public GameObject DropPrefab => Values.DropPrefab;
        /// <summary>[2026-11-09 추가] 드롭 가능한 아이템인가: 프리팹이 있어야 하고 재화(화면에 없음)는 제외한다.</summary>
        public bool bDroppable => Values.DropPrefab != null && Values.Kind != EItemKind.Currency;
        /// <summary>장비(무기)는 소유 여부만 의미가 있고 사용·소비하지 않는다.</summary>
        public bool bEquippable => Values.Kind == EItemKind.Equipment;

        /// <summary>코드·테스트에서 인메모리 아이템을 만들 때 쓴다. 에셋 값은 Inspector에서 편집한다.</summary>
        public void Configure(FItemConfig InValues)
        {
            Values = InValues ?? new FItemConfig();
        }
    }
}
