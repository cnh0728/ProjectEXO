using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>[2026-11-01 추가] 사망·부활·체크포인트 규칙 수치 ScriptableObject (DA_RespawnRules). 씬의 PartyRespawnManager가 참조한다 (DEC-018).</summary>
    [CreateAssetMenu(fileName = "DA_RespawnRules", menuName = "ProjectEXO/Combat/Respawn Rule Data")]
    public sealed class RespawnRuleData : ScriptableObject
    {
        [SerializeField] private FReviveRuleConfig Values = new FReviveRuleConfig();

        public FReviveRuleConfig Config => Values;
    }
}
