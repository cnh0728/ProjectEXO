using System;
using System.Collections.Generic;

namespace ProjectEXO.Combat.Core
{
    // 미니보스 1 고유 규칙 (기획 5-3, 12/02판): 연속 행동 N16, 연속 중단 N17, 1.5~3m 세 갈래 N11·N12, 물러나기 반응 R06 실행.
    // 수치·행동 번호는 FBossRuleConfig.Combo, 행동 단계는 IBossComboOption.ComboStage에서 읽는다.
    public sealed class MiniBoss01AttackRules : BossAttackRules
    {
        private enum EFilter : byte
        {
            None,
            ComboStart,
            Finisher
        }

        // 테스트가 순서를 정해 넣는다. 비어 있으면 내부 난수를 쓴다.
        public Func<float> Random01;

        private readonly Random Fallback = new Random();
        private EFilter Filter;
        private FBossComboConfig FilterConfig;

        public override void Reset()
        {
            Filter = EFilter.None;
            FilterConfig = null;
        }

        protected override int PreSelect(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, float Now)
        {
            FBossComboConfig C = Cfg.Combo;
            if (C == null || !C.bEnabled)
            {
                return -1;
            }

            if (S.bApproaching && Distance > C.MidRangeMax)
            {
                S.bApproaching = false;
            }

            if (!S.bRetreatPending || S.bPhaseTransitioning)
            {
                return -1;
            }

            S.bRetreatPending = false;
            int Retreat = C.RetreatIndex;
            return IsValid(Attacks, Retreat) && Now >= S.GetReadyTime(Retreat) ? Retreat : -1;
        }

        protected override bool TrySelect(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, float RandomAttack, float Now, out int Index)
        {
            Index = -1;
            FBossComboConfig C = Cfg.Combo;
            if (C == null || !C.bEnabled)
            {
                return false;
            }

            if (Distance <= C.ComboRange)
            {
                Index = PickFiltered(EFilter.ComboStart, C, S, Cfg, Attacks, Distance, RandomAttack, Now);
                return true;
            }

            if (Distance <= C.MidRangeMax)
            {
                Index = SelectMidBand(S, Cfg, Attacks, Distance, RandomAttack, Now);
                return true;
            }

            return false;
        }

        protected override bool TrySelectEntry(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, float RandomAttack, float Now, out int Index)
        {
            Index = -1;
            FBossComboConfig C = Cfg.Combo;
            if (C == null || !C.bEnabled)
            {
                return false;
            }

            // 같은 틱에 일반 선택이 이미 세 갈래를 굴려 계속 접근이 나왔으면 다시 굴리지 않는다 (돌진 확률이 1/3보다 커짐)
            if (S.bApproaching)
            {
                return true;
            }

            Index = SelectMidBand(S, Cfg, Attacks, Distance, RandomAttack, Now);
            return true;
        }

        protected override void OnAttackCommitted(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, int Index, bool bWasFirstAttack, float Now)
        {
            FBossComboConfig C = Cfg.Combo;
            int Stage = StageOf(Attacks, Index);
            // 전투 첫 공격은 연속 행동이 아니다 (기획 5-3 N16)
            if (C == null || !C.bEnabled || bWasFirstAttack || Stage < 0 || Stage >= C.FinisherStage)
            {
                return;
            }

            int Min = C.GetMinCount(S.Phase);
            int Max = C.GetMaxCount(S.Phase);
            if (Max < Min)
            {
                Max = Min;
            }

            int Count = Min + (int)Math.Floor(Roll() * (Max - Min + 1));
            S.bComboActive = true;
            S.ComboCount = Count > Max ? Max : Count;
            S.ComboDone = 0;
            S.ComboStage = Stage;
            S.bComboSingleUsed = Stage == C.SingleUseStage;
            S.bComboFinisher = false;
            S.bComboBreakRequested = false;
        }

