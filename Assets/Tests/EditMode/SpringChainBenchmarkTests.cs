using System.Diagnostics;
using NUnit.Framework;
using ProjectEXO.Gameplay;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// [2026-11-20 추가] 머리카락 흔들림 계산 비용 (DEC-039 방식으로 다시 잴 수 있게 남김).
    /// 조건: 미니보스 1과 같은 크기 — 체인 2개(질점 7·4), 캡슐 7개, 서브스텝 4, 반복 2. 에디터·EditMode, 1프레임 = 체인 2개 × 서브스텝 4.
    /// </summary>
    // [2026-11-20 변경] 이름 HairSpringBenchmarkTests → SpringChainBenchmarkTests (대상 타입 이름 변경에 맞춤)
    public sealed class SpringChainBenchmarkTests
    {
        [Test, Category("Benchmark")]
        public void Frame_MiniBossSize_Microseconds()
        {
            var BraidPos = new Vector3[7]; var BraidPrev = new Vector3[7]; var BraidTarget = new Vector3[7]; var BraidLen = new float[7];
            var TailPos = new Vector3[4]; var TailPrev = new Vector3[4]; var TailTarget = new Vector3[4]; var TailLen = new float[4];
            for (int I = 0; I < 7; I++) { BraidTarget[I] = BraidPos[I] = BraidPrev[I] = new Vector3(0f, 2f - 0.1f * I, -0.2f); BraidLen[I] = 0.1f; }
            for (int I = 0; I < 4; I++) { TailTarget[I] = TailPos[I] = TailPrev[I] = new Vector3(0f, 1.4f - 0.1f * I, -0.25f); TailLen[I] = 0.1f; }
            var CapStart = new Vector3[7]; var CapEnd = new Vector3[7]; var CapR0 = new float[7]; var CapR1 = new float[7];
            for (int C = 0; C < 7; C++) { CapStart[C] = new Vector3(0f, 1.0f + 0.15f * C, 0f); CapEnd[C] = CapStart[C] + Vector3.up * 0.2f; CapR0[C] = 0.15f; CapR1[C] = 0.2f; }

            const int Frames = 20000;
            for (int F = 0; F < 200; F++) RunFrame();   // 워밍업
            var Watch = Stopwatch.StartNew();
            for (int F = 0; F < Frames; F++) RunFrame();
            Watch.Stop();
            double MicrosecondsPerFrame = Watch.Elapsed.TotalMilliseconds * 1000.0 / Frames;
            TestContext.WriteLine($"HairSpring frame: {MicrosecondsPerFrame:F3} µs (2 chains, 7 capsules, 4 substeps, 2 iterations, {Frames} frames)");
            Assert.Less(MicrosecondsPerFrame, 200.0);

            void RunFrame()
            {
                for (int S = 0; S < 4; S++)
                {
                    SpringChainSolver.Step(BraidPos, BraidPrev, BraidTarget, BraidLen, 7, 0.05f, 0.12f, Vector3.down * 9.8f, 1f / 240f, 2, CapStart, CapEnd, CapR0, CapR1, 7);
                    SpringChainSolver.Step(TailPos, TailPrev, TailTarget, TailLen, 4, 0.05f, 0.12f, Vector3.down * 9.8f, 1f / 240f, 2, CapStart, CapEnd, CapR0, CapR1, 7);
                }
            }
        }

        /// <summary>
        /// [2026-11-20 추가] 한삼 흔들림 1프레임 비용. 조건: 체인 2개 × 질점 9(본 8 + 끝), 캡슐 5개, 서브스텝 4, 반복 2, 서브스텝마다 바닥 제한. 에디터·EditMode.
        /// </summary>
        [Test, Category("Benchmark")]
        public void Frame_MiniBossHansam_Microseconds()
        {
            const int Chains = 2, Points = 9, Capsules = 5;
            var Pos = new Vector3[Chains][]; var Prev = new Vector3[Chains][]; var Target = new Vector3[Chains][]; var Len = new float[Chains][];
            for (int C = 0; C < Chains; C++)
            {
                Pos[C] = new Vector3[Points]; Prev[C] = new Vector3[Points]; Target[C] = new Vector3[Points]; Len[C] = new float[Points];
                float Side = C == 0 ? -1f : 1f;
                for (int I = 0; I < Points; I++) { Target[C][I] = Pos[C][I] = Prev[C][I] = new Vector3(Side * 0.4f, 0.9f - 0.2f * I, 0f); Len[C][I] = 0.2f; }
            }
            var CapStart = new Vector3[Capsules]; var CapEnd = new Vector3[Capsules]; var CapR0 = new float[Capsules]; var CapR1 = new float[Capsules];
            for (int C = 0; C < Capsules; C++) { CapStart[C] = new Vector3(0f, 1.8f - 0.3f * C, 0f); CapEnd[C] = CapStart[C] + Vector3.down * 0.3f; CapR0[C] = 0.17f; CapR1[C] = 0.25f; }

            const int Frames = 20000;
            for (int F = 0; F < 200; F++) RunFrame();   // 워밍업
            var Watch = Stopwatch.StartNew();
            for (int F = 0; F < Frames; F++) RunFrame();
            Watch.Stop();
            double MicrosecondsPerFrame = Watch.Elapsed.TotalMilliseconds * 1000.0 / Frames;
            TestContext.WriteLine($"HansamSpring frame: {MicrosecondsPerFrame:F3} µs (2 chains x 9 points, 5 capsules, 4 substeps, 2 iterations, floor, {Frames} frames)");
            Assert.Less(MicrosecondsPerFrame, 300.0);

            void RunFrame()
            {
                for (int S = 0; S < 4; S++)
                    for (int C = 0; C < Chains; C++)
                    {
                        SpringChainSolver.Step(Pos[C], Prev[C], Target[C], Len[C], Points, 0.04f, 0.15f, Vector3.down * 9.8f, 1f / 240f, 2, CapStart, CapEnd, CapR0, CapR1, Capsules);
                        SpringChainSolver.ClampAboveFloor(Pos[C], Points, 0.02f);
                    }
            }
        }

        /// <summary>
        /// [2026-11-20 추가] 한삼 선분 충돌 켜기 전·후 비용 (같은 실행에서 둘 다 잰다). 조건: 체인 2개 × 질점 9, 캡슐 7개(현재 한삼 데이터와 같은 수),
        /// 서브스텝 4, 반복 2, 바닥 제한, 20000프레임, 에디터·EditMode. 캡슐은 체인과 겹치게 둬 밀어내기가 실제로 일어나게 한다.
        /// </summary>
        [Test, Category("Benchmark")]
        public void Frame_MiniBossHansam_SegmentCollision_OffVsOn_Microseconds()
        {
            const int Chains = 2, Points = 9, Capsules = 7, Frames = 20000;
            double Off = Measure(false, 0f, 0f, false), On = Measure(true, 0f, 0f, false);
            // [2026-11-20 추가] 속도 상한(8 m/s) 켠 비용도 같은 조건으로 잰다
            double OnCap = Measure(true, 8f, 0f, false);
            // [2026-11-20 추가] 현재 한삼 설정 = 선분 충돌 + 상한 8 + 펄럭임 30
            double OnCapFlutter = Measure(true, 8f, 30f, false);
            // [2026-11-20 추가] + 천 옵션(굽힘 0.3·끝 감쇠 ×2·시간 기준 감쇠·면 수직 저항 0.3) — 솔버 비용만 (비틀림 이어 넘기기는 컴포넌트 Apply라 별도)
            double OnCloth = Measure(true, 8f, 30f, true);
            TestContext.WriteLine($"Hansam segment collision: off {Off:F3} µs, on {On:F3} µs, x{On / Off:F2}, on + max speed 8 {OnCap:F3} µs, + flutter 30 {OnCapFlutter:F3} µs, + cloth options {OnCloth:F3} µs (2 chains x 9 points, 7 capsules, 4 substeps, 2 iterations, floor, {Frames} frames)");
            Assert.Less(On, 300.0);
            Assert.Less(OnCap, 300.0);
            Assert.Less(OnCapFlutter, 300.0);
            Assert.Less(OnCloth, 300.0);

            double Measure(bool bSegments, float MaxSpeed, float Flutter, bool bCloth)
            {
                // [2026-11-20 추가] 천 옵션 (폭 방향은 고정값 — 비용 측정용)
                var Widths = new Vector3[Points]; for (int I = 0; I < Points; I++) Widths[I] = Vector3.right;
                var Cloth = bCloth ? new FSpringClothParams(0.3f, 2f, 1f / 240f, 0.3f, Widths) : FSpringClothParams.Off;
                var Pos = new Vector3[Chains][]; var Prev = new Vector3[Chains][]; var Target = new Vector3[Chains][]; var Len = new float[Chains][];
                for (int C = 0; C < Chains; C++)
                {
                    Pos[C] = new Vector3[Points]; Prev[C] = new Vector3[Points]; Target[C] = new Vector3[Points]; Len[C] = new float[Points];
                    float Side = C == 0 ? -1f : 1f;
                    for (int I = 0; I < Points; I++) { Target[C][I] = Pos[C][I] = Prev[C][I] = new Vector3(Side * 0.3f, 1.1f - 0.2f * I, 0.05f); Len[C][I] = 0.2f; }
                }
                var CapStart = new Vector3[Capsules]; var CapEnd = new Vector3[Capsules]; var CapR0 = new float[Capsules]; var CapR1 = new float[Capsules];
                for (int C = 0; C < Capsules; C++)
                {
                    float X = C < 3 ? 0f : (C % 2 == 0 ? -0.15f : 0.15f);
                    CapStart[C] = new Vector3(X, 1.6f - 0.25f * C, 0f); CapEnd[C] = CapStart[C] + Vector3.down * 0.4f; CapR0[C] = 0.2f; CapR1[C] = 0.15f;
                }
                for (int F = 0; F < 200; F++) RunFrame();   // 워밍업
                var Watch = Stopwatch.StartNew();
                for (int F = 0; F < Frames; F++) RunFrame();
                Watch.Stop();
                return Watch.Elapsed.TotalMilliseconds * 1000.0 / Frames;

                void RunFrame()
                {
                    for (int S = 0; S < 4; S++)
                        for (int C = 0; C < Chains; C++)
                        {
                            SpringChainSolver.ApplyFlutter(Pos[C], Points, Flutter, 1.2f, 1f, S * (1f / 240f) + C * 0.37f, 1f / 240f); // [2026-11-20 추가] 0이면 바로 반환
                            SpringChainSolver.Step(Pos[C], Prev[C], Target[C], Len[C], Points, 0f, 0.15f, Vector3.down * 9.8f, 1f / 240f, 2, CapStart, CapEnd, CapR0, CapR1, Capsules, bSegments, MaxSpeed, Cloth); // [2026-11-20 변경] 속도 상한·천 옵션 인자
                            SpringChainSolver.ClampAboveFloor(Pos[C], Points, 0.02f);
                        }
                }
            }
        }

        /// <summary>
        /// [2026-11-20 추가] 치마 흔들림 1프레임 비용. 조건: 미니보스 1 치마와 같은 크기 — 체인 8개 × 질점 5(본 4 + 끝), 캡슐 5개,
        /// 서브스텝 4, 반복 3, 서브스텝마다 둘레 간격 유지 + 캡슐 재해결. 에디터·EditMode.
        /// </summary>
        [Test, Category("Benchmark")]
        public void Frame_MiniBossSkirt_Microseconds()
        {
            const int Chains = 8, Points = 5, Capsules = 5;
            var Pos = new Vector3[Chains][]; var Prev = new Vector3[Chains][]; var Target = new Vector3[Chains][]; var Len = new float[Chains][];
            for (int C = 0; C < Chains; C++)
            {
                Pos[C] = new Vector3[Points]; Prev[C] = new Vector3[Points]; Target[C] = new Vector3[Points]; Len[C] = new float[Points];
                float Angle = C * Mathf.PI * 2f / Chains;
                for (int I = 0; I < Points; I++)
                {
                    float Radius = 0.15f + 0.04f * I;
                    Target[C][I] = Pos[C][I] = Prev[C][I] = new Vector3(Mathf.Cos(Angle) * Radius, 1.58f - 0.28f * I, Mathf.Sin(Angle) * Radius);
                    Len[C][I] = 0.28f;
                }
            }
            var CapStart = new Vector3[Capsules]; var CapEnd = new Vector3[Capsules]; var CapR0 = new float[Capsules]; var CapR1 = new float[Capsules];
            for (int C = 0; C < Capsules; C++) { CapStart[C] = new Vector3(C % 2 == 0 ? -0.13f : 0.13f, 1.3f - 0.5f * (C / 2), 0f); CapEnd[C] = CapStart[C] + Vector3.down * 0.5f; CapR0[C] = 0.075f; CapR1[C] = 0.068f; }

            const int Frames = 20000;
            for (int F = 0; F < 200; F++) RunFrame();   // 워밍업
            var Watch = Stopwatch.StartNew();
            for (int F = 0; F < Frames; F++) RunFrame();
            Watch.Stop();
            double MicrosecondsPerFrame = Watch.Elapsed.TotalMilliseconds * 1000.0 / Frames;
            TestContext.WriteLine($"SkirtSpring frame: {MicrosecondsPerFrame:F3} µs (8 chains x 5 points, 5 capsules, 4 substeps, 3 iterations, ring link, {Frames} frames)");
            Assert.Less(MicrosecondsPerFrame, 400.0);

            void RunFrame()
            {
                for (int S = 0; S < 4; S++)
                {
                    for (int C = 0; C < Chains; C++)
                        SpringChainSolver.Step(Pos[C], Prev[C], Target[C], Len[C], Points, 0.12f, 0.25f, Vector3.down * 9.8f, 1f / 240f, 3, CapStart, CapEnd, CapR0, CapR1, Capsules);
                    for (int C = 0; C < Chains; C++)
                    {
                        int N = (C + 1) % Chains;
                        for (int I = 1; I < Points; I++)
                            SpringChainSolver.KeepDistance(ref Pos[C][I], ref Pos[N][I], (Target[N][I] - Target[C][I]).magnitude, 0.5f);
                    }
                    for (int C = 0; C < Chains; C++) SpringChainSolver.ResolveCapsules(Pos[C], Points, CapStart, CapEnd, CapR0, CapR1, Capsules);
                }
            }
        }
    }
}
