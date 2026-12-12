using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss02CoinFxTests
    {
        private const string RainPath = "Assets/VFX/Enemy/PF_FX_MB2_CoinRain.prefab";
        private const string BurstPath = "Assets/VFX/Enemy/PF_FX_MB2_CoinBurst.prefab";
        private const string MeshName = "SM_FX_MB2_CoinQuad";
        private const string MaterialName = "M_FX_MB2_Coin";
        private const string PlaneName = "GroundPlane";
        private const string LandedName = "CoinLanded";
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss02.asset";
        private const string CombatPath = "Assets/Data/Combat/DA_Enemy_MiniBoss02.asset";
        private const string JumpSangmoName = "MB2_P04";

        [TestCase(RainPath, 40)]
        [TestCase(BurstPath, 30)]
        public void CoinFx_References_AreCoinMeshAndClippedMaterial(string PrefabPath, int MaxParticles)
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(Prefab, PrefabPath);
            ParticleSystem Particles = Prefab.GetComponent<ParticleSystem>();
            ParticleSystemRenderer Renderer = Prefab.GetComponent<ParticleSystemRenderer>();

            Assert.AreEqual(ParticleSystemRenderMode.Mesh, Renderer.renderMode);
            Assert.IsNotNull(Renderer.mesh, "메시가 비면 입자가 안 그려진다");
            Assert.AreEqual(MeshName, Renderer.mesh.name);
            Assert.IsNotNull(Renderer.sharedMaterial);
            Assert.AreEqual(MaterialName, Renderer.sharedMaterial.name);
            Assert.IsNotNull(Renderer.sharedMaterial.GetTexture("_BaseMap"), "텍스처가 없으면 사각 판으로 보인다");
            Assert.IsTrue(Renderer.sharedMaterial.IsKeywordEnabled("_ALPHATEST_ON"), "구멍과 원 바깥은 알파로 잘라야 한다");
            Assert.AreEqual(ShadowCastingMode.Off, Renderer.shadowCastingMode);
            Assert.LessOrEqual(Particles.main.maxParticles, MaxParticles, "개수 상한");

            ParticleSystem.TextureSheetAnimationModule Sheet = Particles.textureSheetAnimation;
            Assert.IsTrue(Sheet.enabled);
            Assert.AreEqual(2, Sheet.numTilesX, "앞면·뒷면 2칸 텍스처");
            Assert.AreEqual(1, Sheet.numTilesY);
        }

        [Test]
        public void CoinMaterial_Glows_SoCoinsReadAgainstTheDarkEarthMood()
        {
            // 전투 화면이 어두운 황토빛이라 조명만 받는 놋쇠색 엽전은 배경에 묻혔다
            Material Coin = AssetDatabase.LoadAssetAtPath<GameObject>(BurstPath).GetComponent<ParticleSystemRenderer>().sharedMaterial;
            Assert.IsTrue(Coin.IsKeywordEnabled("_EMISSION"), "발광이 꺼지면 엽전이 어두운 전투 화면에 묻힌다");
            Assert.AreEqual(Coin.GetTexture("_BaseMap"), Coin.GetTexture("_EmissionMap"), "발광 맵이 없으면 무늬 없이 한 색 판으로 빛난다");
            Color Emission = Coin.GetColor("_EmissionColor");
            Assert.Greater(Emission.maxColorComponent, 1f, "텍스처가 어두워서(선형 평균 0.28) 1 이하면 발광이 거의 안 보인다");
        }

        [Test]
        public void CoinRain_LodGroup_CoversEmitArea()
        {
            // SetLODs가 크기를 1m로 다시 잡아 카메라 몇 m 밖에서 엽전이 전부 꺼진 적이 있다
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RainPath);
            LODGroup Lod = Prefab.GetComponent<LODGroup>();
            Assert.IsNotNull(Lod);
            float Radius = Prefab.GetComponent<ParticleSystem>().shape.radius;
            Assert.GreaterOrEqual(Lod.size, Radius * 2f, "거리 컬링 기준 크기가 생성 범위보다 작다");

            bool bRendererInLod = false;
            foreach (Renderer Item in Lod.GetLODs()[0].renderers)
            {
                if (Item == Prefab.GetComponent<ParticleSystemRenderer>()) bRendererInLod = true;
            }
            Assert.IsTrue(bRendererInLod, "엽전 렌더러가 거리 컬링에 들어 있지 않다");

            ParticleSystemRenderer LandedRenderer = Prefab.transform.Find(LandedName).GetComponent<ParticleSystemRenderer>();
            Assert.Contains(LandedRenderer, Lod.GetLODs()[0].renderers, "누운 엽전 렌더러가 거리 컬링에 들어 있지 않다");
        }

        [TestCase(RainPath)]
        [TestCase(BurstPath)]
        public void CoinFx_GroundCollision_SpawnsFlatLandedCoin(string PrefabPath)
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            ParticleSystem Particles = Prefab.GetComponent<ParticleSystem>();
            Transform Plane = Prefab.transform.Find(PlaneName);
            Transform Landed = Prefab.transform.Find(LandedName);
            Assert.IsNotNull(Plane, PlaneName);
            Assert.IsNotNull(Landed, LandedName);

            ParticleSystem.CollisionModule Collision = Particles.collision;
            Assert.IsTrue(Collision.enabled);
            Assert.AreEqual(ParticleSystemCollisionType.Planes, Collision.type, "지형 충돌은 엽전마다 물리 검사를 해서 평면만 쓴다");
            Assert.AreEqual(Plane, Collision.GetPlane(0));
            Assert.AreEqual(1f, Collision.lifetimeLoss.constant, 0.001f, "떨어지는 엽전은 바닥에 닿으면 사라지고 누운 엽전으로 바뀐다");
            Assert.Greater(Particles.shape.position.y, Plane.localPosition.y, "생성 위치가 바닥 평면보다 위여야 한다");

            ParticleSystem LandedParticles = Landed.GetComponent<ParticleSystem>();
            ParticleSystem.SubEmittersModule Subs = Particles.subEmitters;
            Assert.IsTrue(Subs.enabled);
            Assert.AreEqual(LandedParticles, Subs.GetSubEmitterSystem(0));
            Assert.AreEqual(ParticleSystemSubEmitterType.Collision, Subs.GetSubEmitterType(0));
            // 충돌 서브 이미터는 자식의 버스트 개수만큼 낸다. 버스트가 없으면 하나도 안 나온다 (Play에서 누운 엽전 0개였던 원인)
            ParticleSystem.EmissionModule LandedEmission = LandedParticles.emission;
            Assert.IsTrue(LandedEmission.enabled);
            Assert.AreEqual(1, LandedEmission.burstCount, "닿은 엽전 하나당 누운 엽전 하나");
            Assert.AreEqual(1f, LandedEmission.GetBurst(0).count.constant, 0.001f);
            // 바닥에 닿은 엽전은 수명 끝(크기 0)이라, 크기를 이어받으면 누운 엽전이 안 보일 수 있다
            Assert.AreEqual(ParticleSystemSubEmitterProperties.InheritNothing, Subs.GetSubEmitterProperties(0) & ParticleSystemSubEmitterProperties.InheritSize);
            Assert.AreEqual(Particles.main.startSize.constantMax, Landed.GetComponent<ParticleSystem>().main.startSize.constantMax, 0.001f, "누운 엽전 크기 = 떨어지는 엽전 크기");

            ParticleSystem.MainModule LandedMain = LandedParticles.main;
            Assert.LessOrEqual(LandedMain.maxParticles, 30, "개수 상한");
            Assert.IsTrue(LandedMain.startRotation3D);
            Assert.AreEqual(Mathf.PI * 0.5f, LandedMain.startRotationX.constant, 0.001f, "눕힌 각도");
            Assert.IsFalse(LandedParticles.rotationOverLifetime.enabled, "누운 엽전이 바닥에서 돌면 안 된다");

            ParticleSystemRenderer LandedRenderer = Landed.GetComponent<ParticleSystemRenderer>();
            Assert.AreEqual(ParticleSystemRenderSpace.World, LandedRenderer.alignment);
            Assert.AreEqual(MaterialName, LandedRenderer.sharedMaterial.name);
            Assert.AreEqual(MeshName, LandedRenderer.mesh.name);
            Assert.AreEqual(ShadowCastingMode.Off, LandedRenderer.shadowCastingMode);
        }

        [Test]
        public void JumpSangmo_ActiveCue_BurstsCoinsOnTheGroundWhereItLands()
        {
            GameObject Burst = AssetDatabase.LoadAssetAtPath<GameObject>(BurstPath);
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            EnemyCombatData Combat = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(CombatPath);
            Assert.IsNotNull(Burst, BurstPath);
            Assert.IsNotNull(Feedback, FeedbackPath);
            Assert.IsNotNull(Combat, CombatPath);
            Assert.AreEqual(Combat.Config.Attacks.Length, Feedback.AttackCues.Length, "공격별 연출 칸은 전투 데이터의 공격 순서와 1:1이다.");

            FEnemyCueEntry Entry = null;
            for (int I = 0; I < Combat.Config.Attacks.Length; I++)
            {
                FEnemyCueEntry Candidate = Feedback.GetAttackOverride(I, EEnemyCue.AttackActive);
                if (Candidate == null || Candidate.VfxPrefab != Burst) continue;
                Assert.IsNull(Entry, "엽전 터짐은 점프 상모 한 곳에만 쓴다 (자주 나오면 페이즈 2 대표 기술 표시가 흐려진다).");
                StringAssert.StartsWith(JumpSangmoName, Combat.Config.Attacks[I].Name, "공격 순서가 바뀌어 엽전 터짐이 다른 공격에 붙었다.");
                Entry = Candidate;
            }

            Assert.IsNotNull(Entry, "점프 상모 판정 칸에 엽전 터짐이 없다.");
            Assert.IsFalse(Entry.Anchor.bFollow, "터진 자리에 남아야 한다 (보스를 따라다니면 누운 엽전이 끌려간다).");
            Assert.IsFalse(Entry.Anchor.bUseBone, "바닥 평면이 프리팹 기준점에 붙어 있어 루트(바닥) 기준이어야 한다.");
            Assert.That(Entry.Anchor.Offset.y, Is.InRange(0f, 0.1f), "바닥 바로 위");

            Assert.IsEmpty(Burst.GetComponentsInChildren<Collider>(true), "연출 프리팹에는 충돌체를 두지 않는다");
            Assert.IsEmpty(Burst.GetComponentsInChildren<AudioSource>(true), "적 소리는 큐 시스템으로만 낸다");
            Assert.IsEmpty(Burst.GetComponentsInChildren<Light>(true), "조명 없이 그린다 (비용 상한)");

            float FallSeconds = Burst.GetComponent<ParticleSystem>().main.startLifetime.constantMax;
            float LandedSeconds = Burst.transform.Find(LandedName).GetComponent<ParticleSystem>().main.startLifetime.constantMax;
            Assert.LessOrEqual(FallSeconds + LandedSeconds, Entry.VfxLifetime, "누운 엽전이 다 사라지기 전에 풀로 돌아가면 뚝 끊긴다");
        }
    }
}
