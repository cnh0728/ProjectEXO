using System;
using System.Collections.Generic;

namespace ProjectEXO.Combat.Core
{
    // 공격 선택 공통 흐름. 보스 고유 규칙은 하위 클래스(<보스>AttackRules.cs)가 훅을 덮어써서 더한다 — 보스 담당자끼리 이 파일을 같이 고치지 않게.
    // 상태를 가진 하위 클래스는 보스마다 인스턴스를 따로 만든다. Default는 상태가 없어 공유한다.
    public class BossAttackRules
    {
        public static readonly BossAttackRules Default = new BossAttackRules();

        public virtual void Reset()
        {
        }

        // 고정 첫 공격이 아닌 회차에서 고르기 직전. true면 이번 회차는 공격하지 않는다(호출자가 NextAttackTime을 정한다).
        protected virtual bool SkipsThisRound(BossRuleState S, FBossRuleConfig Cfg, float RandomInterval, float Now)
        {
            return false;
        }

        // 이번 틱에 후보에서 뺄 행동.
        protected virtual bool IsBlocked(IBossAttackOption Option)
        {
            return false;
        }

        // 행동이 끝난 틱. true면 다음 행동·간격을 하위 클래스가 정했다(PendingChainIndex 또는 NextAttackTime).
        protected virtual bool OnActionEnded(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, int Played, float Distance, float RandomInterval, float Now)
        {
            return false;
        }

        // 재생 중이 아니고 이어 쓸 행동도 없을 때, 간격 검사 전에 부른다. 0 이상이면 그 행동을 바로 시작한다.
        protected virtual int PreSelect(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, float Now)
        {
            return -1;
        }

        // 일반 회차의 고르기. true면 Index(음수 = 이번엔 안 함)를 하위 클래스가 정했다.
        protected virtual bool TrySelect(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, float RandomAttack, float Now, out int Index)
        {
            Index = -1;
            return false;
        }

        // 진입(TickEntryLunge)의 고르기. true면 Index(음수 = 이번엔 안 함)를 하위 클래스가 정했다.
        protected virtual bool TrySelectEntry(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, float RandomAttack, float Now, out int Index)
        {
            Index = -1;
            return false;
        }

        // 일반 회차에서 행동을 시작한 직후. bWasFirstAttack = 이 행동이 전투 첫 공격.
        protected virtual void OnAttackCommitted(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, int Index, bool bWasFirstAttack, float Now)
        {
        }

