using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 미니보스 2 고유 동작: 막히지 않은 방향으로 물러나기(M01), 곡선 이동 공격(P03 돌며 상모·P04 점프 상모·P07 점프 소고).
    // 물러나기 방향 찾기·이동은 최종보스 파일(EnemyBrain.FinalBoss.cs)의 함수를 그대로 쓴다 — 그 파일을 고치지 않으려고 옮기지 않았다.
    public sealed partial class EnemyBrain
    {
        private sealed class MiniBoss02Brain : BossBrain
        {
            private readonly MiniBoss02AttackRules MiniBoss02Rules;

            public MiniBoss02Brain(EnemyBrain InBrain) : this(InBrain, new MiniBoss02AttackRules())
            {
            }

            private MiniBoss02Brain(EnemyBrain InBrain, MiniBoss02AttackRules InRules) : base(InBrain, InRules)
            {
                MiniBoss02Rules = InRules;
            }

            public override void BeforeAttackTick(float Time, Transform Target, Vector3 ToTarget, float Distance, bool bAttackPlaying)
            {
                // 고르는 순간에만 막힘을 잰다 — 공격 중·간격 중에는 레이를 쏘지 않는다
                MiniBoss02Rules.bRetreatBlocked = bAttackPlaying || Time < Brain.Boss.NextAttackTime || !Brain.FindRetreatDirections(Target, ToTarget, Distance);
            }

            public override void OnAttackStarted(int Index, Vector3 ToTarget, float Distance)
            {
                FEnemyAttackDefinition Attack = Brain.Config.GetAttack(Index);
                if (Attack != null && Attack.Kind == EBossActionKind.Retreat)
                {
                    Brain.RetreatDirection = Brain.RetreatDirectionCount > 0 ? Brain.RetreatDirections[UnityEngine.Random.Range(0, Brain.RetreatDirectionCount)] : -Brain.transform.forward;
                    return;
                }

                Brain.BeginBossMove(Attack, ToTarget, Distance);
            }

            public override Vector3 PlayingMotion(float Time, float DeltaTime, Transform Target, Vector3 ToTarget, float Distance)
            {
                FEnemyAttackDefinition Playing = Brain.Playback.CurrentAttack;
                if (Playing != null && Playing.Kind == EBossActionKind.Retreat)
                {
                    return Brain.RetreatMotion(DeltaTime);
                }

                return Brain.bIsBossMoving ? Brain.BossMoveMotion(Time, DeltaTime) : base.PlayingMotion(Time, DeltaTime, Target, ToTarget, Distance);
            }
        }
    }
}
