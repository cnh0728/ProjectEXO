using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss02ModelTests
    {
        private const string PrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss02.prefab";
        private const string DataPath = "Assets/Data/Combat/DA_Enemy_MiniBoss02.asset";
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss02.asset";
        private const string MouthMaterialPath = "Assets/Art/Characters/MiniBoss_02/Materials/M_MB2_MouthInner.mat";

        private static Animator Model => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<EnemyAnimatorDriver>().Animator;

        [Test]
        public void Model_BodyGongArmsCloth_MaterialsFilledWithoutMouth()
        {
            Material Mouth = AssetDatabase.LoadAssetAtPath<Material>(MouthMaterialPath);
            var Meshes = new HashSet<string>();
            foreach (SkinnedMeshRenderer Each in Model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Meshes.Add(Each.sharedMesh.name);
                foreach (Material Mat in Each.sharedMaterials)
                {
                    Assert.AreNotEqual(Mouth, Mat, Each.name + " 입안 머티리얼은 v6 모델에 칸이 없다");
                }
            }

            foreach (string Name in new[] { "SK_MB2_Yeonhui", "SK_MB2_Yeonhui_Gong", "SK_MB2_Yeonhui_XArms", "SK_MB2_Yeonhui_Cloth" })
            {
                Assert.IsTrue(Meshes.Contains(Name), Name);
            }
        }

        // MeshCloth는 메시·칠하기 맵 Read/Write가 꺼져 있으면 Play에서야 조용히 빠진다
        [Test]
        public void Cloth_RibbonMeshCloth_ReadableAndNotGlowing()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var ClothRenderers = new HashSet<Renderer>();
            foreach (MagicaCloth2.MagicaCloth Cloth in Prefab.GetComponentsInChildren<MagicaCloth2.MagicaCloth>(true))
            {
                MagicaCloth2.ClothSerializeData Data = Cloth.SerializeData;
                if (Data.clothType != MagicaCloth2.ClothProcess.ClothType.MeshCloth)
                {
                    continue;
                }

                Assert.AreEqual(1, Data.sourceRenderers.Count, Cloth.name);
                var Skinned = Data.sourceRenderers[0] as SkinnedMeshRenderer;
                Assert.IsNotNull(Skinned, Cloth.name);
                Assert.IsTrue(Skinned.sharedMesh.isReadable, Cloth.name + " mesh Read/Write");
                Assert.AreEqual(1, Data.paintMaps.Count, Cloth.name);
                Assert.IsTrue(Data.paintMaps[0].isReadable, Cloth.name + " paint map Read/Write");
                Assert.AreEqual(1, Data.paintMaps[0].mipmapCount, Cloth.name + " paint map mip");
                Assert.Greater(Data.colliderCollisionConstraint.colliderList.Count, 0, Cloth.name);
                foreach (MagicaCloth2.ColliderComponent Collider in Data.colliderCollisionConstraint.colliderList)
                {
                    Assert.IsNotNull(Collider, Cloth.name);
                }

                Assert.IsTrue(Cloth.GetSerializeData2().initData.HasData(), Cloth.name + " 초기화 캐시가 없으면 프리팹을 둔 씬에 오버라이드가 써진다");
                ClothRenderers.Add(Skinned);
            }

            Assert.AreEqual(1, ClothRenderers.Count, "옷자락·띠 천 렌더러");
            SerializedProperty Glow = new SerializedObject(Prefab.GetComponentInChildren<EnemyWeakPoint>(true)).FindProperty("GlowTargets");
            Assert.AreEqual(3, Glow.arraySize, "몸·징·팔");
            for (int I = 0; I < Glow.arraySize; I++)
            {
                Assert.IsFalse(ClothRenderers.Contains(Glow.GetArrayElementAtIndex(I).objectReferenceValue as Renderer), "GlowTargets[" + I + "]");
            }
        }

        [Test]
        public void PhaseTwoLook_SwapsBodyMaterialAndFinishesWithinTransition()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            FEnemySustainCue Entry = null;
            foreach (FEnemySustainCue Each in Feedback.Sustains)
            {
                if (Each.Sustain == EEnemySustain.PhaseTwoLook) Entry = Each;
            }

            Assert.IsNotNull(Entry, "PhaseTwoLook 유지 연출");
            Assert.IsTrue(Entry.Anchor.bFollow && !Entry.Anchor.bUseBone, "적 아래에 붙어야 몸을 찾는다");
            EnemyBodyLookSustain Look = Entry.Prefab.GetComponent<EnemyBodyLookSustain>();
            Assert.IsNotNull(Look);

            var BodyMeshes = new HashSet<Mesh>();
            var BodyMaterials = new HashSet<Material>();
            foreach (SkinnedMeshRenderer Each in Model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                BodyMeshes.Add(Each.sharedMesh);
                BodyMaterials.UnionWith(Each.sharedMaterials);
            }

            Assert.IsTrue(BodyMeshes.Contains(Look.TargetWritheMesh), "들썩일 메시가 모델에 있어야 함");
            Assert.AreEqual(7, Look.TargetWritheMesh.blendShapeCount, "붙은 얼굴 7개");
            Assert.Greater(Look.Swaps.Count, 0);
            foreach (EnemyBodyLookSustain.FMaterialSwap Swap in Look.Swaps)
            {
                Assert.IsTrue(BodyMaterials.Contains(Swap.From), "바꿀 머티리얼이 몸에 있어야 함");
                Assert.IsNotNull(Swap.To);
                Assert.AreNotEqual(Swap.From.mainTexture, Swap.To.mainTexture, "P2 텍스처");
                if (Swap.Blend == null) continue;
                Assert.IsTrue(Swap.Blend.HasProperty("_PhaseBlend"), "섞기 셰이더");
                Assert.AreEqual(Swap.From.mainTexture, Swap.Blend.mainTexture, "번지기 전 텍스처");
                Assert.AreEqual(Swap.To.mainTexture, Swap.Blend.GetTexture("_PhaseBlendMap"), "번진 뒤 텍스처");
            }

            SerializedProperty Phases = new SerializedObject(AssetDatabase.LoadAssetAtPath<EnemyCombatData>(DataPath)).FindProperty("Values.Boss.Phases");
            Assert.Greater(Phases.arraySize, 0);
            float Transition = Phases.GetArrayElementAtIndex(0).FindPropertyRelative("TransitionDuration").floatValue;
            Assert.LessOrEqual(Look.WritheDuration, Transition, "들썩임은 전환 시간 안에서 끝난다");
            Assert.LessOrEqual(Look.BlendEndSeconds, Transition, "텍스처 번짐은 전환 시간 안에서 끝난다");
        }

        // 페이즈 전환 컷은 상태 값으로만 켜지므로 컷 길이가 전환 시간과 어긋나면 잘리거나 빈 화면이 남는다
        [Test]
        public void PhaseCut_FollowsEnemyAndMatchesTransitionLength()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            BossPhaseCutSustain Cut = null;
            foreach (FEnemySustainCue Each in Feedback.Sustains)
            {
                if (Each.Sustain != EEnemySustain.PhaseChange || Each.Prefab == null || Each.Prefab.GetComponent<BossPhaseCutSustain>() == null) continue;
                Assert.IsTrue(Each.Anchor.bFollow && !Each.Anchor.bUseBone, "적 아래에 붙어야 몸을 찾는다");
                Cut = Each.Prefab.GetComponent<BossPhaseCutSustain>();
            }

            Assert.IsNotNull(Cut, "페이즈 전환 컷 유지 연출");
            Assert.IsNotNull(Cut.CutData);
            FBossPhaseCutConfig Cfg = Cut.CutData.Config;
            SerializedProperty Phases = new SerializedObject(AssetDatabase.LoadAssetAtPath<EnemyCombatData>(DataPath)).FindProperty("Values.Boss.Phases");
            Assert.AreEqual(Phases.GetArrayElementAtIndex(0).FindPropertyRelative("TransitionDuration").floatValue, Cfg.TotalSeconds, 0.001f);
            Assert.Greater(Cfg.Shots.Length, 0);
            float Previous = -1f;
            foreach (FBossPhaseCutShot Shot in Cfg.Shots)
            {
                Assert.IsNotNull(Shot);
                Assert.Greater(Shot.StartSeconds, Previous, "컷은 시작 시각 순서로");
                Assert.Less(Shot.StartSeconds, Cfg.TotalSeconds);
                Previous = Shot.StartSeconds;
            }

            Assert.IsTrue(Cfg.Shots[Cfg.Shots.Length - 1].bReturnToPlayer, "마지막 컷은 플레이어 시점 복귀");
        }

        [Test]
        public void PhaseTwoLookRule_OnFromTransitionUntilRetry()
        {
            Assert.IsFalse(EnemyCueRules.IsSustainActive(EEnemySustain.PhaseTwoLook, EEnemyState.Normal, false));
            Assert.IsTrue(EnemyCueRules.IsSustainActive(EEnemySustain.PhaseTwoLook, EEnemyState.PhaseChange, false));
            Assert.IsTrue(EnemyCueRules.IsSustainActive(EEnemySustain.PhaseTwoLook, EEnemyState.Normal, true));
            Assert.IsTrue(EnemyCueRules.IsSustainActive(EEnemySustain.PhaseTwoLook, EEnemyState.Groggy, true));
            Assert.IsTrue(EnemyCueRules.IsSustainActive(EEnemySustain.PhaseTwoLook, EEnemyState.Dead, true), "쓰러져도 바뀐 모습 유지");
            Assert.IsFalse(EnemyCueRules.IsSustainActive(EEnemySustain.PhaseTwoLook, EEnemyState.PreFight, true), "재도전이면 원래 모습");
        }
    }
}
