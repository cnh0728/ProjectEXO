using System;

namespace ProjectEXO.Combat.Core
{
    public static class DisplayRules
    {
        // UI 명세서는 16:9만 지원한다. 1366×768처럼 1% 안쪽으로 어긋난 해상도도 16:9로 본다.
        public static bool IsSixteenByNine(int Width, int Height)
        {
            if (Width <= 0 || Height <= 0) return false;
            return Math.Abs(Width * 9 - Height * 16) <= Math.Max(Width, Height) / 100;
        }
    }
}
