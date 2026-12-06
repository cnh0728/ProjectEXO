using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 미니보스 1 고유 동작: 이동 행동(물러나기 M01·도약 M02, EnemyBrain.BossMove.cs), 근거리 예비 동작 회전, 연속 마지막 돌진은 타겟 앞에서 멈추지 않음.
    public sealed partial class EnemyBrain
    {
        private sealed class MiniBoss01Brain : BossBrain
        {
            public MiniBoss01Brain(EnemyBrain InBrain) : base(InBrain, new MiniBoss01AttackRules { Random01 = UnityRandom01 })
            {
            }

            private static float UnityRandom01() => UnityEngine.Random.value;

            public override void OnAttackStarted(int Index, Vector3 ToTarget, float Distance)
            {
                Brain.BeginBossMove(Brain.Config.GetAttack(Index), ToTarget, Distance);
            }

            public override Vector3 PlayingMotion(float Time, float DeltaTime, Transform Target, Vector3 ToTarget, float Distance)
            {
                if (Brain.bIsBossMoving)
                {
                    return Brain.BossMoveMotion(Time, DeltaTime);
                }

                TurnDuringWindup(Time, DeltaTime, Target, ToTarget, Distance);
                // 연속 마지막 돌진은 타겟을 지나 끝까지 간다 (기획 5-3 N16)
                return Brain.LungeMotion(Time, Brain.Boss.bComboFinisher ? float.MaxValue : Distance, DeltaTime);
            }

            private void TurnDuringWindup(float Time, float DeltaTime, Transform Target, Vector3 ToTarget, float Distance)
            {
                FEnemyAttackDefinition Attack = Brain.Playback.CurrentAttack;
                if (Attack == null || !Attack.bTurnsDuringWindup || Target == null || Distance < 0.01f || Brain.Playback.GetElapsed(Time) >= Attack.StrikeStart)
                {
                    return;
                }

                Quaternion Facing = Quaternion.LookRotation(ToTarget / Distance, Vector3.up);
                Brain.transform.rotation = Quaternion.RotateTowards(Brain.transform.rotation, Facing, Brain.Config.RotationSpeedDegrees * DeltaTime);
            }
        }
    }
}
