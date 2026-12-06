using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed partial class EnemyBrain
    {
        // Host fills this every frame to drive a mob by script (tutorial mob) instead of the mob rules.
        public FScriptedMobOrder Scripted { get; set; }

        private bool bRunScripted => Scripted.bActive && !Scripted.bUseRules;

        private Vector3 TickScripted(float Time, float DeltaTime)
        {
            FScriptedMobOrder Order = Scripted;
            AnimatorDriver?.SetInvestigatePose(EnemyAnimatorDriver.InvestigatePoseNone);
            if (Playback != null && Playback.bIsPlaying)
            {
                return LungeMotion(Time, Order.TargetDistance, DeltaTime);
            }

            if (Order.bMove && PlanarLength(Order.MoveGoal - transform.position) > Order.ArriveDistance)
            {
                return MoveAlong(SteerDirection(Order.MoveGoal, Time), Order.MoveSpeed, DeltaTime);
            }

            Vector3 Face = Order.FaceDirection;
            Face.y = 0f;
            if (Face.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(Face, Vector3.up), Config.RotationSpeedDegrees * DeltaTime);
            }

            return Vector3.zero;
        }
    }
}
