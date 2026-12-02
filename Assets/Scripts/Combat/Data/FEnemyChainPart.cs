using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public struct FEnemyChainPart
    {
        [Tooltip("판정 체인 번호 = 프리팹 EnemyAttackPlayback.StrikeChains 배열의 번호 (예: 0 상모 끈, 1 발).")]
        public int Chain;
        [Tooltip("이 부위에 맞았을 때 피해 (공격력 × 행동 피해 배율). 같은 순간 여러 부위가 닿으면 큰 쪽 하나만.")]
        public float Damage;
    }
}
