using UnityEngine;

namespace ProjectEXO.Networking
{
    public sealed partial class NetworkEnemy
    {
        private Transform ServerCurrentTarget;

        public bool ServerIsInCombatWith(NetworkPlayer Player)
        {
            if (!IsServer || Player == null || Config == null || State == Combat.Core.EEnemyState.Dead)
            {
                return false;
            }

            if (Config.bUsesBossRules)
            {
                return Brain.Boss.bEngaged && (Brain.BossArena == null || Brain.BossArena.Contains(Player.transform.position));
            }

            if (Config.bUsesMobRules)
            {
                return Brain.Mob.bEngaged && ServerCurrentTarget == Player.transform;
            }

            return false;
        }
    }
}
