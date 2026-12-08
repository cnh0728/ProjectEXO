using System;

namespace ProjectEXO.Combat.Core
{
    public struct FChainBodyPose
    {
        public float HeadX;
        public float HeadZ;
        public float HeadTurn;
        public float SpineX;
        public float SpineZ;

        public static FChainBodyPose Lerp(FChainBodyPose A, FChainBodyPose B, float Alpha)
        {
            return new FChainBodyPose
            {
                HeadX = A.HeadX + (B.HeadX - A.HeadX) * Alpha,
                HeadZ = A.HeadZ + (B.HeadZ - A.HeadZ) * Alpha,
                HeadTurn = A.HeadTurn + (B.HeadTurn - A.HeadTurn) * Alpha,
                SpineX = A.SpineX + (B.SpineX - A.SpineX) * Alpha,
                SpineZ = A.SpineZ + (B.SpineZ - A.SpineZ) * Alpha,
            };
        }
    }

    public struct FChainBodyFollow
    {
        public float HeadTilt;
        public float HeadTurn;
        public float HeadLead;
        public float SpineLean;
        public float SpineLeanLow;
        public float SpineLead;
    }

    // 끈 방향만으로 고개·상체 기울기를 정한다 — 끈과 같은 시간값에서 나오므로 피어마다 같은 자세 (끈 뿌리 위치 = 판정 위치가 같다)
    public static class ChainBodyFollowRules
    {
        private const float DegToRad = (float)(Math.PI / 180.0);

        // 입력: 적 기준 끈 뿌리 방향(정면 +Z, 오른쪽 +X, 위 +Y). 출력: 기울일 쪽(X·Z)과 크기(도), 고개 돌림(도, + = 오른쪽).
        public static FChainBodyPose Compute(float X, float Y, float Z, FChainBodyFollow Follow)
        {
            float Horizontal = (float)Math.Sqrt(X * X + Z * Z);
            FChainBodyPose Pose = default;
            if (Horizontal < 1e-5f)
            {
                return Pose;
            }

            Rotate(X, Z, Follow.HeadLead, out float HX, out float HZ);
            Pose.HeadX = HX * Follow.HeadTilt;
            Pose.HeadZ = HZ * Follow.HeadTilt;
            Pose.HeadTurn = X * Follow.HeadTurn;

            float Lean = Follow.SpineLean + Follow.SpineLeanLow * Math.Max(0f, -Y);
            Rotate(X, Z, Follow.SpineLead, out float SX, out float SZ);
            Pose.SpineX = SX / Horizontal * Lean;
            Pose.SpineZ = SZ / Horizontal * Lean;
            return Pose;
        }

        private static void Rotate(float X, float Z, float Degrees, out float OutX, out float OutZ)
        {
            float Sin = (float)Math.Sin(Degrees * DegToRad);
            float Cos = (float)Math.Cos(Degrees * DegToRad);
            OutX = X * Cos + Z * Sin;
            OutZ = Z * Cos - X * Sin;
        }
    }
}
