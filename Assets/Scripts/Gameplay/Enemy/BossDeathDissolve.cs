using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class BossDeathDissolve : MonoBehaviour
    {
        public enum EStage : byte
        {
            Idle = 0,
            Pending = 1,
            Running = 2,
            Gone = 3
        }

        private struct FSwappedRenderer
        {
            public Renderer Target;
            public Material[] Original;
        }

        // shortcut: 분해 값을 전역 셰이더 값으로 보낸다 — 보스 둘이 동시에 분해되면 값이 겹친다. 그런 전투가 생기면 머티리얼별 값으로 바꾼다.
        private static readonly int OriginId = Shader.PropertyToID("_ExoDissolveOrigin");
        private static readonly int ParamsId = Shader.PropertyToID("_ExoDissolveParams");
        private static readonly int EdgeColorId = Shader.PropertyToID("_ExoDissolveEdgeColor");

        [SerializeField] private BossDeathDissolveData Data;
        [SerializeField] private BossFinisherPlayer Finisher;
        [SerializeField] private EnemyAnimatorDriver AnimatorDriver;
        [SerializeField] private EnemyFeedbackPlayer Feedback;

        private readonly DeathDissolveSampler Sampler = new DeathDissolveSampler();
        private readonly List<Renderer> RendererScratch = new List<Renderer>(16);
        private readonly List<Renderer> HiddenRenderers = new List<Renderer>(16);
        private readonly List<FSwappedRenderer> Swapped = new List<FSwappedRenderer>(8);
        private readonly List<Material> Instances = new List<Material>(8);
        private readonly Dictionary<Material, Material> InstanceBySource = new Dictionary<Material, Material>(8);
        private readonly List<ParticleSystem> StoppedSystems = new List<ParticleSystem>(4);

        private ParticleSystem Particles;
        private Animator FrozenAnimator;
        private float FrozenAnimatorSpeed;
        private EStage Stage;
        private bool bFinisherSeen;
        private float PendingSince;
        private float FinisherEndedAt;
        private float StartTime;
        private Vector3 Origin;
        private float InverseHeight;
        private int Cursor;

        public BossDeathDissolveData DissolveData => Data;
        public EStage CurrentStage => Stage;
        public int PointCount => Sampler.Count;
        public int EmittedCount => Cursor;
        public float Progress => Stage == EStage.Running ? DeathDissolveRules.GetProgress(Time.time - StartTime, Data.DurationSeconds) : Stage == EStage.Gone ? 1f : 0f;

        private void Reset()
        {
            Finisher = GetComponent<BossFinisherPlayer>();
            AnimatorDriver = GetComponent<EnemyAnimatorDriver>();
            Feedback = GetComponent<EnemyFeedbackPlayer>();
        }

        private void Awake()
        {
            if (AnimatorDriver == null) AnimatorDriver = GetComponent<EnemyAnimatorDriver>();
            if (Feedback == null) Feedback = GetComponent<EnemyFeedbackPlayer>();
            enabled = Stage == EStage.Pending || Stage == EStage.Running;
        }

        public void SetDead(bool bDead)
        {
            if (!bDead)
            {
                Restore();
                return;
            }

            if (Stage != EStage.Idle)
            {
                return;
            }

            if (Data == null)
            {
                Debug.LogError($"[BossDeathDissolve] {name}: 분해 데이터가 비어 있다.", this);
                return;
            }

            Stage = EStage.Pending;
            PendingSince = Time.time;
            FinisherEndedAt = -1f;
            bFinisherSeen = false;
            enabled = true;
        }

        public void CompleteImmediately()
        {
            if (Stage == EStage.Gone)
            {
                return;
            }

            HideAllRenderers();
            Stage = EStage.Gone;
            enabled = false;
        }

        private void Update()
        {
            float Now = Time.time;
            if (Stage == EStage.Pending)
            {
                if (IsStartDue(Now)) Begin(Now);
                return;
            }

            if (Stage != EStage.Running)
            {
                enabled = false;
                return;
            }

            float Ratio = DeathDissolveRules.GetProgress(Now - StartTime, Data.DurationSeconds);
            float Front = DeathDissolveRules.GetFront(Ratio, Data.EdgeWidth);
            ApplyShaderValues(Front);
            EmitUpTo(Front);

            if (Ratio >= 1f)
            {
                HideAllRenderers();
                Stage = EStage.Gone;
                enabled = false;
            }
        }

        private bool IsStartDue(float Now)
        {
            if (Data.bWaitForFinisher && Finisher != null)
            {
                if (Finisher.bIsRunning)
                {
                    bFinisherSeen = true;
                    return false;
                }

                if (bFinisherSeen)
                {
                    if (FinisherEndedAt < 0f) FinisherEndedAt = Now;
                    return Now - FinisherEndedAt >= Data.AfterFinisherDelaySeconds;
                }
            }

            return Now - PendingSince >= Data.StartDelaySeconds;
        }

        private void Begin(float Now)
        {
            Stage = EStage.Running;
            StartTime = Now;
            Cursor = 0;

            // 구운 표면 점과 실제 몸이 어긋나지 않게 자세를 멈춘다
            FrozenAnimator = AnimatorDriver != null ? AnimatorDriver.Animator : null;
            if (FrozenAnimator != null)
            {
                FrozenAnimatorSpeed = FrozenAnimator.speed;
                FrozenAnimator.speed = 0f;
            }

            Sampler.Clear();
            Bounds Fallback = new Bounds(transform.position, Vector3.zero);
            bool bHasFallback = false;
            GetComponentsInChildren(false, RendererScratch);
            for (int I = 0; I < RendererScratch.Count; I++)
            {
                Renderer Each = RendererScratch[I];
                if (!Each.enabled)
                {
                    continue;
                }

                if (Each is ParticleSystemRenderer)
                {
                    if (Each.TryGetComponent(out ParticleSystem System) && System.isEmitting)
                    {
                        System.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                        StoppedSystems.Add(System);
                    }

                    continue;
                }

                if (!(Each is SkinnedMeshRenderer || Each is MeshRenderer) || !TrySwapMaterials(Each))
                {
                    Each.enabled = false;
                    HiddenRenderers.Add(Each);
                    continue;
                }

                Sampler.AddRenderer(Each);
                if (bHasFallback) Fallback.Encapsulate(Each.bounds);
                else Fallback = Each.bounds;
                bHasFallback = true;
            }

            float MinY = Sampler.bHasGeometry ? Sampler.MinY : Fallback.min.y;
            float MaxY = Sampler.bHasGeometry ? Sampler.MaxY : Fallback.max.y;
            Origin = new Vector3(Fallback.center.x, MinY, Fallback.center.z);
            InverseHeight = MaxY - MinY > 1e-4f ? 1f / (MaxY - MinY) : 1f;

            Sampler.Build(Data.PointsPerSquareMeter, Data.MaxPoints, Origin, InverseHeight, Data.NoiseWeight, Data.NoiseScale, Data.OutwardBias, (uint)GetInstanceID());
            ApplyShaderValues(DeathDissolveRules.GetFront(0f, Data.EdgeWidth));
            PrepareParticles();

            if (Data.StartCue != EEnemyCue.None && Feedback != null)
            {
                Feedback.PlayCue(Data.StartCue);
            }
        }

        private bool TrySwapMaterials(Renderer Target)
        {
            if (Data.DissolveShader == null)
            {
                return false;
            }

            Material[] Original = Target.sharedMaterials;
            Material[] Replaced = null;
            for (int I = 0; I < Original.Length; I++)
            {
                Material Source = Original[I];
                if (Source == null || !IsReplaceable(Source.shader))
                {
                    continue;
                }

                if (!InstanceBySource.TryGetValue(Source, out Material Instance))
                {
                    Instance = new Material(Data.DissolveShader) { name = Source.name + " (Dissolve)", hideFlags = HideFlags.HideAndDontSave };
                    Instance.CopyPropertiesFromMaterial(Source);
                    InstanceBySource.Add(Source, Instance);
                    Instances.Add(Instance);
                }

                if (Replaced == null) Replaced = (Material[])Original.Clone();
                Replaced[I] = Instance;
            }

            if (Replaced == null)
            {
                return false;
            }

            Swapped.Add(new FSwappedRenderer { Target = Target, Original = Original });
            Target.sharedMaterials = Replaced;
            return true;
        }

        private bool IsReplaceable(Shader Candidate)
        {
            Shader[] Allowed = Data.ReplaceShaders;
            for (int I = 0; I < Allowed.Length; I++)
            {
                if (Allowed[I] == Candidate)
                {
                    return true;
                }
            }

            return false;
        }

        private void PrepareParticles()
        {
            if (Data.ParticlePrefab == null || Sampler.Count == 0)
            {
                return;
            }

            if (Particles == null)
            {
                // 보스 렌더러를 끌 때 같이 꺼지지 않도록 보스 밑에 두지 않는다
                Particles = Instantiate(Data.ParticlePrefab, Origin, Quaternion.identity);
            }

            Particles.transform.SetPositionAndRotation(Origin, Quaternion.identity);
            ParticleSystem.MainModule Main = Particles.main;
            Main.maxParticles = Data.MaxAliveParticles;
            Particles.Clear(true);
            Particles.Play(true);
        }

        private void EmitUpTo(float Front)
        {
            int Target = DeathDissolveRules.AdvanceCursor(Sampler.Keys, Sampler.Count, Cursor, Front);
            if (Particles == null)
            {
                Cursor = Target;
                return;
            }

            ParticleSystem.EmitParams Emit = default;
            Emit.applyShapeToPosition = false;
            for (; Cursor < Target; Cursor++)
            {
                int Index = Sampler.Order[Cursor];
                Emit.position = Sampler.Positions[Index];
                Emit.velocity = Sampler.Directions[Index] * Mathf.Lerp(Data.OutwardSpeedRange.x, Data.OutwardSpeedRange.y, Sampler.Next01())
                    + Vector3.up * Mathf.Lerp(Data.RiseSpeedRange.x, Data.RiseSpeedRange.y, Sampler.Next01());
                Emit.startSize = Mathf.Lerp(Data.SizeRange.x, Data.SizeRange.y, Sampler.Next01());
                Emit.startLifetime = Mathf.Lerp(Data.LifetimeRange.x, Data.LifetimeRange.y, Sampler.Next01());
                Emit.startColor = Sampler.Next01() < Data.AccentRatio ? Data.AccentColor : Data.BaseColor;
                Particles.Emit(Emit, 1);
            }
        }

        private void ApplyShaderValues(float Front)
        {
            Shader.SetGlobalVector(OriginId, new Vector4(Origin.x, Origin.y, Origin.z, InverseHeight));
            Shader.SetGlobalVector(ParamsId, new Vector4(Front, Data.NoiseWeight, Data.NoiseScale, Data.EdgeWidth));
            Color Edge = Data.EdgeColor;
            Shader.SetGlobalVector(EdgeColorId, new Vector4(Edge.r, Edge.g, Edge.b, Data.EdgeGrain));
        }

        private void HideAllRenderers()
        {
            GetComponentsInChildren(false, RendererScratch);
            for (int I = 0; I < RendererScratch.Count; I++)
            {
                Renderer Each = RendererScratch[I];
                if (Each.enabled)
                {
                    Each.enabled = false;
                    HiddenRenderers.Add(Each);
                }
            }
        }

        private void Restore()
        {
            if (Stage == EStage.Idle)
            {
                return;
            }

            Stage = EStage.Idle;
            enabled = false;

            for (int I = 0; I < Swapped.Count; I++)
            {
                if (Swapped[I].Target != null) Swapped[I].Target.sharedMaterials = Swapped[I].Original;
            }

            Swapped.Clear();
            DestroyInstances();

            for (int I = 0; I < HiddenRenderers.Count; I++)
            {
                if (HiddenRenderers[I] != null) HiddenRenderers[I].enabled = true;
            }

            HiddenRenderers.Clear();

            for (int I = 0; I < StoppedSystems.Count; I++)
            {
                if (StoppedSystems[I] != null) StoppedSystems[I].Play(false);
            }

            StoppedSystems.Clear();

            if (FrozenAnimator != null)
            {
                FrozenAnimator.speed = FrozenAnimatorSpeed;
                FrozenAnimator = null;
            }

            if (Particles != null)
            {
                Particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void DestroyInstances()
        {
            for (int I = 0; I < Instances.Count; I++)
            {
                if (Instances[I] == null) continue;
                if (Application.isPlaying) Destroy(Instances[I]);
                else DestroyImmediate(Instances[I]);
            }

            Instances.Clear();
            InstanceBySource.Clear();
        }

        private void OnDestroy()
        {
            DestroyInstances();
            Sampler.Dispose();
            if (Particles != null)
            {
                if (Application.isPlaying) Destroy(Particles.gameObject);
                else DestroyImmediate(Particles.gameObject);
            }
        }
    }
}
