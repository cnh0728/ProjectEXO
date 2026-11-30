using System;
using System.Collections.Generic;

namespace ProjectEXO.Combat.Core
{
    public interface IBossAttackOption : IMobAttackOption
    {
        bool bExcludedFromFirstAttack { get; }
        int MinPhase { get; }
        float Cooldown { get; }
        float Chance { get; }
    }

    public enum EBossPhaseEvent : byte
    {
        None = 0,
        TransitionStarted = 1,
        TransitionEnded = 2
    }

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

    public sealed class BossRuleState
    {
        public bool bEngaged { get; internal set; }

        public bool bHasBaseTarget { get; internal set; }
        public ulong BaseTargetId { get; internal set; }
        public int ActionsSinceTargetSwitch { get; internal set; }
        public bool bBackHitPending { get; internal set; }
        public ulong BackHitAttackerId { get; internal set; }

        public int Phase { get; internal set; }
        public bool bPhaseTransitioning { get; internal set; }
        public float PhaseTransitionUntil { get; internal set; }
        public bool bPhaseFirstAttackPending { get; internal set; }
        public float PhaseFirstAttackDeadline { get; internal set; } = float.PositiveInfinity;
        public bool bWasBeyondEntryRange { get; internal set; }

        public float NextAttackTime { get; internal set; }
        public int LastAttackIndex { get; internal set; } = -1;
        public bool bFirstAttackDone { get; internal set; }
        internal bool bWasAttackPlaying;
        private float[] ReadyTimes = Array.Empty<float>();

        public float GetReadyTime(int Index)
        {
            return Index >= 0 && Index < ReadyTimes.Length ? ReadyTimes[Index] : 0f;
        }

        internal void SetReadyTime(int Index, float Time)
        {
            if (Index < 0)
            {
                return;
            }

            if (Index >= ReadyTimes.Length)
            {
                Array.Resize(ref ReadyTimes, Index + 1);
            }

            ReadyTimes[Index] = Time;
        }

        public void Reset()
        {
            NextAttackTime = 0f;
            LastAttackIndex = -1;
            bFirstAttackDone = false;
            bWasAttackPlaying = false;
            bHasBaseTarget = false;
            BaseTargetId = 0;
            ActionsSinceTargetSwitch = 0;
            bBackHitPending = false;
            BackHitAttackerId = 0;
            Phase = 0;
            bPhaseTransitioning = false;
            PhaseTransitionUntil = 0f;
            bPhaseFirstAttackPending = false;
            PhaseFirstAttackDeadline = float.PositiveInfinity;
            bWasBeyondEntryRange = false;
            bEngaged = false;
            Array.Clear(ReadyTimes, 0, ReadyTimes.Length);
        }
    }

    public static class BossRules
    {
        public static int TickAttack(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, bool bAttackPlaying, float RandomAttack, float RandomInterval, float Now, float RandomChance = 0f)
        {
            if (S.bWasAttackPlaying && !bAttackPlaying)
            {
                S.NextAttackTime = Now + Cfg.AttackIntervalMin + (Cfg.AttackIntervalMax - Cfg.AttackIntervalMin) * Clamp01(RandomInterval);
                S.ActionsSinceTargetSwitch++;
            }
            S.bWasAttackPlaying = bAttackPlaying;

            if (bAttackPlaying || S.bPhaseTransitioning || Now < S.NextAttackTime)
            {
                return -1;
            }

            if (S.bPhaseFirstAttackPending && Now >= S.PhaseFirstAttackDeadline)
            {
                S.bPhaseFirstAttackPending = false;
            }

            int Index;
            if (S.bPhaseFirstAttackPending)
            {
                Index = GetPhaseFirstAttackIndex(S, Cfg, Attacks);
                if (Index >= 0 && (Distance < Attacks[Index].MinRange || Distance > Attacks[Index].MaxRange))
                {
                    return -1;
                }

                if (Index < 0)
                {
                    S.bPhaseFirstAttackPending = false;
                    Index = SelectReadyAttack(S, Attacks, Distance, Cfg, RandomAttack, RandomChance, Now);
                }
            }
            else
            {
                Index = SelectReadyAttack(S, Attacks, Distance, Cfg, RandomAttack, RandomChance, Now);
            }

            if (Index >= 0)
            {
                CommitAttack(S, Attacks, Index, Now);
            }

            return Index;
        }

