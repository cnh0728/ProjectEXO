using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FBossIntroShotLight
    {
        [Tooltip("세기. 0 = 이 컷에는 보조 조명을 켜지 않는다.")]
        public float Intensity;
        public Color Color = Color.white;
        [Tooltip("빛이 닿는 거리(m).")]
        public float Range = 8f;
        [Tooltip("스포트 조명의 바깥 각도(도).")]
        public float SpotAngle = 50f;
        [Tooltip("조명 자리 (m, 오른쪽·위·앞). 씬 기준점 컷은 기준점 기준, 보스 컷은 보스 기준으로 바라보는 점에서 잰다. 조명은 이 자리에서 그 점을 비춘다.")]
        public Vector3 Offset = new Vector3(0f, 3f, 2f);
    }

    [Serializable]
    public sealed class FBossIntroShot
    {
        [Tooltip("편집용 메모 (동작에 쓰지 않는다).")]
        public string Note;
        public FBossIntroShotTiming Timing = new FBossIntroShotTiming();
        [Tooltip("켜면 이 컷은 보스를 찍지 않고 플레이어 시점으로 돌아간다 (전환 시간 동안 섞는다). 아래 구도 값은 쓰지 않는다.")]
        public bool bReturnToPlayer;

        [Header("씬 기준점 (보스가 아닌 소품을 찍는 컷)")]
        [Tooltip("0 이상이면 보스 부위 대신 카메라 디렉터의 '씬 기준점' 목록에서 이 번호의 Transform을 본다. 좌우 각도 0°는 기준점의 정면이고, 아래 '바라보는 곳' 부위는 쓰지 않는다. -1 = 보스 부위.")]
        public int AnchorIndex = -1;

        [Header("보조 조명 (이 컷 동안만 바라보는 곳을 비춘다)")]
        public FBossIntroShotLight KeyLight = new FBossIntroShotLight();

        [Header("바라보는 곳")]
        [Tooltip("바라보는 부위. 본 이름이 아니라 Humanoid 부위로 찾는다 (모델이 바뀌어도 그대로).")]
        public HumanBodyBones Bone = HumanBodyBones.Head;
        [Tooltip("부위에서 바라보는 점을 옮긴다 (m, 보스 기준 오른쪽·위·앞).")]
        public Vector3 LookOffset;
        [Tooltip("부위가 움직일 때 바라보는 점이 따라가는 빠르기. 0 = 컷이 시작될 때의 위치에 고정 (관절이 화면 안에서 움직이는 것이 보인다).")]
        public float TrackSharpness;

        [Header("카메라 위치 (바라보는 점 기준)")]
        [Tooltip("좌우 각도(도). 0 = 보스 정면, 양수 = 보스의 오른쪽, 180 = 등 뒤.")]
        public float YawDegrees;
        [Tooltip("높이 각도(도). 양수 = 위에서 내려다봄, 음수 = 아래에서 올려다봄.")]
        public float PitchDegrees;
        public float StartDistance = 2f;
        public float EndDistance = 2f;

        [Header("화각 (도)")]
        public float StartFieldOfView = 40f;
        public float EndFieldOfView = 40f;

        // DEC-074: 숄더 컷 — 플레이어 어깨 너머로 보스를 본다 (플레이어가 화면 왼쪽, 보스가 가운데).
        // 켜면 위의 좌우·높이 각도는 쓰지 않고, 거리(Start → End)는 "플레이어 뒤로 떨어진 거리"가 된다 (줄이면 천천히 다가간다).
        [Header("숄더 컷 (켜면 플레이어 어깨 너머)")]
        [Tooltip("켜면 카메라를 이 피어의 플레이어 뒤에 두고 위의 '바라보는 곳'을 본다. 멀리 있는 플레이어(2인)는 보스 정면에 서 있다고 보고 같은 구도를 만든다.")]
        public bool bPlayerShoulder;
        [Tooltip("플레이어 오른쪽으로 옮기는 거리(m) — 양수면 플레이어가 화면 왼쪽에 온다.")]
        public float ShoulderSide = 0.55f;
        [Tooltip("플레이어 발 기준 카메라 높이(m).")]
        public float ShoulderHeight = 1.5f;

        // DEC-075 보완: 스캔 컷 — 바라보는 점이 컷 동안 아래 부위에서 위의 '바라보는 곳' 부위로 올라간다 (개발자 "발끝부터 머리까지 가까이서 스캔")
        [Header("스캔 컷 (켜면 아래 부위 → 바라보는 곳으로 올라감)")]
        public bool bScan;
        [Tooltip("스캔을 시작하는 부위 (예: 발).")]
        public HumanBodyBones ScanFromBone = HumanBodyBones.LeftFoot;
        [Tooltip("시작 부위에서 바라보는 점을 옮긴다 (m, 보스 기준 오른쪽·위·앞).")]
        public Vector3 ScanFromOffset;

        [Header("기준 방향")]
        [Tooltip("켜면 좌우 각도 0°가 보스 정면이 아니라 '보스 → 이 피어의 플레이어' 방향이고, 컷이 시작될 때 정해 고정한다 — 보스가 돌아도 카메라가 따라 돌지 않는다. 멀리 있는 플레이어는 보스 정면 기준.")]
        public bool bPlayerSideBasis;
    }

    [Serializable]
    public sealed class FCinematicScreenConfig
    {
        [Tooltip("레터박스가 만드는 화면비 (가로 ÷ 세로). 화면이 이보다 넓으면 띠가 생기지 않는다.")]
        public float LetterboxAspect = 2.39f;
        [Tooltip("띠가 화면 밖에서 밀려 들어오는 시간(초).")]
        public float LetterboxInSeconds = 0.5f;
        [Tooltip("띠가 빠져나가는 시간(초).")]
        public float LetterboxOutSeconds = 0.5f;
    }

    [Serializable]
    public sealed class FBossIntroCameraConfig
    {
        public FBossIntroShot[] Shots = Array.Empty<FBossIntroShot>();

        [Header("복귀")]
        [Tooltip("컷씬이 끝났을 때(건너뛰기·재도전 포함) 플레이어 시점으로 돌아오는 시간(초). 복귀 컷이 이미 끝난 뒤라면 보이는 변화가 없다.")]
        public float ReleaseSeconds = 0.35f;

        [Header("멀리 있는 플레이어 (2인)")]
        [Tooltip("컷씬이 시작될 때 카메라가 보스에서 이 거리(m)보다 멀면 날아가지 않고 즉시 컷으로 넘어가고, 끝에도 즉시 컷으로 돌아온다.")]
        public float FarCutDistance = 20f;
        [Tooltip("멀리 있는 플레이어의 첫 컷이 출발하는 거리(m) — 첫 컷의 각도 그대로 이 거리에서 다가간다.")]
        public float FarStartDistance = 9f;

        [Header("벽")]
        [Tooltip("컷 자리가 벽·바닥·천장 너머면 이 반지름(m)의 공으로 보스 쪽에서 쓸어 막힌 곳 앞으로 당긴다. 0 = 끔.")]
        public float WallProbeRadius = 0.3f;

        [Header("화면")]
        public FCinematicScreenConfig Screen = new FCinematicScreenConfig();
    }

    [CreateAssetMenu(menuName = "ProjectEXO/Combat/Boss Intro Camera", fileName = "DA_BossIntroCamera_")]
    public sealed class BossIntroCameraData : ScriptableObject
    {
        public FBossIntroCameraConfig Config = new FBossIntroCameraConfig();
    }
}
