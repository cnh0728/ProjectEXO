using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-09 추가] 플레이어 피격 연출 — 카메라 셰이크 + 피격 비네팅 + 저체력 비네팅. 로컬 카메라(씬 Main Camera)에 붙는다. 네트워크를 모른다.
    /// 호출 지점은 Networking의 NetworkPlayer: 소유자만 HP 변화를 받아 <see cref="Play"/>(데미지 비율)·<see cref="SetHealthRatio"/>를 부르므로
    /// 동료가 맞아도 내 화면은 변하지 않는다. 규칙·시간 진행은 순수 C# <see cref="HitFeedbackState"/>, 수치는 <see cref="HitFeedbackData"/>(DA_HitFeedback).
    /// - 셰이크: Cinemachine이 없어 <see cref="ThirdPersonFollowCamera.SetShakeOffset"/>에 펄린 노이즈 오프셋(위치 m·회전 도)을 넘긴다. 카메라는 자기 추적 위치는 따로 들고 오프셋만 더해 흔들림이 추적 보간에 섞이지 않는다.
    /// - 비네팅: 이 카메라의 전용 URP <see cref="Volume"/>(global, 높은 priority)의 <c>weight</c>를 강도로 쓴다. 프로필은 <see cref="Volume.profile"/>(런타임 복사본)이라 에셋을 더럽히지 않는다.
    ///   weight 섞기라서 아트 씬의 무드 비네팅(검정 0.27)을 줄이지 않고 그 위에 붉은 비네팅을 더한다.
    /// - 시간: <see cref="Time.unscaledDeltaTime"/>으로 진행한다. Time.timeScale(히트스톱 등)이 0이어도 플래시·셰이크는 끝까지 꺼진다.
    /// - <see cref="ShakeIntensityScale"/>은 옵션 슬라이더 연결 지점. 데이터의 기본값으로 시작하고 런타임에 바꾼다.
    /// </summary>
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

        /// <summary>셰이크 강도 배율 (옵션 슬라이더 연결 지점). 0이면 셰이크 없음, 비네팅은 그대로.</summary>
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

        /// <summary>현재 비네팅 강도 0~1 (HUD·디버그용).</summary>
        public float VignetteIntensity => State.VignetteIntensity;
        /// <summary>현재 셰이크 강도 (배율 적용 전).</summary>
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

        /// <summary>피격 연출 재생. <paramref name="DamageRatio"/> = 받은 데미지 / 최대 체력. 소유자(로컬 플레이어)의 피격에서만 부른다.</summary>
        public void Play(float DamageRatio)
        {
            State.RegisterHit(DamageRatio, Config.Tuning);
        }

        /// <summary>현재 체력 비율(0~1). 저체력 비네팅 목표를 갱신한다 (임계 미만 켜짐, 회복 시 페이드아웃).</summary>
        public void SetHealthRatio(float HealthRatio)
        {
            State.SetHealthRatio(HealthRatio);
        }

        /// <summary>모든 연출을 즉시 끈다 (세션 이탈 정리).</summary>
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
