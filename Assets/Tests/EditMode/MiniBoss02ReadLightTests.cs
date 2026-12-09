using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss02ReadLightTests
    {
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss02.asset";
        private const string PrefabPath = "Assets/VFX/Enemy/PF_FX_MB2_CharacterReadLights.prefab";
        private const string BossPrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss02.prefab";

        private static FCharacterReadLightConfig LoadConfig()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(Prefab, PrefabPath);
            CharacterReadLights Lights = Prefab.GetComponent<CharacterReadLights>();
            Assert.IsNotNull(Lights);
            Assert.IsNotNull(Lights.LightData, "데이터 참조");
            return Lights.LightData.Config;
        }

        [Test]
        public void ReadLightPrefab_UsesOwnDataAndCharacterLayersOnly()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            FCharacterReadLightConfig Cfg = LoadConfig();
            Assert.AreEqual("DA_CharacterReadLight_MiniBoss02", Prefab.GetComponent<CharacterReadLights>().LightData.name);
            Assert.GreaterOrEqual(Cfg.PlayerRenderingLayer, 1, "0(Default)은 배경까지 비춘다");
            Assert.GreaterOrEqual(Cfg.BossRenderingLayer, 1, "0(Default)은 배경까지 비춘다");
            Assert.AreNotEqual(Cfg.PlayerRenderingLayer, Cfg.BossRenderingLayer, "보스 조명이 보스 앞 플레이어를 비추지 않게");
            Assert.IsFalse(string.IsNullOrEmpty(RenderingLayerMask.RenderingLayerToName(Cfg.PlayerRenderingLayer)));
            Assert.IsFalse(string.IsNullOrEmpty(RenderingLayerMask.RenderingLayerToName(Cfg.BossRenderingLayer)));
            Assert.Greater(Cfg.PlayerIntensity, 0f);
            Assert.Greater(Cfg.BossIntensity, 0f);
            Assert.AreEqual(0, Prefab.GetComponentsInChildren<Light>(true).Length, "조명은 실행 중에 대상 수만큼 만든다");
            Assert.AreEqual(0, Prefab.GetComponentsInChildren<Collider>(true).Length);
        }

        [Test]
        public void PreFightGlow_LightsOnlyTheBoss_AndOnlyBeforeTheFight()
        {
            GameObject Glow = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VFX/Enemy/PF_FX_MB2_PreFightGlow.prefab");
            Assert.IsNotNull(Glow);
            FCharacterReadLightConfig Cfg = Glow.GetComponent<CharacterReadLights>().LightData.Config;
            Assert.AreEqual(0f, Cfg.PlayerIntensity, "전투 전에는 플레이어 밝기를 건드리지 않는다");
            Assert.Greater(Cfg.BossIntensity, 0f);
            Assert.AreEqual(LoadConfig().BossRenderingLayer, Cfg.BossRenderingLayer, "전투 조명과 같은 레이어를 써야 배경이 밝아지지 않는다");
            Assert.AreEqual(0, Glow.GetComponentsInChildren<Collider>(true).Length);

            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            int Rows = 0;
            foreach (FEnemySustainCue Row in Feedback.Sustains)
            {
                if (Row.Prefab != Glow) continue;
                Rows++;
                Assert.AreEqual(EEnemySustain.PreFightOnly, Row.Sustain, "컷씬에는 컷별 보조 조명이 따로 있어 겹치면 과하게 밝다");
                Assert.IsTrue(Row.Anchor.bFollow, "보스 아래에 붙어야 보스를 찾는다");
                Assert.IsFalse(Row.bMuted);
            }

            Assert.AreEqual(1, Rows);
        }

        [Test]
        public void BossLight_ReachesFeetAndSitsBelowHead()
        {
            FCharacterReadLightConfig Cfg = LoadConfig();
            GameObject Root = PrefabUtility.LoadPrefabContents(BossPrefabPath);
            try
            {
                Animator Body = null;
                foreach (Animator Anim in Root.GetComponentsInChildren<Animator>(false))
                {
                    if (Anim.isHuman) Body = Anim;
                }

                Assert.IsNotNull(Body, "켜진 휴머노이드 몸");
                float Ground = Root.transform.position.y;
                float Head = Body.GetBoneTransform(HumanBodyBones.Head).position.y - Ground;
                float Feet = Body.GetBoneTransform(HumanBodyBones.LeftFoot).position.y - Ground;

                // 머리보다 높으면 위에서 내리비춰 얼굴·몸 앞면이 어둡다
                Assert.Less(Cfg.BossHeight, Head, "조명 높이 < 머리 높이");
                float ToFeet = Mathf.Sqrt((Cfg.BossHeight - Feet) * (Cfg.BossHeight - Feet) + Cfg.BossTowardCamera * Cfg.BossTowardCamera);
                Assert.Less(ToFeet, Cfg.BossRange * 0.8f, "보스 발까지 빛이 닿아야 한다(상체만 비추지 않게)");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(Root);
            }
        }

        [Test]
        public void Feedback_ReadLights_FollowBossOnlyDuringFight()
        {
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(Feedback, FeedbackPath);

            int Lines = 0;
            foreach (FEnemySustainCue Line in Feedback.Sustains)
            {
                if (Line.Prefab == null || !Line.Prefab.TryGetComponent(out CharacterReadLights _)) continue;
                // 전투 전 춤 조명은 같은 컴포넌트를 쓰는 별도 줄이다 — PreFightGlow 테스트가 본다
                if (Line.Sustain == EEnemySustain.PreFightOnly) continue;
                Lines++;
                Assert.AreSame(Prefab, Line.Prefab, "미니보스 2 전용 데이터를 쓴다");
                Assert.IsTrue(Line.Anchor.bFollow, "보스 아래에 붙어야 보스를 찾는다");
                Assert.IsTrue(EnemyCueRules.IsSustainActive(Line.Sustain, EEnemyState.Normal, false));
                Assert.IsTrue(EnemyCueRules.IsSustainActive(Line.Sustain, EEnemyState.Normal, true), "페이즈 2");
                Assert.IsTrue(EnemyCueRules.IsSustainActive(Line.Sustain, EEnemyState.PhaseChange, false));
                Assert.IsFalse(EnemyCueRules.IsSustainActive(Line.Sustain, EEnemyState.PreFight, false), "전투 전에는 켜지 않는다");
            }

            Assert.AreEqual(1, Lines);
        }
    }
}
