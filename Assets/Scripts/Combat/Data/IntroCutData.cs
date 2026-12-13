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
        [Tooltip("컷 동안 앞으로 다가가는 거리(m). 0 = 고정, 음수 = 뒤로 물러남.")]
        public float PushDistance;
        [Tooltip("컷 동안 제자리에서 오른쪽으로 도는 각도(도). 음수 = 왼쪽.")]
        public float TurnDegrees;
        [Tooltip("대사 없는 컷의 길이(초). 대사 컷은 대사가 넘어갈 때까지 멈춰 있고, 다가가기만 이 시간에 맞춘다.")]
        [Min(0f)] public float Seconds;
        [Tooltip("ESC 스킵 뒤에도 재생한다 (C09처럼 인트로를 닫는 컷).")]
        public bool bPlayAfterSkip;
        [Tooltip("이 컷에서 촛불이 크게 흔들리다 꺼지고 화면이 검게 덮인다 (C09).")]
        public bool bCandlesOut;
    }

    [Serializable]
    public sealed class FIntroGazeConfig
    {
        [Tooltip("고개를 돌리는 데 걸리는 시간(초).")]
        [Min(0f)] public float TurnSeconds = 0.7f;
        [Tooltip("대사 컷 바로 앞의 대사 없는 컷에서, 끝나기 몇 초 전에 미리 상궁을 보는지. 대사 컷에는 형제가 안 보일 수 있어 고개 돌림을 앞 컷에서 보여 준다.")]
        [Min(0f)] public float LeadSeconds = 1.2f;
        [Tooltip("회전 중 목이 나눠 맡는 비율. 나머지는 머리가 맡는다.")]
        [Range(0f, 1f)] public float NeckShare = 0.4f;
        [Tooltip("끄덕일 때 숙이는 각도(도).")]
        [Range(0f, 40f)] public float NodDegrees = 18f;
        [Tooltip("한 번 끄덕이는 시간(초).")]
        [Min(0.1f)] public float NodSeconds = 0.6f;
        [Min(1)] public int NodCount = 2;
        [Tooltip("대사가 나온 뒤 끄덕이기까지의 시간(초).")]
        [Min(0f)] public float NodDelaySeconds = 0.9f;
        [Tooltip("다음 인물이 늦게 끄덕이는 시간(초). 둘이 똑같이 움직이지 않게 한다.")]
        [Min(0f)] public float NodStaggerSeconds = 0.25f;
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
        [Tooltip("장면 E: 정신세계, 어좌의 왕 (C10~C12). 위치는 게임 씬 IntroMindStage 기준(m). 비우면 장면 E를 건너뛴다.")]
        public FIntroCut[] SceneE = Array.Empty<FIntroCut>();

        [Header("시선·끄덕임 (장면 A·D)")]
        public FIntroGazeConfig Gaze = new FIntroGazeConfig();

        [Header("끝 (C09)")]
        [Tooltip("C09 끝에서 화면이 검게 덮이는 시간(초).")]
        [Min(0f)] public float WhiteFadeSeconds = 1f;
        [Tooltip("플레이어 시점으로 돌아간 뒤 검은 화면이 걷히는 시간(초).")]
        [Min(0f)] public float WhiteClearSeconds = 1f;
        public Color FadeColor = Color.black;

        [Header("장면 E (C10~C12)")]
        [Tooltip("검은 화면에서 C10이 나타나는 시간(초). C10 길이에 포함된다.")]
        [Min(0f)] public float MindFadeInSeconds = 1f;
        [Tooltip("컷 사이에 어두워졌다 밝아지는 시간(초). 절반은 앞 컷, 절반은 뒤 컷에 쓴다.")]
        [Min(0f)] public float MindCutFadeSeconds = 0.5f;
        [Tooltip("C12 끝이나 ESC 스킵에서 화면이 검게 덮이는 시간(초).")]
        [Min(0f)] public float MindFadeOutSeconds = 1f;
        [Tooltip("게임 화면이 밝아지기 전에 검은 화면으로 머무는 시간(초).")]
        [Min(0f)] public float MindBlackSeconds = 0.5f;

        [Header("촛불")]
        [Tooltip("평소 흔들림 세기 (0.1 = 밝기 ±10%).")]
        [Range(0f, 1f)] public float FlickerAmount = 0.12f;
        [Min(0f)] public float FlickerSpeed = 6f;
        [Tooltip("C09 동안의 촛불 밝기 배율. 가로 = 컷 진행(0~1).")]
        public AnimationCurve CandleOutCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.35f, 1.4f), new Keyframe(0.55f, 0.5f), new Keyframe(0.7f, 1.1f), new Keyframe(0.85f, 0f), new Keyframe(1f, 0f));
        [Tooltip("C09 동안의 흔들림 세기 배율. 가로 = 컷 진행(0~1).")]
        public AnimationCurve CandleOutFlicker = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.4f, 4f), new Keyframe(0.85f, 4f), new Keyframe(1f, 0f));

        [Header("소리")]
        [Tooltip("침전 환경음 (멀리서 우는 풀벌레). 장면 A~D 동안 반복.")]
        public AudioClip Ambience;
        [Range(0f, 1f)] public float AmbienceVolume = 1f;
        [Tooltip("촛불 타는 소리. 촛불 밝기 배율(CandleOutCurve)을 따라 함께 줄어든다.")]
        public AudioClip CandleSound;
        [Range(0f, 1f)] public float CandleVolume = 0.7f;
        [Tooltip("인트로가 시작될 때 두 소리가 0에서 커지는 시간(초). 끝날 때는 WhiteFadeSeconds를 따른다.")]
        [Min(0f)] public float AmbienceFadeInSeconds = 1.5f;
        [Tooltip("연결 끊김 등으로 세트가 먼저 지워질 때 두 소리가 줄어드는 시간(초).")]
        [Min(0f)] public float AbortFadeSeconds = 0.3f;
        [Tooltip("정신세계로 들어가는 전환음. C09 검은 페이드와 함께.")]
        public AudioClip EnterMindSound;
        [Range(0f, 1f)] public float EnterMindVolume = 0.8f;
        [Tooltip("멀리서 들리는 굿 소리(장구, 징). C10에서 시작해 마지막 페이드에서 끊긴다.")]
        public AudioClip GutSound;
        [Range(0f, 1f)] public float GutVolume = 0.5f;
        [Tooltip("마지막 컷이 끝날 때의 굿 소리 크기 배율.")]
        [Range(0f, 1f)] public float GutEndScale = 0.3f;
        [Tooltip("무당 방울 한 번. 마지막 검은 페이드가 시작될 때 (스킵해도 재생).")]
        public AudioClip BellSound;
        [Range(0f, 1f)] public float BellVolume = 0.8f;
    }
}
