using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>[2026-11-09 추가] 아이템 드롭 수치 ScriptableObject (DA_ItemDropRules). 카탈로그(DA_ItemCatalog)가 참조해 PartyInventory가 읽는다.</summary>
    [CreateAssetMenu(fileName = "DA_ItemDropRules", menuName = "ProjectEXO/Items/Item Drop Rules")]
    public sealed class ItemDropRulesData : ScriptableObject
    {
        [SerializeField] private FItemDropConfig Values = new FItemDropConfig();

        public FItemDropConfig Config => Values;
    }
}
