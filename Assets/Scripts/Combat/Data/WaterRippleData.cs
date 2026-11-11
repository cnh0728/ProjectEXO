using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// [2026-11-10 추가] 상호작용 물결 파동 시뮬레이션 수치 (DEC-027). 영역(사각·수면 높이)은 씬의 수면 Renderer 경계에서 얻고,
    /// 여기는 시뮬레이션 성질만 둔다. 값은 전부 [임시].
    /// </summary>
    [Serializable]
    public sealed class FWaterRippleConfig
    {
        [Tooltip("상태 RT 한 변 텍셀 수. 영역 / 해상도 = 텍셀 크기(m). 0.1m 안팎을 권장.")]
        public int Resolution = 1024;
        [Tooltip("물결 전파 속도(m/s). 실제 잔물결은 0.3~1.5. 안정 조건: 속도 × 스텝 / 텍셀 ≤ 0.5")]
        public float WaveSpeed = 1.5f;
        [Tooltip("스텝마다 곱하는 감쇠(1 = 감쇠 없음). 작을수록 물결이 빨리 사라져 멀리 못 간다.")]
        [Range(0.9f, 1f)] public float Damping = 0.993f;
        [Tooltip("고정 시뮬레이션 스텝(초). 프레임레이트와 무관하게 같은 물결을 만든다.")]
        public float StepSeconds = 1f / 60f;
        [Tooltip("한 프레임에 돌릴 최대 스텝 수 (프레임이 길어질 때 폭주 방지).")]
        public int MaxStepsPerFrame = 3;
        [Tooltip("물 셰이더에서 높이 기울기를 노멀에 섞는 배율.")]
        public float NormalStrength = 1f;
        // [2026-11-10 추가] 섬·기단·벽 반사
        [Tooltip("수면을 뚫고 선 물체(섬·기단·벽)를 찾을 레이어. 이 레이어의 MeshRenderer 중 수면 영역과 겹치고 수면 위로 올라오는 것이 장애물 후보.")]
        public LayerMask ObstacleLayers = ~0;

        // [2026-11-11 추가] 무거운 충격(돌·잔해)으로 얕은 물이 눌려 바닥이 드러나는 표현 (개발자 요청, 픽셀 방식 1단계)
        [Header("마른 바닥 (물결 높이 + 물 깊이 ≤ 0)")]
        [Tooltip("물이 빠진 곳과 물 사이 경계를 부드럽게 섞는 폭(m). 작을수록 구멍 테두리가 또렷하다.")]
        public float DryEdgeWidth = 0.05f;
        [Tooltip("드러난 바닥 밝기 배율(0~1). 젖은 흙처럼 원래 바닥보다 어둡게.")]
        [Range(0f, 1f)] public float DryGroundBrightness = 0.75f;

        // [2026-11-11 추가] 2단계: 수면 메시가 물결 높이만큼 실제로 꺼진다 (HLSL 테셀레이션, WaterRippleTessellation.hlsl). 켜고 끄기는 메인 화면 설정
        [Header("수면 메시 꺼짐 (테셀레이션)")]
        [Tooltip("정점을 물결 높이 × 이 값만큼 움직인다. 0이면 테셀레이션은 돌지만 모양은 평면.")]
        public float DisplacementScale = 1f;
        [Tooltip("카메라 가까운 곳 삼각형 간격(m). 작을수록 매끈하고 비싸다. 입력 메시 변 길이 ≤ 64 × 이 값.")]
        public float TessNearSpacing = 0.25f;
        [Tooltip("먼 곳 삼각형 간격(m).")]
        public float TessFarSpacing = 4f;
        [Tooltip("이 거리(m)까지는 가까운 간격을 유지한다.")]
        public float TessNearDistance = 15f;
        [Tooltip("가까운 간격 → 먼 간격으로 바뀌는 데 걸리는 거리(m).")]
        public float TessFalloffDistance = 40f;

        [Header("시험 버튼 (Tools/EXO/Water/Heavy Impact at Scene View)")]
        [Tooltip("눌러 내리는 깊이(m, AddDisplacement). 연못 깊이(0.2~0.25m)보다 크면 바닥이 드러난다. 편집 모드 측정(0.25m 물): 0.6/0.8 → 충격 즉시 반경 1.1m 구멍 0.2초, 약 1초 뒤 작게 한 번 더.")]
        public float PreviewHeavyImpactDepth = 0.6f;
        [Tooltip("눌러 내리는 반경(m, 가우시안 표준편차). 구멍 크기와 퍼지는 물결 폭.")]
        public float PreviewHeavyImpactRadius = 0.8f;

        /// <summary>안정 조건(쿠랑 수 ≤ 0.5)을 넘으면 계수를 잘라 false. 시뮬레이션이 발산하지 않게 한다.</summary>
        public bool TryGetStableCoefficients(float TexelX, float TexelZ, out float Kx, out float Kz)
        {
            const float MaxCourant = 0.5f;
            float Cx = WaveSpeed * StepSeconds / Mathf.Max(TexelX, 1e-5f);
            float Cz = WaveSpeed * StepSeconds / Mathf.Max(TexelZ, 1e-5f);
            bool bStable = Cx <= MaxCourant && Cz <= MaxCourant;
            Cx = Mathf.Min(Cx, MaxCourant);
            Cz = Mathf.Min(Cz, MaxCourant);
            Kx = Cx * Cx;
            Kz = Cz * Cz;
            return bStable;
        }
    }

    /// <summary>[2026-11-10 추가] 물결 시뮬레이션 수치 ScriptableObject (DA_WaterRipple). 씬의 WaterRippleSystem이 참조한다.</summary>
    [CreateAssetMenu(fileName = "DA_WaterRipple", menuName = "ProjectEXO/Environment/Water Ripple Data")]
    public sealed class WaterRippleData : ScriptableObject
    {
        [SerializeField] private FWaterRippleConfig Config = new FWaterRippleConfig();
        public FWaterRippleConfig Settings => Config;
    }
}
