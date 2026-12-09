using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public struct FIntroCut
    {
        [Tooltip("컷 ID (인트로 기획안 C01 등). 대사의 Cut이 이 값을 가리킨다.")]
        public string Id;
        [Tooltip("카메라 위치. 세트 프리팹 원점 기준(m).")]
        public Vector3 Position;
        [Tooltip("카메라가 보는 점. 세트 프리팹 원점 기준(m).")]
        public Vector3 LookAt;
        [Min(1f)] public float FieldOfView;
        [Tooltip("컷 동안 앞으로 다가가는 거리(m). 0 = 고정.")]
        [Min(0f)] public float PushDistance;
        [Tooltip("대사 없는 컷의 길이(초). 대사 컷은 대사가 넘어갈 때까지 멈춰 있고, 다가가기만 이 시간에 맞춘다.")]
        [Min(0f)] public float Seconds;
        [Tooltip("ESC 스킵 뒤에도 재생한다 (C09처럼 인트로를 닫는 컷).")]
        public bool bPlayAfterSkip;
        [Tooltip("이 컷에서 촛불이 크게 흔들리다 꺼지고 화면이 하얗게 번진다 (C09).")]
        public bool bCandlesOut;
    }

    // 인트로 기획안 3·4·7장 컷 구성. 대사(DA_IntroDialogue)는 줄마다 컷 ID로 여기에 붙는다.
    [CreateAssetMenu(fileName = "DA_IntroCuts", menuName = "ProjectEXO/UI/Intro Cuts")]
    public sealed class IntroCutData : ScriptableObject
    {
        [Header("세트")]
        [Tooltip("침전 세트 프리팹 (IntroStage가 붙어 있어야 한다). 인트로 동안만 게임 씬의 먼 곳에 만든다.")]
        public GameObject StagePrefab;
        [Tooltip("세트를 놓을 월드 위치. 플레이 구역과 겹치지 않는 곳.")]
        public Vector3 StagePosition = new Vector3(0f, -400f, 0f);

        [Header("컷")]
        [Tooltip("장면 A: 인게임 컷씬 (C01~C05).")]
        public FIntroCut[] SceneA = Array.Empty<FIntroCut>();
        [Tooltip("장면 D: 상궁의 당부 (C08~C09).")]
        public FIntroCut[] SceneD = Array.Empty<FIntroCut>();
        [Tooltip("사주 확인 얼굴에서 C08로 빠져나오는 연결 무빙(초).")]
        [Min(0f)] public float OutroLinkSeconds = 1f;

        [Header("끝 (C09)")]
        [Tooltip("C09 끝에서 화면이 하얗게 번지는 시간(초).")]
        [Min(0f)] public float WhiteFadeSeconds = 1f;
        [Tooltip("플레이어 시점으로 돌아간 뒤 하얀 화면이 걷히는 시간(초).")]
        [Min(0f)] public float WhiteClearSeconds = 0.6f;
        public Color FadeColor = Color.white;

        [Header("촛불")]
        [Tooltip("평소 흔들림 세기 (0.1 = 밝기 ±10%).")]
        [Range(0f, 1f)] public float FlickerAmount = 0.12f;
        [Min(0f)] public float FlickerSpeed = 6f;
        [Tooltip("C09 동안의 촛불 밝기 배율. 가로 = 컷 진행(0~1).")]
        public AnimationCurve CandleOutCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.35f, 1.4f), new Keyframe(0.55f, 0.5f), new Keyframe(0.7f, 1.1f), new Keyframe(0.85f, 0f), new Keyframe(1f, 0f));
        [Tooltip("C09 동안의 흔들림 세기 배율. 가로 = 컷 진행(0~1).")]
        public AnimationCurve CandleOutFlicker = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.4f, 4f), new Keyframe(0.85f, 4f), new Keyframe(1f, 0f));

        [Header("소리")]
        [Tooltip("침전 환경음 (먼 바람, 촛불). 장면 A~D 동안 반복.")]
        public AudioClip Ambience;
        [Range(0f, 1f)] public float AmbienceVolume = 0.6f;
        [Tooltip("정신세계로 들어가는 전환음. C09 하얀 번짐과 함께.")]
        public AudioClip EnterMindSound;
        [Range(0f, 1f)] public float EnterMindVolume = 0.8f;
    }
}
