using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public sealed partial class NetworkPlayer
    {
        private static readonly int TintColorId = Shader.PropertyToID("_TintColor");

        [Header("오행 옷 색")]
        [Tooltip("옷 색을 칠할 렌더러 (재질 셰이더 = ProjectEXO/Character/Lit Tint Mask).")]
        [SerializeField] private Renderer[] TintRenderers;
        [SerializeField] private ElementTintData ElementTint;
        private MaterialPropertyBlock TintBlock;

        public Color ElementColor { get; private set; } = Color.white;
        public Color ElementGlowColor { get; private set; } = Color.white;

        // 명식만으로 계산해 모든 피어가 같은 색을 본다 (장신구 기운은 원격 피어에 없을 수 있어 넣지 않음).
        private void ApplyElementTint()
        {
            if (ElementTint == null || TintRenderers == null || !TryGetSkillMultipliersWith(default, out FFiveElementValues Values))
            {
                return;
            }

            ElementColor = ElementTint.Resolve(Values);
            ElementGlowColor = ElementTint.ToGlow(ElementColor);
            if (Feedback != null) Feedback.ElementGlowColor = ElementGlowColor;
            TintBlock ??= new MaterialPropertyBlock();
            TintBlock.SetColor(TintColorId, ElementColor);
            foreach (Renderer TargetRenderer in TintRenderers)
            {
                if (TargetRenderer != null)
                {
                    TargetRenderer.SetPropertyBlock(TintBlock);
                }
            }

            if (Pouch != null) Pouch.SetColor(ElementColor);
        }
    }
}
