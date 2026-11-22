using ProjectEXO.Combat.Data;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ProjectEXO.Gameplay
{
    public sealed class ScreenColorZone : MonoBehaviour, ISustainedCueVisual
    {
        public static readonly int CenterId = Shader.PropertyToID("_ExoColorZoneCenter");
        public static readonly int ParamsId = Shader.PropertyToID("_ExoColorZoneParams");
        public static readonly int TintId = Shader.PropertyToID("_ExoColorZoneTint");
        public static readonly int WaveId = Shader.PropertyToID("_ExoColorZoneWave");
        public static readonly int ScreenCenterId = Shader.PropertyToID("_ExoColorZoneScreenCenter");
        public static readonly int RingColorId = Shader.PropertyToID("_ExoColorZoneRingColor");
        public static readonly int RingShapeId = Shader.PropertyToID("_ExoColorZoneRingShape");

        private const float MinStrength = 0.001f;

        [SerializeField] private ColorZoneData Data;
        [Tooltip("PC_Renderer에 추가한 전체 화면 패스 (평소 꺼져 있고 이 컴포넌트가 켠다).")]
        [SerializeField] private ScriptableRendererFeature Feature;

        private bool bHeld;
        private bool bWaving;
        private float WaveStartTime;
        private float Radius;
        private float RingFade;
        private float PassStartTime = -1f;
        private float PassPulse;
        private float Blend;
        private Vector3 Center;
        private Camera ViewCamera;

        public ColorZoneData ZoneData => Data;
        public ScriptableRendererFeature RendererFeature => Feature;
        public bool bIsWaving => bWaving;
        public float CurrentRadius => Radius;

        public static float ComputeStrength(float InBlend, float CameraDistance, float FadeStartDistance, float FadeFullDistance, float Desaturation)
        {
            float DistanceFactor = FadeStartDistance > FadeFullDistance
                ? 1f - Mathf.InverseLerp(FadeFullDistance, FadeStartDistance, CameraDistance)
                : CameraDistance <= FadeFullDistance ? 1f : 0f;
            return Mathf.Clamp01(InBlend) * DistanceFactor * Mathf.Clamp01(Desaturation);
        }

        public static float ComputeWaveRadius(float StartRadius, float MaxRadius, float WaveSeconds, float Elapsed)
        {
            return ComputeWaveRadius(StartRadius, MaxRadius, WaveSeconds, Elapsed, 1f);
        }

        public static float ComputeWaveRadius(float StartRadius, float MaxRadius, float WaveSeconds, float Elapsed, float EaseOut)
        {
            if (WaveSeconds <= 0f)
            {
                return Mathf.Max(StartRadius, MaxRadius);
            }

            float T = Mathf.Clamp01(Elapsed / WaveSeconds);
            float Eased = Mathf.Lerp(T, 1f - (1f - T) * (1f - T), Mathf.Clamp01(EaseOut));
            return Mathf.Lerp(StartRadius, Mathf.Max(StartRadius, MaxRadius), Eased);
        }

        public static float ComputeRingFade(float WaveSeconds, float Elapsed)
        {
            return WaveSeconds <= 0f ? 0f : 1f - Mathf.Clamp01(Elapsed / WaveSeconds);
        }

        public static float ComputePassPulse(float SincePass, float PassSeconds)
        {
            return SincePass < 0f || PassSeconds <= 0f ? 0f : 1f - Mathf.Clamp01(SincePass / PassSeconds);
        }

        private void OnEnable()
        {
            bHeld = true;
            bWaving = false;
            RingFade = 0f;
            Center = transform.position;
            Radius = Data != null ? Data.ColorRadius : 0f;
            if (Data == null || Feature == null)
            {
                Debug.LogError("[ScreenColorZone] ColorZoneData 또는 전체 화면 패스(Feature)가 비어 있습니다. 효과가 나오지 않습니다.", this);
            }
        }

        private void OnDisable()
        {
            Blend = 0f;
            bWaving = false;
            Apply(0f);
        }

        public void BeginSustain()
        {
            bHeld = true;
            bWaving = false;
            RingFade = 0f;
            if (Data != null) Radius = Data.ColorRadius;
        }

        public void EndSustain()
        {
            bHeld = false;
            if (Data != null && Data.WaveSeconds > 0f && Blend > MinStrength)
            {
                bWaving = true;
                WaveStartTime = Time.time;
                PassStartTime = -1f;
            }
        }

        private void LateUpdate()
        {
            if (Data == null || Feature == null)
            {
                return;
            }

            if (bHeld)
            {
                Center = transform.position;
                Radius = Data.ColorRadius;
                Blend = Mathf.MoveTowards(Blend, 1f, Data.FadeInSeconds > 0f ? Time.deltaTime / Data.FadeInSeconds : 1f);
            }
            else if (bWaving)
            {
                float Elapsed = Time.time - WaveStartTime;
                Radius = ComputeWaveRadius(Data.ColorRadius, Data.WaveMaxRadius, Data.WaveSeconds, Elapsed, Data.WaveEaseOut);
                RingFade = ComputeRingFade(Data.WaveSeconds, Elapsed);
                if (Elapsed >= Data.WaveSeconds)
                {
                    bWaving = false;
                    RingFade = 0f;
                }
            }
            else
            {
                Blend = Mathf.MoveTowards(Blend, 0f, Data.FadeOutSeconds > 0f ? Time.deltaTime / Data.FadeOutSeconds : 1f);
            }

            if (ViewCamera == null || !ViewCamera.isActiveAndEnabled)
            {
                ViewCamera = Camera.main;
            }

            float CameraDistance = 0f;
            if (ViewCamera != null)
            {
                Vector3 ToCamera = ViewCamera.transform.position - Center;
                ToCamera.y = 0f;
                CameraDistance = ToCamera.magnitude;
            }

            if (bWaving && PassStartTime < 0f && Radius >= CameraDistance)
            {
                PassStartTime = Time.time;
            }

            PassPulse = PassStartTime < 0f ? 0f : ComputePassPulse(Time.time - PassStartTime, Data.PassSeconds);

            Apply(ComputeStrength(Blend, CameraDistance, Data.FadeStartDistance, Data.FadeFullDistance, Data.Desaturation));

            if (!bHeld && !bWaving && Blend <= 0f)
            {
                gameObject.SetActive(false);
            }
        }

        private void Apply(float Strength)
        {
            bool bOn = Strength > MinStrength && Data != null;
            if (bOn)
            {
                Shader.SetGlobalVector(CenterId, new Vector4(Center.x, Center.y, Center.z, Mathf.Max(0f, Radius)));
                Shader.SetGlobalVector(ParamsId, new Vector4(Mathf.Max(0.01f, Data.EdgeSoftness), Strength, 0f, 0f));
                Shader.SetGlobalVector(TintId, new Vector4(Data.ZoneTint.r, Data.ZoneTint.g, Data.ZoneTint.b, 1f));
                Shader.SetGlobalVector(WaveId, new Vector4(Mathf.Max(0.01f, Data.RingWidth), Data.RingBrightness * RingFade, Data.RingDistortion * RingFade, Data.RingTrailLength));
                Shader.SetGlobalVector(RingColorId, new Vector4(Data.RingColor.r, Data.RingColor.g, Data.RingColor.b, 0f) * RingFade);
                Shader.SetGlobalVector(RingShapeId, new Vector4(Data.RingStreaks, Data.RingFloorHeight, Data.PassDistortion * PassPulse, 0f));
                Vector2 ScreenCenter = new Vector2(0.5f, 0.5f);
                if (ViewCamera != null)
                {
                    Vector3 Viewport = ViewCamera.WorldToViewportPoint(Center);
                    ScreenCenter = Viewport.z > 0f ? new Vector2(Viewport.x, Viewport.y) : new Vector2(1f - Viewport.x, 1f - Viewport.y);
                }

                Shader.SetGlobalVector(ScreenCenterId, new Vector4(ScreenCenter.x, ScreenCenter.y, 0f, 0f));
            }
            else
            {
                Shader.SetGlobalVector(ParamsId, Vector4.zero);
                Shader.SetGlobalVector(WaveId, Vector4.zero);
                Shader.SetGlobalVector(RingColorId, Vector4.zero);
                Shader.SetGlobalVector(RingShapeId, Vector4.zero);
            }

            if (Feature != null && Feature.isActive != bOn)
            {
                Feature.SetActive(bOn);
            }
        }
    }
}
