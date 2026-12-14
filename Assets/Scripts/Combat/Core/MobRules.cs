using System;
using System.Collections.Generic;

namespace ProjectEXO.Combat.Core
{
    public interface IMobAttackOption
    {
        float MinRange { get; }
        float MaxRange { get; }
        float Weight { get; }
    }

    public enum EMobAction : byte
    {
        Hold = 0,
        Patrol = 1,
        Chase = 2,
        Attack = 3,
        // 소리 위치로 걸어간다
        Investigate = 4
    }

    public enum EMobHitReaction : byte
    {
        None = 0,
        Hitstun = 1,
        Flinch = 2,
        GuardBreak = 3
    }

    public enum EMobInvestigatePhase : byte
    {
        Turn = 0,
        Move = 1,
        LookAround = 2
    }

    // 호스트의 Gameplay 계층이 매 틱 채워 주는 관측값. 감지 판정은 Gameplay 계층(StealthRules + 시야선).
    public readonly struct FMobSenses
    {
        public readonly bool bPlayerDetected;
        public readonly float NearestDistance;
        public readonly float ShooterDistance;
        public readonly bool bAttackPlaying;
        public readonly float RandomAttack;
        public readonly float RandomInterval;
        public readonly bool bArrivedAtSound;

        public FMobSenses(bool bInPlayerDetected, float InNearestDistance, float InShooterDistance, bool bInAttackPlaying, float InRandomAttack, float InRandomInterval, bool bInArrivedAtSound = false)
        {
            bArrivedAtSound = bInArrivedAtSound;
            bPlayerDetected = bInPlayerDetected;
            NearestDistance = InNearestDistance;
            ShooterDistance = InShooterDistance;
            bAttackPlaying = bInAttackPlaying;
            RandomAttack = InRandomAttack;
            RandomInterval = InRandomInterval;
        }
    }

    public readonly struct FMobDecision
    {
        public readonly EMobAction Action;
        public readonly int AttackIndex;
        public readonly bool bHealFull;
        public readonly bool bChaseShooter;

        public FMobDecision(EMobAction InAction, int InAttackIndex = -1, bool bInHealFull = false, bool bInChaseShooter = false)
        {
            Action = InAction;
            AttackIndex = InAttackIndex;
            bHealFull = bInHealFull;
            bChaseShooter = bInChaseShooter;
        }
    }

    public readonly struct FMobHit
    {
        public readonly EPlayerSkill Skill;
        public readonly float AttackerDistance;
        public readonly bool bAttackPlaying;

        public FMobHit(EPlayerSkill InSkill, float InAttackerDistance, bool bInAttackPlaying)
        {
            Skill = InSkill;
            AttackerDistance = InAttackerDistance;
            bAttackPlaying = bInAttackPlaying;
        }
    }

    public readonly struct FMobHitResult
    {
        public readonly float DamageMultiplier;
        public readonly EMobHitReaction Reaction;
        public readonly bool bHealFull;

        public FMobHitResult(float InDamageMultiplier, EMobHitReaction InReaction, bool bInHealFull = false)
        {
            DamageMultiplier = InDamageMultiplier;
            Reaction = InReaction;
            bHealFull = bInHealFull;
        }
    }

    public sealed class MobRuleState
    {
        public EEnemyState State { get; internal set; } = EEnemyState.Patrol;
        public float StateUntil { get; internal set; }
        public bool bEngaged { get; internal set; }
        public bool bHitWhileBowing { get; internal set; }
        public int LightHitStreak { get; internal set; }
        public float LastLightHitTime { get; internal set; } = float.NegativeInfinity;
        public bool bGuardPending { get; internal set; }
        public float NextAttackTime { get; internal set; }
        public int LastAttackIndex { get; internal set; } = -1;
        public bool bFirstAttackDone { get; internal set; }
        public bool bRangedChase { get; internal set; }
        public float RangedChaseUntil { get; internal set; }
        public EMobInvestigatePhase InvestigatePhase { get; internal set; }
        // 소리 확인 중 절하면 절이 끝난 뒤 소리 확인을 잇는다
        internal bool bResumeInvestigate;
        internal bool bWasAttackPlaying;

        public void Reset()
        {
            State = EEnemyState.Patrol;
            StateUntil = 0f;
            bEngaged = false;
            bHitWhileBowing = false;
            LightHitStreak = 0;
            LastLightHitTime = float.NegativeInfinity;
            bGuardPending = false;
            NextAttackTime = 0f;
            LastAttackIndex = -1;
            bFirstAttackDone = false;
            bRangedChase = false;
            RangedChaseUntil = 0f;
            InvestigatePhase = EMobInvestigatePhase.Turn;
            bResumeInvestigate = false;
            bWasAttackPlaying = false;
        }
    }

