using ProjectEXO.Combat.Data;
using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed partial class PlayerCombatController
    {
        private void SetKnockback(float Time, Vector3 KnockbackFrom, float Knockback)
        {
            Vector3 Away = transform.position - KnockbackFrom;
            Away.y = 0f;
            if (Knockback > 0f && Away.sqrMagnitude > 0.0001f)
            {
                KnockbackDirection = Away.normalized;
                KnockbackDistance = Knockback;
                KnockbackStartTime = Time;
            }
            else
            {
                KnockbackDistance = 0f;
            }
        }

        private void EnterHitStun(float Time, Vector3 KnockbackFrom, float Knockback, float Duration, EPlayerAnimAction Anim)
        {
            Weapon?.EndWindow();
            Strategy?.CancelPending();
            HitStunUntil = Time + Duration;

            SetKnockback(Time, KnockbackFrom, Knockback);
            ChangeState(EPlayerActionState.HitStun, Time);
            bool bHoldStun = Anim == EPlayerAnimAction.GuardBreak;
            PlayAnim(Anim, bHoldStun ? 0f : Duration);
            AnimatorDriver?.SetStunned(bHoldStun);
        }

        private void EnterDead(float Time)
        {
            Weapon?.EndWindow();
            Strategy?.CancelPending();
            Targeting?.Clear();
            ChangeState(EPlayerActionState.Dead, Time);
            PlayAnim(EPlayerAnimAction.Death, 0f);
        }

        private EIncomingAttackResult LastIncomingResult;

        public bool WasHitBy(uint AttackInstanceId) => AttackInstanceId == LastJudgedIncomingId && LastIncomingResult == EIncomingAttackResult.Hit;

        private void OnStruck(FTraceHit Hit)
        {
            if (Hit.AttackerTeam != ECombatTeam.Enemy || State == EPlayerActionState.Dead)
            {
                return;
            }

            if (Hit.AttackInstanceId == LastJudgedIncomingId)
            {
                return;
            }

            LastJudgedIncomingId = Hit.AttackInstanceId;
            float Time = LastTickTime;
            Vector3 AttackerPosition = Hit.AttackOrigin ?? (Hit.AttackerRoot != null ? Hit.AttackerRoot.position : Hit.Point);
            Vector3 ToAttacker = AttackerPosition - transform.position;
            Vector3 Forward = transform.forward;
            bool bFromParryArc = ParryRules.IsInParryArc(Forward.x, Forward.z, ToAttacker.x, ToAttacker.z, Config.ParryFrontArcDegrees);
            bool bFirstContactBlock = !Hit.bGuardable
                && GuardFirstContactRules.CanBlock(Hit.bGuardBlocksFirstContact, State == EPlayerActionState.Guard, Hit.ContactGroup, LastGuardBlockedGroup);
            EIncomingAttackResult Result = JudgeIncoming(Hit.bParryable, Hit.bGuardable || bFirstContactBlock, bFromParryArc, Hit.AttackerRoot, Time, out bool bPrecise);
            LastIncomingResult = Result;
            float GuardStamina = Stamina;
            bool bGuardBroken = false;

            switch (Result)
            {
                case EIncomingAttackResult.Parried:
                    EmpowerUntil = Time + Config.ParryEmpowerDuration;
                    Stamina = Mathf.Min(Config.MaxStamina, Stamina + ParryRules.ResolveParryStaminaRefund(Result, PaidParryStamina));
                    PaidParryStamina = 0f;
                    bParrySucceeded = true;
                    PlayAnim(EPlayerAnimAction.Parry, 0f);
                    break;
                case EIncomingAttackResult.Guarded when bFirstContactBlock:
                    LastGuardBlockedGroup = Hit.ContactGroup;
                    ChangeState(EPlayerActionState.Idle, Time);
                    bGuardBroken = true;
                    break;
                case EIncomingAttackResult.Guarded:
                    if (GuardReleaseRules.IsForcedGuardBreak(Hit.GuardBreakStun))
                    {
                        EnterHitStun(Time, AttackerPosition, Hit.Knockback, Hit.GuardBreakStun, EPlayerAnimAction.GuardBreak);
                        bGuardBroken = true;
                    }
                    else
                    {
                        bGuardBroken = ApplyGuardedHit(Time, AttackerPosition, in Hit);
                    }
                    break;
                case EIncomingAttackResult.Hit:
                    EnterHitStun(Time, AttackerPosition, Hit.Knockback, HitStunRules.Resolve(Hit.HitStunOverride, Config.HitStunDuration), EPlayerAnimAction.Hit);
                    break;
                case EIncomingAttackResult.Dodged:
                    if (bPrecise) bPreciseDodgeHappened = true;
                    break;
            }

            IncomingAttackJudged?.Invoke(new FIncomingAttackJudgement(Hit.AttackInstanceId, Hit.AttackerRoot, Result, bPrecise, GuardStamina, Hit.Damage, bGuardBroken));
        }

        private bool ApplyGuardedHit(float Time, Vector3 AttackerPosition, in FTraceHit Hit)
        {
            FPlayerCombatConfig Cfg = Config;
            float Overflow = ParryRules.ResolveGuard(Hit.Damage, Hit.StaminaDamage, Stamina, Cfg.GuardStaminaPerDamage, out float StaminaCost);
            Stamina = Mathf.Max(0f, Stamina - StaminaCost);
            LastStaminaSpendTime = Time;

            if (Overflow > 0f)
            {
                float Stun = ParryRules.ComputeGuardBreakStun(Overflow, Cfg.GuardBreakStunPerDamage, Cfg.GuardBreakStunMin, Cfg.GuardBreakStunMax);
                EnterHitStun(Time, AttackerPosition, Hit.Knockback, Stun, EPlayerAnimAction.GuardBreak);
                return true;
            }

            SetKnockback(Time, AttackerPosition, Cfg.GuardBlockPushback);
            AnimatorDriver?.PlayGuardHit();
            return false;
        }

        private EIncomingAttackResult JudgeIncoming(bool bParryable, bool bGuardable, bool bFromParryArc, Transform Attacker, float Time, out bool bPreciseDodge)
        {
            float Elapsed = Time - StateStartTime;
            bool bDodgeInvulnerable = State == EPlayerActionState.Dodge && Elapsed >= Config.DodgeInvulnerableStart && Elapsed <= Config.DodgeInvulnerableEnd;
            bool bGuarding = State == EPlayerActionState.Guard;
            bool bParryWindow = bGuarding && bGuardCanParry && Elapsed <= Config.ParryWindow * AssistScale(Attacker, Assist.ParryWindowScale);

            EIncomingAttackResult Result = ParryRules.Resolve(bParryable, bGuardable, bDodgeInvulnerable, bParryWindow, bGuarding, bFromParryArc);
            bPreciseDodge = Result == EIncomingAttackResult.Dodged && Elapsed <= Config.PreciseDodgeWindow * AssistScale(Attacker, Assist.PreciseDodgeWindowScale);
            return Result;
        }
    }
}
