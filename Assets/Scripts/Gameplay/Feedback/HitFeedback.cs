using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ProjectEXO.Gameplay
{
    // unscaled 시간으로 돈다 — 히트스톱으로 timeScale이 0이어도 흔들림·번쩍임이 끝까지 꺼져야 한다
    [DisallowMultipleComponent]
    public sealed class HitFeedback : MonoBehaviour
    {
        private static readonly FHitFeedbackConfig FallbackConfig = new FHitFeedbackConfig();

        [SerializeField] private HitFeedbackData Data;
        [SerializeField] private ThirdPersonFollowCamera FollowCamera;
        [Tooltip("피격 비네팅 전용 Volume. 비우면 이 오브젝트에서 찾고, 없으면 런타임에 추가한다 (global, 데이터의 VolumePriority).")]
        [SerializeField] private Volume FeedbackVolume;

        private readonly HitFeedbackState State = new HitFeedbackState();
        private Vignette Vignette;
        private float NoisePhase;
        private bool bWarnedMissingData;
        private bool bScaleInitialized;
        private float ShakeScale = 1f;

        public float ShakeIntensityScale
        {
            get
            {
                EnsureScale();
                return ShakeScale;
            }
            set
            {
                bScaleInitialized = true;
                ShakeScale = Mathf.Max(0f, value);
            }
        }

        public float VignetteIntensity => State.VignetteIntensity;
        public float ShakeStrength => State.ShakeStrength;
        public bool bHasData => Data != null;

        private FHitFeedbackConfig Config
        {
            get
            {
                if (Data != null)
                {
                    return Data.Config;
                }

                if (!bWarnedMissingData)
                {
                    bWarnedMissingData = true;
                    Debug.LogError($"[HitFeedback] {name}: HitFeedbackData(DA_HitFeedback)가 비어 있어 코드 기본값으로 동작합니다.", this);
                }

                return FallbackConfig;
            }
        }

        private void Reset()
        {
            FollowCamera = GetComponent<ThirdPersonFollowCamera>();
            FeedbackVolume = GetComponent<Volume>();
        }

        private void Awake()
        {
            if (FollowCamera == null) FollowCamera = GetComponent<ThirdPersonFollowCamera>();
            if (FeedbackVolume == null) FeedbackVolume = GetComponent<Volume>();
            if (FeedbackVolume == null)
            {
                FeedbackVolume = gameObject.AddComponent<Volume>();
                FeedbackVolume.isGlobal = true;
            }

            FHitFeedbackConfig Cfg = Config;
            FeedbackVolume.priority = Cfg.VolumePriority;
            FeedbackVolume.weight = 0f;

            // Volume.profile은 sharedProfile의 런타임 복사본(없으면 새 프로필)을 만든다 — 에셋 수정 없음
            VolumeProfile Profile = FeedbackVolume.profile;
            if (!Profile.TryGet(out Vignette))
            {
                Vignette = Profile.Add<Vignette>(false);
            }

            Vignette.active = true;
            Vignette.intensity.overrideState = true;
            Vignette.color.overrideState = true;
            Vignette.smoothness.overrideState = true;
            Vignette.intensity.value = Cfg.VignetteFullIntensity;
            Vignette.smoothness.value = Cfg.VignetteSmoothness;
            Vignette.color.value = Cfg.FlashColor;
        }

        private void OnDisable()
        {
            Clear();
        }

        private void OnDestroy()
        {
            if (FeedbackVolume != null && FeedbackVolume.HasInstantiatedProfile())
            {
                Destroy(FeedbackVolume.profile);
            }
        }

        public void Play(float DamageRatio)
        {
            State.RegisterHit(DamageRatio, Config.Tuning);
        }

        public void PlayShake(float Strength, float Seconds)
        {
            State.RegisterShake(Strength, Seconds, Config.Tuning);
        }

        public void SetHealthRatio(float HealthRatio)
        {
            State.SetHealthRatio(HealthRatio);
        }

        public void Clear()
        {
            State.Clear();
            NoisePhase = 0f;
            if (FeedbackVolume != null) FeedbackVolume.weight = 0f;
            if (FollowCamera != null) FollowCamera.SetShakeOffset(Vector3.zero, Vector3.zero);
        }

        private void Update()
        {
            FHitFeedbackConfig Cfg = Config;
            float DeltaTime = Time.unscaledDeltaTime;
            State.Tick(DeltaTime, Cfg.Tuning);

            ApplyShake(Cfg, DeltaTime);
            ApplyVignette(Cfg);
        }

        private void ApplyShake(FHitFeedbackConfig Cfg, float DeltaTime)
        {
            if (FollowCamera == null)
            {
                return;
            }

            EnsureScale();
            float Strength = State.ShakeStrength * ShakeScale;
            if (Strength <= 0f)
            {
                FollowCamera.SetShakeOffset(Vector3.zero, Vector3.zero);
                return;
            }

            NoisePhase += DeltaTime * Mathf.Max(0.01f, Cfg.ShakeFrequencyHz);
            // 펄린 노이즈(0~1)를 -1~1로 펴서 축마다 다른 시드로 샘플링. 셰이크 강도가 0이 되면 오프셋도 정확히 0.
            Vector3 Position = new Vector3(
                Noise(NoisePhase, 0.13f),
                Noise(0.29f, NoisePhase),
                0f) * (Cfg.ShakePositionMeters * Strength);
            Vector3 Rotation = new Vector3(
                Noise(NoisePhase, 0.61f),
                Noise(0.83f, NoisePhase),
                Noise(NoisePhase, 0.97f)) * (Cfg.ShakeRotationDegrees * Strength);
            FollowCamera.SetShakeOffset(Position, Rotation);
        }

        private void ApplyVignette(FHitFeedbackConfig Cfg)
        {
            if (FeedbackVolume == null || Vignette == null)
            {
                return;
            }

            float Flash = State.FlashIntensity;
            float Low = State.LowHealthIntensity;
            float Weight = State.VignetteIntensity;
            FeedbackVolume.weight = Weight;
            if (Weight <= 0f)
            {
                return;
            }

            // 플래시가 지배적이면 플래시 색, 저체력이 지배적이면 저체력 색으로 섞는다
            float FlashShare = Flash / (Flash + Low);
            Vignette.color.value = Color.Lerp(Cfg.LowHealthColor, Cfg.FlashColor, FlashShare);
            Vignette.intensity.value = Cfg.VignetteFullIntensity;
            Vignette.smoothness.value = Cfg.VignetteSmoothness;
        }

        private void EnsureScale()
        {
            if (!bScaleInitialized)
            {
                bScaleInitialized = true;
                ShakeScale = Mathf.Max(0f, Config.DefaultShakeIntensityScale);
            }
        }

        private static float Noise(float X, float Y)
        {
            return (Mathf.PerlinNoise(X, Y) - 0.5f) * 2f;
        }
    }
}
