using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FBossPhaseCutShot
    {
        public string Note;
        [Tooltip("페이즈 전환이 시작된 뒤 이 컷이 시작되는 시각(초). 앞 컷보다 늦어야 한다.")]
        [Min(0f)] public float StartSeconds;
        [Tooltip("앞 자세에서 이 컷 구도로 넘어가는 시간(초). 0 = 바로 컷.")]
        [Min(0f)] public float BlendSeconds = 0.5f;
        [Tooltip("켜면 보스를 찍지 않고 플레이어 시점으로 돌아간다. 아래 구도 값은 쓰지 않는다.")]
        public bool bReturnToPlayer;

        [Header("바라보는 곳")]
        public HumanBodyBones Bone = HumanBodyBones.Chest;
        [Tooltip("부위에서 바라보는 점을 옮긴다 (m, 보스 기준 오른쪽·위·앞).")]
        public Vector3 LookOffset;

        [Header("카메라 위치 (보스 정면 = 0°)")]
        public float YawDegrees;
        [Tooltip("양수 = 위에서 내려다봄, 음수 = 아래에서 올려다봄.")]
        public float PitchDegrees;
        public float StartDistance = 3f;
        public float EndDistance = 3f;

        [Header("화각 (도)")]
        public float StartFieldOfView = 40f;
        public float EndFieldOfView = 40f;
    }

    [Serializable]
    public sealed class FBossPhaseCutConfig
    {
        public FBossPhaseCutShot[] Shots = Array.Empty<FBossPhaseCutShot>();
        [Tooltip("컷 길이(초). 보스 데이터의 페이즈 전환 시간(TransitionDuration)과 같아야 한다 — 상태가 먼저 끝나면 그때 끝난다.")]
        [Min(0f)] public float TotalSeconds = 4f;
        [Tooltip("조작을 막을 때 이동이 멈추기까지 미끄러지는 시간(초).")]
        [Min(0f)] public float PlayerStopSeconds = 0.25f;
        [Tooltip("끝날 때 플레이어 시점으로 돌아오는 시간(초). 복귀 컷이 이미 끝났으면 보이는 변화가 없다.")]
        [Min(0f)] public float ReleaseSeconds = 0.25f;
        [Tooltip("카메라가 보스에서 이 거리(m)보다 멀면 날아가지 않고 즉시 컷으로 넘어간다.")]
        [Min(0f)] public float FarCutDistance = 20f;
        public FCinematicScreenConfig Screen = new FCinematicScreenConfig();
    }

    // 보스 페이즈 전환 동안 각 피어 화면에서만 도는 짧은 컷. 에셋: Assets/Data/Combat/DA_BossPhaseCut_*.asset
    [CreateAssetMenu(menuName = "ProjectEXO/Combat/Boss Phase Cut", fileName = "DA_BossPhaseCut_")]
    public sealed class BossPhaseCutData : ScriptableObject
    {
        public FBossPhaseCutConfig Config = new FBossPhaseCutConfig();
    }
}
