using System;

namespace ProjectEXO.Combat.Core
{
    public sealed class BossDetourState
    {
        public float BlockedSince { get; internal set; } = -1f;
        public float DetourUntil { get; internal set; } = float.NegativeInfinity;
        public int DetourSide { get; internal set; }

        public bool IsDetouring(float Now) => Now < DetourUntil;

        public void Reset()
        {
            BlockedSince = -1f;
            DetourUntil = float.NegativeInfinity;
            DetourSide = 0;
        }
    }

    public static class BossDetourRules
    {
        private const float HeadOnSideHint = 0.05f;

        public static bool IsEnabled(FBossRuleConfig Cfg)
        {
            return Cfg != null && Cfg.DetourBlockedSpeedRatio > 0f && Cfg.DetourBlockedSeconds > 0f && Cfg.DetourDuration > 0f;
        }

        public static void ReportMotion(BossDetourState S, FBossRuleConfig Cfg, bool bApproaching, bool bHitCharacter, float IntendedSpeed, float ActualSpeed, float SideHint, float Now)
        {
            if (!IsEnabled(Cfg) || !bApproaching || IntendedSpeed <= 0f)
            {
                S.BlockedSince = -1f;
                return;
            }

            if (S.IsDetouring(Now))
            {
                return;
            }

            if (!bHitCharacter || ActualSpeed >= IntendedSpeed * Cfg.DetourBlockedSpeedRatio)
            {
                S.BlockedSince = -1f;
                return;
            }

            if (S.BlockedSince < 0f)
            {
                S.BlockedSince = Now;
                return;
            }

            if (Now - S.BlockedSince < Cfg.DetourBlockedSeconds)
            {
                return;
            }

            S.DetourSide = SideHint > HeadOnSideHint ? -1 : SideHint < -HeadOnSideHint ? 1 : (S.DetourSide != 0 ? S.DetourSide : 1);
            S.DetourUntil = Now + Cfg.DetourDuration;
            S.BlockedSince = -1f;
        }

        public static void Steer(BossDetourState S, FBossRuleConfig Cfg, float Now, float DirX, float DirZ, out float OutX, out float OutZ)
        {
            OutX = DirX;
            OutZ = DirZ;
            if (!IsEnabled(Cfg) || !S.IsDetouring(Now) || S.DetourSide == 0)
            {
                return;
            }

            float SideX = DirZ * S.DetourSide;
            float SideZ = -DirX * S.DetourSide;
            float Forward = Math.Max(0f, Cfg.DetourForwardWeight);
            float X = DirX * Forward + SideX;
            float Z = DirZ * Forward + SideZ;
            float Length = (float)Math.Sqrt(X * X + Z * Z);
            if (Length < 0.0001f)
            {
                return;
            }

            OutX = X / Length;
            OutZ = Z / Length;
        }

        public static float SideHint(float DirX, float DirZ, float ToHitX, float ToHitZ)
        {
            return ToHitX * DirZ - ToHitZ * DirX;
        }
    }
}
