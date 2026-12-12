using System.Collections.Generic;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 인트로 장면 E: 근정전을 그대로 쓰되 인트로 동안만 이 화면에서 보스·임시 왕·붉은 빛줄기를 숨기고 푸른 조명으로 덮는다 (인트로 기획안 8-2).
    public sealed class IntroMindStage : MonoBehaviour
    {
        [Tooltip("푸른 조명·분위기. 평소 꺼져 있고 장면 E 동안만 켠다.")]
        [SerializeField] private GameObject Content;
        [SerializeField] private StageMoodOverride Mood;
        [SerializeField] private AudioSource GutSource;
        [Tooltip("방울 여운이 게임 시작 뒤까지 남으므로 Content 밖에 둔다.")]
        [SerializeField] private AudioSource SfxSource;
        [Tooltip("장면 E 동안 숨길 오브젝트 (자식 포함). 최종보스, 임시 왕.")]
        [SerializeField] private Transform[] HideRoots = System.Array.Empty<Transform>();
        [Tooltip("근정전 안 범위. 이 안의 반투명·파티클(붉은 빛줄기, 연기)은 숨기고 발광색은 덮는다. 이 오브젝트 기준(m).")]
        [SerializeField] private Bounds HallBox;

        [Tooltip("상자 안 발광 재질(붉은 창호·등)의 발광색을 장면 E 동안 이 색으로 덮는다.")]
        [SerializeField, ColorUsage(false, true)] private Color ColdEmission = new Color(0.12f, 0.2f, 0.26f);

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private readonly List<Renderer> Hidden = new List<Renderer>(64);
        private readonly List<(Renderer Target, int Slot)> Recolored = new List<(Renderer, int)>(96);

        public void Begin(AudioClip Gut, float GutVolume)
        {
            foreach (Transform Root in HideRoots)
            {
                if (Root == null) continue;
                foreach (Renderer Each in Root.GetComponentsInChildren<Renderer>(true)) Hide(Each);
            }

            var Block = new MaterialPropertyBlock();
            Block.SetColor(EmissionColorId, ColdEmission);
            foreach (Renderer Each in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (Each.transform.IsChildOf(transform)) continue;
                if (!HallBox.Contains(transform.InverseTransformPoint(Each.bounds.center))) continue;
                if (IsTransparent(Each)) Hide(Each);
                else CoolEmission(Each, Block);
            }

            if (Content != null) Content.SetActive(true);
            if (Mood != null) Mood.BeginSustain();
            if (GutSource == null || Gut == null) return;
            GutSource.clip = Gut;
            GutSource.volume = GutVolume;
            GutSource.loop = true;
            GutSource.Play();
        }

        public void SetGutVolume(float Volume)
        {
            if (GutSource != null) GutSource.volume = Volume;
        }

        public void PlayOneShot(AudioClip Clip, float Volume)
        {
            if (SfxSource != null && Clip != null) SfxSource.PlayOneShot(Clip, Volume);
        }

        public void End()
        {
            foreach (Renderer Each in Hidden)
            {
                if (Each != null) Each.forceRenderingOff = false;
            }

            Hidden.Clear();
            foreach ((Renderer Target, int Slot) in Recolored)
            {
                if (Target != null) Target.SetPropertyBlock(null, Slot);
            }

            Recolored.Clear();
            if (Content != null) Content.SetActive(false);
        }

        private void Hide(Renderer Target)
        {
            if (Target.forceRenderingOff) return;
            Target.forceRenderingOff = true;
            Hidden.Add(Target);
        }

        private void CoolEmission(Renderer Target, MaterialPropertyBlock Block)
        {
            // 이미 블록을 쓰는 렌더러는 되돌릴 때 원래 값을 잃으므로 건드리지 않는다.
            if (Target.HasPropertyBlock()) return;
            Material[] Shared = Target.sharedMaterials;
            for (int Slot = 0; Slot < Shared.Length; Slot++)
            {
                if (Shared[Slot] == null || !Shared[Slot].IsKeywordEnabled("_EMISSION")) continue;
                Target.SetPropertyBlock(Block, Slot);
                Recolored.Add((Target, Slot));
            }
        }

        private static bool IsTransparent(Renderer Target)
        {
            if (Target is ParticleSystemRenderer) return true;
            Material Shared = Target.sharedMaterial;
            return Shared != null && Shared.renderQueue >= (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
    }
}
