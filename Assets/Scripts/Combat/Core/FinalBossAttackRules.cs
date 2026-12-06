using System;
using System.Collections.Generic;

namespace ProjectEXO.Combat.Core
{
    // 최종보스 고유 규칙: 넋 소환(부채질 행동으로 대신하거나, 혼자 남으면 국무 공격 쉼)·물러나기 막힘. 두뇌가 매 틱 TickAttack 전에 입력 필드를 채운다.
    public sealed class FinalBossAttackRules : BossAttackRules
    {
        public float RandomSummon = 1f;
        public bool bAlone;
        public bool bRetreatBlocked;

        public float SummonCooldownUntil { get; private set; }
        private bool bForcedSummonPending;
        private bool bSummonRequested;
        private int SeenPhase;
        private bool bGesturePending;
        private float GestureRestUntil;
        private bool bLastWasApproach;

        public override void Reset()
        {
            SummonCooldownUntil = 0f;
            bForcedSummonPending = false;
            bSummonRequested = false;
            SeenPhase = 0;
            bGesturePending = false;
            GestureRestUntil = 0f;
            bLastWasApproach = false;
        }

        public bool ConsumeSummonRequest()
        {
            bool bRequested = bSummonRequested;
            bSummonRequested = false;
            return bRequested;
        }

        protected override bool IsBlocked(IBossAttackOption Option)
        {
            return (bRetreatBlocked || bLastWasApproach) && Option.Kind == EBossActionKind.Retreat;
        }

        // 다가가기는 끝나자마자 간격 없이 다시 고르므로, 막지 않으면 뛰어와서 곧바로 튕겨 물러나는 왕복이 된다
        protected override int PreSelect(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, float Now)
        {
            bLastWasApproach = Attacks != null && BossRules.IsKind(Attacks, S.LastAttackIndex, EBossActionKind.Approach);
            return -1;
        }

        protected override bool SkipsThisRound(BossRuleState S, FBossRuleConfig Cfg, float RandomInterval, float Now)
        {
            if (!TryStartSummon(S, Cfg.Summon, Now))
            {
                return false;
            }

            if (Cfg.Summon.GestureIndex >= 0)
            {
                bGesturePending = true;
                GestureRestUntil = bAlone ? Now + Cfg.Summon.AloneRestSeconds : 0f;
                return false;
            }

            if (!bAlone)
            {
                return false;
            }

            // 혼자 남았을 때는 소환체 공격과 겹치지 않게 이번 회차 보스 공격을 쉰다
            float Rest = BossRules.RollInterval(S, Cfg, RandomInterval);
            S.NextAttackTime = Now + Math.Max(Cfg.Summon.AloneRestSeconds, Rest);
            return true;
        }

        protected override bool TrySelect(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, float Distance, float RandomAttack, float Now, out int Index)
        {
            Index = -1;
            if (!bGesturePending)
            {
                return false;
            }

            bGesturePending = false;
            int Gesture = Cfg.Summon.GestureIndex;
            if (Attacks == null || Gesture >= Attacks.Count || Attacks[Gesture] == null)
            {
                return false;
            }

            Index = Gesture;
            return true;
        }

        protected override bool OnActionEnded(BossRuleState S, FBossRuleConfig Cfg, IReadOnlyList<IBossAttackOption> Attacks, int Played, float Distance, float RandomInterval, float Now)
        {
            if (Cfg.Summon == null || Played != Cfg.Summon.GestureIndex || Now >= GestureRestUntil)
            {
                return false;
            }

            // 혼자 남았을 때는 부채질이 끝나도 넋 공격이 끝날 때까지 국무 공격을 미룬다
            S.NextAttackTime = Math.Max(Now + BossRules.RollInterval(S, Cfg, RandomInterval), GestureRestUntil);
            S.ActionsSinceTargetSwitch++;
            return true;
        }

        private bool TryStartSummon(BossRuleState S, FBossSummonConfig Summon, float Now)
        {
            if (Summon == null)
            {
                return false;
            }

            // 고정 첫 공격 다음 회차에서야 여기 오므로, MinPhase에 들어선 뒤 처음 고르는 공격에서 한 번 강제한다
            if (S.Phase != SeenPhase)
            {
                SeenPhase = S.Phase;
                if (Summon.bForceOnPhaseEntry && S.Phase == Summon.MinPhase)
                {
                    bForcedSummonPending = true;
                }
            }

            if (S.Phase < Summon.MinPhase)
            {
                return false;
            }

            bool bStart = bForcedSummonPending || (Summon.Chance > 0f && Now >= SummonCooldownUntil && BossRules.Clamp01(RandomSummon) < Summon.Chance);
            if (!bStart)
            {
                return false;
            }

            bForcedSummonPending = false;
            SummonCooldownUntil = Now + Summon.Cooldown;
            bSummonRequested = true;
            return true;
        }
    }
}
