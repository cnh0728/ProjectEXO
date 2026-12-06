using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    // 씬의 PartyRespawnManager가 참조한다.
    [CreateAssetMenu(fileName = "DA_RespawnRules", menuName = "ProjectEXO/Combat/Respawn Rule Data")]
    public sealed class RespawnRuleData : ScriptableObject
    {
        [SerializeField] private FReviveRuleConfig Values = new FReviveRuleConfig();

        public FReviveRuleConfig Config => Values;
    }
}
