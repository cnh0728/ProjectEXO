using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [CreateAssetMenu(menuName = "ProjectEXO/Feedback/Color Zone", fileName = "DA_ColorZone_")]
    public sealed class ColorZoneData : ScriptableObject
    {
        [Header("컬러 구역 (세로 기둥)")]
        [Tooltip("이 반지름(m) 안은 원래 색 그대로다.")]
        public float ColorRadius = 4f;
        [Tooltip("반지름 밖에서 흑백으로 풀리는 폭(m).")]
        public float EdgeSoftness = 2f;
        [Tooltip("구역 밖의 흑백 세기. 1 = 완전 흑백.")]
        [Range(0f, 1f)] public float Desaturation = 1f;
        [Tooltip("컬러 구역 안에 곱하는 색. 흰색 = 원래 색 그대로. 흑백 세기만큼 적용된다.")]
        public Color ZoneTint = Color.white;

        [Header("카메라 거리에 따른 세기")]
        [Tooltip("카메라가 중심에서 이 거리(m)보다 멀면 효과가 없다.")]
        public float FadeStartDistance = 60f;
        [Tooltip("카메라가 이 거리(m) 안이면 효과가 최대다.")]
        public float FadeFullDistance = 30f;

        [Header("켜고 끄는 시간")]
        public float FadeInSeconds = 1.5f;
        [Tooltip("끝날 때 서서히 풀리는 시간(초). 쇼크웨이브를 쓰면 파동이 다 퍼진 뒤 남은 구역 색이 이 시간 동안 풀린다.")]
        public float FadeOutSeconds = 1f;

        [Header("[임시 연출] 끝날 때 쇼크웨이브 — 컬러가 중심에서 퍼져 나간다")]
        [Tooltip("파동이 최대 반경까지 퍼지는 시간(초). 0 = 쇼크웨이브 없이 서서히 풀린다.")]
        [Min(0f)] public float WaveSeconds = 0f;
        [Tooltip("파동이 멈추는 반경(m). 이 반경까지 컬러가 된다.")]
        [Min(0f)] public float WaveMaxRadius = 60f;
        [Tooltip("퍼지는 속도 곡선. 0 = 처음부터 끝까지 같은 속도, 1 = 처음에 빠르고 끝에서 느림.")]
        [Range(0f, 1f)] public float WaveEaseOut = 1f;
        [Tooltip("파동 고리 바깥 경계의 폭(m). 작을수록 선명한 선.")]
        [Min(0.01f)] public float RingWidth = 1.5f;
        [Tooltip("고리 안쪽으로 남는 꼬리 길이(m). 0 = 꼬리 없음(양쪽이 같은 경계).")]
        [Min(0f)] public float RingTrailLength = 0f;
        [Tooltip("고리 안쪽 꼬리의 방사형 줄무늬 세기 0~1.")]
        [Range(0f, 1f)] public float RingStreaks = 0f;
        [Tooltip("고리를 그리는 높이 범위(m, 중심 높이 ±). 0 = 높이 제한 없이 모든 면. 0보다 크면 위를 향한 면(바닥)에만 그린다.")]
        [Min(0f)] public float RingFloorHeight = 0f;
        [Tooltip("고리에서 밝아지는 정도. 0.3 = 1.3배.")]
        [Min(0f)] public float RingBrightness = 0.3f;
        [Tooltip("고리에 더하는 빛의 색·세기. 검정 = 더하지 않음. 어두운 장면에서도 고리가 보이게 한다.")]
        [ColorUsage(false, true)] public Color RingColor = Color.black;
        [Tooltip("고리에서 화면이 밀리는 정도(화면 높이 비율). 0 = 일렁임 없음.")]
        [Min(0f)] public float RingDistortion = 0.012f;
        [Tooltip("고리가 카메라 위치를 지나가는 순간 화면 전체가 한 번 일렁이는 정도(화면 높이 비율). 0 = 없음.")]
        [Min(0f)] public float PassDistortion = 0f;
        [Tooltip("지나갈 때 일렁임이 사라지는 시간(초).")]
        [Min(0.01f)] public float PassSeconds = 0.15f;
    }
}