        private static int SelectReadyAttack(BossRuleState S, IReadOnlyList<IBossAttackOption> Attacks, float Distance, FBossRuleConfig Cfg, float RandomAttack, float RandomChance, float Now)
        {
            int Index = SelectAttack(S, Attacks, Distance, !S.bFirstAttackDone, Cfg, RandomAttack, Now);
            if (Index < 0 || PassesChance(S, Attacks[Index], Index, RandomChance, Now))
            {
                return Index;
            }

            Index = SelectAttack(S, Attacks, Distance, !S.bFirstAttackDone, Cfg, RandomAttack, Now);
            return Index < 0 || PassesChance(S, Attacks[Index], Index, RandomChance, Now) ? Index : -1;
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

        private static int SelectAttack(BossRuleState S, IReadOnlyList<IBossAttackOption> Attacks, float Distance, bool bFirstAttack, FBossRuleConfig Cfg, float Random01, float Now)
        {
            if (Attacks == null || Attacks.Count == 0)
            {
                return -1;
            }

            float Total = 0f;
            for (int I = 0; I < Attacks.Count; I++)
            {
                Total += ReadyWeight(S, Attacks[I], I, Distance, bFirstAttack, Cfg, Now);
            }

            if (Total <= 0f)
            {
                return -1;
            }

            float Pick = Math.Min(Clamp01(Random01), 0.999999f) * Total;
            int Last = -1;
            for (int I = 0; I < Attacks.Count; I++)
            {
                float W = ReadyWeight(S, Attacks[I], I, Distance, bFirstAttack, Cfg, Now);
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

            return Last;
        }

        private static float ReadyWeight(BossRuleState S, IBossAttackOption Option, int Index, float Distance, bool bFirstAttack, FBossRuleConfig Cfg, float Now)
        {
            if (Now < S.GetReadyTime(Index))
            {
                return 0f;
            }

            return EffectiveWeight(Option, Index, Distance, S.LastAttackIndex, bFirstAttack, S.Phase, Cfg);
        }

        public static int TickEntryLunge(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, bool bAttackPlaying, float RandomRoll, float RandomAttack, float Now = 0f)
        {
            bool bBeyond = Distance > Cfg.EntryLungeRange;
            bool bEntered = S.bWasBeyondEntryRange && !bBeyond;
            S.bWasBeyondEntryRange = bBeyond;

            if (!bEntered || Cfg.EntryLungeChance <= 0f || bAttackPlaying || !S.bFirstAttackDone || S.bPhaseTransitioning || S.bPhaseFirstAttackPending)
            {
                return -1;
            }

            if (Clamp01(RandomRoll) >= Cfg.EntryLungeChance)
            {
                return -1;
            }

            int Index = SelectAttack(S, Attacks, Distance, false, Cfg, RandomAttack, Now);
            if (Index >= 0)
            {
                CommitAttack(S, Attacks, Index, Now);
            }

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
            float Cooldown = Attacks[Index] != null ? Attacks[Index].Cooldown : 0f;
            if (Cooldown > 0f)
            {
                S.SetReadyTime(Index, Now + Cooldown);
            }

            S.bPhaseFirstAttackPending = false;
            S.LastAttackIndex = Index;
            S.bFirstAttackDone = true;
            S.bWasAttackPlaying = true;
            S.bBackHitPending = false;
        }

        public static bool SelectTarget(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<FBossTargetCandidate> Alive, out ulong TargetId)
        {
            TargetId = 0;
            if (Alive == null || Alive.Count == 0)
            {
                return false;
            }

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

        public static int SelectAttack(IReadOnlyList<IBossAttackOption> Attacks, float Distance, int LastIndex, bool bFirstAttack, int Phase, FBossRuleConfig Cfg, float Random01)
        {
            if (Attacks == null || Attacks.Count == 0)
            {
                return -1;
            }

            float Total = 0f;
            for (int I = 0; I < Attacks.Count; I++)
            {
                Total += EffectiveWeight(Attacks[I], I, Distance, LastIndex, bFirstAttack, Phase, Cfg);
            }

            if (Total <= 0f)
            {
                return -1;
            }

            float Pick = Math.Min(Clamp01(Random01), 0.999999f) * Total;
            int Last = -1;
            for (int I = 0; I < Attacks.Count; I++)
            {
                float W = EffectiveWeight(Attacks[I], I, Distance, LastIndex, bFirstAttack, Phase, Cfg);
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

            return Last;
        }

        public static EBossPhaseEvent TickPhase(BossRuleState S, FBossRuleConfig Cfg, float HealthRatio, bool bAttackPlaying, bool bGroggy, float Now)
        {
            if (S.bPhaseTransitioning)
            {
                if (Now < S.PhaseTransitionUntil)
                {
                    return EBossPhaseEvent.None;
                }

                S.bPhaseTransitioning = false;
                float MaxWait = S.Phase > 0 && Cfg.Phases != null && S.Phase <= Cfg.Phases.Length && Cfg.Phases[S.Phase - 1] != null ? Cfg.Phases[S.Phase - 1].FirstAttackMaxWait : 0f;
                S.PhaseFirstAttackDeadline = S.bPhaseFirstAttackPending && MaxWait > 0f ? Now + MaxWait : float.PositiveInfinity;
                return EBossPhaseEvent.TransitionEnded;
            }

            if (Cfg.Phases == null || S.Phase >= Cfg.Phases.Length || Cfg.Phases[S.Phase] == null)
            {
                return EBossPhaseEvent.None;
            }

            FBossPhaseConfig Next = Cfg.Phases[S.Phase];
            if (HealthRatio <= 0f || HealthRatio > Next.HealthRatioThreshold || bAttackPlaying || bGroggy)
            {
                return EBossPhaseEvent.None;
            }

            S.Phase++;
            S.bPhaseTransitioning = true;
            S.PhaseTransitionUntil = Now + (Next.TransitionDuration > 0f ? Next.TransitionDuration : 0f);
            S.bPhaseFirstAttackPending = Next.FirstAttackIndex >= 0;
            return EBossPhaseEvent.TransitionStarted;
        }

        public static float GetAttackPowerMultiplier(BossRuleState S, FBossRuleConfig Cfg)
        {
            if (S.Phase <= 0 || Cfg.Phases == null || S.Phase > Cfg.Phases.Length || Cfg.Phases[S.Phase - 1] == null)
            {
                return 1f;
            }

            float Multiplier = Cfg.Phases[S.Phase - 1].AttackPowerMultiplier;
            return Multiplier > 0f ? Multiplier : 1f;
        }

        public static int GetPhaseFirstAttackIndex(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks)
        {
            if (S.Phase <= 0 || Cfg.Phases == null || S.Phase > Cfg.Phases.Length || Cfg.Phases[S.Phase - 1] == null || Attacks == null)
            {
                return -1;
            }

            int Index = Cfg.Phases[S.Phase - 1].FirstAttackIndex;
            return Index >= 0 && Index < Attacks.Count && Attacks[Index] != null ? Index : -1;
        }

        private static float EffectiveWeight(IBossAttackOption Option, int Index, float Distance, int LastIndex, bool bFirstAttack, int Phase, FBossRuleConfig Cfg)
        {
            if (Option == null || Option.Weight <= 0f || Distance < Option.MinRange || Distance > Option.MaxRange || Option.MinPhase > Phase)
            {
                return 0f;
            }

            if (bFirstAttack && Option.bExcludedFromFirstAttack)
            {
                return 0f;
            }

            return Index == LastIndex ? Option.Weight * Cfg.RepeatWeightScale : Option.Weight;
        }

        private static float Clamp01(float Value)
        {
            return Value < 0f ? 0f : Value > 1f ? 1f : Value;
        }
    }
}
