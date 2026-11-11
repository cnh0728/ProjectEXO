using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Gameplay;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// [2026-11-10 추가] 블렌드 트리 발소리 중복 방지. AC_Player Locomotion의 실제 위상 불일치(앞 왼발 .36 / 앞왼45 왼발 .88)를
    /// 흉내 내어, 두 클립이 섞여도 한 주기에 발소리가 정확히 2번(왼·오른)이고 간격이 최소 간격 이상인지 본다.
    /// </summary>
    public sealed class FootstepGateTests
    {
        private const float CycleSeconds = 0.7f;
        private const float MinInterval = 0.12f;

        // (정규화 시각, 발) — 베이크 결과 그대로
        private static readonly (float Time, int Foot)[] ClipA = { (0.36f, 0), (0.84f, 1) }; // Run_Front
        private static readonly (float Time, int Foot)[] ClipB = { (0.33f, 1), (0.88f, 0) }; // RunStrafe_FrontL45

        private struct FEvent
        {
            public float Time;
            public int Clip;
        }

        /// <summary>WeightA(t)로 A 비중을 주고 3주기 동안 두 클립의 이벤트를 시간순으로 게이트에 넣는다. 받아들인 시각 목록을 돌려준다.</summary>
        private static List<float> Simulate(System.Func<float, float> WeightA, int Cycles = 3)
        {
            List<FEvent> Events = new List<FEvent>();
            for (int C = 0; C < Cycles; C++)
            {
                foreach ((float T, int _) in ClipA) Events.Add(new FEvent { Time = (C + T) * CycleSeconds, Clip = 0 });
                foreach ((float T, int _) in ClipB) Events.Add(new FEvent { Time = (C + T) * CycleSeconds, Clip = 1 });
            }

            Events.Sort((X, Y) => X.Time.CompareTo(Y.Time));
            FootstepGate Gate = new FootstepGate(MinInterval);
            List<float> Weights = new List<float>(2) { 0f, 0f };
            List<float> Accepted = new List<float>();
            foreach (FEvent E in Events)
            {
                float A = WeightA(E.Time);
                Weights[0] = A;
                Weights[1] = 1f - A;
                bool bDominant = FootstepGate.IndexOfDominant(Weights) == E.Clip;
                if (Gate.TryAccept(E.Time, bDominant)) Accepted.Add(E.Time);
            }

            return Accepted;
        }

        private static void AssertTwoPerCycleAndSpaced(List<float> Accepted, int Cycles)
        {
            Assert.That(Accepted.Count, Is.EqualTo(2 * Cycles), "주기당 발소리 2번 (왼·오른)");
            for (int I = 1; I < Accepted.Count; I++)
            {
                Assert.That(Accepted[I] - Accepted[I - 1], Is.GreaterThanOrEqualTo(MinInterval - 1e-5f), $"{I}번째 간격");
            }
        }

        [Test]
        public void TryAccept_EvenBlend_OneClipRhythmOnly()
        {
            AssertTwoPerCycleAndSpaced(Simulate(_ => 0.5f), 3);
        }

        [Test]
        public void TryAccept_SixtyForty_OneClipRhythmOnly()
        {
            AssertTwoPerCycleAndSpaced(Simulate(_ => 0.6f), 3);
            AssertTwoPerCycleAndSpaced(Simulate(_ => 0.4f), 3);
        }

        [Test]
        public void TryAccept_WeightCrossesOver_NoDoubleStepAtSwitch()
        {
            // A 비중이 1 → 0 으로 3주기에 걸쳐 넘어감 (대각선으로 방향을 틀 때). 주도 클립이 바뀌는 순간에도 겹친 발소리가 없어야 한다.
            List<float> Accepted = Simulate(T => 1f - T / (3f * CycleSeconds));
            for (int I = 1; I < Accepted.Count; I++)
            {
                Assert.That(Accepted[I] - Accepted[I - 1], Is.GreaterThanOrEqualTo(MinInterval - 1e-5f));
            }

            Assert.That(Accepted.Count, Is.InRange(5, 6), "주도 클립이 바뀔 때 많아야 한 걸음이 빠진다");
        }

        [Test]
        public void TryAccept_SingleClip_BothFeetPass()
        {
            AssertTwoPerCycleAndSpaced(Simulate(_ => 1f), 3);
        }

        [Test]
        public void TryAccept_OppositeFootTooSoon_Blocked()
        {
            FootstepGate Gate = new FootstepGate(MinInterval);
            Assert.That(Gate.TryAccept(1.00f, true), Is.True);
            Assert.That(Gate.TryAccept(1.05f, true), Is.False, "0.05s 뒤 반대 발");
            Assert.That(Gate.TryAccept(1.30f, true), Is.True);
            Assert.That(Gate.TryAccept(2.00f, false), Is.False, "주도 클립이 아님");
        }

        [Test]
        public void IndexOfDominant_TieAndEmpty()
        {
            Assert.That(FootstepGate.IndexOfDominant(new List<float> { 0.5f, 0.5f }), Is.EqualTo(0), "동률이면 앞쪽");
            Assert.That(FootstepGate.IndexOfDominant(new List<float> { 0.2f, 0.7f, 0.1f }), Is.EqualTo(1));
            Assert.That(FootstepGate.IndexOfDominant(new List<float>()), Is.EqualTo(-1));
        }
    }
}
