using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss02ContactRulesTests
    {
        private readonly List<GameObject> Spawned = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            for (int I = 0; I < Spawned.Count; I++)
            {
                if (Spawned[I] != null) Object.DestroyImmediate(Spawned[I]);
            }

            Spawned.Clear();
        }

        [TestCase(1.0f, 1.0f, 2)]
        [TestCase(0.5f, 1.0f, 1)]
        [TestCase(2.5f, 1.0f, 3)]
        [TestCase(1.0f, 0f, 1)]
        public void ContactSlots_ActiveAndCooldown_MaxContactsPerHit(float Active, float Cooldown, int Expected)
        {
            Assert.AreEqual(Expected, ChainContactRules.ContactSlots(Active, Cooldown));
        }

        [Test]
        public void EncodeOffset_DecodeOffset_RoundTripsEveryCombination()
        {
            const int Hits = 4, Slots = 3, Parts = 2;
            HashSet<int> Seen = new HashSet<int>();
            for (int H = 0; H < Hits; H++)
            for (int C = 0; C < Slots; C++)
            for (int P = 0; P < Parts; P++)
            {
                int Offset = ChainContactRules.EncodeOffset(H, C, P, Slots, Parts);
                Assert.IsTrue(Seen.Add(Offset), "번호가 겹침");
                Assert.Less(Offset, ChainContactRules.InstanceCount(Hits, Slots, Parts));
                ChainContactRules.DecodeOffset(Offset, Slots, Parts, out int DH, out int DC, out int DP);
                Assert.AreEqual((H, C, P), (DH, DC, DP));
            }
        }

        [Test]
        public void IsReady_CooldownOneSecond_BlocksUntilOneSecond()
        {
            Assert.IsTrue(ChainContactRules.IsReady(ChainContactRules.Never, 0f, 1f));
            Assert.IsFalse(ChainContactRules.IsReady(2f, 2.5f, 1f));
            Assert.IsTrue(ChainContactRules.IsReady(2f, 3f, 1f));
        }

        [Test]
        public void IsStronger_FootOverRope_PicksHigherDamage()
        {
            Assert.IsTrue(ChainContactRules.IsStronger(58.5f, 46.8f, true));
            Assert.IsFalse(ChainContactRules.IsStronger(46.8f, 58.5f, true));
            Assert.IsTrue(ChainContactRules.IsStronger(1f, 99f, false));
        }

        [Test]
        public void CanBlock_FirstContactWhileGuarding_OnlyOncePerGroup()
        {
            Assert.IsTrue(GuardFirstContactRules.CanBlock(true, true, 10u, GuardFirstContactRules.NoGroup));
            Assert.IsFalse(GuardFirstContactRules.CanBlock(true, true, 10u, 10u), "같은 행동 두 번째 접촉");
            Assert.IsTrue(GuardFirstContactRules.CanBlock(true, true, 20u, 10u), "다음 행동은 다시 첫 접촉");
            Assert.IsFalse(GuardFirstContactRules.CanBlock(true, false, 10u, 0u), "가드 중 아님");
            Assert.IsFalse(GuardFirstContactRules.CanBlock(false, true, 10u, 0u), "행동이 허용하지 않음");
        }

        [Test]
        public void AttackDefinition_Defaults_KeepExistingBehaviour()
        {
            FEnemyAttackDefinition Attack = new FEnemyAttackDefinition { HitCount = 3, bParryable = false, Damage = 20f };
            Assert.IsFalse(Attack.bUsesChain);
            Assert.AreEqual(3, Attack.InstanceCount);
            Assert.IsFalse(Attack.IsHitParryable(2));
            Assert.AreEqual(20f, Attack.GetPartDamage(0));
            Attack.DecodeInstance(2, out int Hit, out int Part);
            Assert.AreEqual((2, 0), (Hit, Part));
        }

        [Test]
        public void IsHitParryable_LastHitOnlyMask_OnlyLastHitParryable()
        {
            FEnemyAttackDefinition Attack = new FEnemyAttackDefinition { HitCount = 3, bParryable = true, HitParryable = new[] { false, false, true } };
            Assert.IsFalse(Attack.IsHitParryable(0));
            Assert.IsFalse(Attack.IsHitParryable(1));
            Assert.IsTrue(Attack.IsHitParryable(2));
        }

        [Test]
        public void ChainAttack_RopeAndFoot_ReservesAndDecodesParts()
        {
            FEnemyAttackDefinition Attack = ChainAttack(2.5f, 1f, new FEnemyChainPart { Chain = 0, Damage = 46.8f }, new FEnemyChainPart { Chain = 1, Damage = 58.5f });
            Assert.AreEqual(3, Attack.ContactSlots);
            Assert.AreEqual(6, Attack.InstanceCount);
            Attack.DecodeInstance(ChainContactRules.EncodeOffset(0, 2, 1, 3, 2), out int Hit, out int Part);
            Assert.AreEqual((0, 1), (Hit, Part));
            Assert.AreEqual(58.5f, Attack.GetPartDamage(Part));
        }

        [Test]
        public void SelectAttack_BlocksNext_NeverPicksBlockedRightAfter()
        {
            FBossRuleConfig Cfg = new FBossRuleConfig();
            FEnemyAttackDefinition Jump = new FEnemyAttackDefinition { Name = "P04", Range = 10f, Weight = 1f, BlocksNext = new[] { 1 } };
            FEnemyAttackDefinition Slam = new FEnemyAttackDefinition { Name = "P07", Range = 10f, Weight = 1f };
            IBossAttackOption[] Attacks = { Jump, Slam };
            for (int I = 0; I < 20; I++)
            {
                Assert.AreEqual(0, BossRules.SelectAttack(Attacks, 3f, 0, false, 0, Cfg, I / 20f), "P04 직후 P07");
            }

            bool bPickedSlam = false;
            for (int I = 0; I < 20; I++)
            {
                bPickedSlam |= BossRules.SelectAttack(Attacks, 3f, 1, false, 0, Cfg, I / 20f) == 1;
            }

            Assert.IsTrue(bPickedSlam, "금지 조합이 아니면 그대로 고름");
        }

        [Test]
        public void SelectAttack_BlocksOwnIndex_NoRepeat()
        {
            FBossRuleConfig Cfg = new FBossRuleConfig();
            FEnemyAttackDefinition A = new FEnemyAttackDefinition { Range = 10f, Weight = 1f, BlocksNext = new[] { 0 } };
            FEnemyAttackDefinition B = new FEnemyAttackDefinition { Range = 10f, Weight = 1f };
            IBossAttackOption[] Attacks = { A, B };
            for (int I = 0; I < 20; I++)
            {
                Assert.AreEqual(1, BossRules.SelectAttack(Attacks, 3f, 0, false, 0, Cfg, I / 20f));
            }
        }

        [Test]
        public void ChainStrike_CooldownOneSecond_HitsAgainAfterCooldownWithNewId()
        {
            EnemyChainStrike Strike = BuildStrike(out Hurtbox Target, out _);
            List<FTraceHit> Hits = Listen(Target);
            FEnemyAttackDefinition Attack = ChainAttack(2.5f, 1f, new FEnemyChainPart { Chain = 0, Damage = 18f });

            Strike.Begin(Attack, 100u, 0, false, 0f);
            Strike.Tick(0f);
            Strike.Tick(0.5f);
            Strike.Tick(1.0f);
            Strike.Tick(1.5f);
            Strike.Tick(2.0f);

            Assert.AreEqual(3, Hits.Count);
            Assert.AreEqual(100u, Hits[0].AttackInstanceId);
            Assert.AreEqual(100u + (uint)ChainContactRules.EncodeOffset(0, 1, 0, 3, 1), Hits[1].AttackInstanceId);
            Assert.AreEqual(100u, Hits[2].ContactGroup);
        }

        [Test]
        public void ChainStrike_NextAction_CooldownCarriesOver()
        {
            EnemyChainStrike Strike = BuildStrike(out Hurtbox Target, out _);
            List<FTraceHit> Hits = Listen(Target);
            FEnemyAttackDefinition Attack = ChainAttack(1f, 1f, new FEnemyChainPart { Chain = 0, Damage = 18f });

            Strike.Begin(Attack, 100u, 0, false, 0f);
            Strike.Tick(5f);
            Strike.End();
            Strike.Begin(Attack, 200u, 0, false, 0f);
            Strike.Tick(5.4f);
            Strike.Tick(6f);

            Assert.AreEqual(2, Hits.Count);
            Assert.AreEqual(200u, Hits[1].AttackInstanceId);
        }

        [Test]
        public void ChainStrike_RopeAndFootSameMoment_OneHitWithFootDamage()
        {
            EnemyChainStrike Strike = BuildStrike(out Hurtbox Target, out _);
            List<FTraceHit> Hits = Listen(Target);
            FEnemyAttackDefinition Attack = ChainAttack(1f, 1f, new FEnemyChainPart { Chain = 0, Damage = 46.8f }, new FEnemyChainPart { Chain = 1, Damage = 58.5f });
            Attack.bGuardBlocksFirstContact = true;
            Attack.bGuardable = false;

            Strike.Begin(Attack, 300u, 0, false, 0f);
            Strike.Tick(0f);

            Assert.AreEqual(1, Hits.Count);
            Assert.AreEqual(58.5f, Hits[0].Damage);
            Assert.AreEqual(300u + (uint)ChainContactRules.EncodeOffset(0, 0, 1, 2, 2), Hits[0].AttackInstanceId);
            Assert.IsTrue(Hits[0].bGuardBlocksFirstContact);
            Assert.IsFalse(Hits[0].bGuardable);
        }

        [Test]
        public void ChainStrike_TargetOutsideChain_NoHit()
        {
            EnemyChainStrike Strike = BuildStrike(out Hurtbox Target, out _);
            Target.transform.position = new Vector3(0f, 0f, 20f);
            Physics.SyncTransforms();
            List<FTraceHit> Hits = Listen(Target);

            Strike.Begin(ChainAttack(1f, 1f, new FEnemyChainPart { Chain = 0, Damage = 18f }), 1u, 0, false, 0f);
            Strike.Tick(0f);

            Assert.AreEqual(0, Hits.Count);
        }

        private static FEnemyAttackDefinition ChainAttack(float Active, float Cooldown, params FEnemyChainPart[] Parts)
        {
            return new FEnemyAttackDefinition { Name = "Chain", HitShape = EEnemyHitShape.Chain, Active = Active, ContactCooldown = Cooldown, ChainParts = Parts, bGuardable = false };
        }

        private static List<FTraceHit> Listen(Hurtbox Target)
        {
            List<FTraceHit> Hits = new List<FTraceHit>();
            Target.Struck += Hit => Hits.Add(Hit);
            return Hits;
        }

        // 적은 원점, 체인 두 개(끈·발)가 모두 정면 1m의 플레이어 캡슐을 지난다.
        private EnemyChainStrike BuildStrike(out Hurtbox Target, out GameObject Enemy)
        {
            Enemy = Track(new GameObject("Enemy"));
            EnemyStrikeChain Rope = MakeChain(Enemy.transform, "Rope", new Vector3(-1f, 1.5f, 1f), new Vector3(1f, 1.5f, 1f));
            EnemyStrikeChain Foot = MakeChain(Enemy.transform, "Foot", new Vector3(0f, 0.3f, 0.5f), new Vector3(0f, 0.3f, 1.5f));

            GameObject Player = Track(new GameObject("Player"));
            Player.transform.position = new Vector3(0f, 0f, 1f);
            CapsuleCollider Body = Player.AddComponent<CapsuleCollider>();
            Body.center = new Vector3(0f, 0.9f, 0f);
            Body.height = 1.8f;
            Body.radius = 0.35f;
            Body.isTrigger = true;
            Target = Player.AddComponent<Hurtbox>();
            Target.Configure(ECombatTeam.Player, Player.transform);
            Physics.SyncTransforms();

            return new EnemyChainStrike(Enemy.transform, new[] { Rope, Foot });
        }

        private EnemyStrikeChain MakeChain(Transform Parent, string Name, Vector3 From, Vector3 To)
        {
            GameObject Root = Track(new GameObject(Name));
            Root.transform.SetParent(Parent, false);
            Transform A = Track(new GameObject("A")).transform;
            Transform B = Track(new GameObject("B")).transform;
            A.SetParent(Root.transform, false);
            B.SetParent(Root.transform, false);
            A.position = From;
            B.position = To;
            EnemyStrikeChain Chain = Root.AddComponent<EnemyStrikeChain>();
            SerializedObject So = new SerializedObject(Chain);
            SerializedProperty Bones = So.FindProperty("Bones");
            Bones.arraySize = 2;
            Bones.GetArrayElementAtIndex(0).objectReferenceValue = A;
            Bones.GetArrayElementAtIndex(1).objectReferenceValue = B;
            So.FindProperty("RootRadius").floatValue = 0.05f;
            So.FindProperty("TipRadius").floatValue = 0.15f;
            So.ApplyModifiedPropertiesWithoutUndo();
            return Chain;
        }

        private GameObject Track(GameObject Go)
        {
            Spawned.Add(Go);
            return Go;
        }
    }
}