        // 이번 틱에 시작할 행동 번호, 없으면 -1(호출자는 타겟에게 이동한다). 재생 중에는 다시 평가하지 않는다.
        public int TickAttack(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, bool bAttackPlaying,
            float RandomAttack, float RandomInterval, float Now, float RandomChance = 0f)
        {
            if (S.bWasAttackPlaying && !bAttackPlaying)
            {
                int Played = S.PlayingIndex;
                bool bContinues = S.bChainContinues;
                S.PlayingIndex = -1;
                S.bChainContinues = false;
                if (bContinues && BossRules.IsChainHead(Attacks, Played))
                {
                    S.PendingChainIndex = Played + 1;
                }
                else if (!OnActionEnded(S, Cfg, Attacks, Played, Distance, RandomInterval, Now))
                {
                    S.NextAttackTime = Now + BossRules.RollInterval(S, Cfg, RandomInterval);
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
                S.bChainContinues = BossRules.IsChainHead(Attacks, Chain);
                S.bWasAttackPlaying = true;
                return Chain;
            }

            int Forced = PreSelect(S, Cfg, Attacks, Distance, Now);
            if (Forced >= 0 && Forced < Attacks.Count && Attacks[Forced] != null)
            {
                S.bApproaching = false;
                CommitAttack(S, Attacks, Forced, Now);
                return Forced;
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
            bool bNormalRound = !S.bPhaseFirstAttackPending;
            bool bWasFirstAttack = !S.bFirstAttackDone;
            if (S.bPhaseFirstAttackPending)
            {
                // 사거리 밖이면 고르지 않는다 — 호출자가 거리를 맞춘다
                Index = BossRules.GetPhaseFirstAttackIndex(S, Cfg, Attacks);
                if (Index >= 0 && (Distance < Attacks[Index].MinRange || Distance > Attacks[Index].MaxRange))
                {
                    return -1;
                }

                if (Index < 0)
                {
                    S.bPhaseFirstAttackPending = false;
                    Index = SelectWithChance(S, Cfg, Attacks, Distance, RandomAttack, RandomChance, Now);
                }
            }
            else
            {
                if (SkipsThisRound(S, Cfg, RandomInterval, Now))
                {
                    return -1;
                }

                if (!TrySelect(S, Cfg, Attacks, Distance, RandomAttack, Now, out Index))
                {
                    Index = SelectWithChance(S, Cfg, Attacks, Distance, RandomAttack, RandomChance, Now);
                }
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
                BossRules.StartCooldown(S, Attacks, Index, Now);
                return -1;
            }

            CommitAttack(S, Attacks, Index, Now);
            if (bNormalRound)
            {
                OnAttackCommitted(S, Cfg, Attacks, Index, bWasFirstAttack, Now);
            }

            return Index;
        }

        // TickAttack보다 먼저, 거리 추적 때문에 매 틱 부른다. 첫 공격 전·재생 중·전환 중·고정 첫 공격 대기 중에는 쓰지 않는다.
        public int TickEntryLunge(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, bool bAttackPlaying, float RandomRoll, float RandomAttack, float Now = 0f)
        {
            bool bBeyond = Distance > Cfg.EntryLungeRange;
            bool bEntered = S.bWasBeyondEntryRange && !bBeyond;
            S.bWasBeyondEntryRange = bBeyond;

            if (!bEntered || Cfg.EntryLungeChance <= 0f || bAttackPlaying || !S.bFirstAttackDone || S.bPhaseTransitioning || S.bPhaseFirstAttackPending
                || BossRules.IsActionInProgress(S))
            {
                return -1;
            }

            if (BossRules.Clamp01(RandomRoll) >= Cfg.EntryLungeChance)
            {
                return -1;
            }

            if (!TrySelectEntry(S, Cfg, Attacks, Distance, RandomAttack, Now, out int Index))
            {
                Index = Pick(Attacks, Distance, S.LastAttackIndex, !S.bFirstAttackDone, S.Phase, Cfg, RandomAttack, S, Now, true);
            }

            if (Index < 0 || Attacks[Index].Kind != EBossActionKind.Attack)
            {
                return -1;
            }

            CommitAttack(S, Attacks, Index, Now);
            return Index;
        }

        // 쿨타임을 보지 않는 순수 가중치 선택 (테스트·외부 확인용).
        public int SelectAttack(IReadOnlyList<IBossAttackOption> Attacks, float Distance, int LastIndex, bool bFirstAttack, int Phase, FBossRuleConfig Cfg, float Random01)
        {
            return Pick(Attacks, Distance, LastIndex, bFirstAttack, Phase, Cfg, Random01, null, 0f, false);
        }

        protected static void CommitAttack(BossRuleState S, IReadOnlyList<IBossAttackOption> Attacks, int Index, float Now)
        {
            S.bPhaseFirstAttackPending = false;
            S.LastAttackIndex = Index;
            S.PlayingIndex = Index;
            S.bChainContinues = BossRules.IsChainHead(Attacks, Index);
            S.bWasAttackPlaying = true;
            S.bBackHitPending = false;
            if (Attacks[Index].Kind == EBossActionKind.Attack)
            {
                S.bFirstAttackDone = true;
                BossRules.CountAttackOnTarget(S);
            }

            BossRules.StartCooldown(S, Attacks, Index, Now);
        }

        // 확률에 실패한 행동은 쿨타임 동안 빼고 한 번만 다시 고른다.
        private int SelectWithChance(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, float RandomAttack, float RandomChance, float Now)
        {
            for (int Try = 0; Try < 2; Try++)
            {
                int Index = Pick(Attacks, Distance, S.LastAttackIndex, !S.bFirstAttackDone, S.Phase, Cfg, RandomAttack, S, Now, false);
                if (Index < 0 || PassesChance(S, Attacks[Index], Index, RandomChance, Now))
                {
                    return Index;
                }
            }

            return -1;
        }

        private static bool PassesChance(BossRuleState S, IBossAttackOption Option, int Index, float RandomChance, float Now)
        {
            if (Option.Chance >= 1f || BossRules.Clamp01(RandomChance) < Option.Chance)
            {
                return true;
            }

            S.SetReadyTime(Index, Now + Math.Max(0f, Option.Cooldown));
            return false;
        }

        protected int Pick(IReadOnlyList<IBossAttackOption> Attacks, float Distance, int LastIndex, bool bFirstAttack, int Phase, FBossRuleConfig Cfg, float Random01,
            BossRuleState S, float Now, bool bNoRetreat)
        {
            if (Attacks == null || Attacks.Count == 0)
            {
                return -1;
            }

            float Total = 0f;
            for (int I = 0; I < Attacks.Count; I++)
            {
                Total += EffectiveWeight(Attacks, I, Distance, LastIndex, bFirstAttack, Phase, Cfg, S, Now, bNoRetreat);
            }

            if (Total <= 0f)
            {
                return -1;
            }

            float Remaining = Math.Min(BossRules.Clamp01(Random01), 0.999999f) * Total;
            int Last = -1;
            for (int I = 0; I < Attacks.Count; I++)
            {
                float W = EffectiveWeight(Attacks, I, Distance, LastIndex, bFirstAttack, Phase, Cfg, S, Now, bNoRetreat);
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

        private float EffectiveWeight(IReadOnlyList<IBossAttackOption> Attacks, int Index, float Distance, int LastIndex, bool bFirstAttack, int Phase, FBossRuleConfig Cfg,
            BossRuleState S, float Now, bool bNoRetreat)
        {
            IBossAttackOption Option = Attacks[Index];
            if (Option == null || Option.MinPhase > Phase)
            {
                return 0f;
            }

            float Weight = BossRules.GetDistanceWeight(Option, Distance);
            if (Weight <= 0f || (bFirstAttack && Option.bExcludedFromFirstAttack))
            {
                return 0f;
            }

            if (S != null && Now < S.GetReadyTime(Index))
            {
                return 0f;
            }

            if (Option.Kind == EBossActionKind.Retreat && (bNoRetreat || BossRules.IsKind(Attacks, LastIndex, EBossActionKind.Retreat)))
            {
                return 0f;
            }

            if (S != null && IsBlocked(Option))
            {
                return 0f;
            }

            if (IsBlockedByPrevious(Attacks, LastIndex, Index))
            {
                return 0f;
            }

            return Index == LastIndex ? Weight * Cfg.RepeatWeightScale : Weight;
        }

        public static bool IsBlockedByPrevious(IReadOnlyList<IBossAttackOption> Attacks, int LastIndex, int Index)
        {
            if (Attacks == null || LastIndex < 0 || LastIndex >= Attacks.Count || Attacks[LastIndex] == null)
            {
                return false;
            }

            IReadOnlyList<int> Blocked = Attacks[LastIndex].BlocksNext;
            for (int I = 0; Blocked != null && I < Blocked.Count; I++)
            {
                if (Blocked[I] == Index)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
