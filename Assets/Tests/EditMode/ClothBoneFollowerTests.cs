using NUnit.Framework;
using ProjectEXO.Gameplay;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class ClothBoneFollowerTests
    {
        private static Transform[] MakeChain(int Count, float Segment, out GameObject Root)
        {
            Root = new GameObject("ChainRoot");
            var Bones = new Transform[Count];
            Transform Parent = Root.transform;
            for (int I = 0; I < Count; I++)
            {
                Bones[I] = new GameObject("Bone" + I).transform;
                Bones[I].SetParent(Parent, false);
                Bones[I].localPosition = I == 0 ? Vector3.zero : new Vector3(Segment, 0f, 0f);
                Parent = Bones[I];
            }

            return Bones;
        }

        private static void Prepare(Transform[] Bones, out Quaternion[] Rest, out Vector3[] Tip)
        {
            Rest = new Quaternion[Bones.Length];
            Tip = new Vector3[Bones.Length];
            for (int B = 0; B < Bones.Length; B++)
            {
                Rest[B] = Bones[B].localRotation;
                Tip[B] = Bones[B].InverseTransformPoint(ClothBoneFollower.TipPointOf(Bones, B + 1));
            }
        }

        [Test]
        public void TipPointOf_PastLastBone_ExtendsLastSegment()
        {
            Transform[] Bones = MakeChain(3, 0.5f, out GameObject Root);
            try
            {
                Assert.That(Vector3.Distance(new Vector3(1.5f, 0f, 0f), ClothBoneFollower.TipPointOf(Bones, 3)), Is.LessThan(1e-4f));
                Assert.That(Vector3.Distance(Bones[1].position, ClothBoneFollower.TipPointOf(Bones, 1)), Is.LessThan(1e-6f));
            }
            finally
            {
                Object.DestroyImmediate(Root);
            }
        }

        [Test]
        public void Solve_HangingPoints_TurnsStraightChainDown()
        {
            Transform[] Bones = MakeChain(4, 0.5f, out GameObject Root);
            try
            {
                Prepare(Bones, out Quaternion[] Rest, out Vector3[] Tip);
                var Points = new Vector3[5];
                for (int I = 0; I < Points.Length; I++) Points[I] = new Vector3(0f, -0.5f * I, 0f);
                ClothBoneFollower.Solve(Bones, Rest, Tip, Points, 0, 1f);
                for (int B = 0; B < Bones.Length; B++)
                {
                    Assert.That(Vector3.Distance(Points[B], Bones[B].position), Is.LessThan(1e-3f), "뼈 " + B + " 위치");
                    Assert.That(Vector3.Distance(Points[B + 1], Bones[B].TransformPoint(Tip[B])), Is.LessThan(1e-3f), "뼈 " + B + " 끝");
                }
            }
            finally
            {
                Object.DestroyImmediate(Root);
            }
        }

        [Test]
        public void Solve_ResetsToRestEachFrame_DoesNotAccumulate()
        {
            Transform[] Bones = MakeChain(3, 0.5f, out GameObject Root);
            try
            {
                Prepare(Bones, out Quaternion[] Rest, out Vector3[] Tip);
                var Down = new Vector3[4];
                var Straight = new Vector3[4];
                for (int I = 0; I < 4; I++)
                {
                    Down[I] = new Vector3(0f, -0.5f * I, 0f);
                    Straight[I] = new Vector3(0.5f * I, 0f, 0f);
                }

                ClothBoneFollower.Solve(Bones, Rest, Tip, Down, 0, 1f);
                ClothBoneFollower.Solve(Bones, Rest, Tip, Straight, 0, 1f);
                for (int B = 0; B < Bones.Length; B++)
                    Assert.That(Quaternion.Angle(Rest[B], Bones[B].localRotation), Is.LessThan(0.1f), "뼈 " + B);
            }
            finally
            {
                Object.DestroyImmediate(Root);
            }
        }

        [Test]
        public void Solve_WithStripWidth_RollsBoneToClothPlane()
        {
            var Parent = new GameObject("Hand");
            var Strip = new FSpringChainBones[3];
            try
            {
                for (int C = 0; C < 3; C++)
                {
                    Transform[] Bones = MakeChain(4, 0.5f, out GameObject Root);
                    Root.transform.SetParent(Parent.transform, false);
                    Root.transform.localPosition = new Vector3(0f, 0f, 0.1f * (C - 1));
                    Bones[0].SetParent(Parent.transform, true);
                    Object.DestroyImmediate(Root);
                    Strip[C] = new FSpringChainBones { Bones = Bones };
                }

                ClothBoneFollower.StripEdges(Strip, 1, out int First, out int Last);
                Assert.AreEqual(0, First);
                Assert.AreEqual(2, Last);

                Transform[] Middle = Strip[1].Bones;
                Prepare(Middle, out Quaternion[] Rest, out Vector3[] Tip);
                Vector3[] Width = ClothBoneFollower.RestWidthLocal(Middle, Strip[0].Bones, Strip[2].Bones);
                var Points = new Vector3[15];
                for (int C = 0; C < 3; C++)
                    for (int I = 0; I < 5; I++)
                        Points[C * 5 + I] = new Vector3(0.1f * (C - 1), -0.5f * I, 0.1f * (C - 1)) + new Vector3(0f, 0f, -0.1f * (C - 1));

                ClothBoneFollower.Solve(Middle, Rest, Tip, Width, Points, 5, 0, 10, 1f, 1f);
                for (int B = 0; B < Middle.Length; B++)
                {
                    Vector3 RolledWidth = Middle[B].TransformDirection(Width[B]).normalized;
                    Assert.That(Vector3.Dot(RolledWidth, Vector3.right), Is.GreaterThan(0.99f), "뼈 " + B + ": 천 폭 방향(+x)을 따라 비틀려야 한다");
                }

                ClothBoneFollower.Solve(Middle, Rest, Tip, Points, 5, 1f);
                Assert.That(Mathf.Abs(Vector3.Dot(Middle[1].TransformDirection(Width[1]).normalized, Vector3.right)), Is.LessThan(0.1f), "비틀림 보정이 없으면 폭이 그대로(+z) — 보정이 실제로 일하는지 확인");
            }
            finally
            {
                Object.DestroyImmediate(Parent);
            }
        }

        [Test, Category("Benchmark")]
        public void Frame_MiniBossHansam_SixChainsOfTwelve_Microseconds()
        {
            const int ChainCount = 6;
            const int BoneCount = 12;
            const int Frames = 20000;
            var Roots = new GameObject[ChainCount];
            var Chains = new Transform[ChainCount][];
            var Rests = new Quaternion[ChainCount][];
            var Tips = new Vector3[ChainCount][];
            var Points = new Vector3[ChainCount * (BoneCount + 1)];
            try
            {
                for (int C = 0; C < ChainCount; C++)
                {
                    Chains[C] = MakeChain(BoneCount, 0.2f, out Roots[C]);
                    Prepare(Chains[C], out Rests[C], out Tips[C]);
                    for (int I = 0; I <= BoneCount; I++) Points[C * (BoneCount + 1) + I] = new Vector3(0.05f * I, -0.2f * I, 0.1f * C);
                }

                var Widths = new Vector3[ChainCount][];
                for (int C = 0; C < ChainCount; C++)
                {
                    int Strip = C / 3 * 3;
                    Widths[C] = ClothBoneFollower.RestWidthLocal(Chains[C], Chains[Strip], Chains[Strip + 2]);
                }

                var Watch = System.Diagnostics.Stopwatch.StartNew();
                for (int F = 0; F < Frames; F++)
                    for (int C = 0; C < ChainCount; C++)
                        ClothBoneFollower.Solve(Chains[C], Rests[C], Tips[C], Points, C * (BoneCount + 1), 1f);
                Watch.Stop();
                double Plain = Watch.Elapsed.TotalMilliseconds * 1000.0 / Frames;

                Watch.Restart();
                for (int F = 0; F < Frames; F++)
                    for (int C = 0; C < ChainCount; C++)
                    {
                        int Strip = C / 3 * 3;
                        ClothBoneFollower.Solve(Chains[C], Rests[C], Tips[C], Widths[C], Points, C * (BoneCount + 1), Strip * (BoneCount + 1), (Strip + 2) * (BoneCount + 1), 1f, 1f);
                    }
                Watch.Stop();
                double Twisted = Watch.Elapsed.TotalMilliseconds * 1000.0 / Frames;
                Assert.Pass($"한삼 뼈 따라가기 (줄 {ChainCount} × 뼈 {BoneCount}, {Frames}프레임, 에디터): 꼬임 보정 없음 {Plain:F1} µs / 있음 {Twisted:F1} µs (프레임당)");
            }
            finally
            {
                foreach (GameObject Root in Roots) if (Root != null) Object.DestroyImmediate(Root);
            }
        }
    }
}
