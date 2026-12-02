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

        public bool LastBossRetreatRequested { get; private set; }

        private void ServerApplyBossHitReaction(ulong AttackerId, EPlayerSkill Skill, float Now)
        {
            LastBossHitReaction = EBossHitReaction.None;
            LastBossRetreatRequested = false;
            FBossHitReactionConfig Reaction = Config.BossHitReaction;
            if (!Config.bUsesBossRules || Reaction == null || !Reaction.bEnabled)
            {
                return;
            }

            bool bCanReact = State == EEnemyState.Normal && !bBossInvulnerable;
            LastBossHitReaction = BossHitReactionRules.Resolve(BossHitReactions, bCanReact, Reaction.IsIgnored(Skill), Reaction.IsHeavy(Skill),
                Reaction.HeavyStaggerSeconds, Reaction.StaggerResistSeconds, Now);

            // R05 > R06 > R04 (기획 5-3)
            if (bCanReact && BossHitReactionRules.CountRetreatHit(BossHitReactions, AttackerId, Reaction.IsRetreatSkill(Skill), Reaction.RetreatHitCount, Reaction.RetreatHitResetSeconds, Now)
                && LastBossHitReaction != EBossHitReaction.Heavy)
            {
                LastBossRetreatRequested = BossRules.RequestRetreat(Brain.Boss, Config.Boss, Now);
            }

            if (LastBossRetreatRequested)
            {
                return;
            }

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
