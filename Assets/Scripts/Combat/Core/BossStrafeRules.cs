using System;

namespace ProjectEXO.Combat.Core
{
    public static class BossStrafeRules
    {
        // 1 = 타겟을 본 채 오른쪽, -1 = 왼쪽. 더 트인 쪽을 고르고, 차이가 Hysteresis 이하면 CurrentSide를 유지한다.
        public static int ChooseSide(float LeftClear, float RightClear, int CurrentSide, float Hysteresis)
        {
            if (Math.Abs(LeftClear - RightClear) <= Hysteresis)
            {
                return CurrentSide < 0 ? -1 : 1;
            }

            return RightClear > LeftClear ? 1 : -1;
        }
    }
}
