using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FProjectileArcConfig
    {
        [Tooltip("조준선에서 옆으로 가장 멀리 벗어나는 거리(m). 수렴 지점의 절반 거리에서 최대.")]
        public float ArcWidth = 1.5f;
        [Tooltip("팔랑임 위아래 폭(m). 좌우는 이 값의 절반. 판정 반지름보다 작게 둬야 회피가 운에 좌우되지 않는다.")]
        public float FlutterAmplitude = 0.25f;
        [Tooltip("팔랑임 빈도(Hz).")]
        public float FlutterFrequency = 3f;
        [Tooltip("타겟 거리가 오지 않았을 때(넋 등) 조준선으로 돌아오는 거리(m).")]
        public float DefaultConvergeDistance = 7f;
        [Tooltip("수렴 거리 하한(m). 너무 가까우면 휘는 각이 급해진다.")]
        public float MinConvergeDistance = 3f;
        [Tooltip("수렴 거리 상한 = 사거리(속도×수명) × 이 비율. 끝에 사선으로 빠지는 구간을 남긴다.")]
        [Range(0.1f, 1f)] public float MaxConvergeRatio = 0.8f;
        [Tooltip("시작 속도 = 평균 속도 × 이 값. 1이면 등속. 사거리·수명은 그대로.")]
        [Range(0f, 1f)] public float StartSpeedRatio = 1f;
        [Tooltip("가속 곡선 지수. 2 = 일정 가속, 3 이상 = 갈수록 가속도가 커진다. 끝 속도 = 평균 × (시작 비율 + (1 − 시작 비율) × 이 값).")]
        [Range(1f, 6f)] public float AccelerationPower = 2f;
        [Tooltip("타겟 쪽으로 꺾는 최대 각속도(°/s). 0이면 유도 없이 발사 방향 그대로. 끝 구간은 빨라서 같은 각속도로도 덜 꺾여 막판 회피가 된다.")]
        [Min(0f)] public float HomingTurnRate = 0f;
        [Tooltip("유도 조준점 = 타겟 발밑 + 이 높이(m).")]
        public float HomingAimHeight = 1f;
        [Tooltip("조준점까지 이 거리(m) 안에 들어오면 유도를 멈추고 그 방향으로 직진한다.")]
        [Min(0f)] public float HomingStopDistance = 2f;
    }

    [CreateAssetMenu(fileName = "DA_ProjectileFlight", menuName = "ProjectEXO/Combat/Projectile Flight Data")]
    public sealed class ProjectileFlightData : ScriptableObject
    {
        [SerializeField] private FProjectileArcConfig Config = new FProjectileArcConfig();
        public FProjectileArcConfig Settings => Config;
    }
}
