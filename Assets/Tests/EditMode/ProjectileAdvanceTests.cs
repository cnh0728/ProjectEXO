using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class ProjectileAdvanceTests
    {
        // 씬의 다른 충돌체와 닿지 않도록 높이 띄운다
        private static readonly Vector3 Origin = new Vector3(0f, 5000f, 0f);

        private readonly List<GameObject> Spawned = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject Item in Spawned)
            {
                if (Item != null) Object.DestroyImmediate(Item);
            }

            Spawned.Clear();
        }

        private Projectile LaunchStraight()
        {
            GameObject Go = new GameObject("TestProjectile");
            Spawned.Add(Go);
            Projectile Shot = Go.AddComponent<Projectile>();
            Shot.Launch(Origin, Vector3.forward * 10f, 0f, 0.1f, 5f, ECombatTeam.Enemy, null, 1, 0, true);
            Shot.ConfigureStrike(true, 0f, 10f, true, 10f);
            return Shot;
        }

        [Test]
        public void Advance_Straight_MovesByElapsedTime()
        {
            Projectile Shot = LaunchStraight();
            Shot.Advance(0.5f);
            Assert.AreEqual(5f, Shot.transform.position.z - Origin.z, 0.001f);
            Assert.IsFalse(Shot.bIsDone);
        }

        [Test]
        public void Advance_LongerThanLifetime_StopsAtLifetimeEnd()
        {
            Projectile Shot = LaunchStraight();
            LogAssert.ignoreFailingMessages = true;
            Shot.Advance(10f);
            Assert.IsTrue(Shot.bIsDone);
            Assert.AreEqual(50f, Shot.transform.position.z - Origin.z, 0.01f, "수명(5초)이 지난 구간은 날리지도 판정하지도 않는다");
        }

        [Test]
        public void Advance_PlayerBetweenOriginAndAdvancedPosition_IsStruck()
        {
            GameObject Player = new GameObject("TestPlayer");
            Spawned.Add(Player);
            Player.transform.position = Origin + Vector3.forward * 3f;
            Player.AddComponent<BoxCollider>();
            Hurtbox Box = Player.AddComponent<Hurtbox>();
            Box.Configure(ECombatTeam.Player, Player.transform);
            Physics.SyncTransforms();
            int StruckCount = 0;
            Box.Struck += _ => StruckCount++;

            Projectile Shot = LaunchStraight();
            // 맞으면 Finish가 Destroy를 부르는데 EditMode에서는 오류 로그가 난다
            LogAssert.ignoreFailingMessages = true;
            Shot.Advance(0.5f);

            Assert.AreEqual(1, StruckCount, "늦어서 앞당긴 구간(0 → 5m) 사이의 플레이어(3m)도 맞아야 한다");
        }

        [Test]
        public void Advance_ArrowIntoPartner_StaysOnBodyWithoutDamage()
        {
            GameObject Partner = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PF_Player.prefab"), Origin + Vector3.forward * 3f, Quaternion.identity);
            Spawned.Add(Partner);
            GameObject Arrow = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Weapons/PF_Projectile_Arrow.prefab"));
            Spawned.Add(Arrow);
            Physics.SyncTransforms();
            int StruckCount = 0;
            foreach (Hurtbox Box in Partner.GetComponentsInChildren<Hurtbox>()) Box.Struck += _ => StruckCount++;
            LogAssert.ignoreFailingMessages = true;

            Projectile Shot = Arrow.GetComponent<Projectile>();
            Shot.Launch(Origin + Vector3.up * 1.1f, Vector3.forward * 20f, 0f, 0.05f, 5f, ECombatTeam.Player, null, 1, 100, true);
            Shot.Advance(0.5f);

            Assert.IsTrue(Shot.bIsDone);
            Assert.IsTrue(Arrow.transform.IsChildOf(Partner.transform), "화살은 동료 몸의 뼈에 붙어 함께 움직인다");
            Assert.AreEqual(0, StruckCount, "동료에게 피해를 주지 않는다");
        }

        [Test]
        public void Advance_Butterfly_OneJumpMatchesSmallSteps()
        {
            GameObject Prefab = FindFinalBossButterflyPrefab();
            Projectile Once = LaunchButterfly(Prefab);
            Projectile Stepped = LaunchButterfly(Prefab);

            Once.Advance(0.6f);
            for (int I = 0; I < 6; I++)
            {
                Stepped.Advance(0.1f);
            }

            Assert.Less(Vector3.Distance(Once.transform.position, Stepped.transform.position), 0.01f,
                "늦은 만큼 한 번에 앞당긴 나비는 매 프레임 날린 나비와 같은 자리에 있어야 한다");
            Assert.Greater(Vector3.Distance(Once.transform.position, Origin), 1f);
        }

        [Test]
        public void Advance_HomingButterfly_OneLongStep_StillStrikesPlayer()
        {
            GameObject Player = new GameObject("TestPlayer");
            Spawned.Add(Player);
            Player.transform.position = Origin + Vector3.forward * 7f;
            BoxCollider Body = Player.AddComponent<BoxCollider>();
            Body.center = Vector3.up;
            Body.size = new Vector3(0.8f, 2f, 0.8f);
            Hurtbox Box = Player.AddComponent<Hurtbox>();
            Box.Configure(ECombatTeam.Player, Player.transform);
            Physics.SyncTransforms();
            int StruckCount = 0;
            Box.Struck += _ => StruckCount++;

            GameObject Go = Object.Instantiate(FindFinalBossButterflyPrefab());
            Spawned.Add(Go);
            Projectile Shot = Go.GetComponent<Projectile>();
            Shot.Launch(Origin + Vector3.up * 1.5f, Vector3.forward * 20f, 0f, 0.3f, 1f, ECombatTeam.Enemy, null, 15, 0, true);
            Shot.ConfigureStrike(true, 0f, 10f, true, 10f);
            Shot.SetTargetDistance(7f);
            Shot.SetTarget(Player.transform);
            // Play에서 빗나간 경우: 0.33초 프레임 하나가 휘어 모이는 구간을 통째로 건넜다
            LogAssert.ignoreFailingMessages = true;
            Shot.Advance(0.95f);

            Assert.AreEqual(1, StruckCount, "휘어 들어오는 나비는 한 번에 길게 날려도 플레이어를 맞혀야 한다");
        }

        private Projectile LaunchButterfly(GameObject Prefab)
        {
            GameObject Go = Object.Instantiate(Prefab);
            Spawned.Add(Go);
            Projectile Shot = Go.GetComponent<Projectile>();
            Shot.Launch(Origin, Vector3.forward * 20f, 0f, 0.3f, 2f, ECombatTeam.Enemy, null, 7, 0, true);
            Shot.SetTargetDistance(10f);
            return Shot;
        }

        private static GameObject FindFinalBossButterflyPrefab()
        {
            foreach (string Guid in AssetDatabase.FindAssets("t:EnemyCombatData"))
            {
                EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(AssetDatabase.GUIDToAssetPath(Guid));
                foreach (FEnemyAttackDefinition Attack in Data.Config.Attacks)
                {
                    if (Attack.bIsRanged && Attack.ProjectilePrefab != null && Attack.ProjectilePrefab.TryGetComponent(out ButterflyProjectile _))
                    {
                        return Attack.ProjectilePrefab;
                    }
                }
            }

            Assert.Fail("ButterflyProjectile을 쓰는 원거리 공격이 없다.");
            return null;
        }
    }
}
