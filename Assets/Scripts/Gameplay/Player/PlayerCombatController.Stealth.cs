using System;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Gameplay
{
    // 유인/은신 기획안: 방울(Q)과 앉기(X). 소리 판정·감지는 호스트(Networking)가 한다.
    public sealed partial class PlayerCombatController
    {
        private float BellReadyTime = float.NegativeInfinity;
        private bool bBellRung;

        public bool bIsCrouching { get; private set; }
        public event Action<bool> CrouchChanged;
        public event Action BellRung;

        private void SetCrouching(bool bCrouching)
        {
            if (bCrouching == bIsCrouching)
            {
                return;
            }

            bIsCrouching = bCrouching;
            AnimatorDriver?.SetCrouching(bCrouching);
            CrouchChanged?.Invoke(bCrouching);
        }

        // Idle에서만 부른다. 방울을 시작했으면 true.
        private bool TickStealthInput(float Time, in FCombatInput Input)
        {
            if (Input.bCrouchToggle && Motor.bIsGrounded)
            {
                SetCrouching(!bIsCrouching);
            }

            // 방울 기력 = 회피 1회 (기획안 결정)
            if (!Input.bBell || !Motor.bIsGrounded || Time < BellReadyTime || !TrySpendStamina(Config.DodgeStaminaCost, Time))
            {
                return false;
            }

            Strategy?.CancelPending();
            BellReadyTime = Time + Config.BellCooldown;
            bBellRung = false;
            ChangeState(EPlayerActionState.Bell, Time);
            PlayAnim(EPlayerAnimAction.Bell, Config.BellWindup + Config.BellRecovery);
            return true;
        }

        private void TickBell(float Time)
        {
            float Elapsed = Time - StateStartTime;
            if (!bBellRung && Elapsed >= Config.BellWindup)
            {
                bBellRung = true;
                BellRung?.Invoke();
            }

            if (Elapsed >= Config.BellWindup + Config.BellRecovery)
            {
                ChangeState(EPlayerActionState.Idle, Time);
            }
        }
    }
}
