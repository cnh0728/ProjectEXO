using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    // 0번 값이 기존 동작(보스 기준)이라 이 칸이 없는 옛 에셋도 그대로 읽힌다
    public enum EBossCutFocus
    {
        Boss = 0,
        LocalPlayer = 1,
        PlayerCenter = 2,
        ArenaPoint = 3,
    }

    public enum EBossCutPlacement
    {
        OrbitFocus = 0,
        ArenaPoint = 1,
    }

    // 현재 = 보스가 지금 쓰는 구역(호스트는 전장 이동 시각에야 바뀐다). 들어갈·떠나는 구역은 전환 시작부터 모든 피어가 같다
    public enum EBossCutArena
    {
        Current = 0,
        Entering = 1,
        Leaving = 2,
    }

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
        [Tooltip("켜면 이 샷 동안 플레이어들을 그리지 않는다(판정·위치·네트워크는 그대로). 보스를 가까이 찍는 샷에서 플레이어가 보스를 가리지 않게.")]
        public bool bHidePlayers;

        [Header("기준 (기본: 보스를 보스 둘레에서 찍는다)")]
        [Tooltip("바라볼 대상. 플레이어 중심 = 쓰러지지 않은 플레이어들의 가운데. 구역 지점 = PointArena 구역의 CutPoints[FocusPointIndex].")]
        public EBossCutFocus Focus = EBossCutFocus.Boss;
        public int FocusPointIndex;
        [Tooltip("켜면 대상을 매 프레임 따라간다. 끄면 샷이 시작된 순간의 위치를 본다.")]
        public bool bTrackFocus;
        [Tooltip("대상 둘레 = 아래 각도·거리로 놓는다. 구역 지점 = PointArena 구역의 CutPoints[CameraPointIndex]에 서서 대상을 본다(각도·거리 무시).")]
        public EBossCutPlacement Placement = EBossCutPlacement.OrbitFocus;
        public int CameraPointIndex;
        [Tooltip("구역 지점을 찾을 구역. 들어갈 구역 = 이 전환이 옮겨 갈 구역(전장 이동 전 샷에서도 쓸 수 있다), 떠나는 구역 = 전환 전 구역.")]
        public EBossCutArena PointArena = EBossCutArena.Current;

        [Header("바라보는 곳")]
        [Tooltip("대상이 보스일 때만 쓴다.")]
        public HumanBodyBones Bone = HumanBodyBones.Chest;
        [Tooltip("바라보는 점을 옮긴다 (m, 기준 방향의 오른쪽·위·앞). 플레이어·지점은 발밑이 기준이다.")]
        public Vector3 LookOffset;

        [Header("카메라 위치 (기준 방향 = 0°: 보스는 보스 정면, 플레이어는 내 플레이어가 보는 방향, 지점은 지점의 앞)")]
        public float YawDegrees;
        [Tooltip("양수 = 위에서 내려다봄, 음수 = 아래에서 올려다봄.")]
        public float PitchDegrees;
        public float StartDistance = 3f;
        public float EndDistance = 3f;

        [Header("화각 (도)")]
        public float StartFieldOfView = 40f;
        public float EndFieldOfView = 40f;

        [Header("흔들림 (0 = 없음, 1 = 컷 설정의 진폭)")]
        [Min(0f)] public float ShakeStrength;
        [Tooltip("샷이 끝날 때 세기. 샷 동안 시작 세기에서 이 값으로 바뀐다.")]
        [Min(0f)] public float ShakeEndStrength;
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

        [Header("흔들림 (샷 세기 1일 때)")]
        [Min(0f)] public float ShakePositionMeters = 0.08f;
        [Min(0f)] public float ShakeRotationDegrees = 0.8f;
        [Min(0.01f)] public float ShakeFrequencyHz = 14f;
        public FCinematicScreenConfig Screen = new FCinematicScreenConfig();
    }

    // 보스 페이즈 전환 동안 각 피어 화면에서만 도는 짧은 컷. 에셋: Assets/Data/Combat/DA_BossPhaseCut_*.asset
    [CreateAssetMenu(menuName = "ProjectEXO/Combat/Boss Phase Cut", fileName = "DA_BossPhaseCut_")]
    public sealed class BossPhaseCutData : ScriptableObject
    {
        public FBossPhaseCutConfig Config = new FBossPhaseCutConfig();
    }
}
