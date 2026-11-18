using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// [2026-11-18 추가] DEC-070 연출 2: 보스 우선 영역(미니보스 1: 꽃자리)의 표시 모양 (ScriptableObject). 에셋: Assets/Data/Feedback/DA_StageVisual_*.asset.
    /// 크기·위치는 여기 두지 않는다 — 판정 영역(BossArena의 StageCenter·StageSize)에서 그대로 가져와 어긋날 수 없게 한다.
    /// 정식 꽃자리 에셋이 오면 머티리얼만 바꾸거나 표시 컴포넌트를 정식 메시로 교체한다. 값은 전부 [임시].
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectEXO/Feedback/Boss Stage Visual", fileName = "DA_StageVisual_")]
    public sealed class BossStageVisualData : ScriptableObject
    {
        [Header("돗자리 판 — 판정 영역과 같은 크기")]
        public Material MatMaterial;
        [Tooltip("판 두께(m). 바닥 위로 이만큼 올라온다.")]
        public float MatThickness = 0.03f;

        [Header("테두리 — 판 가장자리 안쪽을 따라 두른다")]
        public Material BorderMaterial;
        [Tooltip("테두리 폭(m). 0이면 테두리 없음.")]
        public float BorderWidth = 0.3f;
        [Tooltip("테두리가 판 위로 올라오는 높이(m).")]
        public float BorderRise = 0.01f;
    }
}
