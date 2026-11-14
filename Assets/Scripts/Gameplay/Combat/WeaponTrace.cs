using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// 검 궤적 판정. 공격의 "활성 구간" 동안 소유자가 매 프레임 <see cref="Tick"/>을 호출하면
    /// 칼날 캡슐(밑동→끝)로 겹침을 검사하고, 공격 인스턴스당 한 피격 영역을 한 번만 맞힌다.
    /// [2026-10-30 변경] 장비 시스템의 무기 프리팹이 `BladeBase`/`BladeTip` 마커를 주면 그 선분을 그대로 쓴다 (정확한 무기 궤적).
    /// 마커가 없을 때만 (손 − 팔뚝) 방향과 캐릭터 정면을 <see cref="ForwardBias"/>로 섞어 근사한다.
    /// 레이어를 추가하지 않고 <see cref="Hurtbox"/> 컴포넌트와 진영으로 거른다.
    /// </summary>
    public sealed class WeaponTrace : MonoBehaviour
    {
        private const int BufferSize = 32;

        [SerializeField] private Transform BladeBase;
        [SerializeField] private Transform BladeTip;
        // [2026-11-03 추가] 왼손 칼날 (쌍검, DEC-026). 장비가 무기 정의의 왼손 프리팹 마커로 채운다. 둘 다 있을 때만 검사한다.
        [SerializeField] private Transform OffHandBladeBase;
        [SerializeField] private Transform OffHandBladeTip;
        [SerializeField] private Transform BladeDirectionReference;
        [SerializeField] private Transform OwnerRoot;
        [SerializeField] private ECombatTeam OwnerTeam = ECombatTeam.Player;
        [SerializeField] private float BladeLength = 1.1f;
        [SerializeField] private float BladeRadius = 0.25f;
        /// <summary>마커가 없을 때 칼날 방향을 본 방향(0)과 캐릭터 정면(1) 사이에서 섞는 비율 [임시].</summary>
        [SerializeField, Range(0f, 1f)] private float ForwardBias = 1f;
        /// <summary>
        /// [2026-10-30 추가] 마커가 있어도 칼날 밑동에서 캐릭터 정면으로 이 길이만큼 보조 캡슐을 함께 검사한다 [임시].
        /// 생성 클립(SwordSlash)이 팔을 앞으로 뻗지 않아 실제 검 궤적만으로는 1m 밖에 닿지 않기 때문이다.
        /// 제대로 된 공격 클립이 오면 0으로 내려 순수 무기 궤적만 쓴다.
        /// </summary>
        [SerializeField] private float ForwardAssistLength = 1.1f;

        private readonly Collider[] Buffer = new Collider[BufferSize];
        private readonly List<Hurtbox> HitThisWindow = new List<Hurtbox>(8);

        private uint CurrentInstanceId;
        private bool bCurrentParryable;
        private float CurrentKnockback; // [2026-11-07 추가] DEC-051: 적 공격 창의 넉백 거리
        private bool bCurrentGuardable; // [2026-11-14 추가] DEC-064: 가드 가능 여부·기력 피해
        private float CurrentStaminaDamage;
        private float CurrentDamage; // [2026-11-13 추가] 가드: 적 공격 창의 피해값 (피해자 소유자의 기력 계산용)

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

        /// <summary>장착한 무기의 마커로 칼날 선분을 바꾼다. <paramref name="InTip"/>이 null이면 방향 근사로 돌아간다.</summary>
        public void ConfigureBlade(Transform InBase, Transform InTip, float InRadius)
        {
            BladeBase = InBase;
            BladeTip = InTip;
            BladeRadius = InRadius;
        }

        /// <summary>[2026-11-03 추가] 왼손 칼날 선분. null이면 왼손 판정을 끈다 (한 손·양손 무기).</summary>
        public void ConfigureOffHandBlade(Transform InBase, Transform InTip)
        {
            OffHandBladeBase = InBase;
            OffHandBladeTip = InTip;
        }

        /// <param name="InKnockback">[2026-11-07 추가] DEC-051: 적 공격이 맞은 플레이어를 밀어내는 거리(m). 플레이어 공격은 0.</param>
        /// <param name="InDamage">[2026-11-13 추가] 가드: 적 공격 정의의 피해값. 플레이어 공격은 0.</param>
        public void BeginWindow(uint InInstanceId, bool bInParryable, float InKnockback = 0f, float InDamage = 0f, bool bInGuardable = false, float InStaminaDamage = 0f)
        {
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

            // 같은 공격 창 안에서는 두 칼날이 같은 대상을 한 번만 맞힌다 (HitThisWindow 공유)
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

                if (Target.CombatTeam == OwnerTeam || Target.Owner == Owner || HitThisWindow.Contains(Target))
                {
                    continue;
                }

                HitThisWindow.Add(Target);
                Vector3 Point = Candidate.ClosestPoint(End);
                FTraceHit Result = new FTraceHit(CurrentInstanceId, OwnerTeam, Owner, Target, Point, bCurrentParryable, CurrentKnockback, CurrentDamage, bCurrentGuardable, CurrentStaminaDamage);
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
                Direction.y *= 0.5f; // 팔뚝 기울기를 조금 눌러 칼날이 땅으로 꺼지지 않게 한다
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
            End = Start + Direction.normalized * BladeLength;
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
