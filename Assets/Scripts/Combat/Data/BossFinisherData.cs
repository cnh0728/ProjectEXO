using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    public enum EFinisherShotStart : byte
    {
        FromStart = 0,
        FromImpact = 1
    }

    public enum EFinisherShotFocus : byte
    {
        Boss = 0,
        Killer = 1,
        Between = 2
    }

    [Serializable]
    public sealed class FBossFinisherShot
    {
        public EFinisherShotStart StartFrom = EFinisherShotStart.FromStart;
        [Tooltip("기준 시점(컷씬 시작 또는 임팩트)에서 몇 초 뒤에 이 컷이 시작되는지.")]
        public float StartSeconds;
        [Tooltip("앞 컷에서 이 컷으로 섞이는 시간. 0이면 바로 끊는다.")]
        [Min(0f)] public float BlendSeconds;
        [Tooltip("이 컷 동안 거리·화각이 바뀌는 시간.")]
        [Min(0.01f)] public float DurationSeconds = 1f;
        public EFinisherShotFocus Focus = EFinisherShotFocus.Between;
        [Tooltip("보스를 볼 때 기준 부위.")]
        public HumanBodyBones BossBone = HumanBodyBones.Chest;
        [Tooltip("바라보는 점 보정 (m, 처치자→보스 방향 기준 x 오른쪽·y 위·z 앞).")]
        public Vector3 LookOffset;
        [Tooltip("처치자에서 보스를 보는 방향 기준 카메라 방위각. 0 = 처치자 뒤, 90 = 왼쪽 옆, -90 = 오른쪽 옆, 180 = 보스 뒤.")]
        public float YawDegrees = 90f;
        [Tooltip("카메라가 내려다보는 각도.")]
        public float PitchDegrees = 10f;
        public float StartDistance = 5f;
        public float EndDistance = 4.5f;
        public float StartFieldOfView = 45f;
        public float EndFieldOfView = 42f;
    }

    [CreateAssetMenu(fileName = "DA_BossFinisher_", menuName = "ProjectEXO/Enemy/Boss Finisher")]
    public sealed class BossFinisherData : ScriptableObject
    {
        [Header("화면")]
        public FCinematicScreenConfig Screen = new FCinematicScreenConfig();
        [Tooltip("잠금 직후 이동 입력이 줄어드는 시간.")]
        [Min(0f)] public float LockCoastSeconds = 0.15f;

        [Header("처치자 위치")]
        [Tooltip("근접 피니셔일 때 처치자를 보스 중심에서 이 거리(m)에 세운다.")]
        [Min(0f)] public float MeleeStandDistance = 1.8f;

        [Header("시간")]
        [Tooltip("처치자가 없거나 피니셔 클립이 없을 때 임팩트까지 시간(초).")]
        [Min(0f)] public float FallbackImpactSeconds = 0.4f;
        [Tooltip("임팩트(보스 사망 동작 시작)부터 컷씬이 끝날 때까지 게임 시간(초). 사망 클립 길이에 맞춘다.")]
        [Min(0f)] public float PostImpactSeconds = 2f;

        [Header("임팩트 슬로모션")]
        [Range(0.05f, 1f)] public float SlowMotionScale = 0.4f;
        [Tooltip("실제 시간(초).")]
        [Min(0f)] public float SlowMotionSeconds = 0.6f;

        [Header("카메라")]
        public FBossFinisherShot[] Shots = Array.Empty<FBossFinisherShot>();
        [Tooltip("컷씬이 끝나고 플레이어 카메라로 돌아오는 시간.")]
        [Min(0f)] public float ReleaseSeconds = 0.6f;
        [Tooltip("보스에서 이 거리보다 먼 플레이어는 첫 컷으로 바로 끊는다.")]
        [Min(0f)] public float FarCutDistance = 20f;

        [Header("끝난 뒤")]
        [Tooltip("컷씬이 끝나면 띄울 승리 배너. 비우면 띄우지 않는다.")]
        public VictoryBannerData Banner;
    }
}
