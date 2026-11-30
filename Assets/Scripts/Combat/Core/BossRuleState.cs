using System;

namespace ProjectEXO.Combat.Core
{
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

        public float SummonCooldownUntil { get; internal set; }
        public bool bForcedSummonPending { get; internal set; }
        public bool bSummonRequested { get; internal set; }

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
            PlayingIndex = -1;
            PendingChainIndex = -1;
            bChainContinues = false;
            bApproaching = false;
            ApproachRange = 0f;
            ApproachGiveUpTime = float.PositiveInfinity;
            SummonCooldownUntil = 0f;
            bForcedSummonPending = false;
            bSummonRequested = false;
            Array.Clear(ReadyTimes, 0, ReadyTimes.Length);
        }
    }
}
