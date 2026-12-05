using System;
using UnityEngine;

namespace ProjectEXO.EditorTools
{
    // 모델 교체 도구가 읽는 렌더러별 머티리얼·발광 설정. 렌더러는 이름 대신 FBX 안의 메시 에셋으로 찾는다.
    [CreateAssetMenu(menuName = "ProjectEXO/Editor/Enemy Model Swap Data", fileName = "DA_ModelSwap_")]
    public sealed class EnemyModelSwapData : ScriptableObject
    {
        [Serializable]
        public sealed class FRendererEntry
        {
            [Tooltip("모델 FBX 안의 메시. 이 메시를 쓰는 렌더러에 아래 설정을 준다.")]
            public Mesh Mesh;
            [Tooltip("서브메시 순서대로.")]
            public Material[] Materials = Array.Empty<Material>();
            [Tooltip("약점 발광(GlowTargets)에 넣을지. 천 렌더러는 원래 스키닝을 복사하는 발광이 따라가지 못해 뺀다 (DEC-115).")]
            public bool bWeakPointGlow = true;
            [Tooltip("상모 끈 높이를 잴 몸 렌더러. 하나만 켠다.")]
            public bool bMeasureCrown;
        }

        public GameObject Model;
        public FRendererEntry[] Renderers = Array.Empty<FRendererEntry>();
    }
}