    // 잡몹 기획안 4-3 BT N00~N17 + 유인/은신 기획안 소리 확인. BT 프레임워크 대신 우선순위 순서 그대로 위에서부터 확인한다.
    // R04(등 뒤 피격 → 돌아섬)는 Gameplay 계층이 전투 중 매 틱 타겟을 향해 도는 것으로 대신한다. R05(기력 0)는 기력 미동기화로 보류.
    public static class MobRules
    {
        public static FMobDecision Tick(MobRuleState S, FMobRuleConfig Cfg, IReadOnlyList<IMobAttackOption> Attacks, in FMobSenses Senses, float Now)
        {
            // 공격이 방금 끝났으면 공격 사이 간격을 잰다 (N08)
            if (S.bWasAttackPlaying && !Senses.bAttackPlaying)
            {
                S.NextAttackTime = Now + Cfg.AttackIntervalMin + (Cfg.AttackIntervalMax - Cfg.AttackIntervalMin) * Senses.RandomInterval;
            }
            S.bWasAttackPlaying = Senses.bAttackPlaying;

            switch (S.State)
            {
                case EEnemyState.Dead: // N01
                    return new FMobDecision(EMobAction.Hold);

                case EEnemyState.Bowing: // N02 → N04
                    if (Now < S.StateUntil)
                    {
                        return new FMobDecision(EMobAction.Hold);
                    }

                    if (!S.bHitWhileBowing)
                    {
                        if (S.bResumeInvestigate)
                        {
                            S.bResumeInvestigate = false;
                            S.State = EEnemyState.Investigate;
                            S.InvestigatePhase = EMobInvestigatePhase.Move;
                            return new FMobDecision(EMobAction.Investigate);
                        }

                        S.State = EEnemyState.Patrol;
                        return new FMobDecision(EMobAction.Patrol);
                    }

                    EnterCombat(S, Now);
                    break;

                case EEnemyState.Alert: // N15
                case EEnemyState.Stunned: // N06a·가드 브레이크
                    if (Now < S.StateUntil)
                    {
                        return new FMobDecision(EMobAction.Hold);
                    }

                    EnterCombat(S, Now);
                    break;

                case EEnemyState.Guard: // N05
                    if (Now - S.LastLightHitTime < Cfg.GuardComboGapSeconds + Cfg.GuardReleaseDelay)
                    {
                        return new FMobDecision(EMobAction.Hold);
                    }

                    S.LightHitStreak = 0;
                    S.State = EEnemyState.Normal;
                    break;

                case EEnemyState.Patrol: // N15 / N17
                case EEnemyState.Investigate:
                    if (!Senses.bPlayerDetected)
                    {
                        return S.State == EEnemyState.Patrol ? new FMobDecision(EMobAction.Patrol) : TickInvestigate(S, Cfg, in Senses, Now);
                    }

                    S.bResumeInvestigate = false;
                    S.bEngaged = true;
                    S.State = EEnemyState.Alert;
                    S.StateUntil = Now + Cfg.AlertDuration;
                    return new FMobDecision(EMobAction.Hold);
            }

            // ---- 전투 중 (Normal) ----
            if (Senses.bAttackPlaying)
            {
                return new FMobDecision(EMobAction.Hold); // 공격 중에는 다시 평가하지 않는다 (3-2 평가 시점)
            }

            if (S.bGuardPending) // 공격 중에 가드 조건이 찼으면 공격을 끝낸 뒤 가드
            {
                S.bGuardPending = false;
                S.State = EEnemyState.Guard;
                return new FMobDecision(EMobAction.Hold);
            }

            // N07 전투 이탈 / 원거리 추격
            if (S.bRangedChase)
            {
                if (Senses.ShooterDistance < Cfg.DisengageRange)
                {
                    S.bRangedChase = false;
                }
                else if (Now < S.RangedChaseUntil)
                {
                    return new FMobDecision(EMobAction.Chase, bInChaseShooter: true);
                }
                else
                {
                    return Disengage(S);
                }
            }

            if (Senses.NearestDistance >= Cfg.DisengageRange)
            {
                return Disengage(S);
            }

            // N08~N14 공격 선택
            if (Now >= S.NextAttackTime)
            {
                int Index = SelectAttack(Attacks, Senses.NearestDistance, S.LastAttackIndex, !S.bFirstAttackDone, Cfg, Senses.RandomAttack);
                if (Index >= 0)
                {
                    S.LastAttackIndex = Index;
                    S.bFirstAttackDone = true;
                    S.bWasAttackPlaying = true; // 호출자가 이 틱에 재생을 시작한다
                    return new FMobDecision(EMobAction.Attack, Index);
                }
            }

            return new FMobDecision(EMobAction.Chase); // N16
        }

