using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FPickupHighlightConfig
    {
        [Tooltip("뒷면만 그리는 반투명 재질 (껍데기를 키워 테두리처럼 보이게). URP Unlit, Cull Front.")]
        public Material OutlineMaterial;
        public Color Color = new Color(1f, 0.85f, 0.45f, 1f);
        [Tooltip("껍데기 확대 배율. 클수록 테두리가 두껍다.")]
        public float OutlineScale = 1.08f;
        [Tooltip("은은하게 깜빡이는 빠르기(Hz).")]
        public float PulseFrequency = 1.2f;
        [Range(0f, 1f)] public float AlphaMin = 0.15f;
        [Range(0f, 1f)] public float AlphaMax = 0.55f;

        [Header("상시 외곽선 (줍기 대상이 아닌 모든 드랍 템)")]
        [Tooltip("상시 외곽선 껍데기 확대 배율. 줍기 외곽선(OutlineScale)보다 작게 해 더 얇게 보이게 한다. 메시 크기 기준이라 멀수록 작게 보인다.")]
        public float IdleOutlineScale = 1.04f;
        [Tooltip("상시 외곽선 투명도(깜빡이지 않음). 0이면 상시 외곽선을 끈다.")]
        [Range(0f, 1f)] public float IdleAlpha = 0.35f;

        [Header("상급 아이템 (EItemTier.Superior)")]
        [Tooltip("상급 아이템 껍데기 확대 배율. 일반보다 크게 해 테두리를 두껍게.")]
        public float SuperiorOutlineScale = 1.14f;
        [Tooltip("상급 아이템 깜빡임 빠르기(Hz).")]
        public float SuperiorPulseFrequency = 2f;
        [Range(0f, 1f)] public float SuperiorAlphaMin = 0.3f;
        [Range(0f, 1f)] public float SuperiorAlphaMax = 0.85f;
        [Tooltip("상급 아이템 테두리 색 밝기 배율 (아이템 색에 곱한다).")]
        [Min(0f)] public float SuperiorBrightness = 1.4f;

        [Header("상급 보상 빛 기둥")]
        [Tooltip("상급 아이템이 바닥에 있는 동안 붙는 빛 기둥 프리팹 (PF_FX_ItemGlow_Superior). 비우면 기둥 없음.")]
        public GameObject SuperiorBeaconPrefab;
        [Tooltip("빛 기둥 색 세기 (아이템 색에 곱하는 HDR 배율). 클수록 블룸으로 번진다.")]
        [Min(0f)] public float SuperiorBeaconIntensity = 3f;
        [Tooltip("빛 기둥 투명도.")]
        [Range(0f, 1f)] public float SuperiorBeaconAlpha = 0.6f;
        [Tooltip("빛 기둥이 맥동하는 빠르기(Hz). 0이면 맥동 없음.")]
        [Min(0f)] public float SuperiorBeaconPulseFrequency = 0.6f;
        [Tooltip("맥동할 때 가장 어두운 순간의 세기 비율.")]
        [Range(0f, 1f)] public float SuperiorBeaconPulseMin = 0.7f;
        [Tooltip("빛 기둥 바닥을 찾을 때 아이템 아래로 내려 보는 거리(m).")]
        [Min(0f)] public float SuperiorBeaconGroundProbe = 3f;
    }

    [CreateAssetMenu(fileName = "DA_PickupHighlight", menuName = "ProjectEXO/Feedback/Pickup Highlight Data")]
    public sealed class PickupHighlightData : ScriptableObject
    {
        [SerializeField] private FPickupHighlightConfig Values = new FPickupHighlightConfig();

        public FPickupHighlightConfig Config => Values;
    }
}
