using System.Collections.Generic;
using ProjectEXO.Combat.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-18 추가] DEC-072: 보스 무대 분위기 덮어쓰기 (개발자 지시 "천장 전구는 줄여 보조광으로, 앰비언트는 어둡게, 후처리는 따뜻한 로우키").
    /// 아트 씬 파일은 고치지 않는다 — 켜져 있는 동안에만 (1) 주변 점·스포트 조명의 밝기를 줄이고 (2) 앰비언트를 어둡게 하고
    /// (3) 같은 오브젝트의 전역 후처리 볼륨 가중치를 올린다. 꺼지면 전부 원래 값으로 되돌린다.
    /// 조명은 켜질 때 한 번만 찾고, 값이 바뀌는 동안에만 다시 쓴다. 앰비언트·후처리는 레벨 전체에 걸리는 값이라 카메라가 가까울 때만 적용한다.
    /// 각 피어가 자기 화면에서 계산하고 동기화하지 않는다. 한 번에 하나만 켜는 것을 전제로 한다 (앰비언트 원래 값을 하나만 기억한다).
    /// 수치는 <see cref="StageMoodData"/>. 유지 연출(<see cref="ISustainedCueVisual"/>)로 쓰면 꺼질 때 서서히 풀린 뒤 스스로 비활성화된다.
    /// </summary>
    public sealed class StageMoodOverride : MonoBehaviour, ISustainedCueVisual
    {
        private const float Epsilon = 0.0005f;

        [SerializeField] private StageMoodData Data;
        [Tooltip("같은 프리팹의 전역 볼륨. 가중치를 이 컴포넌트가 정한다 (평소 0).")]
        [SerializeField] private Volume MoodVolume;

        private readonly List<Light> Lights = new List<Light>(48);
        private readonly List<float> OriginalIntensities = new List<float>(48);
        private Color OriginalAmbient;
        // [2026-11-18 추가] 거리 안개 원래 값 (씬에 선형 거리 안개가 켜져 있을 때만 덮어쓴다)
        private bool bFogCaptured;
        private float OriginalFogStart;
        private float OriginalFogEnd;
        private Color OriginalFogColor;
        // [2026-11-18 추가] 지수 안개로 바꿔 덮어쓸 때: 원래 방식·밀도와, 원래 안개와 비슷하게 보이는 출발 밀도
        private FogMode OriginalFogMode;
        private float OriginalFogDensity;
        private float FogBlendStartDensity;
        private bool bCaptured;
        private bool bHeld;
        private float Blend;
        private float AppliedLightBlend = -1f;
        private float AppliedWeight = -1f;
        private Camera ViewCamera;

        public StageMoodData MoodData => Data;
        public Volume PostVolume => MoodVolume;
        /// <summary>지금 밝기를 줄이고 있는 조명 수 (확인용).</summary>
        public int AffectedLightCount => Lights.Count;

        /// <summary>조명 밝기 배율: 켜짐 정도 0 → 1, 1 → Scale.</summary>
        public static float ComputeLightFactor(float InBlend, float Scale)
        {
            return Mathf.Lerp(1f, Mathf.Clamp01(Scale), Mathf.Clamp01(InBlend));
        }

        /// <summary>
        /// [2026-11-18 추가] 선형 거리 안개(시작·끝 거리)와 비슷하게 보이는 지수 안개 밀도 —
        /// 선형 안개가 절반을 가리는 거리(시작과 끝의 가운데)에서 지수 안개도 절반을 가리게 맞춘다.
        /// </summary>
        public static float ComputeEquivalentFogDensity(float LinearStart, float LinearEnd)
        {
            float HalfDistance = (Mathf.Max(0f, LinearStart) + Mathf.Max(LinearStart, LinearEnd)) * 0.5f;
            return HalfDistance > 0.01f ? 0.6931472f / HalfDistance : 0f;
        }

        private void OnEnable()
        {
            bHeld = true; // 유지 연출 없이 씬에 직접 놓아도 켜진다
            if (Data == null)
            {
                Debug.LogError("[StageMoodOverride] StageMoodData(DA_StageMood_*)가 비어 있습니다. 효과가 나오지 않습니다.", this);
            }

            // [2026-11-18 변경] 조명은 여기서 찾지 않는다 — 연출 재생기가 프리팹을 만든 직후(원점)에 OnEnable이 먼저 불려,
            // 위치가 정해지기 전에 찾으면 반지름 안에 조명이 하나도 없다 (Play 2026-11-18: 첫 진입 때 천장 전구가 줄지 않음). 첫 LateUpdate에서 찾는다.
        }

        private void OnDisable()
        {
            Blend = 0f;
            Restore();
        }

        public void BeginSustain()
        {
            bHeld = true;
        }

        public void EndSustain()
        {
            bHeld = false;
        }

        private void LateUpdate()
        {
            if (Data == null)
            {
                return;
            }

            if (!bCaptured)
            {
                Capture(); // 위치가 정해진 뒤의 첫 프레임
            }

            float Duration = bHeld ? Data.FadeInSeconds : Data.FadeOutSeconds;
            Blend = Mathf.MoveTowards(Blend, bHeld ? 1f : 0f, Duration > 0f ? Time.deltaTime / Duration : 1f);

            if (ViewCamera == null || !ViewCamera.isActiveAndEnabled)
            {
                ViewCamera = Camera.main;
            }

            float CameraDistance = 0f;
            if (ViewCamera != null)
            {
                Vector3 ToCamera = ViewCamera.transform.position - transform.position;
                ToCamera.y = 0f;
                CameraDistance = ToCamera.magnitude;
            }

            Apply(Blend, ScreenColorZone.ComputeStrength(Blend, CameraDistance, Data.FadeStartDistance, Data.FadeFullDistance, 1f));

            if (!bHeld && Blend <= 0f)
            {
                gameObject.SetActive(false); // OnDisable이 원래 값으로 되돌린다
            }
        }

        /// <summary>반지름 안의 점·스포트 조명과 지금 앰비언트를 기억한다. 같은 연출 묶음(형제 프리팹)의 조명은 뺀다.</summary>
        private void Capture()
        {
            Restore();
            Transform OwnRoot = transform.parent != null ? transform.parent : transform;
            float RadiusSqr = Data.LightRadius * Data.LightRadius;
            Light[] All = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int I = 0; I < All.Length; I++)
            {
                Light L = All[I];
                if (L.type == LightType.Directional || L.transform.IsChildOf(OwnRoot))
                {
                    continue;
                }

                if ((L.transform.position - transform.position).sqrMagnitude <= RadiusSqr)
                {
                    Lights.Add(L);
                    OriginalIntensities.Add(L.intensity);
                }
            }

            OriginalAmbient = RenderSettings.ambientLight;
            // [2026-11-18 추가] 거리 안개: 시작·끝 거리는 선형 방식에만 있다. 안개가 꺼져 있거나 다른 방식이면 건드리지 않는다
            // [2026-11-18 변경] 지수 안개로 바꾸는 데이터면 원래 방식과 관계없이 덮어쓴다 (방식도 기억했다가 되돌린다)
            bFogCaptured = Data.bOverrideFog && RenderSettings.fog && (Data.bUseExponentialFog || RenderSettings.fogMode == FogMode.Linear);
            if (bFogCaptured)
            {
                OriginalFogMode = RenderSettings.fogMode;
                OriginalFogDensity = RenderSettings.fogDensity;
                OriginalFogStart = RenderSettings.fogStartDistance;
                OriginalFogEnd = RenderSettings.fogEndDistance;
                OriginalFogColor = RenderSettings.fogColor;
                // 방식이 바뀌는 순간 화면이 튀지 않게, 원래 선형 안개와 비슷하게 보이는 밀도에서 출발해 목표 밀도로 간다
                FogBlendStartDensity = OriginalFogMode == FogMode.Linear
                    ? ComputeEquivalentFogDensity(OriginalFogStart, OriginalFogEnd)
                    : OriginalFogDensity;
            }

            bCaptured = true;
            AppliedLightBlend = -1f;
            AppliedWeight = -1f;
        }

        private void Apply(float LightBlend, float Weight)
        {
            if (Mathf.Abs(LightBlend - AppliedLightBlend) > Epsilon)
            {
                AppliedLightBlend = LightBlend;
                float Factor = ComputeLightFactor(LightBlend, Data.LightIntensityScale);
                for (int I = 0; I < Lights.Count; I++)
                {
                    if (Lights[I] != null) Lights[I].intensity = OriginalIntensities[I] * Factor;
                }
            }

            if (Mathf.Abs(Weight - AppliedWeight) > Epsilon)
            {
                AppliedWeight = Weight;
                // [2026-11-18 변경] 밝기 배율 + 색조 (그림자·앰비언트를 약간 차갑게 — 따뜻한 달빛과 색 대비)
                Color Target = OriginalAmbient * Data.AmbientTint * Mathf.Clamp01(Data.AmbientScale);
                Target.a = OriginalAmbient.a;
                RenderSettings.ambientLight = Color.Lerp(OriginalAmbient, Target, Weight);
                if (MoodVolume != null) MoodVolume.weight = Weight;
                if (bFogCaptured)
                {
                    // [2026-11-18 추가] 거리 안개를 가깝게 당긴다 (값만 바뀐다 — 그리기는 그대로)
                    if (Data.bUseExponentialFog)
                    {
                        // [2026-11-18 추가] 지수 안개: 걸려 있는 동안만 방식을 바꾸고, 가중치 0이면 원래 방식으로 돌려놓는다
                        if (Weight > 0f)
                        {
                            RenderSettings.fogMode = FogMode.Exponential;
                            RenderSettings.fogDensity = Mathf.Lerp(FogBlendStartDensity, Mathf.Max(0f, Data.FogDensity), Weight);
                        }
                        else
                        {
                            RenderSettings.fogMode = OriginalFogMode;
                            RenderSettings.fogDensity = OriginalFogDensity;
                        }
                    }
                    else
                    {
                        RenderSettings.fogStartDistance = Mathf.Lerp(OriginalFogStart, Data.FogStartDistance, Weight);
                        RenderSettings.fogEndDistance = Mathf.Lerp(OriginalFogEnd, Mathf.Max(Data.FogStartDistance + 1f, Data.FogEndDistance), Weight);
                    }

                    RenderSettings.fogColor = Color.Lerp(OriginalFogColor, Data.FogColor, Weight);
                }
            }
        }

        private void Restore()
        {
            if (!bCaptured)
            {
                return;
            }

            for (int I = 0; I < Lights.Count; I++)
            {
                if (Lights[I] != null) Lights[I].intensity = OriginalIntensities[I];
            }

            Lights.Clear();
            OriginalIntensities.Clear();
            RenderSettings.ambientLight = OriginalAmbient;
            if (bFogCaptured)
            {
                RenderSettings.fogMode = OriginalFogMode; // [2026-11-18 추가]
                RenderSettings.fogDensity = OriginalFogDensity;
                RenderSettings.fogStartDistance = OriginalFogStart;
                RenderSettings.fogEndDistance = OriginalFogEnd;
                RenderSettings.fogColor = OriginalFogColor;
                bFogCaptured = false;
            }

            if (MoodVolume != null) MoodVolume.weight = 0f;
            bCaptured = false;
        }
    }
}
