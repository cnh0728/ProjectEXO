using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed partial class EnemyBrain
    {
        private FEnemyAttackDefinition BossMoveAttack;
        private Vector3 BossMoveDirection;
        private Vector3 BossMoveFacing;
        private float BossMoveTotal;
        private float BossMoveDone;

        public bool bIsBossMoving => BossMoveAttack != null && Playback != null && Playback.bIsPlaying && Playback.CurrentAttack == BossMoveAttack;

        private void BeginBossMove(FEnemyAttackDefinition Attack, Vector3 ToTarget, float Distance)
        {
            BossMoveAttack = null;
            if (Attack == null || !(Attack.bIsMove || Attack.bHasMoveCurve))
            {
                return;
            }

            Vector3 Toward = Distance > 0.01f ? ToTarget / Distance : transform.forward;
            Toward.y = 0f;
            BossMoveFacing = Toward;
            BossMoveDirection = Attack.bMoveAway ? -Toward : Toward;
            BossMoveTotal = Attack.ResolveMoveDistance(Distance);
            BossMoveDone = 0f;
            BossMoveAttack = Attack;
        }

        private Vector3 BossMoveMotion(float Time, float DeltaTime)
        {
            if (!bIsBossMoving)
            {
                BossMoveAttack = null;
                return Vector3.zero;
            }

            if (BossMoveFacing.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(BossMoveFacing, Vector3.up), Config.RotationSpeedDegrees * DeltaTime);
            }

            float Progress = BossMoveAttack.GetMoveProgress(Playback.GetElapsed(Time));
            float Step = (Progress - BossMoveDone) * BossMoveTotal;
            BossMoveDone = Progress;
            return BossMoveDirection * Step;
        }
    }
}