        public static int SelectAttack(IReadOnlyList<IMobAttackOption> Attacks, float Distance, int LastIndex, bool bFirstAttack, FMobRuleConfig Cfg, float Random01)
        {
            if (Attacks == null || Attacks.Count == 0)
            {
                return -1;
            }

            if (bFirstAttack && Cfg.FirstAttackIndex >= 0 && Cfg.FirstAttackIndex < Attacks.Count)
            {
                return InRange(Attacks[Cfg.FirstAttackIndex], Distance) ? Cfg.FirstAttackIndex : -1;
            }

            float Total = 0f;
            for (int I = 0; I < Attacks.Count; I++)
            {
                Total += EffectiveWeight(Attacks[I], I, Distance, LastIndex, Cfg);
            }

            if (Total <= 0f)
            {
                return -1;
            }

            float Pick = Math.Min(Math.Max(Random01, 0f), 0.999999f) * Total;
            int Last = -1;
            for (int I = 0; I < Attacks.Count; I++)
            {
                float W = EffectiveWeight(Attacks[I], I, Distance, LastIndex, Cfg);
                if (W <= 0f)
                {
                    continue;
                }

                Last = I;
                if (Pick < W)
                {
                    return I;
                }

                Pick -= W;
            }

            return Last; // 부동소수 오차 대비
        }

        public static bool TryStartBow(MobRuleState S, FMobRuleConfig Cfg, float Now)
        {
            if (S.State != EEnemyState.Patrol && S.State != EEnemyState.Investigate)
            {
                return false;
            }

            S.bResumeInvestigate = S.State == EEnemyState.Investigate;
            S.State = EEnemyState.Bowing;
            S.StateUntil = Now + Cfg.BowDuration;
            S.bHitWhileBowing = false;
            return true;
        }

        // 방울 소리 (유인/은신 기획안 3-1). 대기·정찰·복귀 중이면 멈춰서 보고, 소리 확인 중이면 목적지만 바뀐다. 반응했으면 true.
        public static bool HearSound(MobRuleState S, FMobRuleConfig Cfg, float Now)
        {
            if (S.State == EEnemyState.Patrol)
            {
                S.State = EEnemyState.Investigate;
                S.InvestigatePhase = EMobInvestigatePhase.Turn;
                S.StateUntil = Now + Cfg.InvestigateTurnSeconds;
                return true;
            }

            if (S.State == EEnemyState.Investigate)
            {
                S.InvestigatePhase = EMobInvestigatePhase.Move;
                return true;
            }

            return false;
        }

        // 스크립트로 움직이는 몹은 Tick이 돌지 않아 가드·경직이 스스로 풀리지 않는다
        public static void SettleScripted(MobRuleState S, float Now)
        {
            bool bTimedStateOver = (S.State == EEnemyState.Stunned || S.State == EEnemyState.Alert || S.State == EEnemyState.Bowing) && Now >= S.StateUntil;
            if (S.State == EEnemyState.Guard || bTimedStateOver)
            {
                S.Reset();
            }
        }

