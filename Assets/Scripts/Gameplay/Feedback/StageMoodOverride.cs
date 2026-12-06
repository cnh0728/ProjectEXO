using System.Collections.Generic;
using ProjectEXO.Combat.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectEXO.Gameplay
{
    // 한 번에 하나만 켜는 것을 전제로 한다 — 앰비언트·안개 원래 값을 하나만 기억한다
    public sealed class StageMoodOverride : MonoBehaviour, ISustainedCueVisual
    {
        private const float Epsilon = 0.0005f;

        [SerializeField] private StageMoodData Data;
        [Tooltip("같은 프리팹의 전역 볼륨. 가중치를 이 컴포넌트가 정한다 (평소 0).")]
        [SerializeField] private Volume MoodVolume;

        private readonly List<Light> Lights = new List<Light>(48);
        private readonly List<float> OriginalIntensities = new List<float>(48);
        private Color OriginalAmbient;
        private bool bFogCaptured;
        private float OriginalFogStart;
        private float OriginalFogEnd;
        private Color OriginalFogColor;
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
        public int AffectedLightCount => Lights.Count;

        public static float ComputeLightFactor(float InBlend, float Scale)
        {
            return Mathf.Lerp(1f, Mathf.Clamp01(Scale), Mathf.Clamp01(InBlend));
        }

        // 선형 안개가 절반을 가리는 거리(시작과 끝의 가운데)에서 지수 안개도 절반을 가리게 맞춘다
        public static float ComputeEquivalentFogDensity(float LinearStart, float LinearEnd)
        {
            float HalfDistance = (Mathf.Max(0f, LinearStart) + Mathf.Max(LinearStart, LinearEnd)) * 0.5f;
            return HalfDistance > 0.01f ? 0.6931472f / HalfDistance : 0f;
        }

        public static float ComputeHoldAreaStrength(Vector3 LocalPoint, Vector3 Size, float Edge, float Strength)
        {
            float Inside = Mathf.Min(Size.x * 0.5f - Mathf.Abs(LocalPoint.x), Size.z * 0.5f - Mathf.Abs(LocalPoint.z));
            if (Inside <= 0f)
            {
                return 0f;
            }

            float EdgeFactor = Edge > 0f ? Mathf.Clamp01(Inside / Edge) : 1f;
            return Mathf.Clamp01(Strength) * EdgeFactor;
        }

        private void OnEnable()
        {
            bHeld = true; // 유지 연출 없이 씬에 직접 놓아도 켜진다
            if (Data == null)
            {
                Debug.LogError("[StageMoodOverride] StageMoodData(DA_StageMood_*)가 비어 있습니다. 효과가 나오지 않습니다.", this);
            }

            // 조명은 여기서 찾지 않는다 — 연출 재생기가 원점에 만든 직후 OnEnable이 먼저 불려 반지름 안에 조명이 없다. 첫 LateUpdate에서 찾는다.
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
            // 풀림 0초면 같은 프레임에 되돌린다 — 바로 이어 켜지는 다른 분위기가 덮어쓴 값을 원래 값으로 기억하지 않게
            if (Data != null && Data.FadeOutSeconds <= 0f)
            {
                gameObject.SetActive(false);
            }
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
            float HoldStrength = 0f;
            if (ViewCamera != null)
            {
                Vector3 CameraPosition = ViewCamera.transform.position;
                Vector3 ToCamera = CameraPosition - transform.position;
                ToCamera.y = 0f;
                CameraDistance = ToCamera.magnitude;
                if (Data.bUseHoldArea)
                {
                    Vector3 Local = Quaternion.Inverse(transform.rotation) * (CameraPosition - transform.position) - Data.HoldAreaOffset;
                    HoldStrength = Blend * ComputeHoldAreaStrength(Local, Data.HoldAreaSize, Data.HoldAreaEdge, Data.HoldAreaStrength);
                }
            }

            float Weight = Mathf.Max(ScreenColorZone.ComputeStrength(Blend, CameraDistance, Data.FadeStartDistance, Data.FadeFullDistance, 1f), HoldStrength);
            Apply(Blend, Weight);

            if (!bHeld && Blend <= 0f)
            {
                gameObject.SetActive(false); // OnDisable이 원래 값으로 되돌린다
            }
        }

        // 같은 연출 묶음(형제 프리팹)의 조명은 뺀다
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
            // 시작·끝 거리는 선형 방식에만 있다. 지수로 바꾸는 데이터면 원래 방식과 관계없이 덮어쓰고 방식도 기억했다가 되돌린다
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
                Color Target = OriginalAmbient * Data.AmbientTint * Mathf.Clamp01(Data.AmbientScale);
                Target.a = OriginalAmbient.a;
                RenderSettings.ambientLight = Color.Lerp(OriginalAmbient, Target, Weight);
                if (MoodVolume != null) MoodVolume.weight = Weight;
                if (bFogCaptured)
                {
                    if (Data.bUseExponentialFog)
                    {
                        // 걸려 있는 동안만 방식을 바꾸고, 가중치 0이면 원래 방식으로 돌려놓는다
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
                RenderSettings.fogMode = OriginalFogMode;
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