        protected override bool OnActionEnded(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, int Played, float Distance, float RandomInterval, float Now)
        {
            FBossComboConfig C = Cfg.Combo;
            if (C == null || !C.bEnabled)
            {
                return false;
            }

            // 물러나기 뒤에는 쉬지 않고 바로 다시 붙는다 (N17과 같음)
            if (Played >= 0 && Played == C.RetreatIndex)
            {
                BossRules.EndCombo(S);
                S.NextAttackTime = Now;
                S.ActionsSinceTargetSwitch++;
                return true;
            }

            if (!S.bComboActive)
            {
                return false;
            }

            S.ActionsSinceTargetSwitch++;
            S.ComboDone++;

            // R06이 N17보다 먼저 (기획 5-6)
            if (S.bRetreatPending)
            {
                BossRules.EndCombo(S);
                S.NextAttackTime = Now;
                return true;
            }

            if (S.bComboFinisher || S.ComboDone >= S.ComboCount)
            {
                FinishCombo(S, Cfg, RandomInterval, Now);
                return true;
            }

            if (S.bComboBreakRequested)
            {
                BossRules.EndCombo(S);
                S.NextAttackTime = Now + BossRules.RollInterval(S, Cfg, RandomInterval);
                return true;
            }

            if (Distance > C.ComboRange)
            {
                BossRules.EndCombo(S);
                S.NextAttackTime = Now;
                return true;
            }

            int Next = PickComboNext(S, Cfg, Attacks, Played, Now);
            if (Next < 0)
            {
                FinishCombo(S, Cfg, RandomInterval, Now);
                return true;
            }

            int Stage = StageOf(Attacks, Next);
            S.PendingChainIndex = Next;
            S.LastAttackIndex = Next;
            S.ComboStage = Stage;
            S.bComboSingleUsed |= Stage == C.SingleUseStage;
            S.bComboFinisher = Stage == C.FinisherStage;
            BossRules.StartCooldown(S, Attacks, Next, Now);
            return true;
        }

        protected override bool IsBlocked(IBossAttackOption Option)
        {
            if (Filter == EFilter.None || FilterConfig == null)
            {
                return false;
            }

            int Stage = Option is IBossComboOption Combo ? Combo.ComboStage : -1;
            return Filter == EFilter.ComboStart
                ? Stage < 0 || Stage >= FilterConfig.FinisherStage
                : Stage != FilterConfig.FinisherStage;
        }

        private void FinishCombo(BossRuleState S, FBossRuleConfig Cfg, float RandomInterval, float Now)
        {
            int Done = S.ComboDone;
            BossRules.EndCombo(S);
            FBossComboConfig C = Cfg.Combo;
            S.NextAttackTime = Now + (Done >= 2
                ? C.RestMin + (C.RestMax - C.RestMin) * BossRules.Clamp01(RandomInterval)
                : BossRules.RollInterval(S, Cfg, RandomInterval));
        }

        // 1.5~3m: 돌진 / 계속 접근 / 도약. 도약 쿨타임 중이면 나머지 둘을 같은 비율로. 전투 첫 공격은 계속 접근만.
        private int SelectMidBand(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, float RandomAttack, float Now)
        {
            FBossComboConfig C = Cfg.Combo;
            if (!S.bFirstAttackDone)
            {
                StartApproach(S, C, Now);
                return -1;
            }

            bool bLeapReady = IsValid(Attacks, C.LeapIndex) && Now >= S.GetReadyTime(C.LeapIndex) && Attacks[C.LeapIndex].MinPhase <= S.Phase;
            float Lunge = Math.Max(0f, C.MidLungeShare);
            float Approach = Math.Max(0f, C.MidApproachShare);
            float Leap = bLeapReady ? Math.Max(0f, C.MidLeapShare) : 0f;
            float Total = Lunge + Approach + Leap;
            float R = Math.Min(Roll(), 0.999999f) * Total;

            if (R < Lunge)
            {
                int Index = PickFiltered(EFilter.Finisher, C, S, Cfg, Attacks, Distance, RandomAttack, Now);
                if (Index >= 0)
                {
                    return Index;
                }

                StartApproach(S, C, Now);
                return -1;
            }

            if (R < Lunge + Approach || Total <= 0f)
            {
                StartApproach(S, C, Now);
                return -1;
            }

            return C.LeapIndex;
        }

