using System.Collections.Generic;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed class CameraOcclusionFader
    {
        private const int HitBufferSize = 16;
        // 구멍 셰이더(SH_LitOcclusionHole)가 이 셰이더의 복사본이라 같은 속성·키워드를 그대로 받을 수 있다. CameraOcclusionFadeTests가 둘의 속성 목록을 비교한다
        public const string LitShaderName = "Universal Render Pipeline/Lit";
        private static readonly int SurfaceId = Shader.PropertyToID("_Surface");
        public static readonly int HoleStrengthId = Shader.PropertyToID("_ExoHoleStrength");
        public static readonly int HoleId = Shader.PropertyToID("_ExoOcclusionHole");
        public static readonly int HoleEdgeId = Shader.PropertyToID("_ExoOcclusionHoleEdge");
        public static readonly int HoleOpacityId = Shader.PropertyToID("_ExoOcclusionHoleOpacity");

        private sealed class FadeEntry
        {
            public Renderer Target;
            public Material[] Original;
            public Material[] Holed;
            public float Strength;
            public bool bOccluding;
            public bool bActive;
        }

        private readonly RaycastHit[] HitBuffer = new RaycastHit[HitBufferSize];
        // null 값 = 구멍을 낼 수 없는 렌더러 (다시 검사하지 않으려고 기억)
        private readonly Dictionary<Renderer, FadeEntry> Entries = new Dictionary<Renderer, FadeEntry>();
        private readonly List<FadeEntry> Active = new List<FadeEntry>();
        private readonly List<Renderer> RendererBuffer = new List<Renderer>();
        private bool bMissingShaderLogged;

        public int ActiveCount => Active.Count;

        public void Tick(Vector3 Pivot, Vector3 CameraPosition, Transform IgnoreRoot, FCameraOcclusionFadeConfig Cfg, bool bSuspended, float DeltaTime)
        {
            if (Cfg.HoleShader == null)
            {
                if (!bMissingShaderLogged) Debug.LogError("[CameraOcclusionFader] DA_PlayerCamera OcclusionFade.HoleShader가 비어 있어 벽 구멍을 내지 않습니다.");
                bMissingShaderLogged = true;
            }
            else if (Cfg.bEnabled && !bSuspended)
            {
                MarkOccluders(Pivot, CameraPosition, IgnoreRoot, Cfg);
            }

            Shader.SetGlobalVector(HoleId, new Vector4(Pivot.x, Pivot.y, Pivot.z, Mathf.Max(0f, Cfg.HoleRadius)));
            Shader.SetGlobalFloat(HoleEdgeId, Cfg.HoleEdge);
            Shader.SetGlobalFloat(HoleOpacityId, Mathf.Clamp01(Cfg.HoleOpacity));

            float Step = Cfg.FadeSpeed > 0f ? Cfg.FadeSpeed * DeltaTime : 1f;
            for (int I = Active.Count - 1; I >= 0; I--)
            {
                FadeEntry Entry = Active[I];
                if (Entry.Target == null)
                {
                    Active.RemoveAt(I);
                    continue;
                }

                Entry.Strength = Mathf.MoveTowards(Entry.Strength, Entry.bOccluding ? 1f : 0f, Step);
                Entry.bOccluding = false;
                if (Entry.Strength <= 0f)
                {
                    Entry.Target.sharedMaterials = Entry.Original;
                    Entry.bActive = false;
                    Active.RemoveAt(I);
                    continue;
                }

                for (int M = 0; M < Entry.Holed.Length; M++) Entry.Holed[M].SetFloat(HoleStrengthId, Entry.Strength);
            }
        }

        public void RestoreAll()
        {
            for (int I = 0; I < Active.Count; I++)
            {
                FadeEntry Entry = Active[I];
                Entry.Strength = 0f;
                Entry.bActive = false;
                if (Entry.Target != null) Entry.Target.sharedMaterials = Entry.Original;
            }

            Active.Clear();
        }

        public void Dispose()
        {
            RestoreAll();
            foreach (FadeEntry Entry in Entries.Values)
            {
                if (Entry == null) continue;
                for (int M = 0; M < Entry.Holed.Length; M++) DestroyMaterial(Entry.Holed[M]);
            }

            Entries.Clear();
        }

        public static bool IsOccluderHit(RaycastHit Hit, Transform IgnoreRoot, float MaxUpNormal)
        {
            Collider Col = Hit.collider;
            if (Col == null || Col.isTrigger || Col is CharacterController || Col.attachedRigidbody != null)
            {
                return false;
            }

            // 바닥은 위를 향하므로 빼고 벽·처마만 남긴다
            if (Hit.normal.y > MaxUpNormal)
            {
                return false;
            }

            if (IgnoreRoot != null && Col.transform.IsChildOf(IgnoreRoot))
            {
                return false;
            }

            return !Col.TryGetComponent(out Hurtbox _);
        }

        public static bool CanFade(Material Source)
        {
            return Source != null && Source.shader != null && Source.shader.name == LitShaderName && Source.GetFloat(SurfaceId) < 0.5f;
        }

        public static Material CreateHoleMaterial(Material Source, Shader HoleShader)
        {
            Material Hole = new Material(Source) { name = Source.name + "_CameraHole", shader = HoleShader };
            // 셰이더를 바꾸면 큐·키워드가 셰이더 기본으로 돌아갈 수 있어 원본 값으로 다시 맞춘다
            Hole.shaderKeywords = Source.shaderKeywords;
            Hole.renderQueue = Source.renderQueue;
            Hole.SetFloat(HoleStrengthId, 0f);
            return Hole;
        }

        private void MarkOccluders(Vector3 Pivot, Vector3 CameraPosition, Transform IgnoreRoot, FCameraOcclusionFadeConfig Cfg)
        {
            Vector3 Delta = CameraPosition - Pivot;
            float Distance = Delta.magnitude;
            if (Distance < 0.01f)
            {
                return;
            }

            int Count = Physics.SphereCastNonAlloc(Pivot, Cfg.ProbeRadius, Delta / Distance, HitBuffer, Distance, ~0, QueryTriggerInteraction.Ignore);
            for (int I = 0; I < Count; I++)
            {
                RaycastHit Hit = HitBuffer[I];
                if (!IsOccluderHit(Hit, IgnoreRoot, Cfg.MaxUpNormal))
                {
                    continue;
                }

                // 문처럼 부모 박스 충돌체 아래 자식 메시가 실제 모습인 경우가 있어 자식 렌더러까지 뚫는다
                Hit.collider.GetComponentsInChildren(RendererBuffer);
                for (int R = 0; R < RendererBuffer.Count; R++)
                {
                    if (RendererBuffer[R].enabled) MarkOccluding(RendererBuffer[R], Cfg.HoleShader);
                }
            }

            RendererBuffer.Clear();
        }

        private void MarkOccluding(Renderer Target, Shader HoleShader)
        {
            FadeEntry Entry = GetOrCreateEntry(Target, HoleShader);
            if (Entry == null)
            {
                return;
            }

            Entry.bOccluding = true;
            if (!Entry.bActive)
            {
                Entry.bActive = true;
                Target.sharedMaterials = Entry.Holed;
                Active.Add(Entry);
            }
        }

        private FadeEntry GetOrCreateEntry(Renderer Target, Shader HoleShader)
        {
            if (Entries.TryGetValue(Target, out FadeEntry Existing))
            {
                return Existing;
            }

            Material[] Original = Target.sharedMaterials;
            for (int M = 0; M < Original.Length; M++)
            {
                if (!CanFade(Original[M]))
                {
                    Entries.Add(Target, null);
                    return null;
                }
            }

            FadeEntry Entry = new FadeEntry
            {
                Target = Target,
                Original = Original,
                Holed = new Material[Original.Length]
            };
            for (int M = 0; M < Original.Length; M++) Entry.Holed[M] = CreateHoleMaterial(Original[M], HoleShader);

            Entries.Add(Target, Entry);
            return Entry;
        }

        private static void DestroyMaterial(Material Target)
        {
            if (Target == null) return;
            if (Application.isPlaying) Object.Destroy(Target);
            else Object.DestroyImmediate(Target);
        }
    }
}
