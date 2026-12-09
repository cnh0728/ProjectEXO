using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    // 최종보스 4단계: DA_Enemy_FinalBoss ↔ 프리팹·애니메이터·연출 데이터가 어긋나지 않는지, 기획 가중치 표가 데이터와 같은지.
    public sealed class FinalBossDataTests
    {
        private const string DataPath = "Assets/Data/Combat/DA_Enemy_FinalBoss.asset";
        private const string PrefabPath = "Assets/Prefabs/PF_Enemy_FinalBoss.prefab";
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_FinalBoss.asset";

        private static FEnemyCombatConfig Config => AssetDatabase.LoadAssetAtPath<EnemyCombatData>(DataPath).Config;

        private static HashSet<string> Triggers(GameObject Prefab)
        {
            Animator Model = Prefab.GetComponentInChildren<Animator>(true);
            Assert.IsNotNull(Model, Prefab.name);
            var Controller = Model.runtimeAnimatorController as UnityEditor.Animations.AnimatorController;
            Assert.IsNotNull(Controller, Prefab.name);
            var Names = new HashSet<string>();
            foreach (AnimatorControllerParameter P in Controller.parameters)
            {
                if (P.type == AnimatorControllerParameterType.Trigger) Names.Add(P.name);
            }

            return Names;
        }

        // 판정은 캐릭터 위치 기준이라 몸이 뜨는 클립은 보이는 몸과 맞는 몸이 어긋난다 (P07·P09 Archer_Skill 클립, 2026-11-30)
        [Test]
        public void ActionClips_StayNearGround()
        {
            EditorCurveBinding BodyY = EditorCurveBinding.FloatCurve("", typeof(Animator), "RootT.y");
            FEnemyCombatConfig Cfg = Config;
            for (int I = 0; I < Cfg.Attacks.Length; I++)
            {
                FEnemyAttackDefinition Attack = Cfg.Attacks[I];
                // 넋 공격은 원본 미니보스 몸이 원본 클립을 그대로 재생한다 (국무 몸 기준 검사가 아님)
                if (Attack.Clip == null || Cfg.IsSpiritAttack(I)) continue;
                AnimationCurve Curve = AnimationUtility.GetEditorCurve(Attack.Clip, BodyY);
                if (Curve == null) continue;
                float Min = float.MaxValue, Max = float.MinValue;
                for (float T = 0f; T <= Attack.Clip.length; T += 0.05f)
                {
                    float Y = Curve.Evaluate(T);
                    Min = Mathf.Min(Min, Y);
                    Max = Mathf.Max(Max, Y);
                }

                Assert.LessOrEqual(Max - Min, 0.5f, Attack.Name + " " + Attack.Clip.name);
            }
        }

        [Test]
        public void SpiritAttacks_MatchMiniBossGuardRules()
        {
            List<FEnemyAttackDefinition> MiniBossAttacks = new List<FEnemyAttackDefinition>(AssetDatabase.LoadAssetAtPath<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_MiniBoss01.asset").Config.Attacks);
            MiniBossAttacks.AddRange(AssetDatabase.LoadAssetAtPath<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_MiniBoss02.asset").Config.Attacks);
            int Checked = 0;
            foreach (FEnemySpiritDefinition Kind in Config.Spirit.Kinds)
            {
                foreach (int Index in Kind.AttackIndices)
                {
                    FEnemyAttackDefinition Copy = Config.Attacks[Index];
                    FEnemyAttackDefinition Source = MiniBossAttacks.Find(A => Copy.Name.EndsWith(A.Name));
                    Assert.IsNotNull(Source, Copy.Name);
                    Assert.AreEqual(Source.GuardBreakStun, Copy.GuardBreakStun, Copy.Name);
                    Assert.AreEqual(Source.StaminaDamage, Copy.StaminaDamage, Copy.Name);
                    Assert.AreEqual(Source.bGuardable, Copy.bGuardable, Copy.Name);
                    Assert.AreEqual(Source.bParryable, Copy.bParryable, Copy.Name);
                    Assert.AreEqual(Source.HitShape, Copy.HitShape, Copy.Name);
                    Assert.AreEqual(Source.ChainMotion, Copy.ChainMotion, Copy.Name + ": 상모 끈 움직임은 원본 그대로");
                    Checked++;
                }
            }

            Assert.AreEqual(5, Checked, "여령 3 + 연희 2 (좌우 상모는 닿지 않아 뺌)");
        }

        [TestCase("여령", "Assets/Art/Characters/MiniBoss_01/Models/SK_MiniBoss01_Yeoryeong.fbx", 0)]
        [TestCase("연희", "Assets/Art/Characters/MiniBoss_02/Models/SK_MB2_Yeonhui.fbx", 3)]
        public void SpiritPrefabs_UseMiniBossModelAndSpiritMaterial(string KindName, string ModelPath, int ExpectedChains)
        {
            FEnemySpiritDefinition Kind = System.Array.Find(Config.Spirit.Kinds, K => K.Name == KindName);
            Assert.IsNotNull(Kind, KindName);
            Animator Body = Kind.Prefab.GetComponentInChildren<Animator>(true);
            Assert.AreEqual(ModelPath, AssetDatabase.GetAssetPath(Body.avatar), KindName + ": 미니보스 정식 모델");
            Assert.AreSame(Body, new SerializedObject(Kind.Prefab.GetComponent<EnemyAnimatorDriver>()).FindProperty("TargetAnimator").objectReferenceValue);
            Material Spirit = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Characters/FinalBoss/Materials/M_FinalBoss_Spirit.mat");
            foreach (SkinnedMeshRenderer R in Kind.Prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                foreach (Material M in R.sharedMaterials) Assert.AreSame(Spirit, M, KindName + "/" + R.name);
            }

            SerializedProperty Chains = new SerializedObject(Kind.Prefab.GetComponent<EnemyAttackPlayback>()).FindProperty("StrikeChains");
            Assert.AreEqual(ExpectedChains, Chains.arraySize, KindName);
            for (int I = 0; I < Chains.arraySize; I++)
            {
                EnemyStrikeChain Chain = Chains.GetArrayElementAtIndex(I).objectReferenceValue as EnemyStrikeChain;
                Assert.IsNotNull(Chain, KindName + " 체인 " + I);
                Assert.IsTrue(Chain.transform.IsChildOf(Kind.Prefab.transform), KindName + ": 체인은 넋 안의 본이어야 한다");
            }

            foreach (Component C in Kind.Prefab.GetComponentsInChildren<Component>(true))
            {
                Assert.IsNotNull(C, KindName + ": 빠진 스크립트");
                Assert.IsFalse(C is Hurtbox, KindName + ": 넋은 맞지 않는다");
            }
        }

        [Test]
        public void ApproachActions_HaveTimeout()
        {
            int Count = 0;
            foreach (FEnemyAttackDefinition Attack in Config.Attacks)
            {
                if (Attack.Kind != EBossActionKind.Approach) continue;
                Count++;
                Assert.Greater(Attack.ApproachTimeout, 0f, Attack.Name);
            }

            Assert.AreEqual(2, Count);
        }

        [Test]
        public void PickWaypoint_SkipsCornerAlreadyReached()
        {
            Vector3[] Corners = { new Vector3(0f, 0f, 0f), new Vector3(0.28f, 0f, 0f), new Vector3(0.6f, 0f, -0.4f), new Vector3(0.6f, 0f, -3f) };
            Vector3 Destination = new Vector3(0.6f, 0f, -3f);

            Assert.AreEqual(Corners[2], EnemyBrain.PickWaypoint(Corners, 4, Vector3.zero, Destination, 0.3f));
            Assert.AreEqual(Corners[1], EnemyBrain.PickWaypoint(Corners, 4, new Vector3(-1f, 0f, 0f), Destination, 0.3f));
            Assert.AreEqual(Destination, EnemyBrain.PickWaypoint(Corners, 2, Vector3.zero, Destination, 0.3f));
            Assert.AreEqual(Destination, EnemyBrain.PickWaypoint(Corners, 0, Vector3.zero, Destination, 0.3f));
        }

        [Test]
        public void Prefab_UsesFinalBossData()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(Prefab);
            Object Data = new SerializedObject(Prefab.GetComponent<EnemyBrain>()).FindProperty("Data").objectReferenceValue;
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<EnemyCombatData>(DataPath), Data);
        }

        [Test]
        public void PlayedActions_HaveClipAndTriggerInTheirAnimator()
        {
            FEnemyCombatConfig Cfg = Config;
            HashSet<string> BossTriggers = Triggers(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            for (int I = 0; I < Cfg.Attacks.Length; I++)
            {
                FEnemyAttackDefinition Attack = Cfg.Attacks[I];
                if (Attack.Kind == EBossActionKind.Approach)
                {
                    continue; // 다가가기·추적은 재생하지 않는다
                }

                Assert.IsNotNull(Attack.Clip, Attack.Name);
                FEnemySpiritDefinition Kind = System.Array.Find(Cfg.Spirit.Kinds, K => System.Array.IndexOf(K.AttackIndices, I) >= 0);
                HashSet<string> Expected = Kind != null ? Triggers(Kind.Prefab) : BossTriggers;
                Assert.IsTrue(Expected.Contains(Attack.AnimatorTrigger), $"{Attack.Name}: 트리거 '{Attack.AnimatorTrigger}'가 애니메이터에 없다");
            }
        }

        // 기획 7-3 행동 선택 규칙 표 (구간별 합 100). 변형 둘은 50:50으로 나눠 넣었다.
        [TestCase(1f, 35f + 25f + 15f + 25f)]
        [TestCase(3f, 50f + 20f + 30f)]
        [TestCase(6f, 50f + 50f)]
        [TestCase(15f, 60f + 40f)]
        public void BandWeights_MatchDesignTable(float Distance, float Expected)
        {
            float Sum = 0f;
            foreach (FEnemyAttackDefinition Attack in Config.Attacks)
            {
                Sum += BossRules.GetDistanceWeight(Attack, Distance);
            }

            Assert.AreEqual(Expected, Sum, 0.001f);
        }

        [Test]
        public void PhaseTwo_StartsWithFlowerRainThatIgnoresPhasePower()
        {
            FEnemyCombatConfig Cfg = Config;
            Assert.AreEqual(1, Cfg.Boss.Phases.Length);
            FEnemyAttackDefinition First = Cfg.Attacks[Cfg.Boss.Phases[0].FirstAttackIndex];
            StringAssert.StartsWith("FB_P09", First.Name);
            Assert.IsTrue(First.bIgnoresPhasePower);
            Assert.AreEqual(0f, First.Weight);
            Assert.IsTrue(Cfg.Boss.Summon.bForceOnPhaseEntry);
        }

        [Test]
        public void ChainHeads_PointAtZeroWeightFollowUps()
        {
            FEnemyAttackDefinition[] Attacks = Config.Attacks;
            for (int I = 0; I < Attacks.Length; I++)
            {
                if (!Attacks[I].bChainsToNext) continue;
                Assert.Less(I + 1, Attacks.Length, Attacks[I].Name);
                Assert.AreEqual(0f, BossRules.GetDistanceWeight(Attacks[I + 1], 1f) + BossRules.GetDistanceWeight(Attacks[I + 1], 6f), $"{Attacks[I + 1].Name}: 연결 뒷부분은 따로 고르지 않는다");
            }
        }

        [TestCase(EEnemyState.PreFight, EBossStage.BeforeFight)]
        [TestCase(EEnemyState.Intro, EBossStage.BeforeFight)]
        [TestCase(EEnemyState.Normal, EBossStage.Fighting)]
        [TestCase(EEnemyState.Groggy, EBossStage.Fighting)]
        [TestCase(EEnemyState.PhaseChange, EBossStage.Fighting)]
        [TestCase(EEnemyState.Dead, EBossStage.Defeated)]
        public void BossStage_FollowsEnemyState(EEnemyState State, EBossStage Expected)
        {
            Assert.AreEqual(Expected, BossStageRules.GetStage(State));
        }

        [Test]
        public void EndingDelay_WaitsThenEnds()
        {
            Assert.IsFalse(BossStageRules.IsEndingDue(10f, 14f, 5f));
            Assert.IsTrue(BossStageRules.IsEndingDue(10f, 15f, 5f));
            Assert.IsTrue(BossStageRules.IsEndingDue(10f, 10f, 0f));
        }

        [Test]
        public void FinalBoss_HiddenBeforeFight_AllPlayersStart_EndingDelay()
        {
            FEnemyCombatConfig Cfg = Config;
            Assert.IsTrue(Cfg.bHiddenBeforeFight);
            Assert.IsTrue(Cfg.Boss.bWaitsForEngage && Cfg.Boss.bEngageRequiresAllPlayers && Cfg.Boss.bLocksPlayersInArena);
            Assert.Greater(Cfg.Boss.EndingDelaySeconds, 0f);
        }

        [Test]
        public void AloneRest_CoversSpiritAppearAndAttack()
        {
            FEnemyCombatConfig Cfg = Config;
            float Longest = 0f;
            foreach (FEnemySpiritDefinition Kind in Cfg.Spirit.Kinds)
            {
                foreach (int Index in Kind.AttackIndices) Longest = Mathf.Max(Longest, Cfg.Attacks[Index].TotalDuration);
            }

            Assert.GreaterOrEqual(Cfg.Boss.Summon.AloneRestSeconds, Cfg.Spirit.AppearSeconds + Longest, "혼자 남았을 때 넋 공격과 국무 공격이 겹친다");
        }

        [Test]
        public void SummonGesture_IsUnpickedGestureWithClipNearSpiritAppear()
        {
            FEnemyCombatConfig Cfg = Config;
            int Index = Cfg.Boss.Summon.GestureIndex;
            Assert.That(Index, Is.InRange(0, Cfg.Attacks.Length - 1));
            FEnemyAttackDefinition Gesture = Cfg.Attacks[Index];
            Assert.AreEqual(EBossActionKind.Gesture, Gesture.Kind);
            Assert.IsFalse(Gesture.bDealsDamage);
            Assert.AreEqual(0f, BossRules.GetDistanceWeight(Gesture, 1f) + BossRules.GetDistanceWeight(Gesture, 6f), "부채질은 소환 회차에만 나온다");
            Assert.IsNotNull(Gesture.Clip);
            Assert.That(Gesture.TotalDuration, Is.GreaterThan(Cfg.Spirit.AppearSeconds), "넋이 나타나기 전에 부채질이 끝난다");
        }

        [Test]
        public void RangedFanAttacks_LaunchFromRightHand_ClipMatchesTimeline()
        {
            int Checked = 0;
            foreach (FEnemyAttackDefinition Attack in Config.Attacks)
            {
                if (Attack.AnimatorTrigger != "FB_BellLong" && Attack.AnimatorTrigger != "FB_BellTriple") continue;
                Assert.IsNotNull(Attack.ProjectilePrefab, Attack.Name);
                Assert.AreEqual(HumanBodyBones.RightHand, Attack.ProjectileSpawnBone, Attack.Name);
                // 준비동작은 클립 앞부분만 느리게 틀므로 그 뒤 구간이 1배속이어야 발사 시각이 클립과 맞는다
                Assert.AreEqual(Attack.TotalDuration - Attack.LeadDuration, Attack.Clip.length - Attack.LeadClipSeconds, 0.05f, $"{Attack.Name}: 부채가 가운데를 지나는 시각이 발사 시각과 어긋난다");
                Checked++;
            }

            Assert.AreEqual(2, Checked);
        }

        [Test]
        public void OtherEnemies_NotHiddenBeforeFight()
        {
            foreach (string Guid in AssetDatabase.FindAssets("t:EnemyCombatData", new[] { "Assets/Data" }))
            {
                string Path = AssetDatabase.GUIDToAssetPath(Guid);
                if (Path == DataPath) continue;
                Assert.IsFalse(AssetDatabase.LoadAssetAtPath<EnemyCombatData>(Path).Config.bHiddenBeforeFight, Path);
            }
        }

        [Test]
        public void FeedbackData_HasOneCueSetPerAttack()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            Assert.IsNotNull(Feedback);
            Assert.AreEqual(Config.Attacks.Length, Feedback.AttackCues.Length);
        }

        // MeshCloth는 메시·페인트맵 Read/Write가 꺼져 있으면 Play에서야 조용히 빠진다 (07단계)
        [Test]
        public void ClothParts_HaveReadableMeshPaintMapAndColliders()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var ClothRenderers = new HashSet<Renderer>();
            foreach (MagicaCloth2.MagicaCloth Cloth in Prefab.GetComponentsInChildren<MagicaCloth2.MagicaCloth>(true))
            {
                MagicaCloth2.ClothSerializeData Data = Cloth.SerializeData;
                Assert.AreEqual(MagicaCloth2.ClothProcess.ClothType.MeshCloth, Data.clothType, Cloth.name);
                Assert.AreEqual(1, Data.sourceRenderers.Count, Cloth.name);
                var Skinned = Data.sourceRenderers[0] as SkinnedMeshRenderer;
                Assert.IsNotNull(Skinned, Cloth.name);
                Assert.IsTrue(Skinned.sharedMesh.isReadable, Cloth.name + " mesh Read/Write");
                Assert.AreEqual(Data.sourceRenderers.Count, Data.paintMaps.Count, Cloth.name);
                foreach (Texture2D Map in Data.paintMaps)
                {
                    Assert.IsNotNull(Map, Cloth.name);
                    Assert.IsTrue(Map.isReadable, Cloth.name + " paint map Read/Write");
                    Assert.AreEqual(1, Map.mipmapCount, Cloth.name + " paint map mip");
                }

                Assert.Greater(Data.colliderCollisionConstraint.colliderList.Count, 0, Cloth.name);
                foreach (MagicaCloth2.ColliderComponent Collider in Data.colliderCollisionConstraint.colliderList)
                {
                    Assert.IsNotNull(Collider, Cloth.name);
                }

                ClothRenderers.Add(Skinned);
            }

            Assert.AreEqual(3, ClothRenderers.Count);

            // 약점 발광 오버레이는 원래 스키닝을 복사하므로 천을 따라가지 않는다
            SerializedProperty Glow = new SerializedObject(Prefab.GetComponentInChildren<EnemyWeakPoint>(true)).FindProperty("GlowTargets");
            Assert.Greater(Glow.arraySize, 0);
            for (int I = 0; I < Glow.arraySize; I++)
            {
                Assert.IsFalse(ClothRenderers.Contains(Glow.GetArrayElementAtIndex(I).objectReferenceValue as Renderer), "GlowTargets[" + I + "]");
            }
        }

        // 준비동작이 첫 타 뒤까지 이어지면 느린 클립 위에서 판정이 열려 보이는 타격과 어긋난다
        [Test]
        public void LeadWindup_EndsBeforeFirstHit_AndLeavesClipToPlay()
        {
            int LeadCount = 0;
            foreach (FEnemyAttackDefinition Attack in Config.Attacks)
            {
                if (Attack == null || !Attack.bHasLead) continue;
                LeadCount++;
                Assert.IsNotNull(Attack.Clip, $"{Attack.Name}: 준비동작은 클립 길이로 배속을 나눈다");
                Assert.Less(Attack.LeadClipSeconds, Attack.Clip.length, Attack.Name);
                Assert.LessOrEqual(Attack.LeadDuration, Attack.StrikeStart + 0.001f, Attack.Name);
            }

            Assert.GreaterOrEqual(LeadCount, 2, "5연격(연격1·연격2) 첫 동작에 준비동작이 있다");
        }
    }
}
