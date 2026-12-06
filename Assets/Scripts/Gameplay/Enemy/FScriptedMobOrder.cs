using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public struct FScriptedMobOrder
    {
        public bool bActive;
        public bool bUseRules;
        public bool bMove;
        public Vector3 MoveGoal;
        public float MoveSpeed;
        public float ArriveDistance;
        public Vector3 FaceDirection;
        public float TargetDistance;
    }
}
