using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [CreateAssetMenu(fileName = "DA_ElementTint", menuName = "ProjectEXO/Combat/Element Tint Data")]
    public sealed class ElementTintData : ScriptableObject
    {
        [Header("오행 색 (옷 색 영역의 평균색, 오방색)")]
        [SerializeField] private Color Wood = new Color32(103, 122, 123, 255);
        [SerializeField] private Color Fire = new Color32(163, 96, 96, 255);
        [SerializeField] private Color Earth = new Color32(134, 117, 57, 255);
        [SerializeField] private Color Metal = new Color32(196, 193, 184, 255);
        [SerializeField] private Color Water = new Color32(46, 50, 60, 255);

        [Header("섞는 정도")]
        [Tooltip("최고 오행이 아닌 오행이 섞이는 최대 비중 (최고 오행 = 1). 0이면 최고 오행 색만.")]
        [SerializeField, Range(0f, 1f)] private float SecondaryStrength = 0.35f;
        [Tooltip("1보다 크면 최저값 근처 오행은 거의 안 섞이고 최고값에 가까운 오행만 섞인다.")]
        [SerializeField, Min(0.1f)] private float SecondaryExponent = 1.5f;

        [Header("빛나는 이펙트 색 (표식·연계 스파크)")]
        [Tooltip("옷 색은 탁해서 가산(빛) 이펙트에 그대로 쓰면 안 보인다. 색조는 두고 채도를 이 배수로 올린다.")]
        [SerializeField, Min(1f)] private float GlowSaturationScale = 2.5f;
        [Tooltip("빛 이펙트 색의 밝기 (HSV 명도). 1 = 가장 밝음.")]
        [SerializeField, Range(0f, 1f)] private float GlowBrightness = 1f;

        public Color ToGlow(Color Cloth)
        {
            Color.RGBToHSV(Cloth, out float Hue, out float Saturation, out _);
            return Color.HSVToRGB(Hue, Mathf.Clamp01(Saturation * GlowSaturationScale), GlowBrightness);
        }

        public Color Resolve(in FFiveElementValues Values)
        {
            FFiveElementValues W = ElementTintRules.ComputeWeights(Values, SecondaryStrength, SecondaryExponent);
            // 선형 공간에서 섞으면 흰색(금)이 조금만 섞여도 검정(수)이 회색이 돼 최고 오행이 안 드러난다 — 보이는 색(sRGB)으로 섞는다
            Color Mixed = Wood * W.Wood + Fire * W.Fire + Earth * W.Earth + Metal * W.Metal + Water * W.Water;
            Mixed.a = 1f;
            return Mixed;
        }
    }
}
