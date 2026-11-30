using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 미니보스 1 고유 동작: 이동 행동(물러나기 M01·도약 M02, EnemyBrain.BossMove.cs).
    public sealed partial class EnemyBrain
    {
        private sealed class MiniBoss01Brain : BossBrain
        {
            public MiniBoss01Brain(EnemyBrain InBrain) : base(InBrain)
            {
            }

            public override void OnAttackStarted(int Index, Vector3 ToTarget, float Distance)
            {
                Brain.BeginBossMove(Brain.Config.GetAttack(Index), ToTarget, Distance);
            }

            public override Vector3 PlayingMotion(float Time, float DeltaTime, Transform Target, Vector3 ToTarget, float Distance)
            {
                return Brain.bIsBossMoving ? Brain.BossMoveMotion(Time, DeltaTime) : base.PlayingMotion(Time, DeltaTime, Target, ToTarget, Distance);
            }
        }
    }
}
