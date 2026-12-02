using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class ProjectileHomingTests
    {
        [Test]
        public void Steer_ZeroTurnRate_KeepsHeading()
        {
            Vector3 Result = ProjectileHoming.Steer(Vector3.forward, Vector3.zero, new Vector3(5f, 0f, 0f), 0f, 0.1f);
            Assert.AreEqual(Vector3.forward, Result);
        }

        [Test]
        public void Steer_TargetToSide_TurnsAtMostTurnRateTimesDelta()
        {
            Vector3 Result = ProjectileHoming.Steer(Vector3.forward, Vector3.zero, new Vector3(5f, 0f, 0f), 90f, 0.1f);
            Assert.AreEqual(9f, Vector3.Angle(Vector3.forward, Result), 0.01f);
            Assert.Greater(Result.x, 0f, "타겟 쪽(+X)으로 꺾어야 한다.");
            Assert.AreEqual(1f, Result.magnitude, 0.0001f);
        }

        [Test]
        public void Steer_SmallRemainingAngle_SnapsOntoTarget()
        {
            Vector3 Aim = new Vector3(0.05f, 0f, 5f);
            Vector3 Result = ProjectileHoming.Steer(Vector3.forward, Vector3.zero, Aim, 90f, 0.1f);
            Assert.AreEqual(0f, Vector3.Angle(Aim, Result), 0.01f);
        }

        [TestCase("Assets/Data/Combat/DA_ProjectileFlight_FB_Butterfly.asset")]
        [TestCase("Assets/Data/Combat/DA_ProjectileFlight_FB_ButterflyLarge.asset")]
        public void FinalBossButterflyFlight_HomingConfigured_WithDodgeWindow(string Path)
        {
            ProjectileFlightData Data = AssetDatabase.LoadAssetAtPath<ProjectileFlightData>(Path);
            Assert.IsNotNull(Data, $"{Path}가 없다.");
            FProjectileArcConfig Cfg = Data.Settings;
            Assert.Greater(Cfg.HomingTurnRate, 0f, "국무 나비는 유도탄이다.");
            Assert.Greater(Cfg.HomingStopDistance, 0f, "유도 정지 거리가 0이면 막판 회피가 안 된다.");
            Assert.That(Cfg.HomingAimHeight, Is.InRange(0.3f, 1.8f), "조준점이 몸통 높이를 벗어났다.");
        }
    }
}
