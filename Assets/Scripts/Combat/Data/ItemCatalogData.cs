using System.Collections.Generic;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [CreateAssetMenu(fileName = "DA_ItemCatalog", menuName = "ProjectEXO/Items/Item Catalog")]
    public sealed class ItemCatalogData : ScriptableObject
    {
        [SerializeField] private ItemData[] Entries = System.Array.Empty<ItemData>();

        [Tooltip("인벤토리 아이템 드롭 수치 (DA_ItemDropRules). 비어 있으면 드롭할 수 없다.")]
        [SerializeField] private ItemDropRulesData DropRules;

        [Tooltip("장신구 진행 규칙 (DA_ItemProgression): 구간별 장착 칸·몹 드랍·체감 중첩·수치 경계.")]
        [SerializeField] private ItemProgressionData ProgressionRules;

        private Dictionary<int, ItemData> Lookup;

        public IReadOnlyList<ItemData> Items => Entries;
        public ItemDropRulesData Drop => DropRules;
        public ItemProgressionData Progression => ProgressionRules;

        public bool TryGet(int Id, out ItemData Item)
        {
            EnsureLookup();
            return Lookup.TryGetValue(Id, out Item);
        }

        public ItemData Get(int Id)
        {
            return TryGet(Id, out ItemData Item) ? Item : null;
        }

        public void SetEntries(ItemData[] InEntries)
        {
            Entries = InEntries ?? System.Array.Empty<ItemData>();
            Lookup = null;
        }

        public bool Validate(List<string> Errors)
        {
            bool bOk = true;
            HashSet<int> Seen = new HashSet<int>();
            for (int I = 0; I < Entries.Length; I++)
            {
                ItemData Item = Entries[I];
                if (Item == null)
                {
                    Errors?.Add($"[{I}] 비어 있는 항목");
                    bOk = false;
                    continue;
                }

                if (Item.Id <= 0)
                {
                    Errors?.Add($"[{I}] '{Item.name}' Id가 {Item.Id} (1 이상이어야 함)");
                    bOk = false;
                }
                else if (!Seen.Add(Item.Id))
                {
                    Errors?.Add($"[{I}] '{Item.name}' Id {Item.Id} 중복");
                    bOk = false;
                }

                if (Item.MaxStack <= 0)
                {
                    Errors?.Add($"[{I}] '{Item.name}' MaxStack이 {Item.MaxStack} (1 이상이어야 함)");
                    bOk = false;
                }
            }

            return bOk;
        }

        private void EnsureLookup()
        {
            if (Lookup != null)
            {
                return;
            }

            Lookup = new Dictionary<int, ItemData>(Entries.Length);
            for (int I = 0; I < Entries.Length; I++)
            {
                ItemData Item = Entries[I];
                if (Item != null && Item.Id > 0 && !Lookup.ContainsKey(Item.Id))
                {
                    Lookup.Add(Item.Id, Item);
                }
            }
        }

        private void OnValidate()
        {
            Lookup = null;
            List<string> Errors = new List<string>();
            if (!Validate(Errors))
            {
                Debug.LogWarning($"[ItemCatalogData] '{name}' 검증 실패: {string.Join(" / ", Errors)}", this);
            }
        }
    }
}
