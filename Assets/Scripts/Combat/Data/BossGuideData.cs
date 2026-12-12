using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FBossGuidePage
    {
        [Tooltip("머리띠에 적는 카테고리 이름. 한 장에 하나.")]
        public string Category = "";
        [Tooltip("이 카테고리의 게임 화면 (16:9). 비우면 액자 안을 비워 둔다.")]
        public Sprite Image;
        [Tooltip("설명. 한 줄에 한 문장, 최대 3줄.")]
        [TextArea(2, 4)] public string Body = "";
    }

    [CreateAssetMenu(fileName = "DA_BossGuide", menuName = "ProjectEXO/UI/Boss Guide")]
    public sealed class BossGuideData : ScriptableObject
    {
        [Tooltip("이 안내의 보스. 씬에서 같은 데이터를 쓰는 적이 살아 있을 때만 안내를 띄운다.")]
        public EnemyCombatData Boss;
        [Tooltip("내 플레이어가 이 영역에 처음 들어가면 안내를 띄운다.")]
        public ETutorialArea Area = ETutorialArea.None;
        [Tooltip("창 제목 (보스 이름).")]
        public string Title = "";
        public FBossGuidePage[] Pages = Array.Empty<FBossGuidePage>();
    }
}
