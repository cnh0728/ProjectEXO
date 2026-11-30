namespace ProjectEXO.Combat.Core
{
    public enum EBossHitReaction : byte
    {
        None = 0,
        Light = 1,
        Heavy = 2
    }

    public sealed class BossHitReactionState
    {
        public float StaggerUntil { get; internal set; } = float.NegativeInfinity;
        public float ResistUntil { get; internal set; } = float.NegativeInfinity;

        public void Reset()
        {
            StaggerUntil = float.NegativeInfinity;
            ResistUntil = float.NegativeInfinity;
        }
    }

    public static class BossHitReactionRules
    {
        public static EBossHitReaction Resolve(BossHitReactionState S, bool bCanReact, bool bNoReaction, bool bHeavy, float StaggerSeconds, float ResistSeconds, float Now)
        {
            if (S == null || !bCanReact || bNoReaction)
            {
                return EBossHitReaction.None;
            }

            if (bHeavy && StaggerSeconds > 0f && Now >= S.ResistUntil)
            {
                S.StaggerUntil = Now + StaggerSeconds;
                S.ResistUntil = S.StaggerUntil + (ResistSeconds > 0f ? ResistSeconds : 0f);
                return EBossHitReaction.Heavy;
            }

            return EBossHitReaction.Light;
        }

        public static bool IsStaggered(BossHitReactionState S, float Now)
        {
            return S != null && Now < S.StaggerUntil;
        }

        public static void DelayNextAttack(BossRuleState Boss, FBossRuleConfig Cfg, float StaggerEnd, float RandomInterval)
        {
            if (Boss == null || Cfg == null)
            {
                return;
            }

            float R = RandomInterval < 0f ? 0f : (RandomInterval > 1f ? 1f : RandomInterval);
            float Ready = StaggerEnd + Cfg.AttackIntervalMin + (Cfg.AttackIntervalMax - Cfg.AttackIntervalMin) * R;
            if (Ready > Boss.NextAttackTime)
            {
                Boss.NextAttackTime = Ready;
            }
        }
    }
}
