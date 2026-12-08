using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed partial class EnemyBrain
    {
        private const float StrafeResumeGapSeconds = 0.5f;
        private const int StrafeProbeSteps = 3;

        private int BossStrafeSide;
        private float BossStrafeLastTime = float.NegativeInfinity;
        // 애니메이터 StrafeX (오른쪽 +). 매 틱 0으로 돌리고 횡이동한 틱에만 채운다.
        private float BossStrafeAnim;

        // 공격 사이 타겟 앞에서 타겟을 본 채 옆으로 걷는다. 벽 관통은 CharacterController와 전투 구역 Clamp가 막는다.
        private Vector3 BossCooldownStrafe(float Time, float DeltaTime, Vector3 Toward)
        {
            FBossRuleConfig Cfg = Config.Boss;
            if (Cfg.CooldownStrafeSpeed <= 0f)
            {
                return Vector3.zero;
            }

            if (Time - BossStrafeLastTime > StrafeResumeGapSeconds)
            {
                BossStrafeSide = Random.value < 0.5f ? -1 : 1;
            }

            BossStrafeLastTime = Time;
            Vector3 Right = Vector3.Cross(Vector3.up, Toward);
            float LeftClear = ProbeStrafeClearance(-Right, Cfg.CooldownStrafeProbeDistance);
            float RightClear = ProbeStrafeClearance(Right, Cfg.CooldownStrafeProbeDistance);
            BossStrafeSide = BossStrafeRules.ChooseSide(LeftClear, RightClear, BossStrafeSide, Cfg.CooldownStrafeSideHysteresis);

            BossStrafeAnim = Config.MoveSpeed > 0f ? BossStrafeSide * Cfg.CooldownStrafeSpeed / Config.MoveSpeed : 0f;
            return Right * (BossStrafeSide * Cfg.CooldownStrafeSpeed * DeltaTime);
        }

        private float ProbeStrafeClearance(Vector3 Direction, float ProbeDistance)
        {
            Vector3 Origin = transform.position;
            float Clear = ProbeDistance;
            BossArena CurrentArena = BossArena;
            if (CurrentArena != null)
            {
                for (int I = 1; I <= StrafeProbeSteps; I++)
                {
                    float Step = ProbeDistance * I / StrafeProbeSteps;
                    if (!CurrentArena.Contains(Origin + Direction * Step))
                    {
                        Clear = ProbeDistance * (I - 1) / StrafeProbeSteps;
                        break;
                    }
                }
            }

            Vector3 RayOrigin = Origin + Vector3.up * (Controller.height * 0.5f);
            int Count = Physics.RaycastNonAlloc(RayOrigin, Direction, RetreatHits, Clear + Controller.radius, Config.RetreatBlockerMask, QueryTriggerInteraction.Ignore);
            for (int I = 0; I < Count; I++)
            {
                if (RetreatHits[I].transform.root != transform.root)
                {
                    Clear = Mathf.Min(Clear, Mathf.Max(0f, RetreatHits[I].distance - Controller.radius));
                }
            }

            return Clear;
        }
    }
}