        private static void StartApproach(BossRuleState S, FBossComboConfig C, float Now)
        {
            S.bApproaching = true;
            S.ApproachRange = C.ComboRange;
            S.ApproachGiveUpTime = C.ApproachTimeout > 0f ? Now + C.ApproachTimeout : float.PositiveInfinity;
        }

        private int PickFiltered(EFilter Mode, FBossComboConfig C, BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, float RandomAttack, float Now)
        {
            Filter = Mode;
            FilterConfig = C;
            int Index = Pick(Attacks, Distance, S.LastAttackIndex, !S.bFirstAttackDone, S.Phase, Cfg, RandomAttack, S, Now, true);
            Filter = EFilter.None;
            FilterConfig = null;
            return Index;
        }

        // 순서 규칙: 단계는 앞으로만, 같은 행동 바로 반복 금지, SingleUseStage는 한 번만. 페이즈 조건이 맞으면 마지막 자리에서 FinisherChance로 돌진.
        private int PickComboNext(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, int Played, float Now)
        {
            FBossComboConfig C = Cfg.Combo;
            bool bLastSlot = S.ComboDone == S.ComboCount - 1;
            bool bFinisherAllowed = bLastSlot && S.Phase >= C.FinisherMinPhase;
            if (bFinisherAllowed && Roll() < C.FinisherChance)
            {
                int Finisher = WeightedPick(S, Cfg, Attacks, Played, Now, true);
                if (Finisher >= 0)
                {
                    return Finisher;
                }
            }

            int Next = WeightedPick(S, Cfg, Attacks, Played, Now, false);
            return Next >= 0 || !bFinisherAllowed ? Next : WeightedPick(S, Cfg, Attacks, Played, Now, true);
        }

        private int WeightedPick(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, int Played, float Now, bool bFinisher)
        {
            float Total = 0f;
            for (int I = 0; I < Attacks.Count; I++)
            {
                Total += ComboWeight(S, Cfg, Attacks, I, Played, Now, bFinisher);
            }

            if (Total <= 0f)
            {
                return -1;
            }

            float Remaining = Math.Min(Roll(), 0.999999f) * Total;
            int Last = -1;
            for (int I = 0; I < Attacks.Count; I++)
            {
                float W = ComboWeight(S, Cfg, Attacks, I, Played, Now, bFinisher);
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

        private static float ComboWeight(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, int Index, int Played, float Now, bool bFinisher)
        {
            IBossAttackOption Option = Attacks[Index];
            if (Option == null || Index == Played || Option.Weight <= 0f || Option.MinPhase > S.Phase || Now < S.GetReadyTime(Index))
            {
                return 0f;
            }

            FBossComboConfig C = Cfg.Combo;
            int Stage = StageOf(Attacks, Index);
            if (bFinisher ? Stage != C.FinisherStage : Stage < S.ComboStage || Stage < 0 || Stage >= C.FinisherStage || (Stage == C.SingleUseStage && S.bComboSingleUsed))
            {
                return 0f;
            }

            return Index == S.LastAttackIndex ? Option.Weight * Cfg.RepeatWeightScale : Option.Weight;
        }

        private static int StageOf(IReadOnlyList<IBossAttackOption> Attacks, int Index)
        {
            return IsValid(Attacks, Index) && Attacks[Index] is IBossComboOption Combo ? Combo.ComboStage : -1;
        }

        private static bool IsValid(IReadOnlyList<IBossAttackOption> Attacks, int Index)
        {
            return Attacks != null && Index >= 0 && Index < Attacks.Count && Attacks[Index] != null;
        }

        private float Roll()
        {
            float Value = Random01 != null ? Random01() : (float)Fallback.NextDouble();
            return BossRules.Clamp01(Value);
        }
    }
}
