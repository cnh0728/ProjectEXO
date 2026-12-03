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
        [Tooltip("0보다 크면 판정 창 동안 직전 프레임 위치에서 지금 위치까지 이 간격(m)으로 나눠 검사한다. 빠른 휘두름이 프레임 사이로 빠지지 않게. 0 = 지금 위치만.")]
        [SerializeField] private float MaxSweepStep = 0f;
        private const int MaxSweepSteps = 16;

        private readonly Collider[] Buffer = new Collider[BufferSize];
        private readonly List<Hurtbox> HitThisWindow = new List<Hurtbox>(8);

        private uint CurrentInstanceId;
        private bool bCurrentParryable;
        private float CurrentKnockback;
        private bool bCurrentGuardable;
        private float CurrentStaminaDamage;
        private float CurrentDamage;
        private float CurrentLengthOverride;
        private float CurrentGuardBreakStun;
        private float CurrentHitStunOverride;
        private bool bHasPreviousBlade;
        private Vector3 PreviousStart;
        private Vector3 PreviousEnd;
        private Vector3 PreviousOffHandStart;
        private Vector3 PreviousOffHandEnd;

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

        public void BeginWindow(uint InInstanceId, bool bInParryable, float InKnockback = 0f, float InDamage = 0f, bool bInGuardable = false, float InStaminaDamage = 0f, float InLengthOverride = 0f, float InGuardBreakStun = 0f, float InHitStunOverride = 0f)
        {
            CurrentGuardBreakStun = InGuardBreakStun;
            CurrentHitStunOverride = InHitStunOverride;
            CurrentLengthOverride = InLengthOverride;
            bCurrentGuardable = bInGuardable;
            CurrentStaminaDamage = InStaminaDamage;
            CurrentInstanceId = InInstanceId;
            bCurrentParryable = bInParryable;
            CurrentKnockback = InKnockback;
            CurrentDamage = InDamage;
            HitThisWindow.Clear();
            bHasPreviousBlade = false;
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
            SweepSegment(PreviousStart, PreviousEnd, Start, End);
            PreviousStart = Start;
            PreviousEnd = End;

            if (OffHandBladeBase != null && OffHandBladeTip != null)
            {
                Vector3 OffStart = OffHandBladeBase.position;
                Vector3 OffEnd = OffHandBladeTip.position;
                SweepSegment(PreviousOffHandStart, PreviousOffHandEnd, OffStart, OffEnd);
                PreviousOffHandStart = OffStart;
                PreviousOffHandEnd = OffEnd;
            }

            bHasPreviousBlade = true;

            if (BladeTip != null && ForwardAssistLength > 0f)
            {
                Vector3 Forward = (OwnerRoot != null ? OwnerRoot : transform).forward;
                OverlapSegment(Start, Start + Forward * ForwardAssistLength);
            }
        }

        private void SweepSegment(Vector3 FromStart, Vector3 FromEnd, Vector3 Start, Vector3 End)
        {
            int Steps = GetSweepSteps(bHasPreviousBlade, MaxSweepStep, FromStart, FromEnd, Start, End);
            for (int I = 1; I <= Steps; I++)
            {
                float Alpha = (float)I / Steps;
                OverlapSegment(Steps == 1 ? Start : Vector3.Lerp(FromStart, Start, Alpha), Steps == 1 ? End : Vector3.Lerp(FromEnd, End, Alpha));
            }
        }

        // shortcut: 직선 보간이라 크게 도는 휘두름의 호 안쪽을 조금 놓칠 수 있다, 측정에서 문제가 보이면 회전 보간으로 바꾼다.
        public static int GetSweepSteps(bool bHasPrevious, float MaxStep, Vector3 FromStart, Vector3 FromEnd, Vector3 Start, Vector3 End)
        {
            if (!bHasPrevious || MaxStep <= 0f)
            {
                return 1;
            }

            float Moved = Mathf.Max((Start - FromStart).magnitude, (End - FromEnd).magnitude);
            return Mathf.Clamp(Mathf.CeilToInt(Moved / MaxStep), 1, MaxSweepSteps);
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
                FTraceHit Result = new FTraceHit(CurrentInstanceId, OwnerTeam, Owner, Target, Point, bCurrentParryable, CurrentKnockback, CurrentDamage, bCurrentGuardable, CurrentStaminaDamage, CurrentGuardBreakStun, CurrentHitStunOverride);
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
