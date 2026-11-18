using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// [2026-11-18 추가] DEC-072: 보스 무대 분위기 덮어쓰기의 수치 (ScriptableObject). 에셋: Assets/Data/Feedback/DA_StageMood_*.asset.
    /// 아트 씬의 조명·앰비언트·후처리를 씬 파일을 고치지 않고 실행 중에만 덮어쓴다 (Gameplay의 StageMoodOverride). 값은 전부 [임시] — Enemy_MiniBoss01.md §6.9.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectEXO/Feedback/Stage Mood", fileName = "DA_StageMood_")]
    public sealed class StageMoodData : ScriptableObject
    {
        [Header("주변 조명 (천장 전구 등)")]
        [Tooltip("이 반지름(m) 안의 점·스포트 조명 밝기를 줄인다. 방향광과 이 연출 자신의 조명은 건드리지 않는다.")]
        public float LightRadius = 25f;
        [Tooltip("밝기 배율. 1 = 그대로, 0.35 = 35%로.")]
        [Range(0f, 1f)] public float LightIntensityScale = 0.35f;

        [Header("앰비언트")]
        [Tooltip("씬 앰비언트 색에 곱하는 배율. 카메라가 가까울 때만 적용된다 (앰비언트는 레벨 전체 값이다).")]
        [Range(0f, 1f)] public float AmbientScale = 0.45f;
        [Tooltip("[2026-11-18 추가] 앰비언트 색에 함께 곱하는 색조. 흰색 = 그대로. 그림자 쪽을 하늘색에 맞춰 차갑게 할 때 쓴다 (개발자 지시).")]
        public Color AmbientTint = Color.white;

        [Header("카메라 거리에 따른 세기 (앰비언트·후처리)")]
        [Tooltip("카메라가 중심에서 이 거리(m)보다 멀면 앰비언트·후처리 덮어쓰기가 없다.")]
        public float FadeStartDistance = 60f;
        [Tooltip("카메라가 이 거리(m) 안이면 최대다.")]
        public float FadeFullDistance = 30f;

        [Header("켜고 끄는 시간")]
        public float FadeInSeconds = 1.5f;
        public float FadeOutSeconds = 1.5f;
    }
}
