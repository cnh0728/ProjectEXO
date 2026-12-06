using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using ProjectEXO.Gameplay;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    // 메뉴에서 시작하면 바닥(아트 씬)보다 캐릭터가 먼저 움직여 맵 아래로 떨어졌다 — 바닥이 준비되기 전에는 움직이지 않아야 한다.
    public sealed class LevelReadyGravityTests
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        private readonly List<Object> Created = new List<Object>();
        private LevelSceneLoader PendingLoader;

        [TearDown]
        public void TearDown()
        {
            if (PendingLoader != null) Registry().Remove(PendingLoader);
            PendingLoader = null;
            for (int I = 0; I < Created.Count; I++) Object.DestroyImmediate(Created[I]);
            Created.Clear();
        }

        private static List<LevelSceneLoader> Registry()
        {
            return (List<LevelSceneLoader>)typeof(LevelSceneLoader).GetField("Loaders", Flags).GetValue(null);
        }

        // Awake does not run on AddComponent in Edit Mode, so the not-yet-ready loader is registered by hand.
        private void RegisterLoadingLoader()
        {
            GameObject Go = new GameObject("PendingLoader");
            Created.Add(Go);
            PendingLoader = Go.AddComponent<LevelSceneLoader>();
            Registry().Add(PendingLoader);
        }

        private PlayerMotor CreateMotor()
        {
            GameObject Go = new GameObject("Motor");
            Created.Add(Go);
            Go.transform.position = new Vector3(0f, 500f, 0f);
            Go.AddComponent<CharacterController>();
            PlayerMotor Motor = Go.AddComponent<PlayerMotor>();
            typeof(PlayerMotor).GetMethod("Awake", Flags).Invoke(Motor, null);
            return Motor;
        }

        [Test]
        public void AllReady_IsFalse_WhileALoaderIsStillLoading()
        {
            Assert.IsTrue(LevelSceneLoader.bAllReady, "로더가 없으면 준비됨");
            RegisterLoadingLoader();
            Assert.IsFalse(LevelSceneLoader.bAllReady);
        }

        [Test]
        public void PlayerMotor_DoesNotFall_UntilLevelIsReady()
        {
            PlayerMotor Motor = CreateMotor();
            RegisterLoadingLoader();
            for (int I = 0; I < 10; I++) Motor.Tick(default, 0.1f);
            Assert.AreEqual(500f, Motor.transform.position.y, 1e-4f, "바닥 준비 전에는 중력이 없어야 한다");

            Registry().Remove(PendingLoader);
            PendingLoader = null;
            for (int I = 0; I < 10; I++) Motor.Tick(default, 0.1f);
            Assert.Less(Motor.transform.position.y, 500f, "준비 뒤에는 중력이 다시 작동한다");
        }
    }
}
