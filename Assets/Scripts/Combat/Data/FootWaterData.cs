using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// [2026-11-10 추가] 발소리·물 접촉 수치 (DEC-027). 발소리는 클립의 애니메이션 이벤트 Footstep(int 발)으로 오고,
    /// 수면 진입은 매 프레임 발바닥 높이로 감지한다. 물결 세기 단위 = 첫 충격 높이(m, 아래로 누름). 값은 전부 [임시].
    /// </summary>
    [Serializable]
    public sealed class FFootWaterConfig
    {
        [Header("발")]
        [Tooltip("발 본(발목)에서 발바닥까지 아래쪽 거리(m). 마네킹 Idle 발목 높이 0.135m 기준.")]
        public float SoleOffset = 0.12f;

        [Header("발소리 이벤트")]
        // [2026-11-10 변경] MinClipWeight 삭제 — 블렌드 트리에서는 비중이 가장 큰 클립의 이벤트만 받는다(FootstepGate)
        [Tooltip("발 상관없이 발소리 사이 최소 간격(초). 주도 클립이 바뀌는 순간의 겹침을 막는다. 달리기 한 걸음(0.33s~)보다 작아야 한다.")]
        public float MinStepInterval = 0.12f;

        [Header("수면 진입 (첨벙)")]
        [Tooltip("발바닥이 이 속도(m/s) 이상으로 내려오며 수면을 지나야 진입으로 본다.")]
        public float EntryMinDownSpeed = 0.4f;
        [Tooltip("내려오는 속도 1 m/s 당 충격 높이(m).")]
        public float EntryStrengthPerSpeed = 0.02f;
        public float EntryMaxStrength = 0.08f;
        [Tooltip("충격 반경(m).")]
        public float EntryRadius = 0.22f;
        [Tooltip("진입 뒤 이 시간(초) 안의 발소리는 물속 보행 물결을 따로 내지 않는다 (이중 첨벙 방지).")]
        public float EntryGraceSeconds = 0.4f;

        // [2026-11-10 추가] 점프 착지는 몸 전체 질량이 실려 걸음보다 훨씬 큰 물결이어야 한다 (개발자 요청).
        // 걸음 진입은 0.5~3 m/s, 점프 착지는 약 7.7 m/s (PlayerMotor JumpHeight 1.2, Gravity −25 → √(2·25·1.2)).
        [Header("무거운 착지 (점프 등, 진입 속도로 구분)")]
        [Tooltip("발바닥 진입 속도(m/s)가 이 값 이상이면 걸음 대신 무거운 착지 수치를 쓴다. 0 이하면 끔.")]
        public float HeavyEntryMinDownSpeed = 4f;
        [Tooltip("무거운 착지: 내려오는 속도 1 m/s 당 충격 높이(m).")]
        public float HeavyEntryStrengthPerSpeed = 0.016f;
        [Tooltip("편집 모드 측정(양발, 1초 뒤): 걸음 상한 0.08/0.22 → 링 0.055m, 0.12/0.3 → 0.18m(약 3배), 0.19/0.45 → 0.47m(기울기 7, 노멀 포화). 반경을 키우면 세기보다 훨씬 크게 늘어난다(부피 ∝ 세기 × 반경²).")]
        public float HeavyEntryMaxStrength = 0.12f;
        [Tooltip("무거운 착지 충격 반경(m). 클수록 물결 마루 간격이 넓고 무겁게 퍼진다.")]
        public float HeavyEntryRadius = 0.3f;

        /// <summary>[2026-11-10 추가] 발 수면 진입 속도 → 충격 세기·반경. 무거운 착지 임계 이상이면 그 수치를 쓴다.</summary>
        public void GetFootEntryImpulse(float DownSpeed, out float Strength, out float Radius)
        {
            if (HeavyEntryMinDownSpeed > 0f && DownSpeed >= HeavyEntryMinDownSpeed)
            {
                Strength = Mathf.Min(DownSpeed * HeavyEntryStrengthPerSpeed, HeavyEntryMaxStrength);
                Radius = HeavyEntryRadius;
                return;
            }

            Strength = Mathf.Min(DownSpeed * EntryStrengthPerSpeed, EntryMaxStrength);
            Radius = EntryRadius;
        }

        [Header("물속 보행 (발이 물 밖으로 안 나온 걸음)")]
        public float WadeStrength = 0.012f;
        public float WadeRadius = 0.25f;

        // [2026-11-10 추가] 구르기 등 몸이 물에 닿을 때 (애니메이션 이벤트가 아니라 본 구 vs 수면 접촉 계산)
        [Header("몸 접촉 (본 구 vs 수면)")]
        [Tooltip("탐침 목록. 구 아래쪽이 수면을 위→아래로 지나면 첨벙(진입 수치 × 배율), 물에 잠긴 채 움직이면 항적.")]
        public FBodyWaterProbe[] BodyProbes =
        {
            new FBodyWaterProbe(HumanBodyBones.Hips, 0.14f, 1f),
            new FBodyWaterProbe(HumanBodyBones.Spine, 0.13f, 0.9f),
            new FBodyWaterProbe(HumanBodyBones.Chest, 0.15f, 0.9f),
            new FBodyWaterProbe(HumanBodyBones.Head, 0.11f, 0.6f),
            new FBodyWaterProbe(HumanBodyBones.LeftHand, 0.05f, 0.4f),
            new FBodyWaterProbe(HumanBodyBones.RightHand, 0.05f, 0.4f),
            new FBodyWaterProbe(HumanBodyBones.LeftLowerLeg, 0.06f, 0.35f),
            new FBodyWaterProbe(HumanBodyBones.RightLowerLeg, 0.06f, 0.35f),
            // 발은 진입 첨벙을 위(발바닥 판정)에서 하므로 물속에서 헤치는 항적만
            new FBodyWaterProbe(HumanBodyBones.LeftFoot, 0.07f, 0.35f, false),
            new FBodyWaterProbe(HumanBodyBones.RightFoot, 0.07f, 0.35f, false)
        };
        [Tooltip("잠긴 탐침이 이 수평 속도(m/s) 이상으로 움직일 때만 항적을 낸다.")]
        public float WakeMinSpeed = 0.6f;
        [Tooltip("항적 물결 사이 이동 거리(m).")]
        public float WakeSpacing = 0.3f;
        [Tooltip("수평 속도 1 m/s 당 항적 충격 높이(m) (× 탐침 배율).")]
        public float WakeStrengthPerSpeed = 0.003f;
        public float WakeMaxStrength = 0.015f;
        [Tooltip("항적·몸 진입 충격 반경 = 탐침 반경 × 이 값.")]
        public float BodyRadiusScale = 1.5f;

        [Header("발소리 이벤트 베이크 (에디터 도구 Tools/EXO/Bake Footstep Events)")]
        [Tooltip("발 높이가 최저점 + 이 값(m) 아래로 들어오는 순간을 착지로 본다.")]
        public float BakePlantThreshold = 0.03f;
        [Tooltip("다시 최저점 + 이 값(m) 위로 들려야 다음 착지를 센다.")]
        public float BakeLiftThreshold = 0.08f;
        [Tooltip("클립 샘플링 주파수(Hz).")]
        public float BakeSampleRate = 60f;
    }

    /// <summary>
    /// [2026-11-10 추가] 몸 접촉 탐침: 휴머노이드 본 하나에 반경(m) 구를 두고 수면과 겹치는지 매 프레임 계산한다
    /// (구르기 때 등·엉덩이가 물에 닿는 경우, 물속에서 정강이가 물을 헤치는 경우). 세기 배율은 큰 몸통일수록 크게.
    /// </summary>
    [Serializable]
    public struct FBodyWaterProbe
    {
        public HumanBodyBones Bone;
        public float Radius;
        public float StrengthScale;
        [Tooltip("끄면 항적만 낸다 (발처럼 진입 첨벙을 따로 처리하는 본).")]
        public bool bEntrySplash;

        public FBodyWaterProbe(HumanBodyBones InBone, float InRadius, float InStrengthScale, bool bInEntrySplash = true)
        {
            Bone = InBone;
            Radius = InRadius;
            StrengthScale = InStrengthScale;
            bEntrySplash = bInEntrySplash;
        }
    }

    /// <summary>[2026-11-10 추가] 발소리·물 접촉 수치 ScriptableObject (DA_FootWater). 캐릭터 모델의 FootWaterEmitter가 참조한다.</summary>
    [CreateAssetMenu(fileName = "DA_FootWater", menuName = "ProjectEXO/Environment/Foot Water Data")]
    public sealed class FootWaterData : ScriptableObject
    {
        [SerializeField] private FFootWaterConfig Config = new FFootWaterConfig();
        public FFootWaterConfig Settings => Config;
    }
}
