using System;
using System.Collections.Generic;

namespace ProjectEXO.Combat.Core
{
    // 거리·가중치는 일반몹과 같은 뜻이라 IMobAttackOption을 잇는다. BandWeights가 비어 있으면 MinRange·MaxRange·Weight를 쓴다.
    public interface IBossAttackOption : IMobAttackOption
    {
        bool bExcludedFromFirstAttack { get; }
        int MinPhase { get; }
        EBossActionKind Kind { get; }
        float Cooldown { get; }
        // 후보로 뽑혀도 이 확률로만 실행한다. 실패하면 Cooldown 동안 후보에서 빠진다 (미니보스 1 도약 M02).
        float Chance { get; }
        // 이 행동이 끝나면 배열의 다음 항목을 간격 없이 같은 타겟에게 이어서 쓴다 (연격 4·5타 변형, 돌진 뒤 휘두르기).
        bool bChainsToNext { get; }
        float ApproachRange { get; }
        float ApproachTimeout { get; }
        IReadOnlyList<FBossBandWeight> BandWeights { get; }
        // 이 행동 바로 다음에 고르지 않는 행동 번호 (점프 상모 → 점프 후 소고 휘두르기). 비어 있으면 없음.
        IReadOnlyList<int> BlocksNext { get; }
    }

    public enum EBossPhaseEvent : byte
    {
        None = 0,
        TransitionStarted = 1,
        TransitionEnded = 2
    }

    // 호스트가 생존·접속 중인 플레이어만 채워 넘긴다.
    public readonly struct FBossTargetCandidate
    {
        public readonly ulong PlayerId;
        public readonly float Distance;
        public readonly bool bOnStage;

        public FBossTargetCandidate(ulong InPlayerId, float InDistance, bool bInOnStage = false)
        {
            PlayerId = InPlayerId;
            Distance = InDistance;
            bOnStage = bInOnStage;
        }
    }

    public static partial class BossRules
    {
        // 공통 규칙만 쓰는 호출(일반 보스·테스트). 보스 고유 규칙이 있으면 그 보스의 BossAttackRules 하위 클래스 인스턴스를 쓴다.
        public static int TickAttack(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, bool bAttackPlaying,
            float RandomAttack, float RandomInterval, float Now, float RandomChance = 0f)
        {
            return BossAttackRules.Default.TickAttack(S, Cfg, Attacks, Distance, bAttackPlaying, RandomAttack, RandomInterval, Now, RandomChance);
        }

        public static int TickEntryLunge(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, bool bAttackPlaying, float RandomRoll, float RandomAttack, float Now = 0f)
        {
            return BossAttackRules.Default.TickEntryLunge(S, Cfg, Attacks, Distance, bAttackPlaying, RandomRoll, RandomAttack, Now);
        }

        public static int SelectAttack(IReadOnlyList<IBossAttackOption> Attacks, float Distance, int LastIndex, bool bFirstAttack, int Phase, FBossRuleConfig Cfg, float Random01)
        {
            return BossAttackRules.Default.SelectAttack(Attacks, Distance, LastIndex, bFirstAttack, Phase, Cfg, Random01);
        }

        public static bool IsWaitingForEngage(BossRuleState S, FBossRuleConfig Cfg)
        {
            return Cfg.bWaitsForEngage && !S.bEngaged;
        }

        public static bool IsEngageConditionMet(FBossRuleConfig Cfg, bool bInsideArena, float HorizontalDistance)
        {
            return Cfg.EngageRadius > 0f ? HorizontalDistance <= Cfg.EngageRadius : bInsideArena;
        }

        // 전멸 리셋 직후 호스트는 아직 부활 전(구역 안) 위치를 보므로, 조건을 만족하는 플레이어가 한 번 0명이 된 뒤에만 다시 시작한다.
        public static bool ResolveEngageAfterReset(ref bool bNeedsClear, int MetCount, bool bReady)
        {
            if (!bNeedsClear)
            {
                return bReady;
            }

            if (MetCount == 0)
            {
                bNeedsClear = false;
            }

            return false;
        }

        // 두 플레이어가 동시에 들어와도 시작은 1회.
        public static bool Engage(BossRuleState S, FBossRuleConfig Cfg, float Now)
        {
            if (S.bEngaged)
            {
                return false;
            }

            S.bEngaged = true;
            S.EngageGraceUntil = Now + Math.Max(0f, Cfg.EngageGraceSeconds);
            S.NextAttackTime = Math.Max(S.NextAttackTime, S.EngageGraceUntil);
            return true;
        }

