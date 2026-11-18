using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// [2026-11-18 추가] DEC-070: "화면은 흑백, 기둥 안만 컬러" 화면 효과의 수치 (ScriptableObject). 에셋: Assets/Data/Feedback/DA_ColorZone_*.asset.
    /// 적용은 Gameplay의 ScreenColorZone. 값은 전부 [임시] — Enemy_MiniBoss01.md §6.9.
    /// </summary>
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

        [Header("카메라 거리에 따른 세기")]
        [Tooltip("카메라가 중심에서 이 거리(m)보다 멀면 효과가 없다.")]
        public float FadeStartDistance = 60f;
        [Tooltip("카메라가 이 거리(m) 안이면 효과가 최대다.")]
        public float FadeFullDistance = 30f;

        [Header("켜고 끄는 시간")]
        public float FadeInSeconds = 1.5f;
        public float FadeOutSeconds = 1f;
    }
}
