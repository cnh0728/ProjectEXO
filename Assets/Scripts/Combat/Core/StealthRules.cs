using System;

namespace ProjectEXO.Combat.Core
{
    public enum EStealthSight : byte
    {
        NotDetected = 0,
        Detected = 1,
        NeedsLineOfSight = 2
    }

    // 유인/은신 기획안 3-1: 금군 한 마리가 플레이어 한 명을 감지하는지. 가림(시야선) 검사는 비싸므로 Gameplay 계층이 필요할 때만 한다.
    public static class StealthRules
    {
        public static EStealthSight Classify(FMobRuleConfig Cfg, float PlanarDistance, float AngleFromForwardDegrees, bool bCrouching, float PlayerPlanarSpeed)
        {
            if (PlanarDistance > Cfg.DetectRange)
            {
                return EStealthSight.NotDetected;
            }

            // 근접 감지는 발소리라 시야각·엄폐물과 상관없다 (개발자 결정 2026-12-04)
            if (!bCrouching && PlayerPlanarSpeed >= Cfg.ProximityMinPlayerSpeed && PlanarDistance <= Cfg.ProximityDetectRange)
            {
                return EStealthSight.Detected;
            }

            if (Cfg.DetectFovDegrees < 360f && AngleFromForwardDegrees > Cfg.DetectFovDegrees * 0.5f)
            {
                return EStealthSight.NotDetected;
            }

            return EStealthSight.NeedsLineOfSight;
        }

        // 여러 마리가 같은 소리 위치로 올 때 서로 Spacing만큼 떨어진 원 위 자리 (기획안 3-1 "여러 마리 조합").
        // 튜토리얼: 방울 단계가 시작되기 조금 전에 친 방울도 그 단계에서 친 것으로 본다
        public static bool bBellCounts(float RungAt, float StepStartedAt, float EarlySeconds) => RungAt >= StepStartedAt - EarlySeconds;

        public static void ArrivalOffset(int Index, int Count, float Spacing, float StartAngleRadians, out float X, out float Z)
        {
            if (Count <= 1 || Spacing <= 0f)
            {
                X = 0f;
                Z = 0f;
                return;
            }

            float Radius = Spacing / (2f * (float)Math.Sin(Math.PI / Count));
            double Angle = StartAngleRadians + 2.0 * Math.PI * Index / Count;
            X = Radius * (float)Math.Cos(Angle);
            Z = Radius * (float)Math.Sin(Angle);
        }
    }
}
