using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// [2026-11-01 추가] Phase C: 플레이어 전투 수치 ScriptableObject (DA_PlayerCombat*). 기획자가 프리팹·씬을 건드리지 않고 값을 넣는다 (Combat_Player.md §9·§11-2, DEC-017).
    /// 수치 본문은 <see cref="FPlayerCombatConfig"/> 그대로이고 이 클래스는 에셋 껍데기만 맡는다.
    /// </summary>
    [CreateAssetMenu(fileName = "DA_PlayerCombat", menuName = "ProjectEXO/Combat/Player Combat Data")]
    public sealed class PlayerCombatData : ScriptableObject
    {
        [SerializeField] private FPlayerCombatConfig Values = new FPlayerCombatConfig();

        public FPlayerCombatConfig Config => Values;
    }
}
