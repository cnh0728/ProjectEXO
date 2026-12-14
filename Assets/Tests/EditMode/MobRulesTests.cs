using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MobRulesTests
    {
        private sealed class Option : IMobAttackOption
        {
            public float MinRange { get; set; }
            public float MaxRange { get; set; }
            public float Weight { get; set; }
        }

        // 금군 행동 요약 표: A01 40 / A02 20 / A03 20 (2.5m 이내), A04 10 / A05 10 (4~8m)
        private static readonly Option[] Attacks =
        {
            new Option { MinRange = 0f, MaxRange = 2.5f, Weight = 40f },
            new Option { MinRange = 0f, MaxRange = 2.5f, Weight = 20f },
            new Option { MinRange = 0f, MaxRange = 2.5f, Weight = 20f },
            new Option { MinRange = 4f, MaxRange = 8f, Weight = 10f },
            new Option { MinRange = 4f, MaxRange = 8f, Weight = 10f },
        };

        private static FMobSenses Senses(bool bDetected = false, float Nearest = 100f, float Shooter = 100f, bool bAttacking = false, float RandomAttack = 0f, float RandomInterval = 0f)
        {
            return new FMobSenses(bDetected, Nearest, Shooter, bAttacking, RandomAttack, RandomInterval);
        }

        private static MobRuleState Engaged(FMobRuleConfig Cfg, float Now)
        {
            MobRuleState S = new MobRuleState();
            MobRules.Tick(S, Cfg, Attacks, Senses(true, 5f), Now - Cfg.AlertDuration);
            MobRules.Tick(S, Cfg, Attacks, Senses(true, 5f), Now); // 5m는 첫 공격 사거리 밖이라 추적만 한다
            Assert.AreEqual(EEnemyState.Normal, S.State);
            return S;
        }

        [Test]
        public void Tick_PatrolWithoutPlayer_Patrols()
        {
            MobRuleState S = new MobRuleState();
            FMobDecision D = MobRules.Tick(S, new FMobRuleConfig(), Attacks, Senses(), 0f);
            Assert.AreEqual(EMobAction.Patrol, D.Action);
            Assert.AreEqual(EEnemyState.Patrol, S.State);
            Assert.IsFalse(S.bEngaged);
        }

        [Test]
        public void Tick_Detected_AlertsThenFirstAttackIsFixed()
        {
            FMobRuleConfig Cfg = new FMobRuleConfig();
            MobRuleState S = new MobRuleState();
            Assert.AreEqual(EMobAction.Hold, MobRules.Tick(S, Cfg, Attacks, Senses(true, 2f), 0f).Action);
            Assert.AreEqual(EEnemyState.Alert, S.State);

            // 난수가 다른 공격을 가리켜도 첫 공격은 A01
            FMobDecision D = MobRules.Tick(S, Cfg, Attacks, Senses(true, 2f, RandomAttack: 0.99f), Cfg.AlertDuration);
            Assert.AreEqual(EMobAction.Attack, D.Action);
            Assert.AreEqual(0, D.AttackIndex);
        }

        [Test]
        public void Tick_FirstAttackOutOfRange_ChasesInsteadOfCharging()
        {
            FMobRuleConfig Cfg = new FMobRuleConfig();
            MobRuleState S = Engaged(Cfg, 10f);
            Assert.AreEqual(EMobAction.Chase, MobRules.Tick(S, Cfg, Attacks, Senses(true, 6f), 10f).Action);
        }

        [Test]
        public void Tick_AfterAttackEnds_WaitsIntervalBeforeNextAttack()
        {
            FMobRuleConfig Cfg = new FMobRuleConfig();
            MobRuleState S = Engaged(Cfg, 10f);
            Assert.AreEqual(EMobAction.Attack, MobRules.Tick(S, Cfg, Attacks, Senses(true, 2f), 10f).Action);
            Assert.AreEqual(EMobAction.Hold, MobRules.Tick(S, Cfg, Attacks, Senses(true, 2f, bAttacking: true), 10.5f).Action);

            // 11초에 공격 종료, 간격 난수 1 → 1.5초
            Assert.AreEqual(EMobAction.Chase, MobRules.Tick(S, Cfg, Attacks, Senses(true, 2f, RandomInterval: 1f), 11f).Action);
            Assert.AreEqual(EMobAction.Chase, MobRules.Tick(S, Cfg, Attacks, Senses(true, 2f), 12.4f).Action);
            Assert.AreEqual(EMobAction.Attack, MobRules.Tick(S, Cfg, Attacks, Senses(true, 2f), 12.5f).Action);
        }

        [Test]
        public void SelectAttack_GapBetweenMeleeAndCharge_HasNoCandidate()
        {
            Assert.AreEqual(-1, MobRules.SelectAttack(Attacks, 3f, -1, false, new FMobRuleConfig(), 0.5f));
            Assert.AreEqual(-1, MobRules.SelectAttack(Attacks, 9f, -1, false, new FMobRuleConfig(), 0.5f));
        }

        [Test]
        public void SelectAttack_Melee_FollowsWeights()
        {
            FMobRuleConfig Cfg = new FMobRuleConfig();
            // 40/20/20 → 경계 0.5, 0.75
            Assert.AreEqual(0, MobRules.SelectAttack(Attacks, 2f, -1, false, Cfg, 0.49f));
            Assert.AreEqual(1, MobRules.SelectAttack(Attacks, 2f, -1, false, Cfg, 0.51f));
            Assert.AreEqual(2, MobRules.SelectAttack(Attacks, 2f, -1, false, Cfg, 0.76f));
            Assert.AreEqual(2, MobRules.SelectAttack(Attacks, 2f, -1, false, Cfg, 1f));
        }

        [Test]
        public void SelectAttack_LastAttack_WeightHalved()
        {
            // 직전이 A01이면 20/20/20 → 경계 1/3
            Assert.AreEqual(1, MobRules.SelectAttack(Attacks, 2f, 0, false, new FMobRuleConfig(), 0.4f));
        }

        [Test]
        public void SelectAttack_ChargeRange_PicksOnlyChargeAttacks()
        {
            FMobRuleConfig Cfg = new FMobRuleConfig();
            Assert.AreEqual(3, MobRules.SelectAttack(Attacks, 6f, -1, false, Cfg, 0.49f));
            Assert.AreEqual(4, MobRules.SelectAttack(Attacks, 6f, -1, false, Cfg, 0.51f));
        }

        [Test]
        public void Tick_AllPlayersBeyondDisengageRange_HealsAndReturnsToPatrol()
        {
            FMobRuleConfig Cfg = new FMobRuleConfig();
            MobRuleState S = Engaged(Cfg, 10f);
            FMobDecision D = MobRules.Tick(S, Cfg, Attacks, Senses(false, 15f), 10f);
            Assert.AreEqual(EMobAction.Patrol, D.Action);
            Assert.IsTrue(D.bHealFull);
            Assert.AreEqual(EEnemyState.Patrol, S.State);
            Assert.IsFalse(S.bEngaged);
        }

        [Test]
        public void OnHit_NotAttacking_HitstunRestartsOnRehit()
        {
            FMobRuleConfig Cfg = new FMobRuleConfig();
            MobRuleState S = Engaged(Cfg, 10f);
            FMobHitResult R = MobRules.OnHit(S, Cfg, new FMobHit(EPlayerSkill.DodgeAttack, 2f, false), 10f);
            Assert.AreEqual(EMobHitReaction.Hitstun, R.Reaction);
            Assert.AreEqual(1f, R.DamageMultiplier);
            MobRules.OnHit(S, Cfg, new FMobHit(EPlayerSkill.DodgeAttack, 2f, false), 10.2f);
            Assert.AreEqual(EMobAction.Hold, MobRules.Tick(S, Cfg, Attacks, Senses(true, 2f), 10.4f).Action);
            Assert.AreNotEqual(EMobAction.Hold, MobRules.Tick(S, Cfg, Attacks, Senses(true, 2f), 10.5f).Action);
        }

        [Test]
        public void SettleScripted_ReleasesGuardAndFinishedStun()
        {
            MobRuleState S = new MobRuleState();
            S.State = EEnemyState.Guard;
            MobRules.SettleScripted(S, 0f);
            Assert.AreEqual(EEnemyState.Patrol, S.State, "가드에 갇히지 않는다");

            S.State = EEnemyState.Stunned;
            S.StateUntil = 1f;
            MobRules.SettleScripted(S, 0.5f);
            Assert.AreEqual(EEnemyState.Stunned, S.State, "경직은 시간만큼 유지");
            Assert.IsFalse(MobRules.HearSound(S, new FMobRuleConfig(), 0.5f), "경직 중에는 못 듣는다");
            MobRules.SettleScripted(S, 1f);
            Assert.AreEqual(EEnemyState.Patrol, S.State);
            Assert.IsTrue(MobRules.HearSound(S, new FMobRuleConfig(), 1f), "풀리면 방울을 듣는다");
            S.Reset();

            S.State = EEnemyState.Investigate;
            MobRules.SettleScripted(S, 9f);
            Assert.AreEqual(EEnemyState.Investigate, S.State, "방울 확인은 끊지 않는다");
        }

        [Test]
        public void OnHit_WhileAttacking_FlinchesWithoutStateChange()
        {
            FMobRuleConfig Cfg = new FMobRuleConfig();
            MobRuleState S = Engaged(Cfg, 10f);
            FMobHitResult R = MobRules.OnHit(S, Cfg, new FMobHit(EPlayerSkill.HeavyAttack, 2f, true), 10f);
            Assert.AreEqual(EMobHitReaction.Flinch, R.Reaction);
            Assert.AreEqual(EEnemyState.Normal, S.State);
        }

        [Test]
        public void OnHit_TwoLightHits_GuardsAndBlocksLightAttacks()
        {
            FMobRuleConfig Cfg = new FMobRuleConfig();
            MobRuleState S = Engaged(Cfg, 10f);
            FMobHit Light = new FMobHit(EPlayerSkill.LightAttack, 2f, false);
            Assert.AreEqual(1f, MobRules.OnHit(S, Cfg, Light, 10f).DamageMultiplier);
            Assert.AreEqual(1f, MobRules.OnHit(S, Cfg, Light, 10.4f).DamageMultiplier, "가드를 올리게 한 2타째는 그대로 맞는다");
            Assert.AreEqual(EEnemyState.Guard, S.State);
            Assert.AreEqual(0f, MobRules.OnHit(S, Cfg, Light, 10.8f).DamageMultiplier);
            Assert.AreEqual(0.3f, MobRules.OnHit(S, Cfg, new FMobHit(EPlayerSkill.DodgeAttack, 2f, false), 10.9f).DamageMultiplier);
            Assert.AreEqual(EEnemyState.Guard, S.State);
        }

        [Test]
        public void OnHit_LightStreak_ResetsByOtherSkillOrTimeout()
        {
            FMobRuleConfig Cfg = new FMobRuleConfig();
            MobRuleState S = Engaged(Cfg, 10f);
            FMobHit Light = new FMobHit(EPlayerSkill.LightAttack, 2f, false);
            MobRules.OnHit(S, Cfg, Light, 10f);
            MobRules.OnHit(S, Cfg, new FMobHit(EPlayerSkill.HeavyAttack, 2f, false), 10.3f);
            MobRules.OnHit(S, Cfg, Light, 10.6f);
            Assert.AreNotEqual(EEnemyState.Guard, S.State);
            MobRules.OnHit(S, Cfg, Light, 12.7f); // 2초 넘게 지남
            Assert.AreNotEqual(EEnemyState.Guard, S.State);
        }

        [Test]
        public void OnHit_SecondLightHitWhileAttacking_GuardsAfterAttackEnds()
        {
            FMobRuleConfig Cfg = new FMobRuleConfig();
            MobRuleState S = Engaged(Cfg, 10f);
            FMobHit Light = new FMobHit(EPlayerSkill.LightAttack, 2f, true);
            MobRules.OnHit(S, Cfg, Light, 10f);
            MobRules.OnHit(S, Cfg, Light, 10.3f);
            Assert.AreEqual(EEnemyState.Normal, S.State);
            MobRules.Tick(S, Cfg, Attacks, Senses(true, 2f), 10.5f);
            Assert.AreEqual(EEnemyState.Guard, S.State);
        }

        [Test]
        public void Guard_ReleasesAfterComboGapPlusDelay()
        {
            FMobRuleConfig Cfg = new FMobRuleConfig();
            MobRuleState S = Engaged(Cfg, 10f);
            FMobHit Light = new FMobHit(EPlayerSkill.LightAttack, 2f, false);
            MobRules.OnHit(S, Cfg, Light, 10f);
            MobRules.OnHit(S, Cfg, Light, 10.4f);
            float Release = 10.4f + Cfg.GuardComboGapSeconds + Cfg.GuardReleaseDelay;
            Assert.AreEqual(EMobAction.Hold, MobRules.Tick(S, Cfg, Attacks, Senses(true, 2f), Release - 0.05f).Action);
            MobRules.Tick(S, Cfg, Attacks, Senses(true, 2f), Release + 0.01f);
            Assert.AreEqual(EEnemyState.Normal, S.State);
            Assert.AreEqual(0, S.LightHitStreak);
        }

        [Test]
        public void OnHit_HeavyAttackOnGuard_BreaksGuardAndStuns()
        {
            FMobRuleConfig Cfg = new FMobRuleConfig();
            MobRuleState S = Engaged(Cfg, 10f);
            FMobHit Light = new FMobHit(EPlayerSkill.LightAttack, 2f, false);
            MobRules.OnHit(S, Cfg, Light, 10f);
            MobRules.OnHit(S, Cfg, Light, 10.4f);

            FMobHitResult R = MobRules.OnHit(S, Cfg, new FMobHit(EPlayerSkill.HeavyAttack, 2f, false), 11f);
            Assert.AreEqual(EMobHitReaction.GuardBreak, R.Reaction);
            Assert.AreEqual(0.3f, R.DamageMultiplier);
            Assert.AreEqual(EEnemyState.Stunned, S.State);
            Assert.AreEqual(11f + Cfg.GuardBreakStunDuration, S.StateUntil, 0.0001f);

            // 경직 중 재피격은 가드 브레이크 경직을 줄이지 않고, 피해는 1배
            Assert.AreEqual(1f, MobRules.OnHit(S, Cfg, new FMobHit(EPlayerSkill.DodgeAttack, 2f, false), 11.1f).DamageMultiplier);
            Assert.AreEqual(11f + Cfg.GuardBreakStunDuration, S.StateUntil, 0.0001f);
        }

        [Test]
        public void Bow_OnlyPatrollingMobsJoin()
        {
            FMobRuleConfig Cfg = new FMobRuleConfig();
            Assert.IsTrue(MobRules.TryStartBow(new MobRuleState(), Cfg, 0f));
            Assert.IsFalse(MobRules.TryStartBow(Engaged(Cfg, 10f), Cfg, 10f));
        }

        [Test]
        public void Bow_IgnoresDetection_AndReturnsToPatrolWhenNotHit()
        {
            FMobRuleConfig Cfg = new FMobRuleConfig();
            MobRuleState S = new MobRuleState();
            MobRules.TryStartBow(S, Cfg, 0f);
            Assert.AreEqual(EMobAction.Hold, MobRules.Tick(S, Cfg, Attacks, Senses(true, 2f), 1f).Action);
            Assert.AreEqual(EEnemyState.Bowing, S.State);
            Assert.AreEqual(EMobAction.Patrol, MobRules.Tick(S, Cfg, Attacks, Senses(), Cfg.BowDuration).Action);
        }

        [Test]
        public void Bow_HitWhileBowing_TakesReducedDamage_ThenAttacksAfterBow()
        {
            FMobRuleConfig Cfg = new FMobRuleConfig();
            MobRuleState S = new MobRuleState();
            MobRules.TryStartBow(S, Cfg, 0f);
            FMobHitResult R = MobRules.OnHit(S, Cfg, new FMobHit(EPlayerSkill.HeavyAttack, 2f, false), 1f);
            Assert.AreEqual(Cfg.BowDamageMultiplier, R.DamageMultiplier);
            Assert.AreEqual(EMobHitReaction.None, R.Reaction);
            Assert.AreEqual(EEnemyState.Bowing, S.State);

            FMobDecision D = MobRules.Tick(S, Cfg, Attacks, Senses(true, 2f), Cfg.BowDuration);
            Assert.AreEqual(EMobAction.Attack, D.Action);
            Assert.AreEqual(Cfg.FirstAttackIndex, D.AttackIndex);
        }

        [Test]
        public void RangedHitFromBeyondDisengageRange_ChasesShooter_HealsAndGivesUpAfterLimit()
        {
            FMobRuleConfig Cfg = new FMobRuleConfig();
            MobRuleState S = new MobRuleState();
            FMobHitResult R = MobRules.OnHit(S, Cfg, new FMobHit(EPlayerSkill.Ranged, 20f, false), 0f);
            Assert.IsTrue(R.bHealFull);
            Assert.IsTrue(S.bRangedChase);

            FMobDecision D = MobRules.Tick(S, Cfg, Attacks, Senses(false, 20f, 20f), Cfg.HitstunDuration);
            Assert.AreEqual(EMobAction.Chase, D.Action);
            Assert.IsTrue(D.bChaseShooter);

            D = MobRules.Tick(S, Cfg, Attacks, Senses(false, 20f, 20f), Cfg.RangedChaseMaxSeconds);
            Assert.AreEqual(EMobAction.Patrol, D.Action);
            Assert.IsTrue(D.bHealFull);
        }

        [Test]
        public void RangedChase_ShooterWithinRange_BecomesNormalCombat()
        {
            FMobRuleConfig Cfg = new FMobRuleConfig();
            MobRuleState S = new MobRuleState();
            MobRules.OnHit(S, Cfg, new FMobHit(EPlayerSkill.Ranged, 20f, false), 0f);
            FMobDecision D = MobRules.Tick(S, Cfg, Attacks, Senses(false, 12f, 12f), 1f);
            Assert.AreEqual(EMobAction.Chase, D.Action);
            Assert.IsFalse(D.bChaseShooter);
            Assert.IsFalse(S.bRangedChase);
        }

        [Test]
        public void Dead_HoldsAndIgnoresHits()
        {
            FMobRuleConfig Cfg = new FMobRuleConfig();
            MobRuleState S = Engaged(Cfg, 10f);
            MobRules.ApplyDeath(S);
            Assert.AreEqual(EMobAction.Hold, MobRules.Tick(S, Cfg, Attacks, Senses(true, 2f), 11f).Action);
            Assert.AreEqual(0f, MobRules.OnHit(S, Cfg, new FMobHit(EPlayerSkill.LightAttack, 2f, false), 11f).DamageMultiplier);
            Assert.AreEqual(EEnemyState.Dead, S.State);
        }

        [Test]
        public void AttackDefinition_MultiHit_DurationCountsEveryHitAndGap()
        {
            FEnemyAttackDefinition Attack = new FEnemyAttackDefinition { Windup = 0.5f, Active = 0.2f, Recovery = 1.2f, HitCount = 3, HitInterval = 0.4f };
            Assert.AreEqual(1.4f, Attack.StrikeDuration, 0.0001f);
            Assert.AreEqual(3.1f, Attack.TotalDuration, 0.0001f);

            Attack.HitCount = 0; // 잘못된 데이터도 1타로 본다
            Assert.AreEqual(0.2f, Attack.StrikeDuration, 0.0001f);
        }

        // DEC-064 ⑧: 패링 경직은 없애지 않고 데이터 0초. 가드 불가였던 기존 공격은 계속 가드 불가
        [Test]
        public void EnemyCombatData_ParryStaggerIsZero_AndUnparryableStaysUnguardable()
        {
            foreach (string Guid in AssetDatabase.FindAssets("t:EnemyCombatData"))
            {
                string Path = AssetDatabase.GUIDToAssetPath(Guid);
                FEnemyCombatConfig Config = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(Path).Config;
                Assert.AreEqual(0f, Config.ParriedStaggerDuration, Path + ": 패링 경직은 기본 0초 (DEC-064 ⑧)");
                foreach (FEnemyAttackDefinition Attack in Config.Attacks)
                {
                    Assert.IsFalse(!Attack.bParryable && Attack.bGuardable, Path + " / " + Attack.Name + ": 패링 불가인데 가드 가능 (DEC-060 ②)");
                }
            }
        }

        // 빠지면 보스 수치로 동작하거나 제자리에 선다 (DEC-027)
        [Test]
        public void MobPrefab_ReferencesMobDataAndPatrolPoint()
        {
            UnityEngine.GameObject Prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/PF_Enemy_Mob01.prefab");
            Assert.IsNotNull(Prefab, "PF_Enemy_Mob01 프리팹이 없습니다.");
            SerializedObject Brain = new SerializedObject(Prefab.GetComponent<ProjectEXO.Gameplay.EnemyBrain>());
            EnemyCombatData Data = Brain.FindProperty("Data").objectReferenceValue as EnemyCombatData;
            Assert.IsNotNull(Data, "EnemyBrain.Data");
            Assert.IsTrue(Data.Config.bUsesMobRules, "금군 프리팹의 데이터는 bUsesMobRules가 켜져 있어야 합니다.");
            UnityEngine.Transform PatrolB = Brain.FindProperty("PatrolPointB").objectReferenceValue as UnityEngine.Transform;
            Assert.IsNotNull(PatrolB, "EnemyBrain.PatrolPointB");
            Assert.IsTrue(PatrolB.IsChildOf(Prefab.transform), "PatrolPointB는 프리팹 안의 오브젝트여야 합니다.");
        }

        [Test]
        public void GameLevelScene_HasPlannedMobs_BowFocusPoint_AndNavMeshData()
        {
            const string ScenePath = "Assets/Scenes/LV_Game_Gyeongbokgung.unity";
            string Scene = System.IO.File.ReadAllText(ScenePath);
            string MobGuid = AssetDatabase.AssetPathToGUID("Assets/Prefabs/PF_Enemy_Mob01.prefab");
            Assert.IsNotEmpty(MobGuid);

            int MobCount = System.Text.RegularExpressions.Regex.Matches(Scene, "m_SourcePrefab: \\{fileID: \\d+, guid: " + MobGuid).Count;
            Assert.AreEqual(19, MobCount, "금군 배치 수 (기획안 4-5: Z02 7마리 + Z04 10마리, + Z01 튜토리얼 전용 2마리)");
            Assert.AreEqual(2, System.Text.RegularExpressions.Regex.Matches(Scene, "value: Mob01_Z01_").Count, "Z01에는 튜토리얼 전용 금군만 있다");
            Assert.AreEqual(2, System.Text.RegularExpressions.Regex.Matches(Scene, "value: Mob01_Z01_Tut_").Count, "Z01 금군 이름은 Mob01_Z01_Tut_*");
            Assert.AreEqual(2, System.Text.RegularExpressions.Regex.Matches(Scene, "propertyPath: bTutorialOnly\\s+value: 1").Count, "Z01 튜토리얼 금군만 bTutorialOnly (튜토리얼 뒤 다시 나오지 않아야 스폰 근처가 비어 있다)");
            Assert.AreEqual(7, System.Text.RegularExpressions.Regex.Matches(Scene, "value: Mob01_Z02_").Count, "Z02 배치 수");
            Assert.AreEqual(10, System.Text.RegularExpressions.Regex.Matches(Scene, "value: Mob01_Z04_").Count, "Z04 배치 수");

            string FocusGuid = AssetDatabase.AssetPathToGUID("Assets/Scripts/Gameplay/Enemy/BowFocusPoint.cs");
            StringAssert.Contains("guid: " + FocusGuid, Scene, "절 기준점(BowFocusPoint)이 씬에 없습니다.");

            string NavGuid = AssetDatabase.AssetPathToGUID("Assets/Scenes/LV_Game_Gyeongbokgung/NavMesh-LV_Game_Gyeongbokgung.asset");
            Assert.IsNotEmpty(NavGuid, "구운 NavMesh 데이터 에셋이 없습니다.");
            StringAssert.Contains("guid: " + NavGuid, Scene, "씬의 NavMeshSurface가 구운 데이터를 가리키지 않습니다.");
        }

        // DEC-027: 일반몹 데이터가 규칙이 기대하는 형태인지 (어긋나면 런타임에 공격을 못 고른다)
        [Test]
        public void EnemyCombatData_MobRules_AreSelectable()
        {
            bool bFoundMob = false;
            foreach (string Guid in AssetDatabase.FindAssets("t:EnemyCombatData"))
            {
                string Path = AssetDatabase.GUIDToAssetPath(Guid);
                FEnemyCombatConfig Config = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(Path).Config;
                if (!Config.bUsesMobRules)
                {
                    continue;
                }

                bFoundMob = true;
                FMobRuleConfig Mob = Config.Mob;
                Assert.IsFalse(Config.bUsesPosture, Path + ": 일반몹은 태세 게이지가 없습니다 (기획안 3-1).");
                Assert.Less(Mob.FirstAttackIndex, Config.Attacks.Length, Path + ": FirstAttackIndex");
                Assert.LessOrEqual(Mob.AttackIntervalMin, Mob.AttackIntervalMax, Path);
                Assert.Less(Mob.DetectRange, Mob.DisengageRange, Path + ": 감지 범위가 이탈 거리 이상이면 감지 즉시 이탈합니다.");
                foreach (FEnemyAttackDefinition Attack in Config.Attacks)
                {
                    Assert.Greater(Attack.Weight, 0f, Path + " / " + Attack.Name);
                    Assert.Less(Attack.MinRange, Attack.Range, Path + " / " + Attack.Name);
                    Assert.LessOrEqual(Attack.Range, Mob.DisengageRange, Path + " / " + Attack.Name);
                    // 타임라인이 음수·0이 되지 않게, 개발자 지시 "일반몹 공격은 전부 패링 가능"
                    Assert.GreaterOrEqual(Attack.HitCount, 1, Path + " / " + Attack.Name);
                    Assert.Greater(Attack.Active, 0f, Path + " / " + Attack.Name);
                    Assert.GreaterOrEqual(Attack.HitInterval, 0f, Path + " / " + Attack.Name);
                    Assert.IsTrue(Attack.bParryable, Path + " / " + Attack.Name + ": 일반몹 공격은 전부 패링 가능 (DEC-064 ⑥)");
                    Assert.LessOrEqual(Attack.LungeDistance, Attack.Range, Path + " / " + Attack.Name + ": 돌진 거리가 사용 거리보다 깁니다.");
                }
            }

            Assert.IsTrue(bFoundMob, "bUsesMobRules가 켜진 EnemyCombatData(DA_Enemy_Mob01)가 없습니다.");
        }
    }
}
