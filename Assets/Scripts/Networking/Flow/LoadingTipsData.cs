using UnityEngine;

namespace ProjectEXO.Networking.Flow
{
    /// <summary>
    /// [2026-11-08 추가] 로딩 화면 글귀(스토리·팁). 문장을 코드에 두지 않고 이 에셋(Assets/Data/UI/DA_LoadingTips.asset)에만 둔다 (DEC-027).
    /// 글귀 추가·수정은 에셋 편집만으로 끝난다. 비어 있으면 로딩 화면은 글귀 없이 뜬다.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectEXO/UI/Loading Tips", fileName = "DA_LoadingTips")]
    public sealed class LoadingTipsData : ScriptableObject
    {
        [TextArea(2, 4)]
        [SerializeField] private string[] Tips = System.Array.Empty<string>();

        public int Count => Tips != null ? Tips.Length : 0;

        public string PickRandom()
        {
            return Count == 0 ? string.Empty : Tips[Random.Range(0, Tips.Length)];
        }
    }
}
