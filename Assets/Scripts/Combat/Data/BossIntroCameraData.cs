using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// [2026-11-18 추가] DEC-073: 진입 컷씬의 카메라 컷 하나. 카메라는 보스의 한 부위(<see cref="Bone"/>)를 바라보고,
    /// 위치는 "보스 정면 기준 각도 + 거리"로 정한다 (보스 정면 = 0°, 얼굴이 보이는 쪽).
    /// 컷 안에서 거리·화각이 시작 값에서 끝 값으로 천천히 바뀐다(느린 접근·후퇴).
    /// </summary>
    [Serializable]
    public sealed class FBossIntroShot
    {
        /// <summary>편집용 메모 (동작에 쓰지 않는다).</summary>
        public string Note;
        public FBossIntroShotTiming Timing = new FBossIntroShotTiming();
        /// <summary>켜면 이 컷은 보스를 찍지 않고 플레이어 시점으로 돌아간다 (전환 시간 동안 섞는다). 아래 구도 값은 쓰지 않는다.</summary>
        public bool bReturnToPlayer;

        [Header("바라보는 곳")]
        /// <summary>바라보는 부위. 본 이름이 아니라 Humanoid 부위로 찾는다 (모델이 바뀌어도 그대로).</summary>
        public HumanBodyBones Bone = HumanBodyBones.Head;
        /// <summary>부위에서 바라보는 점을 옮긴다 (m, 보스 기준 오른쪽·위·앞).</summary>
        public Vector3 LookOffset;
        /// <summary>부위가 움직일 때 바라보는 점이 따라가는 빠르기. 0 = 컷이 시작될 때의 위치에 고정 (관절이 화면 안에서 움직이는 것이 보인다).</summary>
        public float TrackSharpness;

        [Header("카메라 위치 (바라보는 점 기준)")]
        /// <summary>좌우 각도(도). 0 = 보스 정면, 양수 = 보스의 오른쪽, 180 = 등 뒤.</summary>
        public float YawDegrees;
        /// <summary>높이 각도(도). 양수 = 위에서 내려다봄, 음수 = 아래에서 올려다봄.</summary>
        public float PitchDegrees;
        public float StartDistance = 2f;
        public float EndDistance = 2f;

        [Header("화각 (도)")]
        public float StartFieldOfView = 40f;
        public float EndFieldOfView = 40f;

        // [2026-11-18 추가] DEC-074: 숄더 컷 — 플레이어 어깨 너머로 보스를 본다 (플레이어가 화면 왼쪽, 보스가 가운데).
        // 켜면 위의 좌우·높이 각도는 쓰지 않고, 거리(Start → End)는 "플레이어 뒤로 떨어진 거리"가 된다 (줄이면 천천히 다가간다).
        [Header("숄더 컷 (켜면 플레이어 어깨 너머)")]
        [Tooltip("켜면 카메라를 이 피어의 플레이어 뒤에 두고 위의 '바라보는 곳'을 본다. 멀리 있는 플레이어(2인)는 보스 정면에 서 있다고 보고 같은 구도를 만든다.")]
        public bool bPlayerShoulder;
        [Tooltip("플레이어 오른쪽으로 옮기는 거리(m) — 양수면 플레이어가 화면 왼쪽에 온다.")]
        public float ShoulderSide = 0.55f;
        [Tooltip("플레이어 발 기준 카메라 높이(m).")]
        public float ShoulderHeight = 1.5f;

        // [2026-11-18 추가] DEC-075 보완: 스캔 컷 — 바라보는 점이 컷 동안 아래 부위에서 위의 '바라보는 곳' 부위로 올라간다 (개발자 "발끝부터 머리까지 가까이서 스캔")
        [Header("스캔 컷 (켜면 아래 부위 → 바라보는 곳으로 올라감)")]
        public bool bScan;
        [Tooltip("스캔을 시작하는 부위 (예: 발).")]
        public HumanBodyBones ScanFromBone = HumanBodyBones.LeftFoot;
        [Tooltip("시작 부위에서 바라보는 점을 옮긴다 (m, 보스 기준 오른쪽·위·앞).")]
        public Vector3 ScanFromOffset;
    }

    /// <summary>[2026-11-18 추가] DEC-073: 컷씬 화면(레터박스) 수치. HUD 숨김은 레터박스와 같이 켜지고 꺼진다.</summary>
    [Serializable]
    public sealed class FCinematicScreenConfig
    {
        /// <summary>레터박스가 만드는 화면비 (가로 ÷ 세로). 화면이 이보다 넓으면 띠가 생기지 않는다.</summary>
        public float LetterboxAspect = 2.39f;
        /// <summary>띠가 화면 밖에서 밀려 들어오는 시간(초).</summary>
        public float LetterboxInSeconds = 0.5f;
        /// <summary>띠가 빠져나가는 시간(초).</summary>
        public float LetterboxOutSeconds = 0.5f;
    }

    /// <summary>[2026-11-18 추가] DEC-073: 진입 컷씬 카메라·화면 수치. 값은 데이터 에셋(BossIntroCameraData)에 있다.</summary>
    [Serializable]
    public sealed class FBossIntroCameraConfig
    {
        public FBossIntroShot[] Shots = Array.Empty<FBossIntroShot>();

        [Header("복귀")]
        /// <summary>컷씬이 끝났을 때(건너뛰기·재도전 포함) 플레이어 시점으로 돌아오는 시간(초). 복귀 컷이 이미 끝난 뒤라면 보이는 변화가 없다.</summary>
        public float ReleaseSeconds = 0.35f;

        [Header("멀리 있는 플레이어 (2인)")]
        /// <summary>컷씬이 시작될 때 카메라가 보스에서 이 거리(m)보다 멀면 날아가지 않고 즉시 컷으로 넘어가고, 끝에도 즉시 컷으로 돌아온다.</summary>
        public float FarCutDistance = 20f;
        /// <summary>멀리 있는 플레이어의 첫 컷이 출발하는 거리(m) — 첫 컷의 각도 그대로 이 거리에서 다가간다.</summary>
        public float FarStartDistance = 9f;

        [Header("화면")]
        public FCinematicScreenConfig Screen = new FCinematicScreenConfig();
    }

    /// <summary>
    /// [2026-11-18 추가] DEC-073: 진입 컷씬 카메라 데이터 (ScriptableObject). 에셋: Assets/Data/Combat/DA_BossIntroCamera_*.asset.
    /// 보스 프리팹의 BossIntroCameraDirector가 참조한다. 컷을 전부 지우면 카메라는 플레이어 시점 그대로다(레터박스·HUD 숨김만 남는다).
    /// 값은 전부 [임시] — Enemy_MiniBoss01.md §6.9.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectEXO/Combat/Boss Intro Camera", fileName = "DA_BossIntroCamera_")]
    public sealed class BossIntroCameraData : ScriptableObject
    {
        public FBossIntroCameraConfig Config = new FBossIntroCameraConfig();
    }
}
