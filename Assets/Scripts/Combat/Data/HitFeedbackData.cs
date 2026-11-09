using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// [2026-11-09 추가] 피격 연출의 표현 수치 (카메라 셰이크 미터·각도·주파수, 비네팅 색·세기, Volume 우선순위). 전부 [임시].
    /// 규칙(강도 계산·시간)은 <see cref="FHitFeedbackTuning"/>(Core)에 중첩해 한 에셋에서 함께 편집한다.
    /// </summary>
    [Serializable]
    public sealed class FHitFeedbackConfig
    {
        [Header("규칙 (강도·시간)")]
        public FHitFeedbackTuning Tuning = new FHitFeedbackTuning();

        [Header("카메라 셰이크 표현 (강도 1 기준)")]
        [Tooltip("강도 1일 때 카메라 위치 노이즈 진폭(m, 카메라 로컬 축).")]
        public float ShakePositionMeters = 0.12f;
        [Tooltip("강도 1일 때 카메라 회전 노이즈 진폭(도, 피치·요·롤).")]
        public float ShakeRotationDegrees = 1.5f;
        [Tooltip("노이즈 변화 빠르기(Hz).")]
        public float ShakeFrequencyHz = 25f;
        [Tooltip("셰이크 강도 배율 기본값. 런타임에는 HitFeedback.ShakeIntensityScale로 바꾼다 (옵션 슬라이더 연결 지점). 0이면 셰이크 없음.")]
        [Range(0f, 2f)] public float DefaultShakeIntensityScale = 1f;

        [Header("비네팅 표현")]
        [Tooltip("피격 플래시 색.")]
        public Color FlashColor = new Color(0.8f, 0.05f, 0.05f, 1f);
        [Tooltip("저체력 비네팅 색.")]
        public Color LowHealthColor = new Color(0.55f, 0f, 0f, 1f);
        [Tooltip("비네팅 강도 1(Volume weight 1)일 때 URP Vignette intensity. 기존 무드 Volume 값에서 이 값으로 섞인다.")]
        [Range(0f, 1f)] public float VignetteFullIntensity = 0.6f;
        [Range(0f, 1f)] public float VignetteSmoothness = 0.45f;
        [Tooltip("피격 연출 Volume 우선순위. 씬·아트 Volume보다 커야 위에 겹친다.")]
        public float VolumePriority = 100f;
    }

    /// <summary>[2026-11-09 추가] 피격 연출 수치 ScriptableObject (DA_HitFeedback). 씬 Main Camera의 HitFeedback이 참조한다.</summary>
    [CreateAssetMenu(fileName = "DA_HitFeedback", menuName = "ProjectEXO/Feedback/Hit Feedback Data")]
    public sealed class HitFeedbackData : ScriptableObject
    {
        [SerializeField] private FHitFeedbackConfig Values = new FHitFeedbackConfig();

        public FHitFeedbackConfig Config => Values;
    }
}