        public static bool IsInEngageGrace(BossRuleState S, float Now)
        {
            return S.bEngaged && Now < S.EngageGraceUntil;
        }

        // 우선순위: ① 우선 영역 위 플레이어가 정확히 1명 ② 등 뒤 피격 예약(R03) ③ 기본 타겟(행동 N회마다 누적 피해 비율로 다시 추첨).
        // 재생 중에는 부르지 않는다 — 진행 중인 행동은 원래 타겟으로 끝까지 한다.
        public static bool SelectTarget(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<FBossTargetCandidate> Alive, float Random01, out ulong TargetId)
        {
            bool bFound = ResolveTarget(S, Cfg, Alive, Random01, out TargetId);
            S.CurrentTargetId = TargetId;
            return bFound;
        }

        private static bool ResolveTarget(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<FBossTargetCandidate> Alive, float Random01, out ulong TargetId)
        {
            TargetId = 0;
            if (Alive == null || Alive.Count == 0)
            {
                return false;
            }

            // 우선 영역·등 뒤 타겟이 앞서는 동안에도 주기 전환은 계속 진행한다
            int BaseIndex = S.bHasBaseTarget ? IndexOf(Alive, S.BaseTargetId) : -1;
            int ExcludedIndex = Alive.Count > 1 && Cfg.MaxSameTargetAttacks > 0 && S.SameTargetAttacks >= Cfg.MaxSameTargetAttacks ? IndexOf(Alive, S.LastAttackedId) : -1;
            bool bRollDue = Cfg.TargetSwitchActionCount > 0 && S.ActionsSinceTargetSwitch >= Cfg.TargetSwitchActionCount;
            if (BaseIndex < 0 || bRollDue || BaseIndex == ExcludedIndex)
            {
                BaseIndex = RollByDamage(S, Alive, ExcludedIndex, Random01);
                SetBaseTarget(S, Alive[BaseIndex].PlayerId);
            }

            int StageIndex = -1;
            int StageCount = 0;
            for (int I = 0; I < Alive.Count; I++)
            {
                if (Alive[I].bOnStage)
                {
                    StageIndex = I;
                    StageCount++;
                }
            }

            if (StageCount == 1)
            {
                TargetId = Alive[StageIndex].PlayerId;
                return true;
            }

            if (S.bBackHitPending && IndexOf(Alive, S.BackHitAttackerId) >= 0)
            {
                TargetId = S.BackHitAttackerId;
                return true;
            }

            TargetId = Alive[BaseIndex].PlayerId;
            return true;
        }

        public static bool NotifyHit(BossRuleState S, FBossRuleConfig Cfg, ulong AttackerId, float BossForwardX, float BossForwardZ, float ToAttackerX, float ToAttackerZ)
        {
            if (!DamageFormula.IsBackAttack(BossForwardX, BossForwardZ, ToAttackerX, ToAttackerZ, Cfg.BackHitArcDegrees))
            {
                return false;
            }

            S.bBackHitPending = true;
            S.BackHitAttackerId = AttackerId;
            return true;
        }

        public static void AddDamage(BossRuleState S, ulong AttackerId, float Damage)
        {
            S.DamageByPlayer.TryGetValue(AttackerId, out float Total);
            S.DamageByPlayer[AttackerId] = Total + Damage;
        }

        // 연속 행동은 처음 한 번만 센다 — 도중에는 타겟을 다시 고르지 않는다.
        internal static void CountAttackOnTarget(BossRuleState S)
        {
            if (S.bComboActive)
            {
                return;
            }

            S.SameTargetAttacks = S.LastAttackedId == S.CurrentTargetId ? S.SameTargetAttacks + 1 : 1;
            S.LastAttackedId = S.CurrentTargetId;
        }

        private static int RollByDamage(BossRuleState S, IReadOnlyList<FBossTargetCandidate> Alive, int ExcludedIndex, float Random01)
        {
            float Total = 0f;
            for (int I = 0; I < Alive.Count; I++)
            {
                Total += I == ExcludedIndex ? 0f : S.GetDamage(Alive[I].PlayerId);
            }

            if (Total <= 0f)
            {
                return NearestIndex(Alive, ExcludedIndex);
            }

            float Roll = Clamp01(Random01) * Total;
            int Picked = -1;
            for (int I = 0; I < Alive.Count; I++)
            {
                float Weight = I == ExcludedIndex ? 0f : S.GetDamage(Alive[I].PlayerId);
                if (Weight <= 0f)
                {
                    continue;
                }

                Picked = I;
                Roll -= Weight;
                if (Roll < 0f)
                {
                    break;
                }
            }

            return Picked;
        }

