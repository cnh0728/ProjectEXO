using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FReviveVisualConfig
    {
        [Header("범위 원 (데칼)")]
        [Tooltip("부활 범위 테두리 데칼 머티리얼 (Shader Graphs/Decal). 반지름은 DA_RespawnRules의 ReviveRadius를 따른다.")]
        public Material RingMaterial;
        [Tooltip("진행도만큼 가운데서 테두리까지 커지는 채움 데칼 머티리얼.")]
        public Material FillMaterial;
        [Tooltip("위아래로 투영하는 깊이(m). 경사·계단에서도 바닥에 닿게 넉넉히.")]
        [Min(0.1f)] public float ProjectionDepth = 2f;
        [Tooltip("이 각도(도)부터 기울어진 면에는 흐려지기 시작한다. 쓰러진 몸·다리 옆면에 덜 칠해지게.")]
        [Range(0f, 180f)] public float AngleFadeStart = 30f;
        [Range(0f, 180f)] public float AngleFadeEnd = 60f;
        [Tooltip("아무도 깨우지 않을 때 테두리 밝기 범위와 숨쉬는 빠르기(Hz).")]
        [Range(0f, 1f)] public float IdleFadeMin = 0.35f;
        [Range(0f, 1f)] public float IdleFadeMax = 0.8f;
        [Min(0f)] public float IdlePulseHz = 0.8f;

        [Header("부활 중 / 일어날 때")]
        [Tooltip("진행 중 시체 자리에서 도는 반복 입자. 방출량은 진행도로 MinRate~MaxRate 사이.")]
        public GameObject ChannelVfxPrefab;
        [Min(0f)] public float ChannelMinRate = 8f;
        [Min(0f)] public float ChannelMaxRate = 40f;
        [Tooltip("그 자리에서 일어나는 순간 한 번 터지는 연출.")]
        public GameObject CompleteVfxPrefab;
        [Min(0.1f)] public float CompleteVfxLifetime = 2f;
        [Tooltip("일어나기 직전 진행도가 이 값 이상이었을 때만 완료 연출을 낸다 (체크포인트 복귀와 구분).")]
        [Range(0f, 1f)] public float CompleteMinProgress = 0.8f;
    }

    [CreateAssetMenu(fileName = "DA_ReviveVisual", menuName = "ProjectEXO/Feedback/Revive Visual Data")]
    public sealed class ReviveVisualData : ScriptableObject
    {
        [SerializeField] private FReviveVisualConfig Values = new FReviveVisualConfig();

        public FReviveVisualConfig Config => Values;
    }
}
