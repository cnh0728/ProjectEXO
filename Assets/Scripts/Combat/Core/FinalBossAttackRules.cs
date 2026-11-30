using System;

namespace ProjectEXO.Combat.Core
{
    // 최종보스 고유 규칙: 넋 소환(혼자 남으면 국무 공격 쉼)·물러나기 막힘. 두뇌가 매 틱 TickAttack 전에 입력 필드를 채운다.
    public sealed class FinalBossAttackRules : BossAttackRules
    {
        public float RandomSummon = 1f;
        public bool bAlone;
        public bool bRetreatBlocked;

        public float SummonCooldownUntil { get; private set; }
        private bool bForcedSummonPending;
        private bool bSummonRequested;
        private int SeenPhase;

        public override void Reset()
        {
            SummonCooldownUntil = 0f;
            bForcedSummonPending = false;
            bSummonRequested = false;
            SeenPhase = 0;
        }

        public bool ConsumeSummonRequest()
        {
            bool bRequested = bSummonRequested;
            bSummonRequested = false;
            return bRequested;
        }

        protected override bool IsBlocked(IBossAttackOption Option)
        {
            return bRetreatBlocked && Option.Kind == EBossActionKind.Retreat;
        }

        protected override bool SkipsThisRound(BossRuleState S, FBossRuleConfig Cfg, float RandomInterval, float Now)
        {
            if (!TryStartSummon(S, Cfg.Summon, Now) || !bAlone)
            {
                return false;
            }

            // 혼자 남았을 때는 소환체 공격과 겹치지 않게 이번 회차 보스 공격을 쉰다
            float Rest = BossRules.RollInterval(S, Cfg, RandomInterval);
            S.NextAttackTime = Now + Math.Max(Cfg.Summon.AloneRestSeconds, Rest);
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
