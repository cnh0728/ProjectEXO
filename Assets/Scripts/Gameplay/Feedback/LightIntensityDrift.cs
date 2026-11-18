using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-18 추가] DEC-072: 조명 밝기를 아주 천천히 흔든다 (개발자 지시 "달빛 강도는 ±5% 범위로 아주 천천히 — 구름이 지나가는 느낌").
    /// 켜질 때의 밝기를 기준으로 삼고, 기준 × (1 ± Amplitude) 사이를 부드러운 노이즈로 오간다. 꺼지면 기준 밝기로 되돌린다.
    /// 다른 연출(컷씬 조명 등)이 밝기를 함께 조절해야 하면 <see cref="Scale"/>에 배율을 넣는다 — 조명의 intensity를 직접 쓰면 이 컴포넌트가 덮어쓴다.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public sealed class LightIntensityDrift : MonoBehaviour
    {
        [Tooltip("밝기 변화 폭. 0.05 = ±5%.")]
        [Range(0f, 0.5f)] [SerializeField] private float Amplitude = 0.05f;
        [Tooltip("한 번 밝아졌다 어두워지는 데 걸리는 대략의 시간(초).")]
        [Min(0.1f)] [SerializeField] private float Period = 24f;

        private Light Target;
        private float BaseIntensity;
        private float Seed;
        private bool bCaptured;

        /// <summary>다른 연출이 곱하는 배율 (기본 1).</summary>
        public float Scale { get; set; } = 1f;

        /// <summary>시각 T(초)에서의 밝기 배율: 1 ± Amplitude 범위.</summary>
        public static float ComputeFactor(float T, float InAmplitude, float InPeriod, float InSeed)
        {
            float Noise = Mathf.PerlinNoise(InSeed, T / Mathf.Max(0.1f, InPeriod)); // 0~1 (범위를 약간 벗어날 수 있어 자른다)
            return 1f + Mathf.Clamp(Noise * 2f - 1f, -1f, 1f) * Mathf.Max(0f, InAmplitude);
        }

        private void OnEnable()
        {
            Target = GetComponent<Light>();
            BaseIntensity = Target.intensity;
            Seed = Mathf.Abs(GetInstanceID() % 1000) * 0.137f;
            bCaptured = true;
            Scale = 1f;
        }

        private void OnDisable()
        {
            if (bCaptured && Target != null)
            {
                Target.intensity = BaseIntensity;
            }

            bCaptured = false;
        }

        private void Update()
        {
            Target.intensity = BaseIntensity * Scale * ComputeFactor(Time.time, Amplitude, Period, Seed);
        }
    }
}
