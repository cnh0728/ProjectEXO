using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed partial class PlayerCombatController
    {
        private Transform AssistTarget;
        private FJudgementAssist Assist = FJudgementAssist.None;

        float IWeaponHost.ComboGraceBonus => AssistTarget != null ? Assist.LightComboGraceBonus : 0f;

        // Owner-side judgement relaxation against one attacker (tutorial mob). Null target clears it.
        public void SetJudgementAssist(Transform Target, in FJudgementAssist InAssist)
        {
            AssistTarget = Target;
            Assist = Target != null ? InAssist : FJudgementAssist.None;
        }

        private float AssistScale(Transform Attacker, float Scale)
        {
            return AssistTarget != null && Attacker != null && Attacker.root == AssistTarget.root && Scale > 0f ? Scale : 1f;
        }
    }
}
