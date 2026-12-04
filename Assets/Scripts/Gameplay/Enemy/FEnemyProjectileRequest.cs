using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public readonly struct FEnemyProjectileRequest
    {
        public readonly uint InstanceId;
        public readonly int Hit;
        public readonly Vector3 Origin;
        public readonly Vector3 Velocity;
        public readonly float Late;

        public FEnemyProjectileRequest(uint InInstanceId, int InHit, Vector3 InOrigin, Vector3 InVelocity, float InLate)
        {
            InstanceId = InInstanceId;
            Hit = InHit;
            Origin = InOrigin;
            Velocity = InVelocity;
            Late = InLate;
        }
    }
}
