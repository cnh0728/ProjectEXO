using System;

namespace ProjectEXO.Combat.Core
{
    /// <summary>
    /// [2026-11-09 추가] 플레이어 피격 연출(카메라 셰이크·피격 비네팅·저체력 비네팅) 규칙 수치. 전부 [임시].
    /// Core는 UnityEngine을 모르므로 색상·미터·각도 같은 표현 단위는 여기 없고 <c>HitFeedbackData</c>(Combat.Data)에 둔다.
    /// 여기 값은 "데미지 비율 → 강도 0~1", "시간(초)" 같은 순수 규칙만 다룬다. 시뮬레이션은 <see cref="HitFeedbackState"/>.
    /// </summary>
    [Serializable]
    public sealed class FHitFeedbackTuning
    {
        // ---- 카메라 셰이크 ----
        /// <summary>셰이크 강도 = 데미지 비율(받은 데미지 / 최대 체력) × 이 값. 2면 최대 체력의 50% 피격이 강도 1.</summary>
        public float ShakeStrengthPerDamageRatio = 2f;
        /// <summary>한 번의 피격이 내는 강도 하한 (약한 피격도 조금은 흔들린다).</summary>
        public float ShakeMinStrength = 0.15f;
        /// <summary>한 번의 피격이 내는 강도 상한.</summary>
        public float ShakeMaxStrength = 1f;
        /// <summary>연속 피격으로 누적되는 강도의 상한. 남은 강도 + 새 강도가 이 값을 넘지 않는다.</summary>
        public float ShakeStackCap = 1.3f;
        /// <summary>셰이크 지속(초). 데미지 비율 0 → Min, 1 → Max.</summary>
        public float ShakeMinDuration = 0.15f;
        public float ShakeMaxDuration = 0.25f;
        /// <summary>감쇠 곡선 지수. 1 = 선형, 2 = ease-out(처음에 세고 끝은 완만히 0).</summary>
        public float ShakeDecayPower = 2f;

        // ---- 피격 플래시 비네팅 ----
        /// <summary>플래시 강도 = 데미지 비율 × 이 값.</summary>
        public float FlashIntensityPerDamageRatio = 2.5f;
        public float FlashMinIntensity = 0.2f;
        public float FlashMaxIntensity = 1f;
        /// <summary>즉시 켜진 플래시가 0으로 꺼지는 데 걸리는 시간(초).</summary>
        public float FlashFadeSeconds = 0.4f;

        // ---- 저체력 비네팅 ----
        /// <summary>이 체력 비율 미만이면 저체력 비네팅을 켠다.</summary>
        public float LowHealthThreshold = 0.3f;
        /// <summary>임계 체력 바로 아래에서의 기본 강도.</summary>
        public float LowHealthMinIntensity = 0.15f;
        /// <summary>체력 0에서의 기본 강도.</summary>
        public float LowHealthMaxIntensity = 0.5f;
        /// <summary>맥동 주기(초).</summary>
        public float LowHealthPulsePeriod = 1f;
        /// <summary>맥동 깊이 0~1. 기본 강도 × (1 − 깊이) ~ 기본 강도 사이를 오간다.</summary>
        public float LowHealthPulseDepth = 0.4f;
        /// <summary>저체력 비네팅이 목표 강도로 켜지고 꺼지는 데 걸리는 시간(초). 회복하면 이 시간에 걸쳐 사라진다.</summary>
        public float LowHealthFadeSeconds = 0.6f;
    }
}
