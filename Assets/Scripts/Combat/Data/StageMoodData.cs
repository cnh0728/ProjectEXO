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

        // [2026-11-18 추가] 개발자 지시 "연못을 포함한 구역 전체에 안개" — 아트 씬의 거리 안개(RenderSettings)를 실행 중에만 가깝게 당긴다. 그리기 비용은 늘지 않는다.
        [Header("거리 안개 (씬에 선형 거리 안개가 켜져 있을 때만)")]
        [Tooltip("켜면 거리 안개의 시작·끝 거리와 색을 덮어쓴다. 카메라가 가까울 때만 적용된다 (레벨 전체 값이다).")]
        public bool bOverrideFog;
        [Tooltip("이 거리(m)부터 흐려지기 시작한다.")]
        public float FogStartDistance = 8f;
        [Tooltip("이 거리(m)에서 완전히 가려진다.")]
        public float FogEndDistance = 70f;
        public Color FogColor = new Color(0.62f, 0.60f, 0.56f, 1f);
        // [2026-11-18 추가] 개발자 지시 "옅은 Exponential 안개로 전체 공기감, 밀도 0.005~0.01": 선형 안개는 시작 거리 안쪽(카메라 앞 바닥)에 전혀 걸리지 않아
        // 바닥과 연못 구역의 경계가 칼같이 보였다. 지수 방식은 0m부터 조금씩 걸린다.
        // [2026-11-18 변경] 주의: 씬의 안개 방식과 다르면 켜지는 순간 화면의 모든 머티리얼이 다른 셰이더 변형으로 갈아탄다 —
        // 에디터에서는 컴파일되는 동안 화면이 청록색이 되고 빌드에서는 끊김이 날 수 있으며, 그래픽 설정의 Fog Modes에 그 방식이 있어야 빌드에 남는다.
        // 미니보스 1은 끈다 (개발자 결정 "선형으로 통일") — 카메라 앞부터 걸리게 하려면 선형 시작 거리를 0으로 둔다.
        [Tooltip("켜면 덮어쓰는 동안 거리 안개를 지수(Exponential) 방식으로 바꾼다. 씬의 안개가 이미 지수 방식일 때만 켠다 — 방식이 다르면 전환 순간 셰이더를 새로 불러와 끊기거나(빌드) 화면이 청록색이 된다(에디터). 끄면 위의 시작·끝 거리(선형)를 쓴다.")]
        public bool bUseExponentialFog;
        [Tooltip("지수 안개 밀도. 0.005 = 아주 옅음, 0.01 = 100m에서 약 63% 가림.")]
        public float FogDensity = 0.0075f;

        [Header("카메라 거리에 따른 세기 (앰비언트·후처리·거리 안개)")]
        [Tooltip("카메라가 중심에서 이 거리(m)보다 멀면 앰비언트·후처리 덮어쓰기가 없다.")]
        public float FadeStartDistance = 60f;
        [Tooltip("카메라가 이 거리(m) 안이면 최대다.")]
        public float FadeFullDistance = 30f;

        [Header("켜고 끄는 시간")]
        public float FadeInSeconds = 1.5f;
        public float FadeOutSeconds = 1.5f;
    }
}
