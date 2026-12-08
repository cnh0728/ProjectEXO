using System;

namespace ProjectEXO.Combat.Core
{
    public static class ProximityDoorRules
    {
        // 열린 뒤에는 더 큰 닫힘 반경을 써서 경계에 선 플레이어 때문에 문이 떨지 않게 한다
        public static bool ShouldBeOpen(bool bWasOpen, float NearestSqrDistance, float OpenRadius, float CloseRadius)
        {
            float Radius = bWasOpen ? Math.Max(OpenRadius, CloseRadius) : OpenRadius;
            return NearestSqrDistance <= Radius * Radius;
        }

        public static float StepProgress(float Progress, bool bOpen, float DeltaSeconds, float OpenSeconds, float CloseSeconds)
        {
            float Seconds = bOpen ? OpenSeconds : CloseSeconds;
            float Step = Seconds > 0f ? DeltaSeconds / Seconds : 1f;
            return bOpen ? Math.Min(1f, Progress + Step) : Math.Max(0f, Progress - Step);
        }
    }
}
