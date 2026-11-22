using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FBossTwitchBone
    {
        public HumanBodyBones Bone = HumanBodyBones.Head;
        [Tooltip("보스 루트 기준 꺾임 각도(도). X = 앞뒤 숙임, Y = 좌우 돌림, Z = 옆 기울임. 컷씬 꺾임(SnapEuler)과 같은 축.")]
        public Vector3 Euler;
        [Tooltip("이 부위가 꺾이기 시작하는 지연(초). 실에 끌려가듯 부위가 차례로 따라오게 한다.")]
        [Min(0f)] public float Delay;
    }

    [Serializable]
    public sealed class FBossTwitchPose
    {
        public string Note;
        [Min(0f)] public float Weight = 1f;
        public FBossTwitchBone[] Bones = Array.Empty<FBossTwitchBone>();
    }

    [Serializable]
    public sealed class FBossTwitchConfig
    {
        [Header("간격")]
        [Tooltip("경련 사이 최소 시간(초). 공격 중에는 새 경련을 시작하지 않고 공격이 끝난 뒤로 미룬다.")]
        [Min(0.1f)] public float IntervalMin = 1.4f;
        [Min(0.1f)] public float IntervalMax = 3.2f;

        [Header("꺾임 모양")]
        [Tooltip("꺾이는 시간(초). 짧을수록 홱 꺾인다.")]
        [Min(0f)] public float SnapSeconds = 0.05f;
        [Tooltip("꺾일 때 지나쳤다 돌아오는 비율.")]
        [Min(0f)] public float Overshoot = 0.15f;
        [Tooltip("꺾인 자세로 멈춰 있는 시간(초). 멈춰 있어야 떨림이 아니라 꺾인 자세로 읽힌다.")]
        [Min(0f)] public float HoldMin = 0.25f;
        [Min(0f)] public float HoldMax = 0.6f;
        [Tooltip("원래 자세로 풀리는 시간(초).")]
        [Min(0f)] public float ReleaseSeconds = 0.35f;
        [Tooltip("경련마다 각도에 곱하는 배율 범위.")]
        [Min(0f)] public float ScaleMin = 0.7f;
        [Min(0f)] public float ScaleMax = 1f;

        [Header("이동 중")]
        [Tooltip("이동 중 각도 배율. 걷기 클립에 이미 경련이 있어 겹치지 않게 줄인다.")]
        [Min(0f)] public float MovingScale = 0.5f;
        [Tooltip("이 Speed 파라미터 값 이상이면 이동 중 배율을 다 적용한다.")]
        [Min(0f)] public float MovingFullSpeed = 0.4444f;

        [Header("끄는 상태")]
        [Tooltip("이 태그가 붙은 애니메이터 상태(전투 전 춤·컷씬·사망)에서는 경련하지 않는다.")]
        public string SuppressTag = "NoTwitch";

        public FBossTwitchPose[] Poses = Array.Empty<FBossTwitchPose>();
    }

    [CreateAssetMenu(fileName = "DA_BossTwitch_", menuName = "ProjectEXO/Enemy/Boss Twitch")]
    public sealed class BossTwitchData : ScriptableObject
    {
        public FBossTwitchConfig Config = new FBossTwitchConfig();
    }
}
