using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed class WeaponTrace : MonoBehaviour
    {
        private const int BufferSize = 32;

        [SerializeField] private Transform BladeBase;
        [SerializeField] private Transform BladeTip;
        [SerializeField] private Transform OffHandBladeBase;
        [SerializeField] private Transform OffHandBladeTip;
        [SerializeField] private Transform BladeDirectionReference;
        [SerializeField] private Transform OwnerRoot;
        [SerializeField] private ECombatTeam OwnerTeam = ECombatTeam.Player;
        [SerializeField] private float BladeLength = 1.1f;
        [SerializeField] private float BladeRadius = 0.25f;
        [SerializeField, Range(0f, 1f)] private float ForwardBias = 1f;
        [SerializeField] private float ForwardAssistLength = 1.1f;

        private readonly Collider[] Buffer = new Collider[BufferSize];
        private readonly List<Hurtbox> HitThisWindow = new List<Hurtbox>(8);

        private uint CurrentInstanceId;
        private bool bCurrentParryable;
        private float CurrentKnockback;
        private bool bCurrentGuardable;
        private float CurrentStaminaDamage;
        private float CurrentDamage;
        private float CurrentLengthOverride;
        private bool bCurrentReleasesGuard;
        private float CurrentHitStunOverride;

        public bool bIsWindowOpen { get; private set; }
        public uint ActiveInstanceId => CurrentInstanceId;

        public event Action<FTraceHit> Hit;

        public void Configure(Transform InBladeBase, Transform InDirectionReference, Transform InOwnerRoot, ECombatTeam InTeam, float InLength, float InRadius)
        {
            BladeBase = InBladeBase;
            BladeDirectionReference = InDirectionReference;
            OwnerRoot = InOwnerRoot;
            OwnerTeam = InTeam;
            BladeLength = InLength;
            BladeRadius = InRadius;
        }

        public void ConfigureBlade(Transform InBase, Transform InTip, float InRadius)
        {
            BladeBase = InBase;
            BladeTip = InTip;
            BladeRadius = InRadius;
        }

        public void ConfigureOffHandBlade(Transform InBase, Transform InTip)
        {
            OffHandBladeBase = InBase;
            OffHandBladeTip = InTip;
        }

        public void BeginWindow(uint InInstanceId, bool bInParryable, float InKnockback = 0f, float InDamage = 0f, bool bInGuardable = false, float InStaminaDamage = 0f, float InLengthOverride = 0f, bool bInReleasesGuard = false, float InHitStunOverride = 0f)
        {
            bCurrentReleasesGuard = bInReleasesGuard;
            CurrentHitStunOverride = InHitStunOverride;
            CurrentLengthOverride = InLengthOverride;
            bCurrentGuardable = bInGuardable;
            CurrentStaminaDamage = InStaminaDamage;
            CurrentInstanceId = InInstanceId;
            bCurrentParryable = bInParryable;
            CurrentKnockback = InKnockback;
            CurrentDamage = InDamage;
            HitThisWindow.Clear();
            bIsWindowOpen = true;
        }

        public void EndWindow()
        {
            bIsWindowOpen = false;
            HitThisWindow.Clear();
        }

        public void Tick()
        {
            if (!bIsWindowOpen || BladeBase == null)
            {
                return;
            }

            GetBlade(out Vector3 Start, out Vector3 End);
            OverlapSegment(Start, End);

            if (OffHandBladeBase != null && OffHandBladeTip != null)
            {
                OverlapSegment(OffHandBladeBase.position, OffHandBladeTip.position);
            }

            if (BladeTip != null && ForwardAssistLength > 0f)
            {
                Vector3 Forward = (OwnerRoot != null ? OwnerRoot : transform).forward;
                OverlapSegment(Start, Start + Forward * ForwardAssistLength);
            }
        }

        private void OverlapSegment(Vector3 Start, Vector3 End)
        {
            int Count = Physics.OverlapCapsuleNonAlloc(Start, End, BladeRadius, Buffer, ~0, QueryTriggerInteraction.Collide);
            Transform Owner = OwnerRoot != null ? OwnerRoot : transform.root;

            for (int I = 0; I < Count; I++)
            {
                Collider Candidate = Buffer[I];
                if (Candidate == null || !Candidate.TryGetComponent(out Hurtbox Target))
                {
                    continue;
                }

                if (Target.bIsProjectileOnly || Target.CombatTeam == OwnerTeam || Target.Owner == Owner || HitThisWindow.Contains(Target))
                {
                    continue;
                }

                HitThisWindow.Add(Target);
                Vector3 Point = Candidate.ClosestPoint(End);
                FTraceHit Result = new FTraceHit(CurrentInstanceId, OwnerTeam, Owner, Target, Point, bCurrentParryable, CurrentKnockback, CurrentDamage, bCurrentGuardable, CurrentStaminaDamage, bCurrentReleasesGuard, CurrentHitStunOverride);
                Hit?.Invoke(Result);
                Target.NotifyStruck(Result);
            }
        }

        private void GetBlade(out Vector3 Start, out Vector3 End)
        {
            Start = BladeBase.position;
            if (BladeTip != null)
            {
                End = BladeTip.position;
                return;
            }

            Vector3 Direction;
            if (BladeDirectionReference != null)
            {
                Direction = Start - BladeDirectionReference.position;
                Direction.y *= 0.5f;
            }
            else
            {
                Direction = BladeBase.forward;
            }

            Vector3 Forward = (OwnerRoot != null ? OwnerRoot : transform).forward;
            if (Direction.sqrMagnitude < 0.0001f)
            {
                Direction = Forward;
            }

            Direction = Vector3.Slerp(Direction.normalized, Forward, ForwardBias);
            float Length = bIsWindowOpen && CurrentLengthOverride > 0f ? CurrentLengthOverride : BladeLength;
            End = Start + Direction.normalized * Length;
        }

        private void OnDrawGizmosSelected()
        {
            if (BladeBase == null)
            {
                return;
            }

            GetBlade(out Vector3 Start, out Vector3 End);
            Gizmos.color = bIsWindowOpen ? Color.red : Color.yellow;
            Gizmos.DrawWireSphere(Start, BladeRadius);
            Gizmos.DrawWireSphere(End, BladeRadius);
            Gizmos.DrawLine(Start, End);
            if (OffHandBladeBase != null && OffHandBladeTip != null)
            {
                Gizmos.DrawLine(OffHandBladeBase.position, OffHandBladeTip.position);
            }
        }
    }
}
