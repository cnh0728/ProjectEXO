using System;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// 플레이어의 락온 (DEC-010·DEC-011): T를 누르면 **시야각 안에서 가장 가까운** 대상을 잡고, 다시 누르면 해제한다.
    /// 잡은 뒤 다른 적이 더 가까워져도 바꾸지 않는다. [2026-10-30 변경] 잡고 있던 적이 죽으면 시야각 안의 다음 가까운 적으로 자동 전환하고,
    /// 없으면 해제한다. 거리가 벗어나도 해제한다.
    /// 락온은 캐릭터 방향을 대상에 고정하는 기술이다 (카메라는 자유). 공격 자동 추적은 없다 (논타게팅 유지).
    /// </summary>
    public sealed class LockOnTargeting : MonoBehaviour
    {
        [Header("락온 [임시]")]
        [SerializeField] private float AcquireDistance = 20f;
        [SerializeField] private float BreakDistance = 25f;
        /// <summary>[2026-10-30 추가] 시야각 조건: 카메라 전방 기준 좌우 이 각도 안의 적만 잡는다.</summary>
        [SerializeField] private float AcquireHalfAngleDegrees = 60f;

        public LockOnTarget Current { get; private set; }
        public bool bHasTarget => Current != null;

        public event Action<LockOnTarget> TargetChanged;

        /// <param name="ViewForward">카메라 전방 (시야각 기준). 수평 성분만 쓴다.</param>
        public void Toggle(Vector3 Origin, Vector3 ViewForward)
        {
            if (Current != null)
            {
                SetTarget(null);
                return;
            }

            SetTarget(FindNearestInView(Origin, ViewForward));
        }

        public void Clear()
        {
            SetTarget(null);
        }

        public void Tick(Vector3 Origin, Vector3 ViewForward)
        {
            if (Current == null)
            {
                return;
            }

            bool bTargetGone = !Current.isActiveAndEnabled || !Current.bIsTargetable;
            bool bTooFar = (Current.AimPosition - Origin).sqrMagnitude > BreakDistance * BreakDistance;

            if (bTargetGone)
            {
                // 싸우던 적이 죽음 → 다음 가까운 적(시야각 안)으로, 없으면 해제 (DEC-011)
                SetTarget(FindNearestInView(Origin, ViewForward));
            }
            else if (bTooFar)
            {
                SetTarget(null);
            }
        }

        private LockOnTarget FindNearestInView(Vector3 Origin, Vector3 ViewForward)
        {
            Vector3 Forward = ViewForward;
            Forward.y = 0f;
            if (Forward.sqrMagnitude < 0.0001f)
            {
                Forward = transform.forward;
                Forward.y = 0f;
            }
            Forward.Normalize();
            float CosLimit = Mathf.Cos(AcquireHalfAngleDegrees * Mathf.Deg2Rad);

            LockOnTarget Best = null;
            float BestSqr = AcquireDistance * AcquireDistance;
            for (int I = 0; I < LockOnTarget.Registry.Count; I++)
            {
                LockOnTarget Candidate = LockOnTarget.Registry[I];
                if (Candidate == null || !Candidate.bIsTargetable || Candidate == Current)
                {
                    continue;
                }

                Vector3 ToTarget = Candidate.AimPosition - Origin;
                ToTarget.y = 0f;
                float Sqr = ToTarget.sqrMagnitude;
                if (Sqr >= BestSqr || Sqr < 0.0001f)
                {
                    continue;
                }

                if (Vector3.Dot(Forward, ToTarget / Mathf.Sqrt(Sqr)) < CosLimit)
                {
                    continue; // 시야각 밖
                }

                BestSqr = Sqr;
                Best = Candidate;
            }

            return Best;
        }

        private void SetTarget(LockOnTarget InTarget)
        {
            if (Current == InTarget)
            {
                return;
            }

            Current = InTarget;
            TargetChanged?.Invoke(Current);
        }
    }
}
