using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Gameplay;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>[2026-11-10 추가] 발 접촉 판정 순수 함수 (수면 진입·착지 시각 베이크).</summary>
    public sealed class FootContactMathTests
    {
        [Test]
        public void IsSurfaceEntry_CrossingDownFastEnough_ReturnsTrueWithSpeed()
        {
            bool bEntry = FootContactMath.IsSurfaceEntry(0.1f, -0.05f, 0f, 0.1f, 0.4f, out float Speed);
            Assert.That(bEntry, Is.True);
            Assert.That(Speed, Is.EqualTo(1.5f).Within(1e-4f));
        }

        [Test]
        public void IsSurfaceEntry_TooSlowOrAlreadyBelowOrRising_ReturnsFalse()
        {
            Assert.That(FootContactMath.IsSurfaceEntry(0.01f, -0.01f, 0f, 0.1f, 0.4f, out _), Is.False, "느린 진입");
            Assert.That(FootContactMath.IsSurfaceEntry(-0.1f, -0.3f, 0f, 0.1f, 0.4f, out _), Is.False, "이미 물속");
            Assert.That(FootContactMath.IsSurfaceEntry(-0.1f, 0.2f, 0f, 0.1f, 0.4f, out _), Is.False, "올라옴");
            Assert.That(FootContactMath.IsSurfaceEntry(0.1f, -0.1f, 0f, 0f, 0.4f, out _), Is.False, "dt 0");
        }

        [Test]
        public void FindContactTimes_TwoStepsPerCycle_FindsBothPlants()
        {
            // 0~1 주기 동안 두 번 바닥(0.25, 0.75 부근)에 닿는 곡선: |sin(2πt)| 형태를 뒤집어 0.25·0.75에서 최저
            List<float> H = new List<float>();
            const int N = 120;
            for (int I = 0; I < N; I++)
            {
                float T = (float)I / N;
                float Phase = UnityEngine.Mathf.Abs(UnityEngine.Mathf.Cos(2f * UnityEngine.Mathf.PI * T));
                H.Add(0.1f + 0.4f * Phase); // 최저 0.1 (t = 0.25, 0.75), 최고 0.5
            }

            List<float> Times = new List<float>();
            FootContactMath.FindContactTimes(H, 0.03f, 0.08f, Times);
            Assert.That(Times.Count, Is.EqualTo(2));
            Assert.That(Times[0], Is.EqualTo(0.25f).Within(0.05f));
            Assert.That(Times[1], Is.EqualTo(0.75f).Within(0.05f));
            Assert.That(Times[0], Is.LessThanOrEqualTo(0.25f), "착지는 최저점에 들어오는 순간(최저점 이전 또는 같음)");
        }

        [Test]
        public void FindContactTimes_ContactAcrossLoopBoundary_CountedOnce()
        {
            // 최저점이 t=0(루프 경계)에 걸친 곡선
            List<float> H = new List<float>();
            const int N = 60;
            for (int I = 0; I < N; I++)
            {
                float T = (float)I / N;
                H.Add(0.1f + 0.4f * UnityEngine.Mathf.Sin(UnityEngine.Mathf.PI * T)); // t=0 최저, t=0.5 최고
            }

            List<float> Times = new List<float>();
            FootContactMath.FindContactTimes(H, 0.03f, 0.08f, Times);
            Assert.That(Times.Count, Is.EqualTo(1));
            Assert.That(Times[0], Is.GreaterThan(0.9f).Or.LessThan(0.05f));
        }

        [Test]
        public void AccumulateWake_EmitsEverySpacing_CarriesRemainder()
        {
            float Acc = 0f;
            Assert.That(FootContactMath.AccumulateWake(ref Acc, 0.2f, 0.3f), Is.False);
            Assert.That(FootContactMath.AccumulateWake(ref Acc, 0.2f, 0.3f), Is.True, "0.4 ≥ 0.3");
            Assert.That(Acc, Is.EqualTo(0.1f).Within(1e-5f), "넘친 거리는 이어진다");
            Assert.That(FootContactMath.AccumulateWake(ref Acc, 5f, 0.3f), Is.True, "순간이동처럼 크게 움직여도 한 번");
            Assert.That(Acc, Is.LessThan(0.3f));
            Assert.That(FootContactMath.AccumulateWake(ref Acc, 1f, 0f), Is.False, "간격 0이면 끔");
        }

        [Test]
        public void FindContactTimes_FootBarelyMoves_ReturnsNone()
        {
            List<float> H = new List<float> { 0.1f, 0.11f, 0.12f, 0.11f, 0.1f, 0.1f };
            List<float> Times = new List<float>();
            FootContactMath.FindContactTimes(H, 0.03f, 0.08f, Times);
            Assert.That(Times, Is.Empty);
        }
    }
}
