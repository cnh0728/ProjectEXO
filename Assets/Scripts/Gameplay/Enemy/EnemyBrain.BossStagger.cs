using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed partial class EnemyBrain
    {
        private bool bBossStaggerPushing;
        private Vector3 BossStaggerDirection;
        private float BossStaggerStartTime;
        private float BossStaggerTotal;
        private float BossStaggerDone;

        public void BeginBossStagger(float Time, float Duration, Vector3 PushDirection)
        {
            Stagger(Time, Duration);
            FBossHitReactionConfig Reaction = Config.BossHitReaction;
            PushDirection.y = 0f;
            bBossStaggerPushing = Reaction != null && Reaction.PushDistance > 0f && PushDirection.sqrMagnitude > 0.0001f;
            BossStaggerDirection = bBossStaggerPushing ? PushDirection.normalized : Vector3.zero;
            BossStaggerStartTime = Time;
            BossStaggerTotal = bBossStaggerPushing ? Reaction.PushDistance : 0f;
            BossStaggerDone = 0f;
        }

        private Vector3 BossStaggerMotion(float Time)
        {
            if (!bBossStaggerPushing)
            {
                return Vector3.zero;
            }

            float Progress = Config.BossHitReaction.GetPushProgress(Time - BossStaggerStartTime);
            float Step = (Progress - BossStaggerDone) * BossStaggerTotal;
            BossStaggerDone = Progress;
            if (Progress >= 1f)
            {
                bBossStaggerPushing = false;
            }

            return BossStaggerDirection * Step;
        }
    }
}
