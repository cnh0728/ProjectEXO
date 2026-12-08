using System.Diagnostics;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class BossIntroCameraTests
    {
        private const string IntroDataPath = "Assets/Data/Combat/DA_BossIntro_MiniBoss01.asset";
        private const string CameraDataPath = "Assets/Data/Combat/DA_BossIntroCamera_MiniBoss01.asset";
        private const string BossPrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss01.prefab";

        private static FBossIntroConfig MakeIntro()
        {
            return new FBossIntroConfig
            {
                Steps = new[]
                {
                    new FBossIntroStep { StartTime = 0f, Duration = 4f },
                    new FBossIntroStep { StartTime = 4f, Duration = 6f },
                    new FBossIntroStep { StartTime = 10f, Duration = 2f }
                }
            };
        }

        private static FBossIntroShotTiming Timing(int Step, float Delay, float Blend = 0f)
        {
            return new FBossIntroShotTiming { StepIndex = Step, Delay = Delay, BlendSeconds = Blend };
        }

        // ---- 규칙 ----

        [Test]
        public void ShotStartTime_FollowsItsStep()
        {
            FBossIntroConfig Intro = MakeIntro();
            Assert.AreEqual(5.5f, BossIntroShotRules.GetShotStartTime(Intro, Timing(1, 1.5f)), 0.0001f);

            Intro.Steps[1].StartTime = 6f; // 단계를 옮기면 컷이 따라간다
            Assert.AreEqual(7.5f, BossIntroShotRules.GetShotStartTime(Intro, Timing(1, 1.5f)), 0.0001f);

            Assert.AreEqual(-1f, BossIntroShotRules.GetShotStartTime(Intro, Timing(3, 0f)), "없는 단계");
            Assert.AreEqual(-1f, BossIntroShotRules.GetShotStartTime(null, Timing(0, 0f)));
        }

        [Test]
        public void PullInFromWalls_StopsCameraInFrontOfWall_IgnoresBossBody()
        {
            GameObject Wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            GameObject Boss = new GameObject("Boss");
            GameObject Body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                Wall.transform.position = new Vector3(0f, 0f, -5f);
                Wall.transform.localScale = new Vector3(4f, 4f, 1f);
                Body.transform.SetParent(Boss.transform, false);
                Body.transform.position = new Vector3(0f, 0f, -2f);
                Physics.SyncTransforms();
                RaycastHit[] Buffer = new RaycastHit[8];

                Vector3 Pulled = BossIntroCameraDirector.PullInFromWalls(Vector3.zero, new Vector3(0f, 0f, -10f), 0.3f, Boss.transform, Buffer);
                Assert.AreEqual(-4.2f, Pulled.z, 0.01f, "벽 앞면(-4.5)에서 탐지 공 반지름만큼 앞");

                Vector3 Free = BossIntroCameraDirector.PullInFromWalls(Vector3.zero, new Vector3(0f, 0f, 3f), 0.3f, Boss.transform, Buffer);
                Assert.AreEqual(3f, Free.z, 0.0001f, "막힌 것이 없으면 그대로");
            }
            finally
            {
                Object.DestroyImmediate(Wall);
                Object.DestroyImmediate(Boss);
            }
        }

        [Test]
        public void ActiveShot_IsLatestStartedShot()
        {
            float[] Starts = { 0.5f, 4f, 5.2f };
            Assert.AreEqual(-1, BossIntroShotRules.FindActiveShot(Starts, 3, 0.4f), "첫 컷 전에는 플레이어 시점");
            Assert.AreEqual(0, BossIntroShotRules.FindActiveShot(Starts, 3, 0.5f));
            Assert.AreEqual(0, BossIntroShotRules.FindActiveShot(Starts, 3, 3.99f));
            Assert.AreEqual(1, BossIntroShotRules.FindActiveShot(Starts, 3, 4f));
            Assert.AreEqual(2, BossIntroShotRules.FindActiveShot(Starts, 3, 99f));
            Assert.AreEqual(-1, BossIntroShotRules.FindActiveShot(null, 0, 1f));
        }

        [Test]
        public void ShotEndAndProgress_UseNextShotOrTotal()
        {
            float[] Starts = { 0f, 4f };
            Assert.AreEqual(4f, BossIntroShotRules.GetShotEndTime(Starts, 2, 0, 12f));
            Assert.AreEqual(12f, BossIntroShotRules.GetShotEndTime(Starts, 2, 1, 12f), "마지막 컷은 컷씬 끝까지");
            Assert.AreEqual(0.5f, BossIntroShotRules.GetProgress(4f, 12f, 8f), 0.0001f);
            Assert.AreEqual(0f, BossIntroShotRules.GetProgress(4f, 12f, 1f));
            Assert.AreEqual(1f, BossIntroShotRules.GetProgress(4f, 12f, 20f));
            Assert.AreEqual(1f, BossIntroShotRules.GetProgress(4f, 4f, 4f), "길이 0");
        }

        [Test]
        public void EaseInOut_StartsAndEndsSlowly()
        {
            Assert.AreEqual(0f, BossIntroShotRules.EaseInOut(0f));
            Assert.AreEqual(1f, BossIntroShotRules.EaseInOut(1f));
            Assert.AreEqual(0.5f, BossIntroShotRules.EaseInOut(0.5f), 0.0001f);
            Assert.Less(BossIntroShotRules.EaseInOut(0.1f), 0.1f, "처음은 직선보다 느리다");
            Assert.Greater(BossIntroShotRules.EaseInOut(0.9f), 0.9f, "끝도 느리게 멈춘다");
            Assert.AreEqual(1f, BossIntroShotRules.EaseInOut(5f));
        }

        [Test]
        public void LetterboxBar_Is16By9To239_AndZeroOnWideScreens()
        {
            Assert.AreEqual(0.128f, BossIntroShotRules.GetLetterboxBarRatio(16f / 9f, 2.39f), 0.001f, "16:9 → 위아래 각 12.8%");
            Assert.AreEqual(0f, BossIntroShotRules.GetLetterboxBarRatio(2.39f, 2.39f));
            Assert.AreEqual(0f, BossIntroShotRules.GetLetterboxBarRatio(3.5f, 2.39f), "더 넓은 화면에는 띠가 없다");
            Assert.AreEqual(0f, BossIntroShotRules.GetLetterboxBarRatio(0f, 2.39f));
        }

        [Test]
        public void Validate_RejectsMissingStepAndUnorderedShots()
        {
            FBossIntroConfig Intro = MakeIntro();
            Assert.IsTrue(BossIntroShotRules.Validate(Intro, new[] { Timing(0, 0f, 4f), Timing(1, 0f), Timing(1, 1.2f) }, out _));
            Assert.IsFalse(BossIntroShotRules.Validate(Intro, new[] { Timing(5, 0f) }, out string Missing));
            Assert.IsNotNull(Missing);
            Assert.IsFalse(BossIntroShotRules.Validate(Intro, new[] { Timing(1, 2f), Timing(1, 1f) }, out _), "시작 시각 순서");
            Assert.IsFalse(BossIntroShotRules.Validate(Intro, new[] { Timing(0, 0f, -1f) }, out _), "전환 시간 음수");
        }

        // ---- 자세 계산 ----

        [Test]
        public void ShotPose_YawZeroIsInFrontOfBoss_LookingAtAnchor()
        {
            Quaternion Basis = Quaternion.LookRotation(Vector3.right); // 보스가 +X를 본다
            Vector3 Anchor = new Vector3(10f, 2f, 5f);
            FBossIntroShot Shot = new FBossIntroShot { YawDegrees = 0f, PitchDegrees = 0f, StartDistance = 2f, EndDistance = 1f, StartFieldOfView = 40f, EndFieldOfView = 30f };

            FCameraPose Start = BossIntroCameraDirector.ComputeShotPose(Shot, Anchor, Basis, 0f);
            Assert.That(Vector3.Distance(Start.Position, new Vector3(12f, 2f, 5f)), Is.LessThan(0.001f), "정면 2m = 보스가 보는 쪽");
            Assert.That(Vector3.Angle(Start.Rotation * Vector3.forward, Vector3.left), Is.LessThan(0.01f), "카메라는 보스를 마주 본다");
            Assert.AreEqual(40f, Start.FieldOfView, 0.001f);

            FCameraPose End = BossIntroCameraDirector.ComputeShotPose(Shot, Anchor, Basis, 1f);
            Assert.That(Vector3.Distance(End.Position, Anchor), Is.EqualTo(1f).Within(0.001f), "컷 안에서 다가간다");
            Assert.AreEqual(30f, End.FieldOfView, 0.001f);
        }

        [Test]
        public void ShotPose_PositivePitchIsAbove_PositiveYawIsBossRight()
        {
            Quaternion Basis = Quaternion.identity; // 보스가 +Z를 본다, 오른쪽 = +X
            FBossIntroShot Above = new FBossIntroShot { PitchDegrees = 30f, StartDistance = 2f, EndDistance = 2f };
            Assert.Greater(BossIntroCameraDirector.ComputeShotPose(Above, Vector3.zero, Basis, 0f).Position.y, 0.9f);

            FBossIntroShot Right = new FBossIntroShot { YawDegrees = 90f, StartDistance = 2f, EndDistance = 2f };
            Assert.That(BossIntroCameraDirector.ComputeShotPose(Right, Vector3.zero, Basis, 0f).Position.x, Is.EqualTo(2f).Within(0.001f));
        }

        [Test]
        public void BlendPose_GoesAroundThePivot_NotThroughIt()
        {
            Vector3 Pivot = new Vector3(0f, 1.5f, 0f);
            FCameraPose Behind = new FCameraPose { Position = Pivot + Vector3.back * 6f, Rotation = Quaternion.LookRotation(Vector3.forward), FieldOfView = 60f };
            FCameraPose Front = new FCameraPose { Position = Pivot + Quaternion.Euler(0f, 10f, 0f) * Vector3.forward * 2f, Rotation = Quaternion.identity, FieldOfView = 30f };
            Front.Rotation = Quaternion.LookRotation(Pivot - Front.Position);

            float Closest = float.MaxValue;
            for (int I = 0; I <= 20; I++)
            {
                FCameraPose Pose = BossIntroCameraDirector.BlendPose(Behind, Front, Pivot, I / 20f);
                Closest = Mathf.Min(Closest, Vector3.Distance(Pose.Position, Pivot));
                Assert.That(Vector3.Angle(Pose.Rotation * Vector3.forward, Pivot - Pose.Position), Is.LessThan(1f), "도는 동안에도 중심점을 본다");
            }

            Assert.That(Closest, Is.GreaterThanOrEqualTo(1.99f), "등 뒤에서 출발해도 보스 몸을 지나가지 않는다 (가장 가까운 거리 = 도착 거리)");
            Assert.AreEqual(45f, BossIntroCameraDirector.BlendPose(Behind, Front, Pivot, 0.5f).FieldOfView, 0.001f);
            Assert.AreEqual(Front.Position, BossIntroCameraDirector.BlendPose(Behind, Front, Pivot, 1f).Position);
            Assert.AreEqual(Behind.Position, BossIntroCameraDirector.BlendPose(Behind, Front, Pivot, 0f).Position);
        }

        // ---- 화면 상태 ----

        [Test]
        public void CinematicScreen_CountsBeginAndEnd()
        {
            Assert.IsFalse(CinematicScreen.bActive, "테스트 시작 때 꺼져 있어야 한다");
            FCinematicScreenConfig Cfg = new FCinematicScreenConfig { LetterboxAspect = 2f };
            CinematicScreen.Begin(Cfg);
            CinematicScreen.Begin(null);
            Assert.IsTrue(CinematicScreen.bActive);
            Assert.AreSame(Cfg, CinematicScreen.Config, "수치 없이 건 쪽이 앞의 수치를 지우지 않는다");
            CinematicScreen.End();
            Assert.IsTrue(CinematicScreen.bActive, "건 횟수만큼 풀어야 꺼진다");
            CinematicScreen.End();
            Assert.IsFalse(CinematicScreen.bActive);
            CinematicScreen.End();
            Assert.IsFalse(CinematicScreen.bActive, "더 풀어도 음수가 되지 않는다");
        }

        // ---- 데이터 ↔ 프리팹 ----

        [Test]
        public void MiniBoss01CameraData_IsValid_AndEndsByReturningToPlayer()
        {
            BossIntroData Intro = AssetDatabase.LoadAssetAtPath<BossIntroData>(IntroDataPath);
            BossIntroCameraData Camera = AssetDatabase.LoadAssetAtPath<BossIntroCameraData>(CameraDataPath);
            Assert.IsNotNull(Intro, IntroDataPath);
            Assert.IsNotNull(Camera, CameraDataPath);

            FBossIntroShot[] Shots = Camera.Config.Shots;
            Assert.Greater(Shots.Length, 0);
            FBossIntroShotTiming[] Timings = new FBossIntroShotTiming[Shots.Length];
            for (int I = 0; I < Shots.Length; I++)
            {
                Assert.IsNotNull(Shots[I], $"컷 {I}");
                Timings[I] = Shots[I].Timing;
                if (!Shots[I].bReturnToPlayer)
                {
                    Assert.Greater(Shots[I].StartDistance, 0.35f, $"컷 {I}: 카메라 근접 평면(0.3m)보다 가깝다");
                    Assert.Greater(Shots[I].EndDistance, 0.35f, $"컷 {I}: 카메라 근접 평면(0.3m)보다 가깝다");
                    Assert.That(Shots[I].StartFieldOfView, Is.InRange(10f, 90f), $"컷 {I} 화각");
                    Assert.That(Shots[I].EndFieldOfView, Is.InRange(10f, 90f), $"컷 {I} 화각");
                }
            }

            Assert.IsTrue(BossIntroShotRules.Validate(Intro.Config, Timings, out string Error), Error);

            float Total = BossIntroRules.GetTotalDuration(Intro.Config);
            FBossIntroShot Last = Shots[Shots.Length - 1];
            Assert.IsTrue(Last.bReturnToPlayer, "마지막 컷은 플레이어 시점 복귀여야 한다 (조작이 풀리는 순간 카메라가 제자리)");
            float LastStart = BossIntroShotRules.GetShotStartTime(Intro.Config, Last.Timing);
            Assert.LessOrEqual(LastStart + Last.Timing.BlendSeconds, Total + 0.001f, "복귀가 컷씬이 끝나기 전에 끝나야 한다");

            Assert.Greater(Camera.Config.Screen.LetterboxAspect, 16f / 9f, "16:9 화면에 띠가 생기지 않는다");
            Assert.GreaterOrEqual(Camera.Config.ReleaseSeconds, 0f);
            Assert.Greater(Camera.Config.FarCutDistance, 7f, "발동 반경(7m) 안의 플레이어가 '멀리 있음'으로 처리된다");
        }

        [Test]
        public void MiniBoss01CameraData_CoversJointCloseUps_WithBonesOnTheModel()
        {
            BossIntroCameraData Camera = AssetDatabase.LoadAssetAtPath<BossIntroCameraData>(CameraDataPath);
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
            Animator Body = null;
            foreach (Animator Candidate in Prefab.GetComponentsInChildren<Animator>(true))
            {
                if (Candidate.avatar != null && Candidate.avatar.isHuman) Body = Candidate;
            }

            Assert.IsNotNull(Body, "미니보스 1 프리팹에 Humanoid Animator가 없다");
            bool bShoulderView = false;
            foreach (FBossIntroShot Shot in Camera.Config.Shots)
            {
                if (Shot.bReturnToPlayer) continue;
                Assert.IsNotNull(Body.GetBoneTransform(Shot.Bone), $"컷 '{Shot.Note}': 모델에 {Shot.Bone} 부위가 없다");
                bShoulderView |= Shot.bPlayerShoulder;
            }

            Assert.IsTrue(bShoulderView, "숄더 컷(플레이어 어깨 너머)이 없다");
        }

        [Test]
        public void MiniBoss01Prefab_HasCameraDirector_WiredToIntroAndData()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
            Assert.IsNotNull(Prefab, BossPrefabPath);
            Assert.IsTrue(Prefab.TryGetComponent(out BossIntroCameraDirector Director), "미니보스 1 프리팹에 BossIntroCameraDirector가 없다");
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<BossIntroCameraData>(CameraDataPath), Director.CameraData);

            SerializedObject Serialized = new SerializedObject(Director);
            Assert.AreSame(Prefab.GetComponent<BossIntroPlayer>(), Serialized.FindProperty("Intro").objectReferenceValue, "컷씬 재생기 연결");
            Assert.IsNotNull(Serialized.FindProperty("BodyAnimator").objectReferenceValue, "부위를 찾을 Animator 연결");
        }

        [Test]
        public void SharedEnemyPrefabs_HaveNoCameraDirector()
        {
            foreach (string Path in new[] { "Assets/Prefabs/PF_Enemy.prefab", "Assets/Prefabs/PF_Enemy_Mob01.prefab" })
            {
                GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
                Assert.IsNotNull(Prefab, Path);
                Assert.IsNull(Prefab.GetComponent<BossIntroCameraDirector>(), $"{Path}: 공용·금군 프리팹에는 컷씬 카메라를 두지 않는다");
            }
        }

        // ---- 비용 (DEC-039 양식: 조건과 단위를 함께 적는다) ----

        [Test]
        [Category("Benchmark")]
        public void Benchmark_ShotPoseAndBlend_PerFrameCost()
        {
            const int Iterations = 200000;
            Quaternion Basis = Quaternion.identity;
            Vector3 Anchor = new Vector3(0f, 2f, 0f);
            FBossIntroShot Shot = new FBossIntroShot { YawDegrees = 30f, PitchDegrees = -10f, StartDistance = 1.6f, EndDistance = 1.1f, StartFieldOfView = 35f, EndFieldOfView = 30f };
            FCameraPose From = new FCameraPose { Position = new Vector3(0f, 3f, -12f), Rotation = Quaternion.identity, FieldOfView = 60f };
            float[] Starts = { 0f, 4f, 5f, 6.2f, 7.4f, 8.6f, 9.8f, 11f, 12.5f };

            // 워밍업
            BossIntroCameraDirector.BlendPose(From, BossIntroCameraDirector.ComputeShotPose(Shot, Anchor, Basis, 0.5f), Anchor, 0.5f);

            long AllocBefore = System.GC.GetAllocatedBytesForCurrentThread();
            Stopwatch Watch = Stopwatch.StartNew();
            float Sink = 0f;
            for (int I = 0; I < Iterations; I++)
            {
                float Ratio = (I % 1000) / 1000f;
                int Index = BossIntroShotRules.FindActiveShot(Starts, Starts.Length, Ratio * 14f);
                FCameraPose Target = BossIntroCameraDirector.ComputeShotPose(Shot, Anchor, Basis, Ratio);
                FCameraPose Pose = BossIntroCameraDirector.BlendPose(From, Target, Anchor, BossIntroShotRules.EaseInOut(Ratio));
                Sink += Pose.Position.x + Index;
            }

            Watch.Stop();
            long Allocated = System.GC.GetAllocatedBytesForCurrentThread() - AllocBefore;
            double Microseconds = Watch.Elapsed.TotalMilliseconds * 1000.0 / Iterations;
            UnityEngine.Debug.Log($"[Benchmark] 컷씬 카메라 자세 계산(지금 컷 찾기 + 컷 자세 + 전환 섞기) 1프레임분: {Microseconds:F3} µs, 할당 {Allocated} B / {Iterations}회 (에디터, EditMode, 컷 9개) sink={Sink:F0}");
            Assert.AreEqual(0, Allocated, "매 프레임 계산에 할당이 있다");
        }
    }
}
