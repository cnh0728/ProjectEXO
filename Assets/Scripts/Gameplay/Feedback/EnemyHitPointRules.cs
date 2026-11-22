using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public static class EnemyHitPointRules
    {
        public static bool IsWithin(Vector3 Point, Vector3 Root, float MaxDistance, out float SqrDistance)
        {
            Vector3 Delta = Point - Root;
            Delta.y = 0f;
            SqrDistance = Delta.sqrMagnitude;
            return MaxDistance > 0f && SqrDistance <= MaxDistance * MaxDistance;
        }

        public static Quaternion ResolveOutward(Vector3 Point, Vector3 Root, Quaternion Fallback)
        {
            Vector3 Delta = Point - Root;
            Delta.y = 0f;
            return Delta.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(Delta.normalized, Vector3.up) : Fallback;
        }
    }
}
