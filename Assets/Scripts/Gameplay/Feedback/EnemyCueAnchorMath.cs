using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public static class EnemyCueAnchorMath
    {
        public static void ResolveOnBone(Vector3 BonePosition, Quaternion BoneRotation, Quaternion RootRotation, Quaternion RestBoneInRoot, Vector3 WorldOffset, out Vector3 Position, out Quaternion Rotation)
        {
            Quaternion Delta = BoneRotation * Quaternion.Inverse(RootRotation * RestBoneInRoot);
            Position = BonePosition + Delta * WorldOffset;
            Rotation = Delta * RootRotation;
        }
    }
}
