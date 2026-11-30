using System.Collections.Generic;

namespace ProjectEXO.Combat.Core
{
    public static class BossSummonRules
    {
        // 넋 소환 대상: 보스 타겟이 아닌 첫 생존 플레이어. 혼자 남았으면 그 사람. 후보가 없으면 -1.
        public static int PickVictimIndex(IReadOnlyList<ulong> AliveIds, bool bHasBossTarget, ulong BossTargetId)
        {
            if (AliveIds == null || AliveIds.Count == 0)
            {
                return -1;
            }

            for (int I = 0; I < AliveIds.Count; I++)
            {
                if (!bHasBossTarget || AliveIds[I] != BossTargetId)
                {
                    return I;
                }
            }

            return 0;
        }

        // [0,1) 난수로 0~Count-1 균등 선택. Count가 0 이하면 -1.
        public static int PickUniform(int Count, float Random01)
        {
            if (Count <= 0)
            {
                return -1;
            }

            int Index = (int)(Random01 * Count);
            return Index < 0 ? 0 : Index >= Count ? Count - 1 : Index;
        }
    }
}
