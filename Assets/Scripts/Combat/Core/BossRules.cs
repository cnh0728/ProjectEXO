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
        // 이번 틱에 시작할 행동 번호, 없으면 -1(호출자는 타겟에게 이동한다). 재생 중에는 다시 평가하지 않는다.
        public static int TickAttack(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, bool bAttackPlaying,
            float RandomAttack, float RandomInterval, float Now, float RandomChance = 0f, float RandomSummon = 1f, bool bAlone = false, bool bRetreatBlocked = false)
        {
            if (S.bWasAttackPlaying && !bAttackPlaying)
            {
                int Played = S.PlayingIndex;
                bool bContinues = S.bChainContinues;
                S.PlayingIndex = -1;
                S.bChainContinues = false;
                if (bContinues && IsChainHead(Attacks, Played))
                {
                    S.PendingChainIndex = Played + 1;
                }
                else
                {
                    S.NextAttackTime = Now + RollInterval(S, Cfg, RandomInterval);
                    S.ActionsSinceTargetSwitch++;
                }
            }
            S.bWasAttackPlaying = bAttackPlaying;

            if (bAttackPlaying)
            {
                return -1;
            }

            if (S.PendingChainIndex >= 0)
            {
                int Chain = S.PendingChainIndex;
                S.PendingChainIndex = -1;
                S.PlayingIndex = Chain;
                S.bChainContinues = IsChainHead(Attacks, Chain);
                S.bWasAttackPlaying = true;
                return Chain;
            }

            if (S.bPhaseTransitioning || Now < S.NextAttackTime)
            {
                return -1;
            }

            if (S.bApproaching)
            {
                // 길이 막혀 못 다가가도 영영 안 고르지 않게, 제한 시간이 지나면 지금 거리에서 다시 고른다
                if (Distance > S.ApproachRange && Now < S.ApproachGiveUpTime)
                {
                    return -1;
                }

                S.bApproaching = false;
            }

            if (S.bPhaseFirstAttackPending && Now >= S.PhaseFirstAttackDeadline)
            {
                S.bPhaseFirstAttackPending = false;
            }

            int Index;
            if (S.bPhaseFirstAttackPending)
            {
                // 사거리 밖이면 고르지 않는다 — 호출자가 거리를 맞춘다
                Index = GetPhaseFirstAttackIndex(S, Cfg, Attacks);
                if (Index >= 0 && (Distance < Attacks[Index].MinRange || Distance > Attacks[Index].MaxRange))
                {
                    return -1;
                }

                if (Index < 0)
                {
                    S.bPhaseFirstAttackPending = false;
                    Index = SelectWithChance(S, Cfg, Attacks, Distance, RandomAttack, RandomChance, Now, bRetreatBlocked);
                }
            }
            else
            {
                if (TryStartSummon(S, Cfg, RandomSummon, Now) && bAlone)
                {
                    // 혼자 남았을 때는 소환체 공격과 겹치지 않게 이번 회차 보스 공격을 쉰다
                    float Rest = RollInterval(S, Cfg, RandomInterval);
                    S.NextAttackTime = Now + (Cfg.Summon.AloneRestSeconds > Rest ? Cfg.Summon.AloneRestSeconds : Rest);
                    return -1;
                }

                Index = SelectWithChance(S, Cfg, Attacks, Distance, RandomAttack, RandomChance, Now, bRetreatBlocked);
            }

            if (Index < 0)
            {
                return -1;
            }

            if (Attacks[Index].Kind == EBossActionKind.Approach)
            {
                S.bApproaching = true;
                S.ApproachRange = Attacks[Index].ApproachRange;
                S.ApproachGiveUpTime = Attacks[Index].ApproachTimeout > 0f ? Now + Attacks[Index].ApproachTimeout : float.PositiveInfinity;
                S.LastAttackIndex = Index;
                StartCooldown(S, Attacks, Index, Now);
                return -1;
            }

            CommitAttack(S, Attacks, Index, Now);
            return Index;
        }

        // TickAttack보다 먼저, 거리 추적 때문에 매 틱 부른다. 첫 공격 전·재생 중·전환 중·고정 첫 공격 대기 중에는 쓰지 않는다.
        public static int TickEntryLunge(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, bool bAttackPlaying, float RandomRoll, float RandomAttack, float Now = 0f)
        {
            bool bBeyond = Distance > Cfg.EntryLungeRange;
            bool bEntered = S.bWasBeyondEntryRange && !bBeyond;
            S.bWasBeyondEntryRange = bBeyond;

            if (!bEntered || Cfg.EntryLungeChance <= 0f || bAttackPlaying || !S.bFirstAttackDone || S.bPhaseTransitioning || S.bPhaseFirstAttackPending
                || IsActionInProgress(S))
            {
                return -1;
            }

            if (Clamp01(RandomRoll) >= Cfg.EntryLungeChance)
            {
                return -1;
            }

            int Index = Select(S, Cfg, Attacks, Distance, RandomAttack, Now, true);
            if (Index < 0 || Attacks[Index].Kind != EBossActionKind.Attack)
            {
                return -1;
            }

            CommitAttack(S, Attacks, Index, Now);
            return Index;
        }

        public static bool IsWaitingForEngage(BossRuleState S, FBossRuleConfig Cfg)
        {
            return Cfg.bWaitsForEngage && !S.bEngaged;
        }

        public static bool IsEngageConditionMet(FBossRuleConfig Cfg, bool bInsideArena, float HorizontalDistance)
        {
            return Cfg.EngageRadius > 0f ? HorizontalDistance <= Cfg.EngageRadius : bInsideArena;
        }

        // 두 플레이어가 동시에 들어와도 시작은 1회.
        public static bool Engage(BossRuleState S)
        {
            if (S.bEngaged)
            {
                return false;
            }

            S.bEngaged = true;
            return true;
        }

        private static void CommitAttack(BossRuleState S, IReadOnlyList<IBossAttackOption> Attacks, int Index, float Now)
        {
            S.bPhaseFirstAttackPending = false;
            S.LastAttackIndex = Index;
            S.PlayingIndex = Index;
            S.bChainContinues = IsChainHead(Attacks, Index);
            S.bWasAttackPlaying = true;
            S.bBackHitPending = false;
            if (Attacks[Index].Kind == EBossActionKind.Attack)
            {
                S.bFirstAttackDone = true;
            }

            StartCooldown(S, Attacks, Index, Now);
        }

        // 우선순위: ① 우선 영역 위 플레이어가 정확히 1명 ② 등 뒤 피격 예약(R03) ③ 기본 타겟(가장 가까운 플레이어 + 행동 N회마다 전환).
        // 재생 중에는 부르지 않는다 — 진행 중인 행동은 원래 타겟으로 끝까지 한다.
        public static bool SelectTarget(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<FBossTargetCandidate> Alive, out ulong TargetId)
        {
            TargetId = 0;
            if (Alive == null || Alive.Count == 0)
            {
                return false;
            }

            // 우선 영역·등 뒤 타겟이 앞서는 동안에도 주기 전환은 계속 진행한다
            int BaseIndex = S.bHasBaseTarget ? IndexOf(Alive, S.BaseTargetId) : -1;
            if (BaseIndex < 0)
            {
                BaseIndex = NearestIndex(Alive, -1);
                SetBaseTarget(S, Alive[BaseIndex].PlayerId);
            }
            else if (Cfg.TargetSwitchActionCount > 0 && S.ActionsSinceTargetSwitch >= Cfg.TargetSwitchActionCount)
            {
                int Other = NearestIndex(Alive, BaseIndex);
                if (Other >= 0)
                {
                    BaseIndex = Other;
                    SetBaseTarget(S, Alive[BaseIndex].PlayerId);
                }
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

        // 쿨타임·물러나기 조건을 보지 않는 순수 가중치 선택 (테스트·외부 확인용).
        public static int SelectAttack(IReadOnlyList<IBossAttackOption> Attacks, float Distance, int LastIndex, bool bFirstAttack, int Phase, FBossRuleConfig Cfg, float Random01)
        {
            return Pick(Attacks, Distance, LastIndex, bFirstAttack, Phase, Cfg, Random01, null, 0f, false);
        }

        private static int Select(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, float Random01, float Now, bool bRetreatBlocked)
        {
            return Pick(Attacks, Distance, S.LastAttackIndex, !S.bFirstAttackDone, S.Phase, Cfg, Random01, S, Now, bRetreatBlocked);
        }

        // 확률에 실패한 행동은 쿨타임 동안 빼고 한 번만 다시 고른다.
        private static int SelectWithChance(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, float RandomAttack, float RandomChance,
            float Now, bool bRetreatBlocked)
        {
            for (int Try = 0; Try < 2; Try++)
            {
                int Index = Select(S, Cfg, Attacks, Distance, RandomAttack, Now, bRetreatBlocked);
                if (Index < 0 || PassesChance(S, Attacks[Index], Index, RandomChance, Now))
                {
                    return Index;
                }
            }

            return -1;
        }

        private static bool PassesChance(BossRuleState S, IBossAttackOption Option, int Index, float RandomChance, float Now)
        {
            if (Option.Chance >= 1f || Clamp01(RandomChance) < Option.Chance)
            {
                return true;
            }

            S.SetReadyTime(Index, Now + Math.Max(0f, Option.Cooldown));
            return false;
        }

        private static int Pick(IReadOnlyList<IBossAttackOption> Attacks, float Distance, int LastIndex, bool bFirstAttack, int Phase, FBossRuleConfig Cfg, float Random01,
            BossRuleState S, float Now, bool bRetreatBlocked)
        {
            if (Attacks == null || Attacks.Count == 0)
            {
                return -1;
            }

            float Total = 0f;
            for (int I = 0; I < Attacks.Count; I++)
            {
                Total += EffectiveWeight(Attacks, I, Distance, LastIndex, bFirstAttack, Phase, Cfg, S, Now, bRetreatBlocked);
            }

            if (Total <= 0f)
            {
                return -1;
            }

            float Remaining = Math.Min(Clamp01(Random01), 0.999999f) * Total;
            int Last = -1;
            for (int I = 0; I < Attacks.Count; I++)
            {
                float W = EffectiveWeight(Attacks, I, Distance, LastIndex, bFirstAttack, Phase, Cfg, S, Now, bRetreatBlocked);
                if (W <= 0f)
                {
                    continue;
                }

                Last = I;
                if (Remaining < W)
                {
                    return I;
                }

                Remaining -= W;
            }

            return Last;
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
            if (Cfg.Summon != null && Cfg.Summon.bForceOnPhaseEntry && S.Phase == Cfg.Summon.MinPhase)
            {
                S.bForcedSummonPending = true;
            }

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

        private static FBossPhaseConfig GetCurrentPhase(BossRuleState S, FBossRuleConfig Cfg)
        {
            return S.Phase > 0 && Cfg.Phases != null && S.Phase <= Cfg.Phases.Length ? Cfg.Phases[S.Phase - 1] : null;
        }

        private static float EffectiveWeight(IReadOnlyList<IBossAttackOption> Attacks, int Index, float Distance, int LastIndex, bool bFirstAttack, int Phase, FBossRuleConfig Cfg,
            BossRuleState S, float Now, bool bRetreatBlocked)
        {
            IBossAttackOption Option = Attacks[Index];
            if (Option == null || Option.MinPhase > Phase)
            {
                return 0f;
            }

            float Weight = GetDistanceWeight(Option, Distance);
            if (Weight <= 0f || (bFirstAttack && Option.bExcludedFromFirstAttack))
            {
                return 0f;
            }

            if (S != null && Now < S.GetReadyTime(Index))
            {
                return 0f;
            }

            if (Option.Kind == EBossActionKind.Retreat && (bRetreatBlocked || IsKind(Attacks, LastIndex, EBossActionKind.Retreat)))
            {
                return 0f;
            }

            return Index == LastIndex ? Weight * Cfg.RepeatWeightScale : Weight;
        }

        private static float Clamp01(float Value)
        {
            return Value < 0f ? 0f : Value > 1f ? 1f : Value;
        }
    }
}
