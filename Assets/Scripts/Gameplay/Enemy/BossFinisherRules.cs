using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public static class BossFinisherRules
    {
        public static float GetImpactSeconds(FFinisherAnimation Finisher, float FallbackSeconds)
        {
            return Finisher != null && Finisher.bHasClip ? Finisher.ImpactSeconds : Mathf.Max(0f, FallbackSeconds);
        }

        public static float GetEndSeconds(float ImpactSeconds, float PostImpactSeconds)
        {
            return ImpactSeconds + Mathf.Max(0f, PostImpactSeconds);
        }

        public static Vector3 GetFlatDirection(Vector3 From, Vector3 To, Vector3 Fallback)
        {
            Vector3 Direction = To - From;
            Direction.y = 0f;
            if (Direction.sqrMagnitude > 0.0001f)
            {
                return Direction.normalized;
            }

            Fallback.y = 0f;
            return Fallback.sqrMagnitude > 0.0001f ? Fallback.normalized : Vector3.forward;
        }

        public static void GetStandPose(Vector3 BossPosition, Vector3 KillerPosition, Vector3 BossForward, float StandDistance, bool bApproach,
            out Vector3 Position, out Quaternion Rotation)
        {
            Vector3 ToBoss = GetFlatDirection(KillerPosition, BossPosition, -BossForward);
            Rotation = Quaternion.LookRotation(ToBoss, Vector3.up);
            if (!bApproach)
            {
                Position = KillerPosition;
                return;
            }

            Position = BossPosition - ToBoss * StandDistance;
            Position.y = KillerPosition.y;
        }

        public static float GetShotStartTime(FBossFinisherShot Shot, float ImpactSeconds)
        {
            if (Shot == null)
            {
                return float.PositiveInfinity;
            }

            return Shot.StartFrom == EFinisherShotStart.FromImpact ? ImpactSeconds + Shot.StartSeconds : Shot.StartSeconds;
        }

        public static int FindActiveShot(FBossFinisherShot[] Shots, float ImpactSeconds, float Elapsed)
        {
            int Best = -1;
            float BestStart = float.NegativeInfinity;
            if (Shots == null)
            {
                return Best;
            }

            for (int I = 0; I < Shots.Length; I++)
            {
                float Start = GetShotStartTime(Shots[I], ImpactSeconds);
                if (Start <= Elapsed && Start >= BestStart)
                {
                    Best = I;
                    BestStart = Start;
                }
            }

            return Best;
        }

        public static FCameraPose ComputeShotPose(FBossFinisherShot Shot, Vector3 Anchor, Quaternion Basis, float Progress)
        {
            float T = Mathf.Clamp01(Progress);
            float Distance = Mathf.Lerp(Shot.StartDistance, Shot.EndDistance, T);
            Vector3 Direction = Basis * (Quaternion.Euler(Shot.PitchDegrees, Shot.YawDegrees, 0f) * Vector3.back);
            Vector3 Position = Anchor + Direction * Distance;
            Vector3 Look = Anchor - Position;
            return new FCameraPose
            {
                Position = Position,
                Rotation = Look.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(Look, Vector3.up) : Basis,
                FieldOfView = Mathf.Lerp(Shot.StartFieldOfView, Shot.EndFieldOfView, T),
            };
        }

        public static FCameraPose Blend(FCameraPose From, FCameraPose To, float Ratio)
        {
            float T = Mathf.Clamp01(Ratio);
            float Eased = T * T * (3f - 2f * T);
            return new FCameraPose
            {
                Position = Vector3.Lerp(From.Position, To.Position, Eased),
                Rotation = Quaternion.Slerp(From.Rotation, To.Rotation, Eased),
                FieldOfView = Mathf.Lerp(From.FieldOfView, To.FieldOfView, Eased),
            };
        }
    }
}
