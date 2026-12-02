namespace ProjectEXO.Combat.Core
{
    public enum EBossHitReaction : byte
    {
        None = 0,
        Light = 1,
        Heavy = 2
    }

    public sealed class BossHitReactionState
    {
        public float StaggerUntil { get; internal set; } = float.NegativeInfinity;
        public float ResistUntil { get; internal set; } = float.NegativeInfinity;

        // 물러나기 반응(R06): 플레이어마다 따로 센다. 2인 협동이라 칸 4개면 재접속까지 넉넉하다.
        internal const int RetreatSlotCount = 4;
        internal readonly ulong[] RetreatPlayerIds = new ulong[RetreatSlotCount];
        internal readonly int[] RetreatHitCounts = new int[RetreatSlotCount];
        internal readonly float[] RetreatLastHitTimes = new float[RetreatSlotCount];

        public int GetRetreatHitCount(ulong PlayerId)
        {
            for (int I = 0; I < RetreatSlotCount; I++)
            {
                if (RetreatHitCounts[I] > 0 && RetreatPlayerIds[I] == PlayerId)
                {
                    return RetreatHitCounts[I];
                }
            }

            return 0;
        }

        public void Reset()
        {
            StaggerUntil = float.NegativeInfinity;
            ResistUntil = float.NegativeInfinity;
            System.Array.Clear(RetreatPlayerIds, 0, RetreatSlotCount);
            System.Array.Clear(RetreatHitCounts, 0, RetreatSlotCount);
            System.Array.Clear(RetreatLastHitTimes, 0, RetreatSlotCount);
        }
    }

    public static class BossHitReactionRules
    {
        public static EBossHitReaction Resolve(BossHitReactionState S, bool bCanReact, bool bNoReaction, bool bHeavy, float StaggerSeconds, float ResistSeconds, float Now)
        {
            if (S == null || !bCanReact || bNoReaction)
            {
                return EBossHitReaction.None;
            }

            if (bHeavy && StaggerSeconds > 0f && Now >= S.ResistUntil)
            {
                S.StaggerUntil = Now + StaggerSeconds;
                S.ResistUntil = S.StaggerUntil + (ResistSeconds > 0f ? ResistSeconds : 0f);
                return EBossHitReaction.Heavy;
            }

            return EBossHitReaction.Light;
        }

        // 한 플레이어가 bCounts인 공격을 ResetSeconds 안에 이어서 RequiredHits번 맞히면 true를 돌려주고 그 플레이어의 수를 0으로 되돌린다.
        // 다른 종류의 공격을 맞히면 그 플레이어의 수만 0이 된다. RequiredHits가 0 이하면 끈다.
        public static bool CountRetreatHit(BossHitReactionState S, ulong AttackerId, bool bCounts, int RequiredHits, float ResetSeconds, float Now)
        {
            if (S == null || RequiredHits <= 0)
            {
                return false;
            }

            int Slot = FindRetreatSlot(S, AttackerId);
            if (!bCounts)
            {
                if (Slot >= 0)
                {
                    S.RetreatHitCounts[Slot] = 0;
                }

                return false;
            }

            if (Slot < 0)
            {
                Slot = FreeRetreatSlot(S);
                S.RetreatPlayerIds[Slot] = AttackerId;
                S.RetreatHitCounts[Slot] = 0;
            }
            else if (ResetSeconds > 0f && Now - S.RetreatLastHitTimes[Slot] > ResetSeconds)
            {
                S.RetreatHitCounts[Slot] = 0;
            }

            S.RetreatLastHitTimes[Slot] = Now;
            S.RetreatHitCounts[Slot]++;
            if (S.RetreatHitCounts[Slot] < RequiredHits)
            {
                return false;
            }

            S.RetreatHitCounts[Slot] = 0;
            return true;
        }

        private static int FindRetreatSlot(BossHitReactionState S, ulong PlayerId)
        {
            for (int I = 0; I < BossHitReactionState.RetreatSlotCount; I++)
            {
                if (S.RetreatHitCounts[I] > 0 && S.RetreatPlayerIds[I] == PlayerId)
                {
                    return I;
                }
            }

            return -1;
        }

        // 빈 칸이 없으면 가장 오래 전에 맞힌 칸을 쓴다.
        private static int FreeRetreatSlot(BossHitReactionState S)
        {
            int Oldest = 0;
            for (int I = 0; I < BossHitReactionState.RetreatSlotCount; I++)
            {
                if (S.RetreatHitCounts[I] == 0)
                {
                    return I;
                }

                if (S.RetreatLastHitTimes[I] < S.RetreatLastHitTimes[Oldest])
                {
                    Oldest = I;
                }
            }

            return Oldest;
        }

        public static bool IsStaggered(BossHitReactionState S, float Now)
        {
            return S != null && Now < S.StaggerUntil;
        }

        public static void DelayNextAttack(BossRuleState Boss, FBossRuleConfig Cfg, float StaggerEnd, float RandomInterval)
        {
            if (Boss == null || Cfg == null)
            {
                return;
            }

            float R = RandomInterval < 0f ? 0f : (RandomInterval > 1f ? 1f : RandomInterval);
            float Ready = StaggerEnd + Cfg.AttackIntervalMin + (Cfg.AttackIntervalMax - Cfg.AttackIntervalMin) * R;
            if (Ready > Boss.NextAttackTime)
            {
                Boss.NextAttackTime = Ready;
            }
        }
    }
}
