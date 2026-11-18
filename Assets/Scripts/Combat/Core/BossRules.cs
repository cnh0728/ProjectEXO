using System;
using System.Collections.Generic;

namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-11-16 추가] 보스 공격 선택에 필요한 값 (Core는 Data의 공격 정의를 모른다).
    /// 거리·가중치는 일반몹과 같은 뜻이라 <see cref="IMobAttackOption"/>을 잇고, 보스 전용 조건만 더한다.
    /// </summary>
    public interface IBossAttackOption : IMobAttackOption
    {
        /// <summary>전투 첫 공격 후보에서 뺀다 (미니보스 1: 돌진 계열, 기획안 5-3 "첫 공격").</summary>
        bool bExcludedFromFirstAttack { get; }
        /// <summary>[2026-11-16 추가] 4단계: 이 페이즈부터 후보가 된다 (0 = 처음부터, 1 = 두 번째 페이즈부터. 미니보스 1: P07·P08 = 1).</summary>
        int MinPhase { get; }
    }

    /// <summary>[2026-11-16 추가] 4단계: <see cref="BossRules.TickPhase"/>가 이번 틱에 알리는 일.</summary>
    public enum EBossPhaseEvent : byte
    {
        None = 0,
        /// <summary>전환 연출 시작 (무적 시작). 호출자가 연출을 재생한다.</summary>
        TransitionStarted = 1,
        /// <summary>전환 연출 종료 (무적 해제, 행동 재개).</summary>
        TransitionEnded = 2
    }

    /// <summary>[2026-11-16 추가] 2단계: 타겟 후보 한 명. 호스트 Gameplay 계층이 생존·접속 중인 플레이어만 채워 넘긴다 (쓰러진·끊긴 플레이어는 대상 아님, 3-3).</summary>
    public readonly struct FBossTargetCandidate
    {
        public readonly ulong PlayerId;
        /// <summary>보스까지 수평 거리(m).</summary>
        public readonly float Distance;
        /// <summary>보스 고유의 우선 타겟 영역 안에 있는지 (미니보스 1: 꽃자리 위). 그런 영역이 없는 보스는 항상 false.</summary>
        public readonly bool bOnStage;

        public FBossTargetCandidate(ulong InPlayerId, float InDistance, bool bInOnStage = false)
        {
            PlayerId = InPlayerId;
            Distance = InDistance;
            bOnStage = bInOnStage;
        }
    }

    /// <summary>[2026-11-16 추가] 보스 하나의 행동 상태 (호스트 소유). 전이는 <see cref="BossRules"/>만 수행한다. 1단계: 공격 선택, 2단계: 타겟.</summary>
    public sealed class BossRuleState
    {
        // [2026-11-16 추가] 6-A단계: 전투 시작 여부 (5-3 N01). 전투 구역에 첫 플레이어가 들어오면 켜지고, 재도전 초기화(Reset)로 꺼진다
        public bool bEngaged { get; internal set; }

        // [2026-11-16 추가] 2단계: 타겟 (3-3 타겟 주기 전환, 5-3 R03)
        /// <summary>기본 타겟(가까운 플레이어 + 주기 전환)이 정해졌는지. 무대 타겟·등 뒤 피격은 이 값을 바꾸지 않는다.</summary>
        public bool bHasBaseTarget { get; internal set; }
        public ulong BaseTargetId { get; internal set; }
        /// <summary>기본 타겟을 정하거나 바꾼 뒤 마친 행동 수.</summary>
        public int ActionsSinceTargetSwitch { get; internal set; }
        /// <summary>등 뒤에서 맞아 다음 공격 타겟이 때린 플레이어로 예약된 상태 (R03). 다음 공격을 시작하면 지운다.</summary>
        public bool bBackHitPending { get; internal set; }
        public ulong BackHitAttackerId { get; internal set; }

        // [2026-11-16 추가] 4단계: 페이즈 (5-3 페이즈)
        /// <summary>현재 페이즈 (0 = 첫 페이즈).</summary>
        public int Phase { get; internal set; }
        /// <summary>전환 연출 중 (무적, 행동·타겟 판정·반응 없음).</summary>
        public bool bPhaseTransitioning { get; internal set; }
        public float PhaseTransitionUntil { get; internal set; }
        /// <summary>전환 직후 첫 공격이 고정된 상태 (N07). 그 공격을 시작하면 풀린다. 호출자는 이 동안 그 공격의 사거리에 맞게 거리를 조절한다.</summary>
        public bool bPhaseFirstAttackPending { get; internal set; }
        /// <summary>[2026-11-16 추가] 5-B단계: 이 시각이 지나면 전환 후 첫 공격 고정을 푼다 (<see cref="FBossPhaseConfig.FirstAttackMaxWait"/>).</summary>
        public float PhaseFirstAttackDeadline { get; internal set; } = float.PositiveInfinity;
        /// <summary>[2026-11-16 추가] 5-B단계: 직전 틱에 타겟이 진입 돌진 거리 밖에 있었는지 (N12 "5m 안으로 들어옴" 판정).</summary>
        public bool bWasBeyondEntryRange { get; internal set; }

        /// <summary>이 시각부터 다음 공격을 고를 수 있다 (공격 사이 간격).</summary>
        public float NextAttackTime { get; internal set; }
        public int LastAttackIndex { get; internal set; } = -1;
        public bool bFirstAttackDone { get; internal set; }
        internal bool bWasAttackPlaying;

        /// <summary>전투 시작·재도전 초기화: 첫 공격 규칙과 직전 행동 기억을 지운다.</summary>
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
        }
    }

    /// <summary>
    /// [2026-11-16 추가] 보스 행동 규칙 (몬스터 기획안 3-2 공통 흐름, 5-3 미니보스 1). 순수 함수 + <see cref="BossRuleState"/>.
    /// 미니보스 1 개발 1단계: 공격 선택(N06·N10·N11). 2단계: 타겟 규칙(3-3 주기 전환, 5-3 무대 타겟·등 뒤 피격 N09).
    /// 4단계: 페이즈 전환(N04)·페이즈별 공격·전환 후 첫 공격(N07). 태세는 <see cref="CoopMarkRules"/>(DEC-067). 5m 진입 돌진(N12)은 5단계.
    /// 새 보스는 코드 수정 없이 공격 정의와 <see cref="FBossRuleConfig"/> 값으로 붙인다 (DEC-027).
    /// </summary>
    public static class BossRules
    {
        /// <summary>
        /// 한 틱의 공격 선택. 고른 공격 번호를 돌려주고, 이번 틱에 공격하지 않으면 -1(호출자는 타겟에게 이동한다).
        /// 공격 재생 중에는 다시 평가하지 않는다 (3-2 평가 시점). 재생이 끝난 틱에 공격 사이 간격을 잰다.
        /// </summary>
        /// <param name="Distance">타겟까지 수평 거리(m).</param>
        /// <param name="RandomAttack">[0,1) 난수: 공격 선택.</param>
        /// <param name="RandomInterval">[0,1) 난수: 공격 사이 간격.</param>
        public static int TickAttack(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, bool bAttackPlaying, float RandomAttack, float RandomInterval, float Now)
        {
            if (S.bWasAttackPlaying && !bAttackPlaying)
            {
                S.NextAttackTime = Now + Cfg.AttackIntervalMin + (Cfg.AttackIntervalMax - Cfg.AttackIntervalMin) * Clamp01(RandomInterval);
                S.ActionsSinceTargetSwitch++; // [2026-11-16 추가] 2단계: 타겟 주기 전환은 마친 행동 수로 센다 (3-3)
            }
            S.bWasAttackPlaying = bAttackPlaying;

            // [2026-11-16 변경] 4단계: 전환 연출 중에는 공격하지 않는다
            if (bAttackPlaying || S.bPhaseTransitioning || Now < S.NextAttackTime)
            {
                return -1;
            }

            // [2026-11-16 추가] 5-B단계: 거리를 맞추지 못한 채 대기 제한 시간이 지나면 고정을 풀고 평소대로 고른다
            if (S.bPhaseFirstAttackPending && Now >= S.PhaseFirstAttackDeadline)
            {
                S.bPhaseFirstAttackPending = false;
            }

            int Index;
            if (S.bPhaseFirstAttackPending)
            {
                // [2026-11-16 추가] 4단계: 전환 직후 첫 공격 고정 (N07). 사거리 밖이면 고르지 않는다 — 호출자가 거리를 맞춘다
                Index = GetPhaseFirstAttackIndex(S, Cfg, Attacks);
                if (Index >= 0 && (Distance < Attacks[Index].MinRange || Distance > Attacks[Index].MaxRange))
                {
                    return -1;
                }

                if (Index < 0)
                {
                    S.bPhaseFirstAttackPending = false; // 데이터가 가리키는 공격이 없으면 일반 선택으로
                    Index = SelectAttack(Attacks, Distance, S.LastAttackIndex, !S.bFirstAttackDone, S.Phase, Cfg, RandomAttack);
                }
            }
            else
            {
                Index = SelectAttack(Attacks, Distance, S.LastAttackIndex, !S.bFirstAttackDone, S.Phase, Cfg, RandomAttack);
            }

            if (Index >= 0)
            {
                CommitAttack(S, Index);
            }

            return Index;
        }

        /// <summary>
        /// [2026-11-16 추가] 5-B단계: 진입 돌진 (5-3 N12). <see cref="TickAttack"/>보다 먼저, 매 틱 부른다.
        /// 다가가던 중 타겟이 <see cref="FBossRuleConfig.EntryLungeRange"/> 안으로 들어온 틱에 <see cref="FBossRuleConfig.EntryLungeChance"/> 확률로
        /// 공격 사이 간격이 남아 있어도 그 거리에서 쓸 수 있는 공격(돌진 구간)을 고른다. 아니면 -1(계속 접근).
        /// 전투 첫 공격 전·공격 재생 중·페이즈 전환 중·전환 후 첫 공격 대기 중에는 적용하지 않는다.
        /// </summary>
        /// <param name="RandomRoll">[0,1) 난수: 돌진할지.</param>
        /// <param name="RandomAttack">[0,1) 난수: 공격 선택.</param>
        public static int TickEntryLunge(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, bool bAttackPlaying, float RandomRoll, float RandomAttack)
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
                return -1; // 계속 접근
            }

            int Index = SelectAttack(Attacks, Distance, S.LastAttackIndex, false, S.Phase, Cfg, RandomAttack);
            if (Index >= 0)
            {
                CommitAttack(S, Index);
            }

            return Index;
        }

        /// <summary>
        /// [2026-11-16 추가] 6-A단계: 전투 전 대기 중인지 (5-3 N01). 대기 중에는 호출자가 공격·이동·타겟 판정을 하지 않고 피해도 받지 않게 한다.
        /// <see cref="FBossRuleConfig.bWaitsForEngage"/>를 끈 보스는 대기 없이 처음부터 전투 상태다.
        /// </summary>
        public static bool IsWaitingForEngage(BossRuleState S, FBossRuleConfig Cfg)
        {
            return Cfg.bWaitsForEngage && !S.bEngaged;
        }

        /// <summary>
        /// [2026-11-18 추가] DEC-072: 이 플레이어가 전투 시작 조건을 채웠는지. 근접 반경을 쓰는 보스(<see cref="FBossRuleConfig.EngageRadius"/> &gt; 0)는
        /// 보스와의 수평 거리만 보고, 아니면 전투 구역 안에 있는지를 본다.
        /// </summary>
        public static bool IsEngageConditionMet(FBossRuleConfig Cfg, bool bInsideArena, float HorizontalDistance)
        {
            return Cfg.EngageRadius > 0f ? HorizontalDistance <= Cfg.EngageRadius : bInsideArena;
        }

        /// <summary>[2026-11-16 추가] 6-A단계: 전투 시작 (전투 구역에 첫 플레이어 진입). 이미 시작했으면 false — 두 플레이어가 동시에 들어와도 시작은 1회 (5-6).</summary>
        public static bool Engage(BossRuleState S)
        {
            if (S.bEngaged)
            {
                return false;
            }

            S.bEngaged = true;
            return true;
        }

        /// <summary>공격 하나를 시작한 것으로 상태에 적는다. 호출자가 이 틱에 재생을 시작한다.</summary>
        private static void CommitAttack(BossRuleState S, int Index)
        {
            S.bPhaseFirstAttackPending = false;
            S.LastAttackIndex = Index;
            S.bFirstAttackDone = true;
            S.bWasAttackPlaying = true;
            S.bBackHitPending = false; // [2026-11-16 추가] 2단계: 등 뒤 피격 타겟은 "다음 공격" 한 번만 (R03)
        }

        /// <summary>
        /// [2026-11-16 추가] 2단계: 타겟 선정 (5-3 타겟 규칙, 3-3 공통). 공격을 고르기 전(공격 재생 중이 아닐 때)에 부른다 —
        /// 진행 중인 공격은 원래 타겟·방향으로 끝까지 수행하므로 재생 중에는 부르지 않는다. 같은 틱에 여러 번 불러도 결과가 같다.
        /// 우선순위: ① 우선 영역(꽃자리) 위 플레이어가 정확히 1명 → 그 플레이어 ② 등 뒤 피격 예약(R03) → 때린 플레이어
        /// ③ 기본 타겟 = 처음엔 가장 가까운 플레이어, 이후 행동을 <see cref="FBossRuleConfig.TargetSwitchActionCount"/>회 마칠 때마다 다른 플레이어로.
        /// 다른 플레이어가 후보에 없으면(쓰러짐·끊김) 바꾸지 않고, 후보로 돌아오는 순간 바꾼다. 후보가 없으면 false.
        /// </summary>
        public static bool SelectTarget(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<FBossTargetCandidate> Alive, out ulong TargetId)
        {
            TargetId = 0;
            if (Alive == null || Alive.Count == 0)
            {
                return false;
            }

            // ③ 기본 타겟을 먼저 갱신한다 (무대 타겟·등 뒤 피격이 우선하는 동안에도 주기 전환은 계속 진행)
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

            // ① 무대 타겟: 우선 영역 위에 정확히 1명일 때만 (둘 다 위·둘 다 밖이면 기본 규칙)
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

            // ② 등 뒤 피격 (무대 타겟이 없을 때만)
            if (S.bBackHitPending && IndexOf(Alive, S.BackHitAttackerId) >= 0)
            {
                TargetId = S.BackHitAttackerId;
                return true;
            }

            TargetId = Alive[BaseIndex].PlayerId;
            return true;
        }

        /// <summary>
        /// [2026-11-16 추가] 2단계: 플레이어 공격 적중 알림 (호스트). 등 뒤 <see cref="FBossRuleConfig.BackHitArcDegrees"/> 안에서 맞았으면
        /// 다음 공격 타겟을 때린 플레이어로 예약하고 true (R03). 평면 x·z. 그로기·페이즈 전환 중 제외는 호출자가 판단한다.
        /// </summary>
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

        /// <summary>가장 가까운 후보. <paramref name="SkipIndex"/>는 뺀다. 없으면 -1.</summary>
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

        /// <summary>
        /// 거리 구간(MinRange ≤ 거리 ≤ MaxRange)을 통과한 후보 중 가중치 랜덤 (5-3 행동 선택 규칙).
        /// 직전 행동은 가중치 × <see cref="FBossRuleConfig.RepeatWeightScale"/>. 첫 공격이면 <see cref="IBossAttackOption.bExcludedFromFirstAttack"/>인 공격을 뺀다.
        /// 후보가 없으면 -1. [2026-11-16 변경] 4단계: <paramref name="Phase"/>보다 늦은 페이즈의 공격(<see cref="IBossAttackOption.MinPhase"/>)은 뺀다.
        /// </summary>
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

            return Last; // 부동소수 오차 대비
        }

        /// <summary>
        /// [2026-11-16 추가] 4단계: 페이즈 전환 한 틱 (5-3 N04). 공격 선택(<see cref="TickAttack"/>)보다 먼저 부른다.
        /// HP 비율이 다음 페이즈의 기준 이하이고, 진행 중인 공격·그로기가 끝났으면 전환을 시작한다 (공격은 끝까지 마친 뒤, 그로기 중이면 그로기 종료 후).
        /// 전환 중에는 <see cref="BossRuleState.bPhaseTransitioning"/>이 켜져 있다 — 호출자는 그동안 피해를 0으로 하고(무적) 반응 행동을 하지 않는다.
        /// 한 번에 한 페이즈씩만 넘어간다. HP 0(사망)은 전환하지 않는다.
        /// </summary>
        public static EBossPhaseEvent TickPhase(BossRuleState S, FBossRuleConfig Cfg, float HealthRatio, bool bAttackPlaying, bool bGroggy, float Now)
        {
            if (S.bPhaseTransitioning)
            {
                if (Now < S.PhaseTransitionUntil)
                {
                    return EBossPhaseEvent.None;
                }

                S.bPhaseTransitioning = false;
                // [2026-11-16 추가] 5-B단계: 고정 첫 공격의 사거리를 맞추는 대기 제한은 연출이 끝난 순간부터 센다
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

        /// <summary>[2026-11-16 추가] 4단계: 현재 페이즈의 공격력 배율 (첫 페이즈 1). 호출자가 공격 피해에 곱한다.</summary>
        public static float GetAttackPowerMultiplier(BossRuleState S, FBossRuleConfig Cfg)
        {
            if (S.Phase <= 0 || Cfg.Phases == null || S.Phase > Cfg.Phases.Length || Cfg.Phases[S.Phase - 1] == null)
            {
                return 1f;
            }

            float Multiplier = Cfg.Phases[S.Phase - 1].AttackPowerMultiplier;
            return Multiplier > 0f ? Multiplier : 1f;
        }

        /// <summary>현재 페이즈에 고정된 첫 공격 번호. 없거나 범위를 벗어나면 -1. [2026-11-16 변경] 5-B단계: 호출자가 거리를 맞출 때 사거리를 읽으려고 공개.</summary>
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
