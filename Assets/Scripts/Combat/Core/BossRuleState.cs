using System;
using System.Collections.Generic;

namespace ProjectEXO.Combat.Core
{
    public sealed class BossRuleState
    {
        public bool bEngaged { get; internal set; }
        public float EngageGraceUntil { get; internal set; }

        public bool bHasBaseTarget { get; internal set; }
        public ulong BaseTargetId { get; internal set; }
        public int ActionsSinceTargetSwitch { get; internal set; }
        public ulong CurrentTargetId { get; internal set; }
        public ulong LastAttackedId { get; internal set; }
        public int SameTargetAttacks { get; internal set; }
        internal readonly Dictionary<ulong, float> DamageByPlayer = new Dictionary<ulong, float>(2);
        public bool bBackHitPending { get; internal set; }
        public ulong BackHitAttackerId { get; internal set; }

        public int Phase { get; internal set; }
        public bool bPhaseTransitioning { get; internal set; }
        public float PhaseTransitionUntil { get; internal set; }
        public bool bPhaseFirstAttackPending { get; internal set; }
        public float PhaseFirstAttackDeadline { get; internal set; } = float.PositiveInfinity;
        public bool bWasBeyondEntryRange { get; internal set; }

        public float NextAttackTime { get; internal set; }
        // 직전 행동 가중치 감소용. 연결 공격의 뒷부분은 적지 않는다 — 고른 행동은 앞부분이다.
        public int LastAttackIndex { get; internal set; } = -1;
        public bool bFirstAttackDone { get; internal set; }
        internal bool bWasAttackPlaying;

        public int PlayingIndex { get; internal set; } = -1;
        public int PendingChainIndex { get; internal set; } = -1;
        public bool bChainContinues { get; internal set; }
        public bool bApproaching { get; internal set; }
        public float ApproachRange { get; internal set; }
        public float ApproachGiveUpTime { get; internal set; } = float.PositiveInfinity;

        public bool bComboActive { get; internal set; }
        public int ComboCount { get; internal set; }
        public int ComboDone { get; internal set; }
        public int ComboStage { get; internal set; } = -1;
        public bool bComboSingleUsed { get; internal set; }
        // 마지막 자리 돌진이 고른 순간부터 끝날 때까지 켜져 있다. 이 돌진은 타겟 앞에서 멈추지 않는다.
        public bool bComboFinisher { get; internal set; }
        public bool bComboBreakRequested { get; internal set; }
        public bool bRetreatPending { get; internal set; }

        private float[] ReadyTimes = Array.Empty<float>();

        public float GetDamage(ulong PlayerId) => DamageByPlayer.TryGetValue(PlayerId, out float Total) ? Total : 0f;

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
            CurrentTargetId = 0;
            LastAttackedId = 0;
            SameTargetAttacks = 0;
            DamageByPlayer.Clear();
            bBackHitPending = false;
            BackHitAttackerId = 0;
            Phase = 0;
            bPhaseTransitioning = false;
            PhaseTransitionUntil = 0f;
            bPhaseFirstAttackPending = false;
            PhaseFirstAttackDeadline = float.PositiveInfinity;
            bWasBeyondEntryRange = false;
            bEngaged = false;
            EngageGraceUntil = 0f;
            PlayingIndex = -1;
            PendingChainIndex = -1;
            bChainContinues = false;
            bApproaching = false;
            ApproachRange = 0f;
            ApproachGiveUpTime = float.PositiveInfinity;
            BossRules.EndCombo(this);
            bRetreatPending = false;
            Array.Clear(ReadyTimes, 0, ReadyTimes.Length);
        }
    }
}
