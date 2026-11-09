using System.Collections.Generic;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// [2026-11-04 추가] 아이템 카탈로그 (DA_ItemCatalog). Id → ItemData 조회와 ID 중복·누락 검사 (DESIGN-GAMEPLAY-INV-001).
    /// 네트워크·저장은 Id만 주고받고, 호스트와 클라이언트가 같은 카탈로그 에셋을 참조해 같은 정의를 얻는다.
    /// </summary>
    [CreateAssetMenu(fileName = "DA_ItemCatalog", menuName = "ProjectEXO/Items/Item Catalog")]
    public sealed class ItemCatalogData : ScriptableObject
    {
        [SerializeField] private ItemData[] Entries = System.Array.Empty<ItemData>();

        // [2026-11-09 추가] 드롭 수치 에셋. 카탈로그가 PartyInventory와 같은 곳에서 참조되므로 씬 수정 없이 연결된다.
        [Tooltip("인벤토리 아이템 드롭 수치 (DA_ItemDropRules). 비어 있으면 드롭할 수 없다.")]
        [SerializeField] private ItemDropRulesData DropRules;

        private Dictionary<int, ItemData> Lookup;

        public IReadOnlyList<ItemData> Items => Entries;
        public ItemDropRulesData Drop => DropRules;

        public bool TryGet(int Id, out ItemData Item)
        {
            EnsureLookup();
            return Lookup.TryGetValue(Id, out Item);
        }

        public ItemData Get(int Id)
        {
            return TryGet(Id, out ItemData Item) ? Item : null;
        }

        /// <summary>코드·테스트용 교체.</summary>
        public void SetEntries(ItemData[] InEntries)
        {
            Entries = InEntries ?? System.Array.Empty<ItemData>();
            Lookup = null;
        }

        /// <summary>
        /// 검증: 빈 칸(null), Id ≤ 0, Id 중복, MaxStack ≤ 0을 찾는다. 문제 설명을 <paramref name="Errors"/>에 더하고 깨끗하면 true.
        /// 에디터에서는 <see cref="OnValidate"/>가, 테스트는 이 메서드를 직접 부른다.
        /// </summary>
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
                    Lookup.Add(Item.Id, Item); // 중복이면 먼저 나온 것을 쓰고 Validate가 보고한다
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
