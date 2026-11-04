using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>[2026-11-04 추가] 줍기 가능 아이템 테두리 강조 수치 [임시] (DEC-034). 정식 이펙트가 오면 재질·수치만 바꾼다.</summary>
    [Serializable]
    public sealed class FPickupHighlightConfig
    {
        /// <summary>뒷면만 그리는 반투명 재질 (껍데기를 키워 테두리처럼 보이게). URP Unlit, Cull Front.</summary>
        public Material OutlineMaterial;
        public Color Color = new Color(1f, 0.85f, 0.45f, 1f);
        /// <summary>껍데기 확대 배율. 클수록 테두리가 두껍다.</summary>
        public float OutlineScale = 1.08f;
        /// <summary>은은하게 깜빡이는 빠르기(Hz)와 투명도 범위.</summary>
        public float PulseFrequency = 1.2f;
        [Range(0f, 1f)] public float AlphaMin = 0.15f;
        [Range(0f, 1f)] public float AlphaMax = 0.55f;
    }

    /// <summary>[2026-11-04 추가] 줍기 강조 ScriptableObject (DA_PickupHighlight). PF_Player의 NetworkPlayer가 참조한다.</summary>
    [CreateAssetMenu(fileName = "DA_PickupHighlight", menuName = "ProjectEXO/Feedback/Pickup Highlight Data")]
    public sealed class PickupHighlightData : ScriptableObject
    {
        [SerializeField] private FPickupHighlightConfig Values = new FPickupHighlightConfig();

        public FPickupHighlightConfig Config => Values;
    }
}