        public static FMobHitResult OnHit(MobRuleState S, FMobRuleConfig Cfg, in FMobHit Hit, float Now)
        {
            bool bLight = Hit.Skill == EPlayerSkill.LightAttack;
            switch (S.State)
            {
                case EEnemyState.Dead:
                    return new FMobHitResult(0f, EMobHitReaction.None);

                case EEnemyState.Bowing: // 절은 끝까지, 피해 0.1배, 피격 반응 없음
                    S.bHitWhileBowing = true;
                    return new FMobHitResult(Cfg.BowDamageMultiplier, EMobHitReaction.None);

                case EEnemyState.Guard:
                    if (bLight)
                    {
                        S.LastLightHitTime = Now; // 콤보가 이어지는 동안 가드 유지
                        return new FMobHitResult(Cfg.GuardLightMultiplier, EMobHitReaction.None);
                    }

                    if (Hit.Skill == EPlayerSkill.HeavyAttack) // 개발자 지시: 강공격 = 가드 브레이크. 깨는 타는 가드 배율을 받는다
                    {
                        S.LightHitStreak = 0;
                        S.State = EEnemyState.Stunned;
                        S.StateUntil = Now + Cfg.GuardBreakStunDuration;
                        return new FMobHitResult(Cfg.GuardOtherMultiplier, EMobHitReaction.GuardBreak);
                    }

                    return new FMobHitResult(Cfg.GuardOtherMultiplier, EMobHitReaction.None);
            }

            // 비전투 중 피격 → 전투 진입 (N15). 이탈 거리 밖 원거리면 쏜 플레이어를 추격하고 그 피해는 회복한다
            bool bHealFull = false;
            if (!S.bEngaged)
            {
                S.bEngaged = true;
                if (Hit.Skill == EPlayerSkill.Ranged && Hit.AttackerDistance >= Cfg.DisengageRange)
                {
                    S.bRangedChase = true;
                    S.RangedChaseUntil = Now + Cfg.RangedChaseMaxSeconds;
                    bHealFull = true;
                }
            }
            else if (S.bRangedChase && Hit.Skill == EPlayerSkill.Ranged && Hit.AttackerDistance >= Cfg.DisengageRange)
            {
                bHealFull = true;
            }

            // R07 가드 연속 타수
            bool bEnterGuard = false;
            if (bLight)
            {
                if (Now - S.LastLightHitTime > Cfg.GuardStreakResetSeconds)
                {
                    S.LightHitStreak = 0;
                }

                S.LightHitStreak++;
                S.LastLightHitTime = Now;
                if (Cfg.GuardTriggerLightHits > 0 && S.LightHitStreak >= Cfg.GuardTriggerLightHits)
                {
                    if (Hit.bAttackPlaying)
                    {
                        S.bGuardPending = true;
                    }
                    else
                    {
                        bEnterGuard = true;
                    }
                }
            }
            else
            {
                S.LightHitStreak = 0;
                S.bGuardPending = false;
            }

            if (Hit.bAttackPlaying)
            {
                return new FMobHitResult(1f, EMobHitReaction.Flinch, bHealFull); // N06b: 공격은 끝까지
            }

            if (bEnterGuard)
            {
                S.State = EEnemyState.Guard;
                return new FMobHitResult(1f, EMobHitReaction.None, bHealFull); // 가드를 올리게 한 타는 그대로 맞는다
            }

            // N06a 경직: 다시 맞으면 처음부터. 더 긴 경직(가드 브레이크)은 줄이지 않는다
            float Until = Now + Cfg.HitstunDuration;
            S.StateUntil = S.State == EEnemyState.Stunned ? Math.Max(S.StateUntil, Until) : Until;
            S.State = EEnemyState.Stunned;
            return new FMobHitResult(1f, EMobHitReaction.Hitstun, bHealFull);
        }

        public static void ApplyDeath(MobRuleState S)
        {
            S.Reset();
            S.State = EEnemyState.Dead;
        }

        private static FMobDecision TickInvestigate(MobRuleState S, FMobRuleConfig Cfg, in FMobSenses Senses, float Now)
        {
            switch (S.InvestigatePhase)
            {
                case EMobInvestigatePhase.Turn:
                    if (Now < S.StateUntil)
                    {
                        return new FMobDecision(EMobAction.Hold);
                    }

                    S.InvestigatePhase = EMobInvestigatePhase.Move;
                    return new FMobDecision(EMobAction.Investigate);

                case EMobInvestigatePhase.Move:
                    if (!Senses.bArrivedAtSound)
                    {
                        return new FMobDecision(EMobAction.Investigate);
                    }

                    S.InvestigatePhase = EMobInvestigatePhase.LookAround;
                    S.StateUntil = Now + Cfg.InvestigateLookSeconds;
                    return new FMobDecision(EMobAction.Hold);

                default:
                    if (Now < S.StateUntil)
                    {
                        return new FMobDecision(EMobAction.Hold);
                    }

                    S.State = EEnemyState.Patrol;
                    S.InvestigatePhase = EMobInvestigatePhase.Turn;
                    return new FMobDecision(EMobAction.Patrol);
            }
        }

        private static void EnterCombat(MobRuleState S, float Now)
        {
            if (!S.bEngaged || S.State == EEnemyState.Alert || S.State == EEnemyState.Bowing)
            {
                // 새 전투: 첫 공격 고정·직전 행동 기억을 지운다
                S.bFirstAttackDone = false;
                S.LastAttackIndex = -1;
                S.NextAttackTime = Now;
            }

            S.bEngaged = true;
            S.State = EEnemyState.Normal;
        }

        private static FMobDecision Disengage(MobRuleState S)
        {
            S.Reset(); // 정찰 상태로. HP가 초기화된 순간부터 감지·절이 다시 작동한다 (4-6)
            return new FMobDecision(EMobAction.Patrol, bInHealFull: true);
        }

        private static bool InRange(IMobAttackOption Option, float Distance)
        {
            return Option != null && Distance >= Option.MinRange && Distance <= Option.MaxRange;
        }

        private static float EffectiveWeight(IMobAttackOption Option, int Index, float Distance, int LastIndex, FMobRuleConfig Cfg)
        {
            if (!InRange(Option, Distance) || Option.Weight <= 0f)
            {
                return 0f;
            }

            return Index == LastIndex ? Option.Weight * Cfg.RepeatWeightScale : Option.Weight;
        }
    }
}
