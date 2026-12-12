using System.Diagnostics;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class BossDeathDissolveTests
    {
        private const string ShaderPath = "Assets/Art/Shaders/Character/SH_CH_LitDissolve.shader";
        private const string NoiseShaderPath = "Assets/Art/Shaders/Character/SH_CH_DissolveCommon.hlsl";

        private static readonly string[] BossPrefabPaths =
        {
            "Assets/Prefabs/PF_Enemy_MiniBoss01.prefab",
            "Assets/Prefabs/PF_Enemy_MiniBoss02.prefab",
            "Assets/Prefabs/PF_Enemy_FinalBoss.prefab"
        };

        [Test]
        public void Front_StartsBelowEveryKey_EndsAboveEveryKey()
        {
            const float Edge = 0.08f;
            Assert.AreEqual(-Edge, DeathDissolveRules.GetFront(0f, Edge), 1e-6f, "시작에는 경계 띠도 몸에 닿지 않는다");
            Assert.Greater(DeathDissolveRules.GetFront(1f, Edge), 1f, "끝에는 키 1인 조각까지 잘린다");
            Assert.AreEqual(0.5f, DeathDissolveRules.GetProgress(1.75f, 3.5f), 1e-6f);
            Assert.AreEqual(1f, DeathDissolveRules.GetProgress(9f, 3.5f));
            Assert.AreEqual(0f, DeathDissolveRules.GetProgress(-1f, 3.5f));
        }

        [Test]
        public void Key_StaysInZeroToOne_AndRisesWithHeight()
        {
            for (int I = 0; I < 200; I++)
            {
                float Noise = DeathDissolveRules.SmoothNoise(I * 0.37f, I * 0.11f - 3f, I * -0.23f);
                Assert.That(Noise, Is.InRange(0f, 1f));
                Assert.That(DeathDissolveRules.GetKey(I / 200f, Noise, 0.3f), Is.InRange(0f, 1f));
            }

            Assert.Less(DeathDissolveRules.GetKey(0.1f, 0.5f, 0.3f), DeathDissolveRules.GetKey(0.9f, 0.5f, 0.3f), "아래가 먼저 사라진다");
        }

        [Test]
        public void NoiseFormula_MatchesShaderConstants()
        {
            string Source = System.IO.File.ReadAllText(NoiseShaderPath);
            foreach (string Constant in new[] { "p.x * 1.7", "p.z * 1.3", "* 1.1", "p.y * 2.1", "p.x * 1.9", "* 0.9", "p.z * 2.3", "p.y * 1.1", "p.y * 2.9", "p.x * 0.7", "a * 0.6 + b * 0.4" })
            {
                StringAssert.Contains(Constant, Source, "DeathDissolveRules.SmoothNoise와 셰이더 노이즈 식이 달라지면 입자와 몸 경계가 어긋난다");
            }
        }

        [Test]
        public void Cursor_AdvancesOnlyPastKeysBelowFront()
        {
            float[] Keys = { 0.1f, 0.2f, 0.2f, 0.5f, 0.9f };
            Assert.AreEqual(0, DeathDissolveRules.AdvanceCursor(Keys, 5, 0, 0.05f));
            Assert.AreEqual(3, DeathDissolveRules.AdvanceCursor(Keys, 5, 0, 0.2f));
            Assert.AreEqual(3, DeathDissolveRules.AdvanceCursor(Keys, 5, 3, 0.4f));
            Assert.AreEqual(5, DeathDissolveRules.AdvanceCursor(Keys, 5, 3, 2f));
        }

        [Test]
        public void Density_IsCappedByMaxPoints()
        {
            Assert.AreEqual(900f, DeathDissolveRules.GetPointDensity(2f, 900f, 6000), 1e-4f);
            Assert.AreEqual(600f, DeathDissolveRules.GetPointDensity(10f, 900f, 6000), 1e-4f);
            Assert.AreEqual(0f, DeathDissolveRules.GetPointDensity(0f, 900f, 6000));
            Assert.AreEqual(3, DeathDissolveRules.GetTrianglePointCount(0.01f, 250f, 0.4f), "기대 2.5개 — 난수가 소수부보다 작으면 올림");
            Assert.AreEqual(2, DeathDissolveRules.GetTrianglePointCount(0.01f, 250f, 0.6f));
        }

        [Test]
        public void Sampler_PutsPointsOnSurface_SortedByKey_WithinCap()
        {
            Mesh Quad = new Mesh
            {
                vertices = new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 2f, 0f), new Vector3(1f, 2f, 0f), new Vector3(1f, 0f, 0f) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };

            try
            {
                DeathDissolveSampler Sampler = new DeathDissolveSampler();
                Sampler.Clear();
                Assert.IsTrue(Sampler.AddMesh(Quad, Matrix4x4.Translate(new Vector3(5f, 1f, 0f))));
                Assert.AreEqual(1f, Sampler.MinY, 1e-5f);
                Assert.AreEqual(3f, Sampler.MaxY, 1e-5f);

                int Count = Sampler.Build(100f, 6000, new Vector3(5.5f, 1f, 0f), 0.5f, 0.3f, 1.6f, 0f, 7u);
                Assert.AreEqual(2f, Sampler.SurfaceArea, 1e-4f);
                Assert.That(Count, Is.InRange(190, 210), "2㎡ × 100개");
                for (int I = 0; I < Count; I++)
                {
                    Vector3 Point = Sampler.Positions[Sampler.Order[I]];
                    Assert.That(Point.x, Is.InRange(5f, 6f));
                    Assert.That(Point.y, Is.InRange(1f, 3f));
                    Assert.AreEqual(0f, Point.z, 1e-5f);
                    Assert.AreEqual(1f, Mathf.Abs(Sampler.Directions[Sampler.Order[I]].z), 1e-4f, "바깥 섞기 0이면 표면 법선 방향");
                    if (I > 0) Assert.LessOrEqual(Sampler.Keys[I - 1], Sampler.Keys[I]);
                }

                Assert.LessOrEqual(Sampler.Build(100000f, 500, new Vector3(5.5f, 1f, 0f), 0.5f, 0.3f, 1.6f, 0.6f, 7u), 500, "상한을 넘지 않는다");
                Sampler.Dispose();
            }
            finally
            {
                Object.DestroyImmediate(Quad);
            }
        }

        [Test]
        public void Sampler_SecondBuild_DoesNotAllocate()
        {
            Mesh Quad = new Mesh
            {
                vertices = new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 2f, 0f), new Vector3(1f, 2f, 0f), new Vector3(1f, 0f, 0f) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };

            try
            {
                DeathDissolveSampler Sampler = new DeathDissolveSampler();
                Sampler.Clear();
                Sampler.AddMesh(Quad, Matrix4x4.identity);
                Sampler.Build(900f, 6000, Vector3.zero, 0.5f, 0.3f, 1.6f, 0.6f, 3u);

                long Before = System.GC.GetAllocatedBytesForCurrentThread();
                Sampler.Build(900f, 6000, Vector3.zero, 0.5f, 0.3f, 1.6f, 0.6f, 3u);
                long Allocated = System.GC.GetAllocatedBytesForCurrentThread() - Before;
                Assert.AreEqual(0, Allocated);
            }
            finally
            {
                Object.DestroyImmediate(Quad);
            }
        }

        [Test]
        public void Shader_Compiles_AndKeepsLitPropertyNames()
        {
            Shader Dissolve = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            Assert.IsNotNull(Dissolve);
            Assert.IsFalse(ShaderUtil.ShaderHasError(Dissolve), "분해 셰이더 컴파일 오류");
            Assert.IsTrue(Dissolve.isSupported);

            Material Instance = new Material(Dissolve);
            try
            {
                foreach (string Property in new[] { "_BaseMap", "_BaseColor", "_BumpMap", "_MetallicGlossMap", "_Smoothness", "_EmissionColor", "_Cutoff", "_Cull" })
                {
                    Assert.IsTrue(Instance.HasProperty(Property), Property + " — URP Lit 머티리얼 값을 그대로 복사하려면 이름이 같아야 한다");
                }

                foreach (string Pass in new[] { "ForwardLit", "ShadowCaster", "DepthOnly", "DepthNormals" })
                {
                    Assert.GreaterOrEqual(Instance.FindPass(Pass), 0, Pass);
                }
            }
            finally
            {
                Object.DestroyImmediate(Instance);
            }
        }

        [Test]
        public void EveryBoss_HasDissolveWired()
        {
            foreach (string Path in BossPrefabPaths)
            {
                GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
                Assert.IsNotNull(Prefab, Path);
                BossDeathDissolve Dissolve = Prefab.GetComponent<BossDeathDissolve>();
                Assert.IsNotNull(Dissolve, Path + ": BossDeathDissolve 없음");
                BossDeathDissolveData Data = Dissolve.DissolveData;
                Assert.IsNotNull(Data, Path + ": 분해 데이터 없음");
                Assert.IsNotNull(Data.DissolveShader, Data.name);
                Assert.IsNotNull(Data.ParticlePrefab, Data.name);
                Assert.Greater(Data.DurationSeconds, 0f, Data.name);
                Assert.LessOrEqual(Data.MaxAliveParticles, 4000, Data.name + ": 동시 입자 상한(성능 예산)");
                Assert.LessOrEqual(Data.MaxPoints, 6000, Data.name + ": 입자 총수 상한(성능 예산)");

                int Replaceable = 0;
                foreach (Renderer Each in Prefab.GetComponentsInChildren<Renderer>(false))
                {
                    if (!(Each is SkinnedMeshRenderer) || !Each.enabled) continue;
                    foreach (Material Mat in Each.sharedMaterials)
                    {
                        if (Mat != null && System.Array.IndexOf(Data.ReplaceShaders, Mat.shader) >= 0) Replaceable++;
                    }
                }

                Assert.Greater(Replaceable, 0, Path + ": 분해 셰이더로 바꿀 수 있는 몸 머티리얼이 없다");

                ParticleSystem Particles = Data.ParticlePrefab;
                Assert.AreEqual(ParticleSystemSimulationSpace.World, Particles.main.simulationSpace, "입자는 몸에서 떨어져 나와 제자리에 남아야 한다");
                Assert.IsFalse(Particles.collision.enabled, "입자 충돌 금지(성능 예산)");
                Assert.IsFalse(Particles.lights.enabled, "입자 조명 금지(성능 예산)");
                Assert.AreEqual(0, Particles.GetComponentsInChildren<Collider>(true).Length, "연출 프리팹에 충돌체 금지");
                ParticleSystemRenderer ParticleRenderer = Particles.GetComponent<ParticleSystemRenderer>();
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, ParticleRenderer.shadowCastingMode);
                Assert.IsNotNull(ParticleRenderer.sharedMaterial);
            }
        }

        [Test]
        public void FinalBoss_DissolveFinishesBeforeEnding()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPaths[2]);
            BossDeathDissolveData Data = Prefab.GetComponent<BossDeathDissolve>().DissolveData;
            float EndingDelay = Prefab.GetComponent<EnemyBrain>().CombatConfig.Boss.EndingDelaySeconds;
            Assert.LessOrEqual(Data.StartDelaySeconds + Data.DurationSeconds, EndingDelay, "엔딩 화면이 뜨기 전에 분해가 끝나야 한다");
        }

        [Test]
        public void BossSurfacePoints_NeverStartTowardBodyAxis()
        {
            foreach (string Path in BossPrefabPaths)
            {
                GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
                BossDeathDissolveData Data = Prefab.GetComponent<BossDeathDissolve>().DissolveData;
                GameObject Instance = Object.Instantiate(Prefab);
                DeathDissolveSampler Sampler = new DeathDissolveSampler();
                try
                {
                    Bounds Body = default;
                    bool bHasBody = false;
                    foreach (Renderer Each in Instance.GetComponentsInChildren<Renderer>(false))
                    {
                        if (!Each.enabled || !(Each is SkinnedMeshRenderer || Each is MeshRenderer) || !Sampler.AddRenderer(Each)) continue;
                        if (bHasBody) Body.Encapsulate(Each.bounds);
                        else Body = Each.bounds;
                        bHasBody = true;
                    }

                    Vector3 Origin = new Vector3(Body.center.x, Sampler.MinY, Body.center.z);
                    float Height = Mathf.Max(Sampler.MaxY - Sampler.MinY, 0.01f);
                    int Count = Sampler.Build(Data.PointsPerSquareMeter, Data.MaxPoints, Origin, 1f / Height, Data.NoiseWeight, Data.NoiseScale, Data.OutwardBias, 11u);
                    int Inward = 0;
                    float OutwardSum = 0f;
                    for (int I = 0; I < Count; I++)
                    {
                        Vector3 Radial = Sampler.Positions[I] - Origin;
                        Radial.y = 0f;
                        if (Radial.sqrMagnitude < 1e-8f) continue;
                        float Outward = Vector3.Dot(Sampler.Directions[I], Radial.normalized);
                        OutwardSum += Outward;
                        if (Outward < -1e-4f) Inward++;
                    }

                    UnityEngine.Debug.Log($"[Measure] DeathDissolve direction {Prefab.name}: points={Count} inward={Inward} meanOutward={OutwardSum / Mathf.Max(Count, 1):F2}");
                    Assert.AreEqual(0, Inward, Path + ": 몸 중심축 쪽으로 출발하는 입자가 없어야 한다");
                    Assert.Greater(OutwardSum / Mathf.Max(Count, 1), 0.5f, Path + ": 평균 방향이 바깥을 향해야 한다");
                    Assert.Greater(Data.OutwardSpeedRange.x, Data.RiseSpeedRange.x, Path + ": 처음 속도는 상승보다 바깥이 커야 한다");
                }
                finally
                {
                    Sampler.Dispose();
                    Object.DestroyImmediate(Instance);
                }
            }
        }

        [Test, Category("Benchmark")]
        public void Benchmark_SampleBossSurface()
        {
            foreach (string Path in BossPrefabPaths)
            {
                GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
                BossDeathDissolveData Data = Prefab.GetComponent<BossDeathDissolve>().DissolveData;
                GameObject Instance = Object.Instantiate(Prefab);
                DeathDissolveSampler Sampler = new DeathDissolveSampler();
                try
                {
                    Renderer[] Renderers = Instance.GetComponentsInChildren<Renderer>(false);
                    double BestMs = double.MaxValue;
                    long SecondRunBytes = 0;
                    int Points = 0;
                    for (int Run = 0; Run < 5; Run++)
                    {
                        long Before = System.GC.GetAllocatedBytesForCurrentThread();
                        Stopwatch Watch = Stopwatch.StartNew();
                        Sampler.Clear();
                        foreach (Renderer Each in Renderers)
                        {
                            if (Each.enabled && (Each is SkinnedMeshRenderer || Each is MeshRenderer)) Sampler.AddRenderer(Each);
                        }

                        float Height = Mathf.Max(Sampler.MaxY - Sampler.MinY, 0.01f);
                        Points = Sampler.Build(Data.PointsPerSquareMeter, Data.MaxPoints, new Vector3(0f, Sampler.MinY, 0f), 1f / Height, Data.NoiseWeight, Data.NoiseScale, Data.OutwardBias, 11u);
                        Watch.Stop();
                        if (Run == 1) SecondRunBytes = System.GC.GetAllocatedBytesForCurrentThread() - Before;
                        if (Run > 0) BestMs = System.Math.Min(BestMs, Watch.Elapsed.TotalMilliseconds);
                    }

                    UnityEngine.Debug.Log($"[Benchmark] DeathDissolve sample {Prefab.name}: tris={Sampler.TriangleCount} area={Sampler.SurfaceArea:F2}m2 points={Points} best={BestMs:F2}ms secondRunAlloc={SecondRunBytes}B (에디터, 5회 중 첫 회 제외 최솟값)");
                    Assert.Greater(Points, 0, Path);
                    Assert.LessOrEqual(Points, Data.MaxPoints, Path);
                }
                finally
                {
                    Sampler.Dispose();
                    Object.DestroyImmediate(Instance);
                }
            }
        }
    }
}
