using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public sealed partial class NetworkEnemy
    {
        private readonly BossHitReactionState BossHitReactions = new BossHitReactionState();

        public EBossHitReaction LastBossHitReaction { get; private set; }
        public BossHitReactionState HostBossHitReactions => BossHitReactions;

        private void ServerApplyBossHitReaction(EPlayerSkill Skill, float Now)
        {
            LastBossHitReaction = EBossHitReaction.None;
            FBossHitReactionConfig Reaction = Config.BossHitReaction;
            if (!Config.bUsesBossRules || Reaction == null || !Reaction.bEnabled)
            {
                return;
            }

            bool bCanReact = State == EEnemyState.Normal && !bBossInvulnerable;
            LastBossHitReaction = BossHitReactionRules.Resolve(BossHitReactions, bCanReact, Reaction.IsIgnored(Skill), Reaction.IsHeavy(Skill),
                Reaction.HeavyStaggerSeconds, Reaction.StaggerResistSeconds, Now);

            switch (LastBossHitReaction)
            {
                case EBossHitReaction.Heavy:
                    Brain.BeginBossStagger(Now, Reaction.HeavyStaggerSeconds, -transform.forward);
                    BossHitReactionRules.DelayNextAttack(Brain.Boss, Config.Boss, BossHitReactions.StaggerUntil, Random.value);
                    StaggerRpc();
                    break;
                case EBossHitReaction.Light:
                    BossHitLightRpc();
                    break;
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void BossHitLightRpc()
        {
            AnimatorDriver.PlayHitLight();
        }
    }
}
