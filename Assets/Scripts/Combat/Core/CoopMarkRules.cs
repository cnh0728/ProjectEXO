namespace ProjectEXO.Combat.Core
{
    public enum EMarkOutcome : byte
    {
        None = 0,
        IgnoredNotQualified = 1,
        IgnoredDead = 2,
        IgnoredGroggy = 3,
        IgnoredCooldown = 4,
        MarkPlaced = 5,
        MarkRefreshed = 6,
        CoopCompleted = 7
    }

    public readonly struct FQualifiedHit
    {
        public readonly ulong PlayerId;
        public readonly EPlayerSkill Skill;
        public readonly bool bMarkCondition;
        public readonly bool bPrimarySkill;

        public FQualifiedHit(ulong InPlayerId, EPlayerSkill InSkill, bool bInMarkCondition, bool bInPrimarySkill)
        {
            PlayerId = InPlayerId;
            Skill = InSkill;
            bMarkCondition = bInMarkCondition;
            bPrimarySkill = bInPrimarySkill;
        }
    }

    public readonly struct FMarkResult
    {
        public readonly EMarkOutcome Outcome;
        public readonly float PostureDamage;
        public readonly bool bEnteredGroggy;
        public readonly ulong InitiatorId;
        public readonly ulong CompleterId;

        public FMarkResult(EMarkOutcome InOutcome, float InPostureDamage, bool bInEnteredGroggy, ulong InInitiatorId, ulong InCompleterId)
        {
            Outcome = InOutcome;
            PostureDamage = InPostureDamage;
            bEnteredGroggy = bInEnteredGroggy;
            InitiatorId = InInitiatorId;
            CompleterId = InCompleterId;
        }

        public static FMarkResult Ignored(EMarkOutcome InOutcome) => new FMarkResult(InOutcome, 0f, false, 0, 0);
    }

    public readonly struct FRuleTickEvents
    {
        public readonly bool bMarkExpired;
        public readonly bool bGroggyEnded;

        public FRuleTickEvents(bool bInMarkExpired, bool bInGroggyEnded)
        {
            bMarkExpired = bInMarkExpired;
            bGroggyEnded = bInGroggyEnded;
        }
    }

    public static class CoopMarkRules
    {
        public static bool IsMarkActive(EnemyRuleState Enemy, FCoopRuleConfig Config, float Time)
        {
            return Enemy.bHasMark && Time < Enemy.MarkPlacedTime + Enemy.MarkDuration;
        }

        public static float GetStateMultiplier(EnemyRuleState Enemy, FCoopRuleConfig Config)
        {
            return Enemy.State == EEnemyState.Groggy ? Config.StateMultiplierGroggy : Config.StateMultiplierNormal;
        }

        public static FMarkResult ProcessHit(EnemyRuleState Enemy, MarkCooldownTracker Cooldowns, in FQualifiedHit Hit, FCoopRuleConfig Config, float Time)
        {
            return ProcessHit(Enemy, Cooldowns, Hit, Config, FMarkTuning.From(Config), Time);
        }

        public static FMarkResult ProcessHit(EnemyRuleState Enemy, MarkCooldownTracker Cooldowns, in FQualifiedHit Hit, FCoopRuleConfig Config, in FMarkTuning Tuning, float Time)
        {
            if (!Hit.bMarkCondition)
            {
                return FMarkResult.Ignored(EMarkOutcome.IgnoredNotQualified);
            }

            if (Enemy.State == EEnemyState.Dead)
            {
                return FMarkResult.Ignored(EMarkOutcome.IgnoredDead);
            }

            if (Enemy.State == EEnemyState.Groggy)
            {
                return FMarkResult.Ignored(EMarkOutcome.IgnoredGroggy);
            }

            bool bActive = IsMarkActive(Enemy, Config, Time);
            if (!bActive && Enemy.bHasMark)
            {
                Enemy.ClearMark();
            }

            if (bActive && Enemy.MarkOwnerId != Hit.PlayerId)
            {
                ulong Initiator = Enemy.MarkOwnerId;
                float PostureDamage = !Enemy.bUsesPosture ? 0f
                    : Config.bUsePostureTable
                        ? PostureFormula.ComputePostureDamageFromTable(Enemy.bMarkByPrimarySkill, Hit.bPrimarySkill, Config.PostureDamageNoPrimary * (1f + Tuning.NoPrimaryPostureBonus), Config.PostureDamageOnePrimary, Config.PostureDamageTwoPrimary)
                        : PostureFormula.ComputePostureDamage(Config.BasePostureDamage, Enemy.bMarkByPrimarySkill, Hit.bPrimarySkill, Config.PrimarySkillPostureBonus);
                if (Config.bUsePostureTable && !Enemy.bMarkByPrimarySkill && !Hit.bPrimarySkill && PostureDamage > Config.PostureDamageOnePrimary)
                {
                    PostureDamage = Config.PostureDamageOnePrimary;
                }
                Enemy.ClearMark();

                bool bGroggy = false;
                if (Enemy.bUsesPosture)
                {
                    Enemy.Posture = Enemy.Posture - PostureDamage;
                    if (Enemy.Posture <= 0f)
                    {
                        Enemy.Posture = 0f;
                        EnterGroggy(Enemy, Tuning.GroggyDuration, Time);
                        Enemy.SetGroggyCompleter(Hit.PlayerId);
                        bGroggy = true;
                    }
                }

                return new FMarkResult(EMarkOutcome.CoopCompleted, PostureDamage, bGroggy, Initiator, Hit.PlayerId);
            }

            if (Cooldowns.IsOnCooldown(Hit.PlayerId, Time))
            {
                return FMarkResult.Ignored(EMarkOutcome.IgnoredCooldown);
            }

            bool bRefresh = bActive;
            Enemy.PlaceMark(Hit.PlayerId, Hit.bPrimarySkill, Hit.Skill, Tuning.MarkDuration, Time);
            Cooldowns.Start(Hit.PlayerId, Time, Tuning.MarkCooldown);
            return new FMarkResult(bRefresh ? EMarkOutcome.MarkRefreshed : EMarkOutcome.MarkPlaced, 0f, false, Hit.PlayerId, 0);
        }

        public static bool ApplyGroggyDamage(EnemyRuleState Enemy, float Amount, FCoopRuleConfig Config, float Time)
        {
            if (Enemy == null || !Enemy.bUsesPosture || !Config.bSoloHitsBuildGroggy || Amount <= 0f || Enemy.State != EEnemyState.Normal)
            {
                return false;
            }

            Enemy.Posture = Enemy.Posture - Amount;
            if (Enemy.Posture > 0f)
            {
                return false;
            }

            Enemy.Posture = 0f;
            EnterGroggy(Enemy, Config, Time);
            return true;
        }

        public static FRuleTickEvents Tick(EnemyRuleState Enemy, FCoopRuleConfig Config, float Time)
        {
            bool bExpired = false;
            if (Enemy.bHasMark && !IsMarkActive(Enemy, Config, Time))
            {
                Enemy.ClearMark();
                bExpired = true;
            }

            bool bGroggyEnded = false;
            if (Enemy.State == EEnemyState.Groggy && Time >= Enemy.GroggyUntil)
            {
                ExitGroggy(Enemy);
                bGroggyEnded = true;
            }

            return new FRuleTickEvents(bExpired, bGroggyEnded);
        }

        public static void EnterGroggy(EnemyRuleState Enemy, FCoopRuleConfig Config, float Time)
        {
            EnterGroggy(Enemy, Config.GroggyDuration, Time);
        }

        public static void EnterGroggy(EnemyRuleState Enemy, float Duration, float Time)
        {
            if (Enemy.State == EEnemyState.Dead)
            {
                return;
            }

            Enemy.State = EEnemyState.Groggy;
            Enemy.GroggyUntil = Time + Duration;
            Enemy.SetGroggyCompleter(null);
            Enemy.ClearMark();
        }

        public static void ExitGroggy(EnemyRuleState Enemy)
        {
            if (Enemy.State != EEnemyState.Groggy)
            {
                return;
            }

            Enemy.State = EEnemyState.Normal;
            Enemy.Posture = Enemy.MaxPosture;
            Enemy.GroggyUntil = 0f;
            Enemy.ClearMark();
        }

        public static void ApplyDeath(EnemyRuleState Enemy)
        {
            Enemy.State = EEnemyState.Dead;
            Enemy.ClearMark();
        }
    }
}
