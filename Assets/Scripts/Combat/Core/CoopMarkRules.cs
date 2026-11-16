namespace ProjectEXO.Combat.Core
{
    public enum EMarkOutcome : byte
    {
        None = 0,
        /// <summary>표식 조건을 충족하지 않은 적중. HP 피해만.</summary>
        IgnoredNotQualified = 1,
        IgnoredDead = 2,
        /// <summary>그로기 중에는 표식을 새기지도 완성하지도 않는다 (§4.4: 태세 감소를 쌓지 않음). 쿨타임도 쓰지 않는다.</summary>
        IgnoredGroggy = 3,
        /// <summary>본인 쿨타임 중이라 새기지 못함.</summary>
        IgnoredCooldown = 4,
        MarkPlaced = 5,
        /// <summary>자신의 표식이 남아 있고 쿨타임이 끝나 유지 시간을 다시 시작.</summary>
        MarkRefreshed = 6,
        /// <summary>다른 플레이어의 표식을 제거해 협동 성공.</summary>
        CoopCompleted = 7
    }

    /// <summary>호스트가 받은 "표식 조건 충족 여부가 판정된 적중" 한 건.</summary>
    public readonly struct FQualifiedHit
    {
        public readonly ulong PlayerId;
        public readonly EPlayerSkill Skill;
        public readonly bool bMarkCondition;
        /// <summary>이 적중이 공격자 자신의 주스킬인지 (사주).</summary>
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

    /// <summary>
    /// [2026-10-31 추가] 협동 표식·태세·그로기 규칙 (Combat_Player.md §2·§4·§7.2, DEC-004). 순수 C#, 호스트만 호출한다.
    /// 표식 새기기/완성 판정은 <see cref="ProcessHit"/> 한 함수에서 직렬로 처리하고(§11-3), 만료·그로기 종료는 <see cref="Tick"/>이 타임스탬프 비교로 처리한다.
    /// </summary>
    public static class CoopMarkRules
    {
        public static bool IsMarkActive(EnemyRuleState Enemy, FCoopRuleConfig Config, float Time)
        {
            return Enemy.bHasMark && Time < Enemy.MarkPlacedTime + Config.MarkDuration;
        }

        public static float GetStateMultiplier(EnemyRuleState Enemy, FCoopRuleConfig Config)
        {
            return Enemy.State == EEnemyState.Groggy ? Config.StateMultiplierGroggy : Config.StateMultiplierNormal;
        }

        /// <summary>표식 조건을 충족한 적중을 적 하나에 적용한다 (§4.1 흐름 1~4, §4.4).</summary>
        public static FMarkResult ProcessHit(EnemyRuleState Enemy, MarkCooldownTracker Cooldowns, in FQualifiedHit Hit, FCoopRuleConfig Config, float Time)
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
                Enemy.ClearMark(); // 만료된 표식 정리 (§4.1-2)
            }

            if (bActive && Enemy.MarkOwnerId != Hit.PlayerId)
            {
                // §4.1-3 협동 완성: 새 표식을 새기지 않고 기존 표식을 제거, 태세 감소. 완성자의 쿨타임은 건드리지 않는다 (§4.4).
                ulong Initiator = Enemy.MarkOwnerId;
                // [2026-11-16 변경] DEC-067: 보스별 태세 감소 표를 켠 적은 주스킬 인원별 값을, 아니면 기존 식을 쓴다
                float PostureDamage = !Enemy.bUsesPosture ? 0f
                    : Config.bUsePostureTable
                        ? PostureFormula.ComputePostureDamageFromTable(Enemy.bMarkByPrimarySkill, Hit.bPrimarySkill, Config.PostureDamageNoPrimary, Config.PostureDamageOnePrimary, Config.PostureDamageTwoPrimary)
                        : PostureFormula.ComputePostureDamage(Config.BasePostureDamage, Enemy.bMarkByPrimarySkill, Hit.bPrimarySkill, Config.PrimarySkillPostureBonus);
                Enemy.ClearMark();

                bool bGroggy = false;
                if (Enemy.bUsesPosture)
                {
                    Enemy.Posture = Enemy.Posture - PostureDamage;
                    if (Enemy.Posture <= 0f)
                    {
                        Enemy.Posture = 0f;
                        EnterGroggy(Enemy, Config, Time);
                        bGroggy = true;
                    }
                }

                return new FMarkResult(EMarkOutcome.CoopCompleted, PostureDamage, bGroggy, Initiator, Hit.PlayerId);
            }

            // 새기기 또는 자신의 표식 갱신: 본인 쿨타임이 끝나야 한다 (§4.1-1, §4.4)
            if (Cooldowns.IsOnCooldown(Hit.PlayerId, Time))
            {
                return FMarkResult.Ignored(EMarkOutcome.IgnoredCooldown);
            }

            bool bRefresh = bActive; // 활성 표식이 남아 있고 소유자가 같음
            Enemy.PlaceMark(Hit.PlayerId, Hit.bPrimarySkill, Time);
            Cooldowns.Start(Hit.PlayerId, Time, Config.MarkCooldown);
            return new FMarkResult(bRefresh ? EMarkOutcome.MarkRefreshed : EMarkOutcome.MarkPlaced, 0f, false, Hit.PlayerId, 0);
        }

        /// <summary>
        /// [2026-11-07 추가] DEC-051 (개발자 지시): 적중 한 번이 주는 그로기 축적량을 태세 게이지에서 뺀다. 협동 완성과 별개로 모든 공격이 쌓는다.
        /// 태세를 쓰지 않는 적(잡몹), 이미 그로기·사망, 0 이하 축적량은 무시. 0에 닿으면 그로기로 전이하고 true를 돌려준다.
        /// </summary>
        public static bool ApplyGroggyDamage(EnemyRuleState Enemy, float Amount, FCoopRuleConfig Config, float Time)
        {
            // [2026-11-16 변경] DEC-067: 단독 축적을 끈 적(미니보스 1)은 연계 완성으로만 태세가 줄어든다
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

        /// <summary>매 프레임(호스트): 표식 만료, 그로기 종료(태세 완전 복구 + 표식 리셋, §2·§4.3).</summary>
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

        /// <summary>그로기 진입: 행동 불가 상태, 표식 리셋 (§4.3). 태세는 0인 채로 두고 종료 때 복구한다.</summary>
        public static void EnterGroggy(EnemyRuleState Enemy, FCoopRuleConfig Config, float Time)
        {
            if (Enemy.State == EEnemyState.Dead)
            {
                return;
            }

            Enemy.State = EEnemyState.Groggy;
            Enemy.GroggyUntil = Time + Config.GroggyDuration;
            Enemy.ClearMark();
        }

        /// <summary>그로기 종료: 평상시로, 태세 완전 복구, 표식 리셋 (§2·§4.3).</summary>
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

        /// <summary>사망: 표식 리셋 (§4.3). 쿨타임은 플레이어 것이라 건드리지 않는다.</summary>
        public static void ApplyDeath(EnemyRuleState Enemy)
        {
            Enemy.State = EEnemyState.Dead;
            Enemy.ClearMark();
        }
    }
}
