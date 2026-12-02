using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public static class ProjectileHoming
    {
        public static Vector3 Steer(Vector3 Heading, Vector3 From, Vector3 AimPoint, float TurnRateDegrees, float DeltaTime)
        {
            Vector3 To = AimPoint - From;
            float Distance = To.magnitude;
            if (TurnRateDegrees <= 0f || Distance < 0.0001f)
            {
                return Heading;
            }

            return Vector3.RotateTowards(Heading, To / Distance, TurnRateDegrees * Mathf.Deg2Rad * DeltaTime, 0f).normalized;
        }
    }
}
