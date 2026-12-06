using UnityEngine;

namespace ProjectEXO.Combat.Data
{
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
        [Tooltip("앰비언트 색에 함께 곱하는 색조. 흰색 = 그대로. 그림자 쪽을 하늘색에 맞춰 차갑게 할 때 쓴다.")]
        public Color AmbientTint = Color.white;

        [Header("거리 안개 (씬에 선형 거리 안개가 켜져 있을 때만)")]
        [Tooltip("켜면 거리 안개의 시작·끝 거리와 색을 덮어쓴다. 카메라가 가까울 때만 적용된다 (레벨 전체 값이다).")]
        public bool bOverrideFog;
        [Tooltip("이 거리(m)부터 흐려지기 시작한다.")]
        public float FogStartDistance = 8f;
        [Tooltip("이 거리(m)에서 완전히 가려진다.")]
        public float FogEndDistance = 70f;
        public Color FogColor = new Color(0.62f, 0.60f, 0.56f, 1f);
        // 씬의 안개 방식과 다르면 켜지는 순간 모든 머티리얼이 다른 셰이더 변형으로 갈아탄다(에디터 청록 화면, 빌드 끊김) — 미니보스 1은 선형으로 통일
        [Tooltip("켜면 덮어쓰는 동안 거리 안개를 지수(Exponential) 방식으로 바꾼다. 씬의 안개가 이미 지수 방식일 때만 켠다 — 방식이 다르면 전환 순간 셰이더를 새로 불러와 끊기거나(빌드) 화면이 청록색이 된다(에디터). 끄면 위의 시작·끝 거리(선형)를 쓴다.")]
        public bool bUseExponentialFog;
        [Tooltip("지수 안개 밀도. 0.005 = 아주 옅음, 0.01 = 100m에서 약 63% 가림.")]
        public float FogDensity = 0.0075f;

        [Header("카메라 거리에 따른 세기 (앰비언트·후처리·거리 안개)")]
        [Tooltip("카메라가 중심에서 이 거리(m)보다 멀면 앰비언트·후처리 덮어쓰기가 없다.")]
        public float FadeStartDistance = 60f;
        [Tooltip("카메라가 이 거리(m) 안이면 최대다.")]
        public float FadeFullDistance = 30f;

        [Header("영역 안 최소 세기 (넓은 무대에서 카메라 방향에 따라 톤이 출렁이지 않게)")]
        [Tooltip("켜면 카메라가 아래 영역 안에 있을 때 세기가 최소 세기 아래로 떨어지지 않는다. 거리로 계산한 세기가 더 크면 그 값을 쓴다.")]
        public bool bUseHoldArea;
        [Tooltip("영역 중심. 이 연출의 위치·방향 기준 오프셋(m).")]
        public Vector3 HoldAreaOffset;
        [Tooltip("영역 크기(m). x·z만 쓴다 (높이는 보지 않는다).")]
        public Vector3 HoldAreaSize = new Vector3(40f, 0f, 40f);
        [Tooltip("영역 안 최소 세기 (0~1).")]
        [Range(0f, 1f)] public float HoldAreaStrength = 0.5f;
        [Tooltip("영역 경계 안쪽 이 폭(m)에서 최소 세기가 0부터 서서히 올라간다. 경계에서 화면이 튀지 않게 한다.")]
        public float HoldAreaEdge = 4f;

        [Header("켜고 끄는 시간")]
        public float FadeInSeconds = 1.5f;
        public float FadeOutSeconds = 1.5f;
    }
}
