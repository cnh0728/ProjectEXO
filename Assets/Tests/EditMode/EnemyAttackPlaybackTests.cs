using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class EnemyAttackPlaybackTests
    {
        private const uint FirstId = 100;

        private GameObject Root;
        private GameObject FakeProjectile;
        private EnemyAttackPlayback Playback;
        private readonly List<FEnemyProjectileRequest> Requests = new List<FEnemyProjectileRequest>();

        [SetUp]
        public void SetUp()
        {
            Root = new GameObject("PlaybackTest");
            FakeProjectile = new GameObject("FakeProjectile");
            Playback = Root.AddComponent<EnemyAttackPlayback>();
            Requests.Clear();
            Playback.ProjectileRequested += Requests.Add;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(Root);
            Object.DestroyImmediate(FakeProjectile);
        }

        // P06과 같은 모양: 예고 0.5초, 판정 창 0.1초 × 3발, 간격 0.3초 → 발 시작 0.5 / 0.9 / 1.3초
        private FEnemyAttackDefinition ThreeShot()
        {
            return new FEnemyAttackDefinition
            {
                Name = "TestRanged",
                Windup = 0.5f,
                Active = 0.1f,
                HitCount = 3,
                HitInterval = 0.3f,
                Recovery = 0.6f,
                ProjectilePrefab = FakeProjectile,
                ProjectileSpeed = 20f,
            };
        }

        [Test]
        public void Tick_LongFrameGap_RequestsEverySkippedShotInOrder()
        {
            Playback.Play(ThreeShot(), FirstId, 0f);
            Playback.Tick(0.4f);
            Assert.IsEmpty(Requests, "예고 중에는 쏘지 않는다");

            Playback.Tick(1.0f);
            Assert.AreEqual(2, Requests.Count, "0.4 → 1.0초 사이에 시작한 첫째(창 0.5~0.6)·둘째 발을 몰아 쏜다");

            Playback.Tick(3.0f);
            Assert.AreEqual(3, Requests.Count, "판정 구간을 통째로 건너뛰어 후딜로 가도 셋째 발을 쏜다");
            for (int I = 0; I < Requests.Count; I++)
            {
                Assert.AreEqual(FirstId + (uint)I, Requests[I].InstanceId);
                Assert.AreEqual(I, Requests[I].Hit);
                Assert.AreEqual(20f, Requests[I].Velocity.magnitude, 0.001f);
            }

            Assert.AreEqual(0.5f, Requests[0].Late, 0.001f, "첫째 발(0.5초)은 1.0초에 요청돼 0.5초 늦다");
            Assert.AreEqual(0.1f, Requests[1].Late, 0.001f);
            Assert.AreEqual(1.7f, Requests[2].Late, 0.001f);
        }

        [Test]
        public void Tick_EveryFrame_RequestsEachShotOnce()
        {
            Playback.Play(ThreeShot(), FirstId, 0f);
            for (float T = 0f; T <= 3f; T += 1f / 60f)
            {
                Playback.Tick(T);
            }

            Assert.AreEqual(3, Requests.Count);
        }

        [Test]
        public void Cancel_AfterFirstShot_StopsRemainingShots()
        {
            Playback.Play(ThreeShot(), FirstId, 0f);
            Playback.Tick(0.55f);
            Assert.AreEqual(1, Requests.Count);

            Playback.Cancel();
            Playback.Tick(3f);
            Assert.AreEqual(1, Requests.Count, "끊긴 공격의 남은 발은 쏘지 않는다");
        }

        [Test]
        public void Tick_MeleeAttack_RequestsNothing()
        {
            FEnemyAttackDefinition Melee = ThreeShot();
            Melee.ProjectilePrefab = null;
            Playback.Play(Melee, FirstId, 0f);
            Playback.Tick(3f);
            Assert.IsEmpty(Requests);
        }
    }
}
