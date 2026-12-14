using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public sealed partial class NetworkEnemy
    {
        private bool bTutorialBellPending;
        private float TutorialBellAt;
        private Vector3 TutorialBellPosition;
        private float TutorialCueSince;

        // 경직 중이거나 방울 단계로 넘어가기 직전에 친 방울이 사라지면 재사용 대기 10초 동안 금군이 서 있기만 한다
        private void ServerRememberTutorialBell(Transform Ringer, float Now)
        {
            Vector3 To = transform.position - Ringer.position;
            To.y = 0f;
            if (Ringer != TutorialPlayer || To.magnitude > Config.Mob.BellHearRange)
            {
                return;
            }

            bTutorialBellPending = true;
            TutorialBellAt = Now;
            TutorialBellPosition = Ringer.position;
        }

        private void ServerAnswerTutorialBell(float Now)
        {
            if (!bTutorialBellPending)
            {
                return;
            }

            bool bCounts = StealthRules.bBellCounts(TutorialBellAt, TutorialCueSince, TutorialData.BellEarlySeconds);
            bTutorialBellPending = bCounts && !Brain.HearSound(TutorialBellPosition, Vector3.zero, Now);
        }
    }
}
