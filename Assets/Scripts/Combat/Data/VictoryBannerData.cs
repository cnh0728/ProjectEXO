using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [CreateAssetMenu(fileName = "DA_VictoryBanner_", menuName = "ProjectEXO/Feedback/Victory Banner")]
    public sealed class VictoryBannerData : ScriptableObject
    {
        [Header("화면")]
        [Tooltip("배너를 그리는 프리팹 (전용 Canvas·먹 번짐·자막·화면 어둡게 Volume·소리). 루트에 배너 표시 컴포넌트가 있어야 한다. 글꼴은 이 프리팹의 라벨에서 바꾼다.")]
        public GameObject ViewPrefab;

        [Header("문구")]
        [Tooltip("화면에 띄울 문구. 보스마다 이 에셋을 복제해 바꾼다.")]
        public string Text = "살이 풀리다";
        public Color TextColor = new Color32(0xE6, 0xDC, 0xC3, 0xFF);
        [Tooltip("글자 크기 (1920×1080 기준 Canvas 단위, 해상도에 맞춰 같은 비율로 커지고 작아진다).")]
        [Min(1f)] public float FontSize = 120f;
        [Tooltip("자간 (TMP 자간 단위, 글자 크기의 1/100).")]
        public float CharacterSpacing = 40f;
        [Tooltip("글자 둘레 빛 색 (TMP Underlay로 그린다). 알파가 세기.")]
        public Color GlowColor = new Color(0.95f, 0.9f, 0.78f, 0.22f);
        [Tooltip("빛 번짐 (TMP Underlay Softness, 0~1).")]
        [Range(0f, 1f)] public float GlowSoftness = 1f;
        [Tooltip("빛 두께 (TMP Underlay Dilate, -1~1). 양수면 글자가 두꺼워 보인다.")]
        [Range(-1f, 1f)] public float GlowDilate = 0f;
        [Tooltip("글자 굵기 보정 (TMP Face Dilate, -1~1). 음수면 얇아진다.")]
        [Range(-1f, 1f)] public float FaceDilate = -0.25f;
        [Tooltip("좌→우로 드러날 때 경계가 번지는 폭 (자막 영역 폭 대비 비율).")]
        [Range(0f, 1f)] public float RevealSoftness = 0.2f;

        [Header("먹 번짐 (가운데에서 바깥으로, 셰이더 파라미터)")]
        [Tooltip("먹 이미지에 곱하는 색. 흰색이면 이미지 색 그대로, 알파가 전체 진하기.")]
        public Color InkColor = new Color(1f, 1f, 1f, 0.92f);
        [Tooltip("다 번졌을 때 번짐 경계가 닿는 거리 (먹 영역 중심 0, 좌우·위아래 끝 1, 모서리 약 1.41). 먹 모양은 이미지 알파가 정한다.")]
        [Range(0f, 2f)] public float InkReach = 1.5f;
        [Tooltip("번지는 경계의 불규칙한 정도 (노이즈 세기).")]
        [Range(0f, 1f)] public float InkEdgeNoise = 0.35f;
        [Tooltip("노이즈 무늬 크기 (클수록 잘게 갈라진다).")]
        [Min(0.1f)] public float InkNoiseScale = 6f;
        [Tooltip("경계의 부드러움.")]
        [Range(0.001f, 0.5f)] public float InkEdgeSoftness = 0.06f;
        [Tooltip("번지는 경계에서 안쪽으로 진해지는 그라데이션 폭. 클수록 옅은 테두리가 넓다.")]
        [Range(0.01f, 1f)] public float InkFadeWidth = 0.45f;
        [Tooltip("번지는 경계 바로 안쪽의 진하기 (안쪽 깊은 곳이 1).")]
        [Range(0f, 1f)] public float InkEdgeAlpha = 0.35f;

        [Header("화면 어둡게 (비네트·채도)")]
        [Tooltip("최대 Volume 가중치 (0~1). 프로필 값 자체는 프리팹의 Volume 프로필에 있다.")]
        [Range(0f, 1f)] public float DimWeight = 1f;

        [Header("시간 (초, 실제 시간)")]
        public FVictoryBannerTiming Timing = FVictoryBannerTiming.Default;

        [Header("소리")]
        [Tooltip("자막이 드러나기 시작할 때 한 음 (가야금·대금, 2~3초). 비우면 소리 없음.")]
        public AudioClip Stinger;
        [Range(0f, 1f)] public float StingerVolume = 0.9f;
        [Tooltip("연출 중 BGM 볼륨 배율.")]
        [Range(0f, 1f)] public float BgmDuckVolume = 0.3f;
        [Tooltip("BGM이 낮아지는 시간.")]
        [Min(0f)] public float BgmDuckFadeSeconds = 0.8f;
        [Tooltip("Timing.BgmRestoreAt부터 BGM이 원래 볼륨으로 돌아오는 시간.")]
        [Min(0f)] public float BgmRestoreSeconds = 2f;

        [Header("단독 재생용 슬로모션 (막타 컷씬이 있으면 끈다)")]
        public bool bSlowMotion;
        [Range(0.05f, 1f)] public float SlowMotionScale = 0.4f;
        [Tooltip("실제 시간(초).")]
        [Min(0f)] public float SlowMotionSeconds = 0.8f;
        [Tooltip("슬로모션 시작 순간 소리 (낮은 북 1회). 비우면 소리 없음.")]
        public AudioClip SlowMotionImpact;
        [Range(0f, 1f)] public float SlowMotionImpactVolume = 1f;

        [Header("입력")]
        [Tooltip("켜면 연출 동안 조작을 잠근다.")]
        public bool bLockInput;
    }
}
