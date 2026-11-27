using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [CreateAssetMenu(fileName = "DA_Item_New", menuName = "ProjectEXO/Items/Item Data")]
    public sealed class ItemData : ScriptableObject
    {
        [SerializeField] private FItemConfig Values = new FItemConfig();

        public FItemConfig Config => Values;
        public int Id => Values.Id;
        public string DisplayName => Values.DisplayName;
        public string Description => Values.Description;
        public string ShortDescription => string.IsNullOrEmpty(Values.ShortDescription) ? Values.Description : Values.ShortDescription;
        public EItemKind Kind => Values.Kind;
        public Sprite Icon => Values.Icon;
        public int MaxStack => Values.MaxStack;
        public bool bUsable => Values.bUsable;
        public float HealAmount => Values.HealAmount;
        public GameObject DropPrefab => Values.DropPrefab;
        public bool bDroppable => Values.DropPrefab != null && Values.Kind != EItemKind.Currency;
        public bool bEquippable => Values.Kind == EItemKind.Equipment;
        public bool bAccessory => Values.Kind == EItemKind.Accessory;
        public EItemType Type => Values.Type;
        public EFiveElement Element => Values.Element;
        public EItemTier Tier => Values.Tier;
        public float DropWeight => Values.DropWeight;
        public Color TintColor => Values.TintColor;
        public FItemModifier[] Effects => Values.Effects;
        public FItemModifier[] Costs => Values.Costs;

        public FItemModifierSet ToModifierSet()
        {
            return new FItemModifierSet(Values.Effects, Values.Costs, Values.Tier, Values.Element);
        }

        public void Configure(FItemConfig InValues)
        {
            Values = InValues ?? new FItemConfig();
        }
    }
}
