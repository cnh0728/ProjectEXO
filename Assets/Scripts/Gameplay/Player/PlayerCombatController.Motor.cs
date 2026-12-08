using ProjectEXO.Combat.Data;
using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed partial class PlayerCombatController
    {
        private Vector3 LimitRootMotionNearTargets(Vector3 Delta)
        {
            float Step = Delta.magnitude;
            if (Step < 0.00001f)
            {
                return Delta;
            }

            FPlayerCombatConfig Cfg = Config;
            float Radius = Cfg.RootMotionStopDistance + Step + Cfg.RootMotionStopSearchMargin;
            float CosHeadOn = Mathf.Cos(Cfg.RootMotionHeadOnAngle * Mathf.Deg2Rad);
            ECombatTeam OwnTeam = OwnHurtbox != null ? OwnHurtbox.CombatTeam : ECombatTeam.Player;
            int Count = Physics.OverlapSphereNonAlloc(transform.position, Radius, StopQueryBuffer, ~0, QueryTriggerInteraction.Collide);
            for (int I = 0; I < Count; I++)
            {
                Collider Candidate = StopQueryBuffer[I];
                if (Candidate == null || !Candidate.TryGetComponent(out Hurtbox Target) || Target.CombatTeam == OwnTeam || Target.Owner == transform)
                {
                    continue;
                }

                Delta = RootMotionLimiter.LimitTowardTarget(Delta, Target.Owner.position - transform.position, Cfg.RootMotionStopDistance, CosHeadOn);
            }

            return Delta;
        }

        private void TickMotor(float Time, float DeltaTime, in FCombatInput Input)
        {
            bool bCharging = State == EPlayerActionState.Charging;
            bool bLock = State != EPlayerActionState.Idle && !(bCharging && Strategy != null && Strategy.bCanMoveWhileCharging);
            bool bHasPending = Strategy != null && Strategy.bHasPendingInput;
            if (Input.bJump && State == EPlayerActionState.Idle && !bHasPending && Stamina < Config.JumpStaminaCost)
            {
                StaminaShort?.Invoke();
            }

            FMotorInput MotorInput = new FMotorInput
            {
                Move = (bCharging && Strategy != null ? Input.Move * Strategy.ChargeMoveSpeedScale : Input.Move) * (bIsCrouching ? Config.CrouchMoveSpeedScale : 1f),
                bJump = Input.bJump && State == EPlayerActionState.Idle && !bHasPending && Stamina >= Config.JumpStaminaCost,
                CameraYawDegrees = Input.CameraYawDegrees,
                bLockMovement = bLock,
            };

            Vector3 RootDelta = AnimatorDriver != null ? AnimatorDriver.ConsumeRootMotion() : Vector3.zero;
            float RootScale = 0f;
            bool bStopAtTarget = false;
            bool bRootMotion = State != EPlayerActionState.Idle && State != EPlayerActionState.Charging
                               && AnimatorDriver != null && AnimatorDriver.TryGetRootMotion(CurrentAnim, out RootScale, out bStopAtTarget);
            if (bRootMotion)
            {
                if (State == EPlayerActionState.Dodge)
                {
                    // 회피 거리는 무기 클립과 관계없이 공통 DodgeDistance여야 범위 공격 탈출이 무기마다 같다 (DEC-170)
                    float ClipDistance = AnimatorDriver.GetRootDistance(CurrentAnim);
                    if (ClipDistance > 0.01f)
                    {
                        RootScale = Config.DodgeDistance / ClipDistance;
                    }
                }

                RootDelta *= RootScale;
                if (State == EPlayerActionState.Dodge)
                {
                    RootDelta = DodgeDirection * RootDelta.magnitude;
                }

                if (bStopAtTarget)
                {
                    RootDelta = LimitRootMotionNearTargets(RootDelta);
                }

                MotorInput.bUseRootMotion = true;
                MotorInput.RootMotionDelta = RootDelta;
            }

            if (State == EPlayerActionState.HitStun || State == EPlayerActionState.Guard)
            {
                float KnockbackSpeed = KnockbackMotion.ComputeSpeed(KnockbackDistance, Config.KnockbackDuration, Time - KnockbackStartTime);
                if (KnockbackSpeed > 0f)
                {
                    if (bRootMotion)
                    {
                        MotorInput.RootMotionDelta += KnockbackDirection * KnockbackSpeed * DeltaTime;
                    }
                    else
                    {
                        MotorInput.bUseDash = true;
                        MotorInput.DashVelocity = KnockbackDirection * KnockbackSpeed;
                    }
                }
            }

            if (State == EPlayerActionState.Dodge)
            {
                if (!bRootMotion)
                {
                    float Elapsed = Time - StateStartTime;
                    float Progress = Config.DodgeDuration > 0f ? Mathf.Clamp01(Elapsed / Config.DodgeDuration) : 1f;
                    float Speed = Config.DodgeDuration > 0f ? 2f * Config.DodgeDistance / Config.DodgeDuration * (1f - Progress) : 0f;
                    MotorInput.bUseDash = true;
                    MotorInput.DashVelocity = DodgeDirection * Speed;
                }

                MotorInput.bHasFacingTarget = true;
                MotorInput.FacingTargetPosition = transform.position + DodgeDirection;
            }
            else if (Targeting != null && Targeting.bHasTarget && State != EPlayerActionState.Dead && State != EPlayerActionState.HitStun)
            {
                MotorInput.bHasFacingTarget = true;
                MotorInput.FacingTargetPosition = Targeting.Current.AimPosition;
            }
            else if (bCharging && Strategy != null && Strategy.bFacesAimWhileCharging)
            {
                Vector3 Aim = ResolveAimDirection(Input.AimDirection);
                Aim.y = 0f;
                if (Aim.sqrMagnitude > 0.0001f)
                {
                    MotorInput.bHasFacingTarget = true;
                    MotorInput.FacingTargetPosition = transform.position + Aim;
                }
            }

            bFacingLockedForLocomotion = MotorInput.bHasFacingTarget && State != EPlayerActionState.Dodge;
            Motor.Tick(in MotorInput, DeltaTime);
        }

        private void OnJumped()
        {
            SetCrouching(false);
            if (Config.JumpStaminaCost > 0f)
            {
                TrySpendStamina(Config.JumpStaminaCost, LastTickTime);
            }
        }
    }
}
