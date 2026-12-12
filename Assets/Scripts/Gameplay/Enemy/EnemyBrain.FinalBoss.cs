using System;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 최종보스(국무) 고유 동작: 넋 소환 요청, 막히지 않은 방향으로 물러나기, 공격 중 타겟 쪽 돌기, 뚫고 지나가는 돌진.
    public sealed partial class EnemyBrain
    {
        // 넋 소환처럼 보스 공격과 따로 도는 보조 행동. 호출자(호스트)가 소환체를 만든다.
        public event Action BossSummonRequested;

        private readonly Vector3[] RetreatDirections = new Vector3[3];
        private int RetreatDirectionCount;
        private Vector3 RetreatDirection;
        private readonly RaycastHit[] RetreatHits = new RaycastHit[8];

        private sealed class FinalBossBrain : BossBrain
        {
            private readonly FinalBossAttackRules FinalRules;

            public FinalBossBrain(EnemyBrain InBrain) : this(InBrain, new FinalBossAttackRules())
            {
            }

            private FinalBossBrain(EnemyBrain InBrain, FinalBossAttackRules InRules) : base(InBrain, InRules)
            {
                FinalRules = InRules;
            }

            public override void BeforeAttackTick(float Time, Transform Target, Vector3 ToTarget, float Distance, bool bAttackPlaying)
            {
                FinalRules.bRetreatBlocked = bAttackPlaying || Time < Brain.Boss.NextAttackTime || !Brain.FindRetreatDirections(Target, ToTarget, Distance);
                FinalRules.bAlone = Brain.BossAlivePlayerCount <= 1;
                FinalRules.RandomSummon = UnityEngine.Random.value;
            }

            public override void AfterAttackTick()
            {
                if (FinalRules.ConsumeSummonRequest())
                {
                    Brain.BossSummonRequested?.Invoke();
                }
            }

            public override void OnAttackStarted(int Index, Vector3 ToTarget, float Distance)
            {
                if (Brain.Config.Attacks[Index].Kind == EBossActionKind.Retreat)
                {
                    Brain.RetreatDirection = Brain.RetreatDirectionCount > 0 ? Brain.RetreatDirections[UnityEngine.Random.Range(0, Brain.RetreatDirectionCount)] : -Brain.transform.forward;
                    return;
                }

                Brain.BeginBossMove(Brain.Config.Attacks[Index], ToTarget, Distance);
            }

            public override Vector3 PlayingMotion(float Time, float DeltaTime, Transform Target, Vector3 ToTarget, float Distance)
            {
                FEnemyAttackDefinition Playing = Brain.Playback.CurrentAttack;
                if (Playing != null && Playing.bTurnsToTarget && Target != null && Distance > 0.01f)
                {
                    Brain.transform.rotation = Quaternion.RotateTowards(Brain.transform.rotation, Quaternion.LookRotation(ToTarget / Distance, Vector3.up), Brain.Config.RotationSpeedDegrees * DeltaTime);
                }

                if (Playing != null && Playing.Kind == EBossActionKind.Retreat)
                {
                    return Brain.RetreatMotion(DeltaTime);
                }

                if (!Brain.bIsBossMoving)
                {
                    return base.PlayingMotion(Time, DeltaTime, Target, ToTarget, Distance);
                }

                if (Playing.bMoveToTarget && Target != null && Brain.Playback.GetElapsed(Time) < Playing.MoveAimUntil)
                {
                    Brain.BeginBossMove(Playing, ToTarget, Distance);
                }

                return Brain.BossMoveMotion(Time, DeltaTime);
            }
        }

        // 타겟에게서 멀어지는 쪽 + 좌우 가운데 막히지 않은 방향을 모은다. 하나라도 있으면 true.
        // shortcut: "가장 가까운 플레이어" 대신 현재 타겟을 기준으로 잡는다, 타겟 주기 전환으로 둘이 자주 어긋나면 가장 가까운 플레이어를 넘겨받는다
        private bool FindRetreatDirections(Transform Target, Vector3 ToTarget, float Distance)
        {
            RetreatDirectionCount = 0;
            float RetreatDistance = GetRetreatDistance();
            if (Target == null || Distance < 0.01f || RetreatDistance <= 0f)
            {
                return false;
            }

            Vector3 Away = -ToTarget / Distance;
            TryAddRetreatDirection(Away, RetreatDistance);
            TryAddRetreatDirection(new Vector3(-Away.z, 0f, Away.x), RetreatDistance);
            TryAddRetreatDirection(new Vector3(Away.z, 0f, -Away.x), RetreatDistance);
            return RetreatDirectionCount > 0;
        }

        private void TryAddRetreatDirection(Vector3 Direction, float RetreatDistance)
        {
            Vector3 Origin = transform.position;
            if (Arena != null && !Arena.Contains(Origin + Direction * RetreatDistance))
            {
                return;
            }

            Vector3 RayOrigin = Origin + Vector3.up * (Controller.height * 0.5f);
            int Count = Physics.RaycastNonAlloc(RayOrigin, Direction, RetreatHits, RetreatDistance + Controller.radius, Config.RetreatBlockerMask, QueryTriggerInteraction.Ignore);
            for (int I = 0; I < Count; I++)
            {
                if (RetreatHits[I].transform.root != transform.root)
                {
                    return;
                }
            }

            RetreatDirections[RetreatDirectionCount++] = Direction;
        }

        private float GetRetreatDistance()
        {
            FEnemyAttackDefinition[] Attacks = Config.Attacks;
            for (int I = 0; Attacks != null && I < Attacks.Length; I++)
            {
                if (Attacks[I] != null && Attacks[I].Kind == EBossActionKind.Retreat)
                {
                    return Attacks[I].LungeDistance;
                }
            }

            return 0f;
        }

        // 몸 방향은 그대로 두고(타겟을 본 채) 판정 구간 동안 정해 둔 방향으로 이동한다.
        private Vector3 RetreatMotion(float DeltaTime)
        {
            FEnemyAttackDefinition Attack = Playback.CurrentAttack;
            if (Attack.LungeDistance <= 0f || Attack.StrikeDuration <= 0f || Playback.Phase != EEnemyAttackPhase.Active)
            {
                return Vector3.zero;
            }

            return RetreatDirection * (Attack.LungeDistance / Attack.StrikeDuration) * DeltaTime;
        }
    }
}
