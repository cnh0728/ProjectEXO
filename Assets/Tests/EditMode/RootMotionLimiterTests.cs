using NUnit.Framework;
using ProjectEXO.Gameplay;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// [2026-11-04 추가] 루트 모션 적 앞 정지 계산 (DEC-029). 정지 거리 0.9m.
    /// [2026-11-04 변경] DEC-031: 정면(30° 이내) = 정지, 사선 = 슬라이드 검증으로 교체.
    /// </summary>
    public sealed class RootMotionLimiterTests
    {
        private const float Stop = 0.9f;
        private static readonly float CosHeadOn = Mathf.Cos(30f * Mathf.Deg2Rad);

        private static Vector3 Limit(Vector3 Delta, Vector3 ToTarget)
        {
            return RootMotionLimiter.LimitTowardTarget(Delta, ToTarget, Stop, CosHeadOn);
        }

        [Test]
        public void LimitTowardTarget_TargetFarAhead_KeepsDelta()
        {
            Assert.AreEqual(0.1f, Limit(new Vector3(0f, 0f, 0.1f), new Vector3(0f, 0f, 3f)).z, 1e-5f);
        }

        [Test]
        public void LimitTowardTarget_HeadOnStepCrossesWall_StopsExactlyAtStopDistance()
        {
            // 대상 1.0m 정면, 정지 0.9m → 0.1m만 허용
            Vector3 Result = Limit(new Vector3(0f, 0f, 0.3f), new Vector3(0f, 0f, 1.0f));
            Assert.AreEqual(0f, Result.x, 1e-5f);
            Assert.AreEqual(0.1f, Result.z, 1e-5f);
        }

        [Test]
        public void LimitTowardTarget_NearlyHeadOnAtWall_StopsWithoutSidewaysSlide()
        {
            // 대상이 이동 방향에서 20°(정면 기준 30° 안), 벽에 닿음 → 옆 성분까지 0 (적 둘레를 돌지 않는다, 시나리오 20 원인)
            Vector3 ToTarget = Quaternion.Euler(0f, 20f, 0f) * Vector3.forward * Stop;
            Vector3 Result = Limit(new Vector3(0f, 0f, 0.2f), ToTarget);
            Assert.AreEqual(0f, Result.magnitude, 1e-5f);
        }

        [Test]
        public void LimitTowardTarget_DiagonalAtWall_SlidesSideways()
        {
            // 대상이 오른쪽 앞 45°(정면 기준 밖), 벽에 닿음 → 대상 방향 성분만 사라지고 왼쪽 앞으로 비껴 지나간다
            Vector3 ToTarget = new Vector3(1f, 0f, 1f).normalized * Stop;
            Vector3 Result = Limit(new Vector3(0f, 0f, 0.2f), ToTarget);
            Assert.AreEqual(0f, Vector3.Dot(Result, ToTarget.normalized), 1e-5f, "대상 방향으로는 더 들어가지 않는다");
            Assert.Greater(Result.magnitude, 0.1f, "옆 성분이 남는다");
            Assert.Less(Result.x, 0f, "대상 반대쪽(왼쪽)으로 비낀다");
        }

        [Test]
        public void LimitTowardTarget_TargetBehind_KeepsDelta()
        {
            Assert.AreEqual(0.2f, Limit(new Vector3(0f, 0f, 0.2f), new Vector3(0f, 0f, -0.5f)).z, 1e-5f);
        }

        [Test]
        public void LimitTowardTarget_IgnoresHeightDifference()
        {
            Vector3 Result = Limit(new Vector3(0f, 0.5f, 0.3f), new Vector3(0f, 2f, 1.0f));
            Assert.AreEqual(0f, Result.y, 1e-5f);
            Assert.AreEqual(0.1f, Result.z, 1e-5f);
        }
    }
}
