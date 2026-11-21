using System;

namespace ProjectEXO.Combat.Core
{
    public static class WeakPointRules
    {
        public const int None = -1;

        public static bool IsShownInState(EEnemyState State)
        {
            return State == EEnemyState.Normal;
        }

        public static bool AdvanceCycle(ref float Elapsed, float DeltaSeconds, bool bRunning, float CycleSeconds, float ActiveSeconds)
        {
            if (!bRunning)
            {
                return false;
            }

            if (CycleSeconds <= 0f || ActiveSeconds <= 0f || ActiveSeconds >= CycleSeconds)
            {
                return true;
            }

            Elapsed = (Elapsed + Math.Max(0f, DeltaSeconds)) % CycleSeconds;
            return Elapsed >= CycleSeconds - ActiveSeconds;
        }

        public static int PickNext(int Count, int Previous, float Roll01)
        {
            if (Count <= 0)
            {
                return None;
            }

            if (Count == 1)
            {
                return 0;
            }

            bool bExcludePrevious = Previous >= 0 && Previous < Count;
            int Range = bExcludePrevious ? Count - 1 : Count;
            int Pick = (int)(Math.Max(0f, Roll01) * Range);
            if (Pick >= Range)
            {
                Pick = Range - 1;
            }

            if (bExcludePrevious && Pick >= Previous)
            {
                Pick++;
            }

            return Pick;
        }

        public static float DistanceToSegment(float Px, float Py, float Pz, float Ax, float Ay, float Az, float Bx, float By, float Bz)
        {
            float Abx = Bx - Ax;
            float Aby = By - Ay;
            float Abz = Bz - Az;
            float Apx = Px - Ax;
            float Apy = Py - Ay;
            float Apz = Pz - Az;
            float LengthSqr = Abx * Abx + Aby * Aby + Abz * Abz;
            float T = LengthSqr > 1e-8f ? (Apx * Abx + Apy * Aby + Apz * Abz) / LengthSqr : 0f;
            T = T < 0f ? 0f : T > 1f ? 1f : T;
            float Dx = Apx - Abx * T;
            float Dy = Apy - Aby * T;
            float Dz = Apz - Abz * T;
            return (float)Math.Sqrt(Dx * Dx + Dy * Dy + Dz * Dz);
        }
    }
}
