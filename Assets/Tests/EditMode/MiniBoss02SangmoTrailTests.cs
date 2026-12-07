using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss02SangmoTrailTests
    {
        private const string TrailPath = "Assets/VFX/Enemy/SangmoTrail/PF_FX_MB2_SangmoTrail.prefab";
        private const string BossPath = "Assets/Prefabs/PF_Enemy_MiniBoss02.prefab";
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss02.asset";
        private const int MaxTrails = 3;
        private const float MaxTrailSeconds = 1f;

        [Test]
        public void SangmoTrail_Prefab_OnlyTrailsWithinBudget()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TrailPath);
            Assert.IsNotNull(Prefab, TrailPath);
            Assert.IsEmpty(Prefab.GetComponentsInChildren<Collider>(true), "연출 프리팹에는 충돌체를 두지 않는다");
            Assert.IsEmpty(Prefab.GetComponentsInChildren<AudioSource>(true), "적 소리는 큐 시스템으로만 낸다");

            TrailRenderer[] Trails = Prefab.GetComponentsInChildren<TrailRenderer>(true);
            Assert.That(Trails.Length, Is.InRange(1, MaxTrails), "트레일 개수 상한");
            foreach (TrailRenderer Trail in Trails)
            {
                Assert.IsFalse(Trail.emitting, $"{Trail.name}: 공격 단계 전에는 그리지 않는다");
                Assert.IsFalse(Trail.autodestruct, $"{Trail.name}: 한 번 만든 인스턴스를 계속 쓴다");
                Assert.LessOrEqual(Trail.time, MaxTrailSeconds, $"{Trail.name}: 정점 수 상한");
                Assert.AreEqual(ShadowCastingMode.Off, Trail.shadowCastingMode, Trail.name);
                Assert.IsNotNull(Trail.sharedMaterial, $"{Trail.name}: 머티리얼이 비면 분홍색으로 보인다");
                Assert.IsTrue(Trail.sharedMaterial.shader.isSupported, $"{Trail.name}: 셰이더가 깨졌다");
            }
        }

        [Test]
        public void MiniBoss02_ChainTrail_TipIsVisibleRopeEnd()
        {
            GameObject Boss = AssetDatabase.LoadAssetAtPath<GameObject>(BossPath);
            EnemyChainTrail Trail = Boss.GetComponent<EnemyChainTrail>();
            Assert.IsNotNull(Trail, "보스 루트에 EnemyChainTrail이 있어야 한다");
            Assert.IsNotNull(Trail.TipBone, "Tip이 비면 궤적을 그리지 않는다");
            Assert.AreEqual(0, Trail.TipBone.childCount, "보이는 끈의 맨 끝 본이어야 한다");
            Assert.IsTrue(Trail.TipBone.IsChildOf(Boss.transform));
        }

        [Test]
        public void MiniBoss02_FeedbackData_ChainTrailReferencesTrailPrefab()
        {
            EnemyFeedbackData Data = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            Assert.IsNotNull(Data, FeedbackPath);
            Assert.IsNotNull(Data.ChainTrail.Prefab);
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<GameObject>(TrailPath), Data.ChainTrail.Prefab);
            Assert.IsTrue(Data.ChainTrail.bDuringWindup || Data.ChainTrail.bDuringActive || Data.ChainTrail.bDuringRecovery, "켜는 단계가 하나도 없다");
        }

        [Test]
        public void MiniBoss02_RopeGlow_MaterialAndRibbonReady()
        {
            EnemyFeedbackData Data = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            Material Glow = Data.ChainTrail.GlowMaterial;
            Assert.IsNotNull(Glow, "끈 빛 머티리얼이 비었다");
            Assert.IsTrue(Glow.shader.isSupported, "끈 빛 셰이더가 깨졌다");
            Assert.IsTrue(Glow.HasProperty("_Intensity"), "코드가 세기를 조절하는 값이 없다");
            Assert.AreEqual(0f, Glow.GetFloat("_Intensity"), "에셋 기본 세기가 0이 아니면 공격 밖에서도 빛난다");
            Assert.IsNotNull(Glow.GetTexture("_FlowTex"));

            EnemyChainTrail Trail = AssetDatabase.LoadAssetAtPath<GameObject>(BossPath).GetComponent<EnemyChainTrail>();
            Assert.IsNotNull(Trail.RibbonRenderer, "Ribbon이 비면 끈 빛을 그리지 않는다");
            Assert.AreEqual(1, Trail.RibbonRenderer.sharedMaterials.Length, "빛 머티리얼은 실행 중에만 붙인다 (프리팹 슬롯 1개)");
        }
    }
}
