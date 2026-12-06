using NUnit.Framework;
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
    }
}
