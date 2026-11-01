using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// [2026-11-01 추가] Phase C: 적 한 종류의 전투 수치 ScriptableObject (DA_Enemy_*). 보스/잡몹은 에셋을 따로 만들어 `bUsesPosture`·공격 목록·협동 규칙 수치를 다르게 둔다 (DEC-017).
    /// </summary>
    [CreateAssetMenu(fileName = "DA_Enemy", menuName = "ProjectEXO/Combat/Enemy Combat Data")]
    public sealed class EnemyCombatData : ScriptableObject
    {
        [SerializeField] private FEnemyCombatConfig Values = new FEnemyCombatConfig();

        public FEnemyCombatConfig Config => Values;
    }
}