        private static void SetBaseTarget(BossRuleState S, ulong PlayerId)
        {
            S.bHasBaseTarget = true;
            S.BaseTargetId = PlayerId;
            S.ActionsSinceTargetSwitch = 0;
        }

        private static int IndexOf(IReadOnlyList<FBossTargetCandidate> Alive, ulong PlayerId)
        {
            for (int I = 0; I < Alive.Count; I++)
            {
                if (Alive[I].PlayerId == PlayerId)
                {
                    return I;
                }
            }

            return -1;
        }

        private static int NearestIndex(IReadOnlyList<FBossTargetCandidate> Alive, int SkipIndex)
        {
            int Best = -1;
            for (int I = 0; I < Alive.Count; I++)
            {
                if (I != SkipIndex && (Best < 0 || Alive[I].Distance < Alive[Best].Distance))
                {
                    Best = I;
                }
            }

            return Best;
        }

        // 공격은 끝까지 마친 뒤, 그로기 중이면 그로기 종료 후 전환한다. 전환 중에는 호출자가 피해를 0으로 한다.
        public static EBossPhaseEvent TickPhase(BossRuleState S, FBossRuleConfig Cfg, float HealthRatio, bool bAttackPlaying, bool bGroggy, float Now)
        {
            if (S.bPhaseTransitioning)
            {
                if (Now < S.PhaseTransitionUntil)
                {
                    return EBossPhaseEvent.None;
                }

                S.bPhaseTransitioning = false;
                // 고정 첫 공격의 대기 제한은 연출이 끝난 순간부터 센다
                FBossPhaseConfig Current = GetCurrentPhase(S, Cfg);
                float MaxWait = Current != null ? Current.FirstAttackMaxWait : 0f;
                S.PhaseFirstAttackDeadline = S.bPhaseFirstAttackPending && MaxWait > 0f ? Now + MaxWait : float.PositiveInfinity;
                return EBossPhaseEvent.TransitionEnded;
            }

            if (Cfg.Phases == null || S.Phase >= Cfg.Phases.Length || Cfg.Phases[S.Phase] == null)
            {
                return EBossPhaseEvent.None;
            }

            FBossPhaseConfig Next = Cfg.Phases[S.Phase];
            if (HealthRatio <= 0f || HealthRatio > Next.HealthRatioThreshold || bAttackPlaying || bGroggy || IsActionInProgress(S))
            {
                return EBossPhaseEvent.None;
            }

            S.Phase++;
            S.bPhaseTransitioning = true;
            S.PhaseTransitionUntil = Now + (Next.TransitionDuration > 0f ? Next.TransitionDuration : 0f);
            S.bPhaseFirstAttackPending = Next.FirstAttackIndex >= 0;
            S.bApproaching = false;

            return EBossPhaseEvent.TransitionStarted;
        }

        public static float GetAttackPowerMultiplier(BossRuleState S, FBossRuleConfig Cfg)
        {
            FBossPhaseConfig Current = GetCurrentPhase(S, Cfg);
            return Current != null && Current.AttackPowerMultiplier > 0f ? Current.AttackPowerMultiplier : 1f;
        }

        public static int GetPhaseFirstAttackIndex(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks)
        {
            FBossPhaseConfig Current = GetCurrentPhase(S, Cfg);
            if (Current == null || Attacks == null)
            {
                return -1;
            }

            int Index = Current.FirstAttackIndex;
            return Index >= 0 && Index < Attacks.Count && Attacks[Index] != null ? Index : -1;
        }

        internal static FBossPhaseConfig GetCurrentPhase(BossRuleState S, FBossRuleConfig Cfg)
        {
            return S.Phase > 0 && Cfg.Phases != null && S.Phase <= Cfg.Phases.Length ? Cfg.Phases[S.Phase - 1] : null;
        }

        internal static float Clamp01(float Value)
        {
            return Value < 0f ? 0f : Value > 1f ? 1f : Value;
        }
    }
}
