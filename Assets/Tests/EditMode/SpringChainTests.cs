using System;
using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class SpringChainTests
    {
        private const string DataPath = "Assets/Data/Feedback/DA_HairSpring_MiniBoss01.asset";
        private const string ModelPath = "Assets/Art/Characters/MiniBoss_01/Models/SK_MiniBoss01.fbx";


        [Test]
        public void PushOutOfCapsule_InsideSphere_MovesToSurface()
        {
            Vector3 Result = SpringChainSolver.PushOutOfCapsule(new Vector3(0.1f, 0f, 0f), Vector3.zero, Vector3.zero, 0.5f, 0.5f);
            Assert.AreEqual(0.5f, Result.magnitude, 1e-5f);
            Assert.Greater(Result.x, 0f);
        }

        [Test]
        public void PushOutOfCapsule_TaperedMiddle_UsesInterpolatedRadius()
        {
            Vector3 Result = SpringChainSolver.PushOutOfCapsule(new Vector3(0.05f, 0.5f, 0f), Vector3.zero, Vector3.up, 0.2f, 0.4f);
            Assert.AreEqual(0.3f, Result.x, 1e-5f);
            Assert.AreEqual(0.5f, Result.y, 1e-5f);
        }

        [Test]
        public void PushOutOfCapsule_Outside_Unchanged()
        {
            Vector3 Point = new Vector3(2f, 0.5f, 0f);
            Assert.AreEqual(Point, SpringChainSolver.PushOutOfCapsule(Point, Vector3.zero, Vector3.up, 0.2f, 0.4f));
        }

        private static void MakeChain(int Count, out Vector3[] Pos, out Vector3[] Prev, out Vector3[] Target, out float[] Lengths)
        {
            Pos = new Vector3[Count]; Prev = new Vector3[Count]; Target = new Vector3[Count]; Lengths = new float[Count];
            for (int I = 0; I < Count; I++)
            {
                Target[I] = new Vector3(0f, -0.1f * I, 0.3f);
                Pos[I] = Target[I]; Prev[I] = Target[I];
                if (I > 0) Lengths[I] = 0.1f;
            }
        }

        [Test]
        public void Step_KeepsSegmentLengths_AndStaysOutsideCapsule()
        {
            MakeChain(7, out var Pos, out var Prev, out var Target, out var Lengths);
            var CapStart = new[] { new Vector3(0f, -0.2f, 0.25f) };
            var CapEnd = new[] { new Vector3(0f, -0.6f, 0.25f) };
            var CapR0 = new[] { 0.1f };
            var CapR1 = new[] { 0.15f };
            for (int Frame = 0; Frame < 120; Frame++)
            {
                Vector3 Offset = new Vector3(Mathf.Sin(Frame * 0.2f) * 0.2f, 0f, 0f);
                for (int I = 0; I < 7; I++) Target[I] = new Vector3(0f, -0.1f * I, 0.3f) + Offset;
                SpringChainSolver.Step(Pos, Prev, Target, Lengths, 7, 0.05f, 0.12f, new Vector3(0f, -9.8f, 0f), 1f / 240f, 2,
                    CapStart, CapEnd, CapR0, CapR1, 1);
            }
            for (int I = 1; I < 7; I++)
            {
                Assert.AreEqual(0.1f, (Pos[I] - Pos[I - 1]).magnitude, 0.01f, $"질점 {I} 길이");
                Vector3 Pushed = SpringChainSolver.PushOutOfCapsule(Pos[I], CapStart[0], CapEnd[0], CapR0[0], CapR1[0]);
                Assert.Less((Pushed - Pos[I]).magnitude, 1e-4f, $"질점 {I}가 캡슐 안");
            }
        }

        [Test]
        public void Step_DoesNotAllocate()
        {
            MakeChain(7, out var Pos, out var Prev, out var Target, out var Lengths);
            var CapStart = new Vector3[7]; var CapEnd = new Vector3[7]; var CapR0 = new float[7]; var CapR1 = new float[7];
            SpringChainSolver.Step(Pos, Prev, Target, Lengths, 7, 0.05f, 0.12f, Vector3.down, 0.004f, 2, CapStart, CapEnd, CapR0, CapR1, 7);
            long Before = GC.GetAllocatedBytesForCurrentThread();
            for (int I = 0; I < 1000; I++)
                SpringChainSolver.Step(Pos, Prev, Target, Lengths, 7, 0.05f, 0.12f, Vector3.down, 0.004f, 2, CapStart, CapEnd, CapR0, CapR1, 7);
            Assert.AreEqual(0, GC.GetAllocatedBytesForCurrentThread() - Before);
        }


        private static float SegmentAxisGap(Vector3 A, Vector3 B, Vector3 CapStart, Vector3 CapEnd, float Radius)
        {
            SpringChainSolver.ClosestPointsSegmentSegment(A, B, CapStart, CapEnd, out float S, out float T);
            return ((A + (B - A) * S) - (CapStart + (CapEnd - CapStart) * T)).magnitude - Radius;
        }

        private static void MakeStraddle(out Vector3[] Pos, out Vector3[] Prev, out Vector3[] Target, out float[] Lengths,
            out Vector3[] CapStart, out Vector3[] CapEnd, out float[] CapR0, out float[] CapR1)
        {
            Pos = new Vector3[3]; Prev = new Vector3[3]; Target = new Vector3[3]; Lengths = new[] { 0f, 0.3f, 0.3f };
            for (int I = 0; I < 3; I++) Pos[I] = Prev[I] = Target[I] = new Vector3(0f, -0.3f * I, 0.01f);
            CapStart = new[] { new Vector3(-0.5f, -0.45f, 0f) }; CapEnd = new[] { new Vector3(0.5f, -0.45f, 0f) };
            CapR0 = new[] { 0.05f }; CapR1 = new[] { 0.05f };
        }

        [Test]
        public void Step_SegmentCollisionOff_SegmentCrossesThinCapsule()
        {
            MakeStraddle(out var Pos, out var Prev, out var Target, out var Lengths, out var CS, out var CE, out var R0, out var R1);
            for (int F = 0; F < 30; F++)
                SpringChainSolver.Step(Pos, Prev, Target, Lengths, 3, 0f, 0.1f, new Vector3(0f, -9.8f, 0f), 1f / 240f, 2, CS, CE, R0, R1, 1, false);
            Assert.Less(SegmentAxisGap(Pos[1], Pos[2], CS[0], CE[0], R0[0]), 0f);
        }

        [Test]
        public void Step_SegmentCollisionOn_SegmentStaysOutsideThinCapsule()
        {
            MakeStraddle(out var Pos, out var Prev, out var Target, out var Lengths, out var CS, out var CE, out var R0, out var R1);
            for (int F = 0; F < 30; F++)
                SpringChainSolver.Step(Pos, Prev, Target, Lengths, 3, 0f, 0.1f, new Vector3(0f, -9.8f, 0f), 1f / 240f, 2, CS, CE, R0, R1, 1, true);
            for (int I = 1; I < 3; I++)
                Assert.GreaterOrEqual(SegmentAxisGap(Pos[I - 1], Pos[I], CS[0], CE[0], R0[0]), -0.005f, $"선분 {I - 1}-{I}");
            Assert.AreEqual(Target[0], Pos[0], "뿌리는 고정");
        }

        [Test]
        public void ResolveSegmentCapsules_SegmentThroughAxis_PushedPerpendicular_RootFixed()
        {
            var Pos = new[] { new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f) };
            var CS = new[] { new Vector3(0f, -1f, 0f) }; var CE = new[] { new Vector3(0f, 1f, 0f) };
            var R = new[] { 0.1f };
            Vector3 Root = Pos[0];
            for (int I = 0; I < 4; I++) SpringChainSolver.ResolveSegmentCapsules(Pos, 2, CS, CE, R, R, 1);
            Assert.AreEqual(Root, Pos[0], "뿌리는 고정");
            Assert.GreaterOrEqual(SegmentAxisGap(Pos[0], Pos[1], CS[0], CE[0], R[0]), -0.002f);
            Assert.AreEqual(0f, Pos[1].y, 1e-5f, "축 방향(위·아래)으로 밀지 않는다");
        }

        [Test]
        public void ResolveSegmentCapsules_RootInsideCapsule_Unchanged()
        {
            var Pos = new[] { new Vector3(0.05f, 0f, 0f), new Vector3(0.5f, 0f, 0.02f) };
            var CS = new[] { new Vector3(0f, -1f, 0f) }; var CE = new[] { new Vector3(0f, 1f, 0f) };
            var R = new[] { 0.1f };
            Vector3 Tip = Pos[1];
            SpringChainSolver.ResolveSegmentCapsules(Pos, 2, CS, CE, R, R, 1);
            Assert.AreEqual(Tip, Pos[1]);
        }

        [Test]
        public void ResolveSegmentCapsules_WithPrev_PreservesVelocity()
        {
            var Pos = new[] { new Vector3(-1f, 0.5f, 0.05f), new Vector3(-0.4f, 0f, 0.05f), new Vector3(0.4f, 0f, 0.05f) };
            var Velocity = new Vector3(0.01f, -0.02f, 0.003f);
            var Prev = new Vector3[3]; for (int I = 0; I < 3; I++) Prev[I] = Pos[I] - Velocity;
            var CS = new[] { new Vector3(0f, -1f, 0f) }; var CE = new[] { new Vector3(0f, 1f, 0f) };
            var R = new[] { 0.2f };
            Vector3 Before1 = Pos[1], Before2 = Pos[2];
            SpringChainSolver.ResolveSegmentCapsules(Pos, Prev, 3, CS, CE, R, R, 1);
            Assert.Greater((Pos[1] - Before1).magnitude + (Pos[2] - Before2).magnitude, 0.01f, "선분이 밀려야 한다");
            for (int I = 0; I < 3; I++)
            {
                Vector3 After = Pos[I] - Prev[I];
                Assert.Less((After - Velocity).magnitude, 1e-5f, $"질점 {I} 속도 유지");
            }
        }

        [Test]
        public void Step_MaxSpeed_ClampsInertialStep()
        {
            const float Dt = 0.01f;
            var Pos = new[] { Vector3.zero, new Vector3(0f, -1f, 0f) };
            var Prev = new[] { Vector3.zero, new Vector3(-0.1f, -1f, 0f) };
            var Target = new[] { Vector3.zero, new Vector3(0f, -1f, 0f) };
            var Lengths = new[] { 0f, 1f };
            var Empty3 = Array.Empty<Vector3>(); var Empty1 = Array.Empty<float>();
            SpringChainSolver.Step(Pos, Prev, Target, Lengths, 2, 0f, 0f, Vector3.zero, Dt, 0, Empty3, Empty3, Empty1, Empty1, 0, false, 5f);
            Vector3 Moved = Pos[1] - Prev[1];
            Assert.AreEqual(5f * Dt, Moved.magnitude, 1e-5f, "5 m/s로 잘림");
            Assert.Greater(Moved.x, 0f, "방향 유지");
            Assert.AreEqual(0f, Moved.y, 1e-6f);
        }

        [Test]
        public void Step_MaxSpeedZero_SameAsWithout()
        {
            MakeChain(7, out var PosA, out var PrevA, out var Target, out var Lengths);
            MakeChain(7, out var PosB, out var PrevB, out _, out _);
            for (int I = 1; I < 7; I++) { PrevA[I] -= new Vector3(0.05f * I, 0f, 0f); PrevB[I] = PrevA[I]; }
            var Empty3 = Array.Empty<Vector3>(); var Empty1 = Array.Empty<float>();
            SpringChainSolver.Step(PosA, PrevA, Target, Lengths, 7, 0.05f, 0.12f, Vector3.down, 0.004f, 2, Empty3, Empty3, Empty1, Empty1, 0, false);
            SpringChainSolver.Step(PosB, PrevB, Target, Lengths, 7, 0.05f, 0.12f, Vector3.down, 0.004f, 2, Empty3, Empty3, Empty1, Empty1, 0, false, 0f);
            for (int I = 0; I < 7; I++) { Assert.AreEqual(PosA[I], PosB[I]); Assert.AreEqual(PrevA[I], PrevB[I]); }
        }

        [Test]
        public void ApplyFlutter_PushesPerpendicular_GrowsTowardTip_RootFixed()
        {
            var Pos = new Vector3[5]; for (int I = 0; I < 5; I++) Pos[I] = new Vector3(0.3f * I, 0f, 0f);
            var Before = (Vector3[])Pos.Clone();
            SpringChainSolver.ApplyFlutter(Pos, 5, 10f, 1f, 0f, 0.25f, 0.01f);
            Assert.AreEqual(Before[0], Pos[0], "뿌리 고정");
            float Prev = 0f;
            for (int I = 1; I < 5; I++)
            {
                Vector3 Moved = Pos[I] - Before[I];
                Assert.AreEqual(0f, Moved.x, Moved.magnitude * 0.01f, $"질점 {I}: 마디 방향(x)으로는 거의 밀지 않는다");
                Assert.Greater(Moved.magnitude, Prev, $"질점 {I}: 끝으로 갈수록 크다");
                Prev = Moved.magnitude;
            }
            Assert.AreEqual(10f * 0.01f * 0.01f, Prev, 1e-6f, "끝 = Accel × dt²");
        }

        [Test]
        public void ApplyFlutter_ZeroAccel_Unchanged()
        {
            MakeChain(7, out var Pos, out _, out _, out _);
            var Before = (Vector3[])Pos.Clone();
            SpringChainSolver.ApplyFlutter(Pos, 7, 0f, 1.2f, 1f, 3.3f, 0.004f);
            for (int I = 0; I < 7; I++) Assert.AreEqual(Before[I], Pos[I]);
        }


        [Test]
        public void StripWidths_UsesNeighborDifference_KeepsSign()
        {
            var Top = new[] { Vector3.zero, new Vector3(0f, 0.2f, 0f), new Vector3(1f, 0.2f, 0f) };
            var Bottom = new[] { Vector3.zero, new Vector3(0f, -0.2f, 0f), new Vector3(1f, -0.2f, 0f) };
            var Out = new[] { Vector3.zero, Vector3.up, Vector3.up };
            SpringChainSolver.StripWidths(Top, Bottom, Out, 3);
            Assert.AreEqual(Vector3.up, Out[1]);
            Assert.AreEqual(Vector3.up, Out[2]);
            Assert.AreEqual(Out[1], Out[0], "질점 0 = 질점 1");
        }

        [Test]
        public void Step_CollisionStartIndex_SkipsRootSideParticles()
        {
            var Pos = new[] { Vector3.zero, new Vector3(0f, -0.1f, 0f), new Vector3(0f, -0.2f, 0f) };
            var Prev = (Vector3[])Pos.Clone(); var Target = (Vector3[])Pos.Clone(); var Lengths = new[] { 0f, 0.1f, 0.1f };
            var CapS = new[] { new Vector3(-1f, -0.15f, 0f) }; var CapE = new[] { new Vector3(1f, -0.15f, 0f) }; var CapR = new[] { 0.3f };
            SpringChainSolver.Step(Pos, Prev, Target, Lengths, 3, 0f, 0f, Vector3.zero, 0.01f, 1, CapS, CapE, CapR, CapR, 1, false, 0f,
                new FSpringClothParams(0f, 1f, 0f, 0f, null, 2));
            Assert.AreEqual(-0.1f, Pos[1].y, 1e-5f, "질점 1은 충돌 제외 → 길이 제약만");
            Assert.Greater(Mathf.Abs(Pos[2].y + 0.15f), 0.29f, "질점 2는 캡슐 밖으로 밀림");
        }

        [Test]
        public void Step_ClothNeutralValues_SameAsOff()
        {
            MakeChain(7, out var PosA, out var PrevA, out var Target, out var Lengths);
            MakeChain(7, out var PosB, out var PrevB, out _, out _);
            for (int I = 1; I < 7; I++) { PrevA[I] -= new Vector3(0.05f * I, 0.01f, 0.02f); PrevB[I] = PrevA[I]; }
            var Widths = new Vector3[7]; for (int I = 0; I < 7; I++) Widths[I] = Vector3.forward;
            var Empty3 = Array.Empty<Vector3>(); var Empty1 = Array.Empty<float>();
            HairStep(PosA, PrevA, Target, Lengths, FSpringClothParams.Off);
            HairStep(PosB, PrevB, Target, Lengths, new FSpringClothParams(0f, 1f, 0f, 0f, Widths));
            for (int I = 0; I < 7; I++) { Assert.AreEqual(PosA[I], PosB[I]); Assert.AreEqual(PrevA[I], PrevB[I]); }

            void HairStep(Vector3[] P, Vector3[] Pr, Vector3[] T, float[] L, FSpringClothParams Cloth) =>
                SpringChainSolver.Step(P, Pr, T, L, 7, 0.05f, 0.12f, Vector3.down, 0.004f, 2, Empty3, Empty3, Empty1, Empty1, 0, false, 8f, Cloth);
        }

        [Test]
        public void ApplyBend_MovesMiddleTowardMidpoint_EndsFixed()
        {
            var Target = new[] { Vector3.zero, new Vector3(0f, -1f, 0f), new Vector3(0f, -2f, 0f) };
            var Pos = new[] { Vector3.zero, new Vector3(0.6f, -1f, 0f), new Vector3(0f, -2f, 0f) };
            SpringChainSolver.ApplyBend(Pos, Target, 3, 0.5f);
            Assert.AreEqual(Vector3.zero, Pos[0], "뿌리 고정");
            Assert.AreEqual(new Vector3(0f, -2f, 0f), Pos[2], "끝 질점 그대로");
            Assert.AreEqual(0.3f, Pos[1].x, 1e-5f, "가운데가 중점 쪽으로 절반");

            var Bowed = new[] { Vector3.zero, new Vector3(0.2f, -1f, 0f), new Vector3(0f, -2f, 0f) };
            Pos = new[] { Vector3.zero, new Vector3(0.2f, -1f, 0f), new Vector3(0f, -2f, 0f) };
            SpringChainSolver.ApplyBend(Pos, Bowed, 3, 1f);
            Assert.AreEqual(0.2f, Pos[1].x, 1e-5f, "포즈의 휨만큼은 남긴다");
        }

        [Test]
        public void Step_Bend_HangingChain_DoesNotCurlUp()
        {
            const int N = 13; const float Seg = 0.14f;
            var Target = new Vector3[N]; var Lengths = new float[N];
            for (int I = 0; I < N; I++) { Target[I] = new Vector3(Seg * I, 1.1f, 0f); Lengths[I] = I == 0 ? 0f : Seg; }
            var Pos = (Vector3[])Target.Clone(); var Prev = (Vector3[])Target.Clone();
            var E3 = Array.Empty<Vector3>(); var E1 = Array.Empty<float>();
            var Cloth = new FSpringClothParams(0.3f, 1f, 0f, 0f, null);
            for (int F = 0; F < 180 * 4; F++)
            {
                SpringChainSolver.Step(Pos, Prev, Target, Lengths, N, 0f, 0.08f, new Vector3(0f, -4.9f, 0f), 1f / 240f, 2, E3, E3, E1, E1, 0, false, 8f, Cloth);
                SpringChainSolver.ClampAboveFloor(Pos, N, 0.02f);
            }
            float Straight = Seg * (N - 1);
            Assert.Less(Pos[N - 1].y, Pos[0].y - 0.5f, "끝이 뿌리보다 충분히 아래");
            Assert.Greater((Pos[N - 1] - Pos[0]).magnitude, Straight * 0.6f, "말리지 않음 (뿌리→끝이 펼친 길이의 60% 이상)");
            for (int I = 1; I < N; I++) Assert.AreEqual(Seg, (Pos[I] - Pos[I - 1]).magnitude, Seg * 0.1f, $"마디 {I} 길이 유지");
        }

        [Test]
        public void Step_TimeBasedDamping_MatchesAtReference_SquaresAtDoubleStep()
        {
            const float D = 0.2f, Ref = 0.01f;
            Assert.AreEqual(1f - D, MovedAfterOneStep(Ref, new FSpringClothParams(0f, 1f, Ref, 0f, null)) / 0.1f, 1e-4f);
            Assert.AreEqual((1f - D) * (1f - D), MovedAfterOneStep(2f * Ref, new FSpringClothParams(0f, 1f, Ref, 0f, null)) / 0.1f, 1e-4f);
            Assert.AreEqual(1f - D, MovedAfterOneStep(2f * Ref, FSpringClothParams.Off) / 0.1f, 1e-4f, "끄면 서브스텝 길이와 무관하게 1 − D");

            float MovedAfterOneStep(float Dt, FSpringClothParams Cloth)
            {
                var Pos = new[] { Vector3.zero, new Vector3(0f, -1f, 0f) };
                var Prev = new[] { Vector3.zero, new Vector3(-0.1f, -1f, 0f) };
                var Target = (Vector3[])Pos.Clone(); var Lengths = new[] { 0f, 1f };
                var E3 = Array.Empty<Vector3>(); var E1 = Array.Empty<float>();
                SpringChainSolver.Step(Pos, Prev, Target, Lengths, 2, 0f, D, Vector3.zero, Dt, 0, E3, E3, E1, E1, 0, false, 0f, Cloth);
                return (Pos[1] - Prev[1]).x;
            }
        }

        [Test]
        public void Step_TipDampingScale_TipDampsMoreThanMiddle()
        {
            const float D = 0.1f;
            var Pos = new Vector3[3]; var Prev = new Vector3[3];
            for (int I = 0; I < 3; I++) { Pos[I] = new Vector3(0f, -I, 0f); Prev[I] = Pos[I] - (I > 0 ? new Vector3(0.1f, 0f, 0f) : Vector3.zero); }
            var Target = (Vector3[])Pos.Clone(); var Lengths = new[] { 0f, 1f, 1f };
            var E3 = Array.Empty<Vector3>(); var E1 = Array.Empty<float>();
            SpringChainSolver.Step(Pos, Prev, Target, Lengths, 3, 0f, D, Vector3.zero, 0.01f, 0, E3, E3, E1, E1, 0, false, 0f,
                new FSpringClothParams(0f, 3f, 0f, 0f, null));
            Assert.AreEqual(1f - D * 2f, (Pos[1] - Prev[1]).x / 0.1f, 1e-4f, "가운데 = Lerp(1, 3, 0.5) = 2배");
            Assert.AreEqual(1f - D * 3f, (Pos[2] - Prev[2]).x / 0.1f, 1e-4f, "끝 = 3배");
        }

        [Test]
        public void Step_NormalDamping_DampsOnlyAcrossClothPlane()
        {
            const float D = 0.1f, N = 0.5f;
            var Pos = new[] { Vector3.zero, new Vector3(0f, -1f, 0f) };
            var Prev = new[] { Vector3.zero, new Vector3(-0.1f, -1f, -0.1f) };
            var Target = (Vector3[])Pos.Clone(); var Lengths = new[] { 0f, 1f };
            var Widths = new[] { Vector3.right, Vector3.right };
            var E3 = Array.Empty<Vector3>(); var E1 = Array.Empty<float>();
            SpringChainSolver.Step(Pos, Prev, Target, Lengths, 2, 0f, D, Vector3.zero, 0.01f, 0, E3, E3, E1, E1, 0, false, 0f,
                new FSpringClothParams(0f, 1f, 0f, N, Widths));
            Vector3 Moved = Pos[1] - Prev[1];
            Assert.AreEqual(0.1f * (1f - D), Moved.x, 1e-5f, "면 방향: Damping만");
            Assert.AreEqual(0.1f * (1f - D) * (1f - N), Moved.z, 1e-5f, "법선 방향: Damping × NormalDamping");
        }

        [Test]
        public void TransportWidth_ProjectsPerpendicular_UsesFallbackWhenParallel()
        {
            Vector3 Width = new Vector3(1f, 1f, 0f);
            Assert.IsTrue(SpringChainSolver.TransportWidth(Vector3.down, ref Width, Vector3.forward));
            Assert.AreEqual(Vector3.right, Width, "y 성분이 빠지고 단위 벡터");
            Width = Vector3.up;
            Assert.IsTrue(SpringChainSolver.TransportWidth(Vector3.down, ref Width, new Vector3(0f, 0.3f, 2f)));
            Assert.AreEqual(Vector3.forward, Width, "대체값을 투영");
            Width = Vector3.up;
            Assert.IsFalse(SpringChainSolver.TransportWidth(Vector3.down, ref Width, Vector3.up), "둘 다 나란하면 실패");
        }

        [Test]
        public void Step_ClothOptionsOn_DoesNotAllocate()
        {
            MakeChain(9, out var Pos, out var Prev, out var Target, out var Lengths);
            var Widths = new Vector3[9]; for (int I = 0; I < 9; I++) Widths[I] = Vector3.right;
            var Cloth = new FSpringClothParams(0.3f, 2f, 1f / 240f, 0.3f, Widths);
            var E3 = Array.Empty<Vector3>(); var E1 = Array.Empty<float>();
            SpringChainSolver.Step(Pos, Prev, Target, Lengths, 9, 0f, 0.08f, Vector3.down, 0.004f, 2, E3, E3, E1, E1, 0, false, 8f, Cloth);
            long Before = GC.GetAllocatedBytesForCurrentThread();
            for (int I = 0; I < 1000; I++)
                SpringChainSolver.Step(Pos, Prev, Target, Lengths, 9, 0f, 0.08f, Vector3.down, 0.004f, 2, E3, E3, E1, E1, 0, false, 8f, Cloth);
            Assert.AreEqual(0, GC.GetAllocatedBytesForCurrentThread() - Before);
        }

        [Test]
        public void Step_SegmentCollisionOn_DoesNotAllocate()
        {
            MakeChain(7, out var Pos, out var Prev, out var Target, out var Lengths);
            var CapStart = new Vector3[7]; var CapEnd = new Vector3[7]; var CapR0 = new float[7]; var CapR1 = new float[7];
            for (int C = 0; C < 7; C++) { CapStart[C] = new Vector3(0f, -0.1f * C, 0.25f); CapEnd[C] = CapStart[C] + Vector3.right; CapR0[C] = CapR1[C] = 0.08f; }
            SpringChainSolver.Step(Pos, Prev, Target, Lengths, 7, 0.05f, 0.12f, Vector3.down, 0.004f, 2, CapStart, CapEnd, CapR0, CapR1, 7, true);
            long Before = GC.GetAllocatedBytesForCurrentThread();
            for (int I = 0; I < 1000; I++)
                SpringChainSolver.Step(Pos, Prev, Target, Lengths, 7, 0.05f, 0.12f, Vector3.down, 0.004f, 2, CapStart, CapEnd, CapR0, CapR1, 7, true);
            Assert.AreEqual(0, GC.GetAllocatedBytesForCurrentThread() - Before);
        }


        [Test]
        public void MiniBossData_ValuesAreValid()
        {
            var Data = AssetDatabase.LoadAssetAtPath<SpringChainData>(DataPath);
            Assert.IsNotNull(Data, DataPath);
            FSpringChainConfig Config = Data.Config;
            Assert.That(Config.Stiffness, Is.InRange(0f, 1f));
            Assert.That(Config.Damping, Is.InRange(0f, 1f));
            Assert.GreaterOrEqual(Config.Substeps, 1);
            Assert.GreaterOrEqual(Config.ConstraintIterations, 1);
            Assert.Greater(Config.MaxFrameSeconds, 0f);
            Assert.That(Config.MaxParticleSpeed, Is.InRange(1f, 12f), "머리 속도 상한 — 컷씬 관절 꺾임 때 채찍질 방지 (DEC-090 변경, 이전 0)");
            Assert.AreEqual(0f, Config.FlutterAccel, "머리는 펄럭임을 쓰지 않는다 (2026-11-20, 기존 동작 유지)");
            AssertClothOptionsOff(Config, "머리");
            Assert.IsNotEmpty(Config.Capsules);
            foreach (FSpringCollisionCapsule Capsule in Config.Capsules)
            {
                Assert.Greater(Capsule.RadiusStartRatio, 0f, Capsule.Note);
                Assert.Greater(Capsule.RadiusEndRatio, 0f, Capsule.Note);
                Assert.GreaterOrEqual(Capsule.Extend, 0f, Capsule.Note);
                Assert.Less((int)Capsule.StartBone, (int)HumanBodyBones.LastBone, Capsule.Note);
                if (Capsule.bHasEnd) Assert.Less((int)Capsule.EndBone, (int)HumanBodyBones.LastBone, Capsule.Note);
            }
        }

        [Test]
        public void MiniBossModel_HasCapsuleBones_AndHairChains()
        {
            var Data = AssetDatabase.LoadAssetAtPath<SpringChainData>(DataPath);
            var Model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            Assert.IsNotNull(Data, DataPath);
            Assert.IsNotNull(Model, ModelPath);
            var Instance = UnityEngine.Object.Instantiate(Model);
            try
            {
                var Anim = Instance.GetComponent<Animator>();
                Assert.IsNotNull(Anim, "Animator");
                Assert.IsTrue(Anim.isHuman, "Humanoid 아바타");
                Assert.IsNotNull(Anim.GetBoneTransform(HumanBodyBones.Hips), "Hips");
                Assert.IsNotNull(Anim.GetBoneTransform(HumanBodyBones.Head), "Head");
                foreach (FSpringCollisionCapsule Capsule in Data.Config.Capsules)
                {
                    Assert.IsNotNull(Anim.GetBoneTransform(Capsule.StartBone), $"{Capsule.Note}: {Capsule.StartBone}");
                    if (Capsule.bHasEnd) Assert.IsNotNull(Anim.GetBoneTransform(Capsule.EndBone), $"{Capsule.Note}: {Capsule.EndBone}");
                }
                AssertChain(Instance.transform, "Hair_Braid_", 6, "Head");
                AssertChain(Instance.transform, "Hair_Daenggi_", 3, "Hair_Braid_06");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(Instance);
            }
        }


        private const string SkirtDataPath = "Assets/Data/Feedback/DA_SkirtSpring_MiniBoss01.asset";
        private const string TestPrefabPath = "Assets/Art/Characters/MiniBoss_01/_Test/PF_MiniBoss01_SpringTest.prefab";
        private static readonly string[] SkirtDirections = { "F", "FL", "L", "BL", "B", "BR", "R", "FR" };
        private const int SkirtBonesPerChain = 4;

        [Test]
        public void KeepDistance_TooFar_MovesBothHalfwayTowardRest()
        {
            Vector3 A = Vector3.zero, B = new Vector3(2f, 0f, 0f);
            SpringChainSolver.KeepDistance(ref A, ref B, 1f, 1f);
            Assert.AreEqual(0.5f, A.x, 1e-5f);
            Assert.AreEqual(1.5f, B.x, 1e-5f);
        }

        [Test]
        public void KeepDistance_ZeroStrength_Unchanged()
        {
            Vector3 A = Vector3.zero, B = new Vector3(2f, 0f, 0f);
            SpringChainSolver.KeepDistance(ref A, ref B, 1f, 0f);
            Assert.AreEqual(Vector3.zero, A);
            Assert.AreEqual(new Vector3(2f, 0f, 0f), B);
        }

        [Test]
        public void SkirtData_ValuesAreValid()
        {
            var Data = AssetDatabase.LoadAssetAtPath<SpringChainData>(SkirtDataPath);
            Assert.IsNotNull(Data, SkirtDataPath);
            FSpringChainConfig Config = Data.Config;
            Assert.That(Config.RingLinkStiffness, Is.InRange(0.0001f, 1f), "치마는 둘레 간격 유지를 켠다");
            Assert.AreEqual(0f, Config.MaxParticleSpeed, "치마는 속도 상한을 쓰지 않는다 (2026-11-20, 기존 동작 유지)");
            Assert.AreEqual(0f, Config.FlutterAccel, "치마는 펄럭임을 쓰지 않는다 (2026-11-20, 기존 동작 유지)");
            AssertClothOptionsOff(Config, "치마");
            Assert.That(Config.Stiffness, Is.InRange(0f, 1f));
            Assert.That(Config.Damping, Is.InRange(0f, 1f));
            Assert.IsNotEmpty(Config.Capsules);
            foreach (FSpringCollisionCapsule Capsule in Config.Capsules)
            {
                Assert.Greater(Capsule.RadiusStartRatio, 0f, Capsule.Note);
                Assert.Greater(Capsule.RadiusEndRatio, 0f, Capsule.Note);
            }
        }

        private static void AssertClothOptionsOff(FSpringChainConfig Config, string Label)
        {
            Assert.AreEqual(0f, Config.BendStiffness, $"{Label}: 굽힘 끔");
            Assert.IsFalse(Config.bTransportTwist, $"{Label}: 비틀림 이어 넘기기 끔");
            Assert.AreEqual(0f, Config.NormalDamping, $"{Label}: 면 수직 저항 끔");
            Assert.AreEqual(1f, Config.TipDampingScale, $"{Label}: 끝 감쇠 배율 끔(1)");
            Assert.AreEqual(0f, Config.DampingReferenceSeconds, $"{Label}: 시간 기준 감쇠 끔");
        }

        [Test]
        public void MiniBossModel_HasSkirtChains_UnderHips()
        {
            var Model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var Instance = UnityEngine.Object.Instantiate(Model);
            try
            {
                string HipsName = Instance.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Hips).name;
                foreach (string Direction in SkirtDirections)
                    AssertChain(Instance.transform, $"Skirt_{Direction}_", SkirtBonesPerChain, HipsName);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(Instance);
            }
        }

        [Test]
        public void SkirtRestPose_ParticlesOutsideCapsules()
        {
            var Data = AssetDatabase.LoadAssetAtPath<SpringChainData>(SkirtDataPath);
            var Model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var Instance = UnityEngine.Object.Instantiate(Model);
            try
            {
                var Anim = Instance.GetComponent<Animator>();
                float Torso = Vector3.Distance(Anim.GetBoneTransform(HumanBodyBones.Hips).position, Anim.GetBoneTransform(HumanBodyBones.Head).position);
                foreach (string Direction in SkirtDirections)
                {
                    var Bones = new Transform[SkirtBonesPerChain];
                    for (int I = 0; I < SkirtBonesPerChain; I++) Bones[I] = FindDeep(Instance.transform, $"Skirt_{Direction}_{I + 1:00}");
                    var Points = new Vector3[SkirtBonesPerChain + 1];
                    for (int I = 0; I < SkirtBonesPerChain; I++) Points[I] = Bones[I].position;
                    Points[SkirtBonesPerChain] = Bones[SkirtBonesPerChain - 1].position * 2f - Bones[SkirtBonesPerChain - 2].position;
                    for (int P = 1; P < Points.Length; P++)
                    {
                        foreach (FSpringCollisionCapsule Capsule in Data.Config.Capsules)
                        {
                            Vector3 Start = Anim.GetBoneTransform(Capsule.StartBone).position;
                            Vector3 End = Capsule.bHasEnd ? Start + (Anim.GetBoneTransform(Capsule.EndBone).position - Start) * (1f + Capsule.Extend) : Start;
                            Vector3 Pushed = SpringChainSolver.PushOutOfCapsule(Points[P], Start, End, Capsule.RadiusStartRatio * Torso, Capsule.RadiusEndRatio * Torso);
                            Assert.Less((Pushed - Points[P]).magnitude, 1e-4f, $"Skirt_{Direction} 질점 {P}가 '{Capsule.Note}' 캡슐 안");
                        }
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(Instance);
            }
        }


        private const string HansamDataPath = "Assets/Data/Feedback/DA_HansamSpring_MiniBoss01.asset";
        private const int HansamBonesPerChain = 12;
        private static readonly string[] HansamRows = { "A", "B", "C" };

        [Test]
        public void ClampAboveFloor_BelowFloor_RaisedExceptRoot()
        {
            var Pos = new[] { new Vector3(0f, -1f, 0f), new Vector3(1f, -0.5f, 2f), new Vector3(0f, 0.3f, 0f) };
            SpringChainSolver.ClampAboveFloor(Pos, 3, 0.02f);
            Assert.AreEqual(-1f, Pos[0].y, 1e-6f, "뿌리는 그대로");
            Assert.AreEqual(new Vector3(1f, 0.02f, 2f), Pos[1], "바닥 아래 → 바닥 높이 (x·z 유지)");
            Assert.AreEqual(0.3f, Pos[2].y, 1e-6f, "바닥 위는 그대로");
        }

        [Test]
        public void ClampAboveFloor_WithWidth_LiftsByVerticalPartOfHalfWidth()
        {
            var Pos = new[] { Vector3.zero, new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f) };
            var Width = new[] { Vector3.zero, Vector3.up, Vector3.right };
            SpringChainSolver.ClampAboveFloor(Pos, 3, 0.02f, Width, 0.2f);
            Assert.AreEqual(0.22f, Pos[1].y, 1e-5f, "세로 천");
            Assert.AreEqual(0.02f, Pos[2].y, 1e-5f, "납작한 천");
        }

        [Test]
        public void HansamData_ValuesAreValid()
        {
            var Data = AssetDatabase.LoadAssetAtPath<SpringChainData>(HansamDataPath);
            Assert.IsNotNull(Data, HansamDataPath);
            FSpringChainConfig Config = Data.Config;
            Assert.IsTrue(Config.bHasFloor, "한삼은 바닥 아래로 내려가지 않게 바닥 제한을 켠다");
            Assert.GreaterOrEqual(Config.FloorHeight, 0f);
            Assert.Greater(Config.FloorClearance, 0f, "천 폭 여유");
            Assert.Greater(Config.FloorWidthAxis.sqrMagnitude, 0.5f, "천 폭 방향");
            Assert.That(Config.RingLinkStiffness, Is.InRange(0.0001f, 1f), "한삼 A–B–C 줄 간격 유지");
            Assert.IsTrue(Config.bRingLinkOpen, "한삼은 열린 띠 (C ↔ A를 잇지 않는다)");
            Assert.GreaterOrEqual(Config.MaxParticleSpeed, 0f, "속도 상한 (0 = 끔)");
            Assert.IsNotEmpty(Config.Capsules);
            foreach (FSpringCollisionCapsule Capsule in Config.Capsules)
            {
                Assert.Greater(Capsule.RadiusStartRatio, 0f, Capsule.Note);
                Assert.Greater(Capsule.RadiusEndRatio, 0f, Capsule.Note);
            }
        }

        [Test]
        public void MiniBossModel_HasHansamChains_UnderHands()
        {
            var Model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var Instance = UnityEngine.Object.Instantiate(Model);
            try
            {
                var Anim = Instance.GetComponent<Animator>();
                foreach (string Row in HansamRows)
                {
                    AssertChain(Instance.transform, $"Hansam_L_{Row}_", HansamBonesPerChain, Anim.GetBoneTransform(HumanBodyBones.LeftHand).name);
                    AssertChain(Instance.transform, $"Hansam_R_{Row}_", HansamBonesPerChain, Anim.GetBoneTransform(HumanBodyBones.RightHand).name);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(Instance);
            }
        }

        [Test]
        public void SpringTestPrefab_ChainsWired()
        {
            var Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TestPrefabPath);
            Assert.IsNotNull(Prefab, TestPrefabPath);
            SpringChain[] Springs = Prefab.GetComponents<SpringChain>();
            Assert.AreEqual(4, Springs.Length, "머리·치마·한삼 왼쪽·한삼 오른쪽 4개");
            foreach (SpringChain Spring in Springs)
            {
                var So = new SerializedObject(Spring);
                var Data = So.FindProperty("Data").objectReferenceValue as SpringChainData;
                Assert.IsNotNull(Data, "Data");
                Assert.IsNotNull(So.FindProperty("TargetAnimator").objectReferenceValue, "TargetAnimator");
                SerializedProperty Chains = So.FindProperty("Chains");
                Assert.Greater(Chains.arraySize, 0, Data.name);
                int FirstCount = -1;
                for (int C = 0; C < Chains.arraySize; C++)
                {
                    SerializedProperty Bones = Chains.GetArrayElementAtIndex(C).FindPropertyRelative("Bones");
                    Assert.Greater(Bones.arraySize, 0, $"{Data.name} 체인 {C}");
                    for (int B = 0; B < Bones.arraySize; B++)
                        Assert.IsNotNull(Bones.GetArrayElementAtIndex(B).objectReferenceValue, $"{Data.name} 체인 {C} 본 {B}");
                    if (Data.Config.RingLinkStiffness > 0f)
                    {
                        if (FirstCount < 0) FirstCount = Bones.arraySize;
                        Assert.AreEqual(FirstCount, Bones.arraySize, $"{Data.name}: 둘레 간격 유지는 체인 길이가 같아야 함");
                    }
                }
            }
        }

        private static void AssertChain(Transform Root, string Prefix, int Count, string ExpectedRootParent)
        {
            Transform Previous = null;
            for (int I = 1; I <= Count; I++)
            {
                Transform Bone = FindDeep(Root, $"{Prefix}{I:00}");
                Assert.IsNotNull(Bone, $"{Prefix}{I:00}");
                Assert.AreEqual(I == 1 ? ExpectedRootParent : Previous.name, Bone.parent.name, $"{Prefix}{I:00} 부모");
                Previous = Bone;
            }
        }

        private static Transform FindDeep(Transform Root, string Name)
        {
            foreach (Transform Child in Root.GetComponentsInChildren<Transform>(true))
                if (Child.name == Name) return Child;
            return null;
        }
    }
}
