using System;

namespace ProjectEXO.Combat.Core
{
    [Serializable]
    public sealed class FBossRuleConfig
    {
        public float AttackIntervalMin = 0.7f;
        public float AttackIntervalMax = 1.2f;
        public float RepeatWeightScale = 0.5f;

        public int TargetSwitchActionCount = 3;
        public float BackHitArcDegrees = 120f;

        public float WalkWithinRange = 5f;
        public float WalkSpeed = 2f;

        public float EntryLungeRange = 5f;
        public float EntryLungeChance = 0.7f;

        public float DetourBlockedSpeedRatio = 0f;
        public float DetourBlockedSeconds = 0f;
        public float DetourDuration = 0f;
        public float DetourForwardWeight = 0.35f;

        public bool bWaitsForEngage = false;

        public float EngageRadius = 0f;

        public bool bLocksPlayersInArena = false;

        public bool bNoRespawnAfterKill = false;

        public FBossPhaseConfig[] Phases = new FBossPhaseConfig[0];
    }

    [Serializable]
    public sealed class FBossPhaseConfig
    {
        public float HealthRatioThreshold = 0.6f;
        public float TransitionDuration = 2f;
        public float AttackPowerMultiplier = 1.3f;
        public int FirstAttackIndex = -1;
        public float FirstAttackMaxWait = 3f;
    }
}
