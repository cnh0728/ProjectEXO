using System.Collections.Generic;
using ProjectEXO.Combat.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectEXO.Gameplay
{
    public sealed class CameraOcclusionFader
    {
        private const int HitBufferSize = 16;
        public const string TransparentKeyword = "_SURFACE_TYPE_TRANSPARENT";
        public const string PremultiplyKeyword = "_ALPHAPREMULTIPLY_ON";
        private static readonly int SurfaceId = Shader.PropertyToID("_Surface");
        private static readonly int BlendId = Shader.PropertyToID("_Blend");
        private static readonly int BlendModePreserveSpecularId = Shader.PropertyToID("_BlendModePreserveSpecular");
        private static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
        private static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
        private static readonly int SrcBlendAlphaId = Shader.PropertyToID("_SrcBlendAlpha");
        private static readonly int DstBlendAlphaId = Shader.PropertyToID("_DstBlendAlpha");
        private static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private sealed class FadeEntry
        {
            public Renderer Target;
            public Material[] Original;
            public Material[] Faded;
            public Color[] BaseColors;
            public float Alpha = 1f;
            public bool bOccluding;
            public bool bActive;
        }

        private readonly RaycastHit[] HitBuffer = new RaycastHit[HitBufferSize];
        // null 값 = 투명으로 바꿀 수 없는 렌더러 (다시 검사하지 않으려고 기억)
        private readonly Dictionary<Renderer, FadeEntry> Entries = new Dictionary<Renderer, FadeEntry>();
        private readonly List<FadeEntry> Active = new List<FadeEntry>();

        public int ActiveCount => Active.Count;

        public void Tick(Vector3 Pivot, Vector3 CameraPosition, Transform IgnoreRoot, FCameraOcclusionFadeConfig Cfg, bool bSuspended, float DeltaTime)
        {
            if (Cfg.bEnabled && !bSuspended)
            {
                MarkOccluders(Pivot, CameraPosition, IgnoreRoot, Cfg);
            }

            float Step = Cfg.FadeSpeed > 0f ? Cfg.FadeSpeed * DeltaTime : 1f;
            float FadedAlpha = Mathf.Clamp01(Cfg.FadeAlpha);
            for (int I = Active.Count - 1; I >= 0; I--)
            {
                FadeEntry Entry = Active[I];
                if (Entry.Target == null)
                {
                    Active.RemoveAt(I);
                    continue;
                }

                float Goal = Entry.bOccluding ? FadedAlpha : 1f;
                Entry.bOccluding = false;
                Entry.Alpha = Mathf.MoveTowards(Entry.Alpha, Goal, Step);
                if (Entry.Alpha >= 1f)
                {
                    Entry.Target.sharedMaterials = Entry.Original;
                    Entry.bActive = false;
                    Active.RemoveAt(I);
                    continue;
                }

                for (int M = 0; M < Entry.Faded.Length; M++)
                {
                    Color Base = Entry.BaseColors[M];
                    Base.a *= Entry.Alpha;
                    Entry.Faded[M].SetColor(BaseColorId, Base);
                }
            }
        }

        public void RestoreAll()
        {
            for (int I = 0; I < Active.Count; I++)
            {
                FadeEntry Entry = Active[I];
                Entry.Alpha = 1f;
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
                for (int M = 0; M < Entry.Faded.Length; M++) DestroyMaterial(Entry.Faded[M]);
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
            return Source != null && Source.HasProperty(SurfaceId) && Source.HasProperty(BaseColorId) && Source.GetFloat(SurfaceId) < 0.5f;
        }

        public static Material CreateFadeMaterial(Material Source)
        {
            // URP 머티리얼 검증이 저장하는 값(Alpha + 반사광 유지 = premultiply)과 같아야 변형 유지용 머티리얼과 키워드 조합이 맞는다
            Material Fade = new Material(Source) { name = Source.name + "_CameraFade" };
            Fade.SetFloat(SurfaceId, 1f);
            Fade.SetFloat(BlendId, 0f);
            Fade.SetFloat(BlendModePreserveSpecularId, 1f);
            Fade.SetFloat(SrcBlendId, (float)BlendMode.One);
            Fade.SetFloat(DstBlendId, (float)BlendMode.OneMinusSrcAlpha);
            Fade.SetFloat(SrcBlendAlphaId, (float)BlendMode.One);
            Fade.SetFloat(DstBlendAlphaId, (float)BlendMode.OneMinusSrcAlpha);
            Fade.SetFloat(ZWriteId, 0f);
            Fade.EnableKeyword(TransparentKeyword);
            Fade.EnableKeyword(PremultiplyKeyword);
            Fade.SetOverrideTag("RenderType", "Transparent");
            Fade.SetShaderPassEnabled("DepthOnly", false);
            Fade.SetShaderPassEnabled("MotionVectors", false);
            Fade.renderQueue = (int)RenderQueue.Transparent;
            return Fade;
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
                // shortcut: 충돌체와 같은 오브젝트의 렌더러만 흐린다 (지금 맵은 FBX 임포트 MeshCollider). 루트 박스 콜라이더 + 자식 메시 프리팹을 맵에 쓰면 자식 렌더러까지 찾게 고친다
                if (!IsOccluderHit(Hit, IgnoreRoot, Cfg.MaxUpNormal) || !Hit.collider.TryGetComponent(out Renderer Target))
                {
                    continue;
                }

                FadeEntry Entry = GetOrCreateEntry(Target);
                if (Entry == null)
                {
                    continue;
                }

                Entry.bOccluding = true;
                if (!Entry.bActive)
                {
                    Entry.bActive = true;
                    Target.sharedMaterials = Entry.Faded;
                    Active.Add(Entry);
                }
            }
        }

        private FadeEntry GetOrCreateEntry(Renderer Target)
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
                Faded = new Material[Original.Length],
                BaseColors = new Color[Original.Length]
            };
            for (int M = 0; M < Original.Length; M++)
            {
                Entry.Faded[M] = CreateFadeMaterial(Original[M]);
                Entry.BaseColors[M] = Original[M].GetColor(BaseColorId);
            }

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
