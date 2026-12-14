using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    public enum EEndingPose : byte
    {
        Stand,
        Walk,
        Reach,
    }

    public enum EEndingTransition : byte
    {
        CrossFade,
        ThroughColor,
    }

    // 장면 A 컷 하나: 카메라와 형제가 서는 자리. 좌표는 모두 EndingStage 프리팹 원점 기준(m)
    [Serializable]
    public struct FEndingStageCut
    {
        [Tooltip("카메라와 길이. 엔딩 무대 원점 기준(m).")]
        public FIntroCut Camera;
        [Tooltip("카메라가 형제와 같은 거리만큼 따라간다 (C02).")]
        public bool bFollow;
        public EEndingPose Pose;
        public Vector3 ElderFrom;
        public Vector3 ElderTo;
        [Tooltip("형이 보는 방향(도). 0 = 무대의 앞(+Z, 어좌 쪽).")]
        public float ElderYaw;
        public Vector3 YoungerFrom;
        public Vector3 YoungerTo;
        public float YoungerYaw;
        public AudioClip Sound;
        [Min(0f)] public float SoundDelay;
        [Range(0f, 1f)] public float SoundVolume;
    }

    [Serializable]
    public struct FEndingImage
    {
        [Tooltip("컷 ID (C06 등). DA_EndingDialogue의 Cut이 이 값을 가리킨다.")]
        public string Id;
        public Sprite Image;
        [Tooltip("확대 중심 (0~1, 왼쪽 아래가 0).")]
        public Vector2 Focus;
        [Min(1f)] public float EndScale;
        [Tooltip("EndScale까지 커지는 시간(초). 지나면 그대로 멈춰 있다.")]
        [Min(0f)] public float ZoomSeconds;
        [Tooltip("확대로 생긴 여유 안에서 왼쪽→오른쪽으로 훑는다 (C10).")]
        public bool bPanRight;
        [Tooltip("앞 그림에서 넘어오는 방식. 첫 그림은 장면 A의 흰 화면에서 나타나므로 쓰지 않는다.")]
        public EEndingTransition Transition;
        [Min(0f)] public float TransitionSeconds;
        [Tooltip("이 그림 동안 반복하는 배경 소리. 비우면 앞 소리가 사라진다.")]
        public AudioClip Ambience;
        [Range(0f, 1f)] public float AmbienceVolume;
        [Range(0f, 1f)] public float MusicVolume;
        [Tooltip("이 그림의 마지막 대사와 함께 한 번 나는 소리 (C09 굿 장단 한 소절).")]
        public AudioClip LastLineSound;
        [Range(0f, 1f)] public float LastLineVolume;
    }

    [Serializable]
    public struct FEndingCredit
    {
        [Tooltip("컷 ID (C01~C11). 그 컷이 나오는 동안 보인다.")]
        public string Cut;
        [Tooltip("맡은 일. 비우면 이름만 보인다.")]
        public string Role;
        public string Name;
    }

    [Serializable]
    public struct FEndingCreditStyle
    {
        [Tooltip("글자 뒤에 번지는 먹 그림. 밝은 그림 위에서도 글자가 읽히게 한다.")]
        public Sprite Ink;
        public Color InkColor;
        [Tooltip("먹이 글자 바깥으로 나오는 크기 (px, 1920×1080 기준).")]
        public Vector2 InkPadding;
        public Color TextColor;
        [Min(1f)] public float FontSize;
        [Tooltip("이름에 대한 맡은 일 글자 크기 비율.")]
        [Range(0.3f, 1f)] public float RoleScale;
        [Tooltip("화면 오른쪽·아래 끝에서 글자까지 거리 (px). 아래는 건너뛰기 안내(64px)보다 위, 나레이션 두 줄보다 아래.")]
        public Vector2 Margin;
        [Min(0f)] public float FadeInSeconds;
        [Min(0f)] public float FadeOutSeconds;
    }

    // 엔딩 기획안 3~7장 컷 구성 (DEC-205). 대사는 줄마다 컷 ID로 여기에 붙는다
    [CreateAssetMenu(fileName = "DA_EndingCuts", menuName = "ProjectEXO/UI/Ending Cuts")]
    public sealed class EndingCutData : ScriptableObject
    {
        public IntroDialogueData Dialogue;
        [Tooltip("엔딩 동안 HUD를 숨기는 컷씬 화면 설정. 화면비 1 = 레터박스 띠 없음.")]
        public FCinematicScreenConfig Screen = new FCinematicScreenConfig { LetterboxAspect = 1f, LetterboxInSeconds = 0f, LetterboxOutSeconds = 0f };

        [Header("장면 A: 근정전 (C01~C05)")]
        [Tooltip("형제 대역·빛·소리 프리팹 (EndingStage).")]
        public GameObject StagePrefab;
        [Tooltip("무대 원점의 월드 위치. 어좌 정면 바닥.")]
        public Vector3 StagePosition;
        [Tooltip("무대의 앞(+Z)이 어좌를 향하는 각도(도).")]
        public float StageYaw;
        public FEndingStageCut[] SceneA = Array.Empty<FEndingStageCut>();
        [Tooltip("걷기(Walk) 컷에서 형제가 서로 다르게 걷는 정도.")]
        public FEndingWalk Walk;
        [Tooltip("장면 A 동안 조명 세기 배율. 가로 = 진행(0~1).")]
        public AnimationCurve Brighten = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("하얀 전환 (C05 → C06)")]
        public Color WhiteColor = Color.white;
        [Min(0f)] public float WhiteInSeconds = 1.5f;
        [Min(0f)] public float WhiteHoldSeconds = 1f;
        [Min(0f)] public float WhiteOutSeconds = 1.5f;
        public AudioClip ReturnSound;
        [Range(0f, 1f)] public float ReturnVolume = 0.8f;

        [Header("장면 B~D: 이미지 (C06~C11)")]
        public FEndingImage[] Images = Array.Empty<FEndingImage>();
        [Tooltip("나레이션 글자 뒤에 까는 그라데이션. 비우면 DA_IntroUi의 대사창 배경을 그대로 쓴다.")]
        public Sprite TextShade;
        public Color TextShadeColor = Color.black;
        public Color FadeColor = Color.black;
        public AudioClip Music;
        [Tooltip("음악·배경 소리 크기가 그림마다 바뀌는 시간(초).")]
        [Min(0f)] public float AudioBlendSeconds = 1.5f;

        [Header("끝")]
        [Min(0f)] public float BoxFadeOutSeconds = 0.3f;
        [Tooltip("마지막 대사 뒤 그림만 보이는 시간(초).")]
        [Min(0f)] public float LastImageSeconds = 2f;
        [Min(0f)] public float EndFadeSeconds = 2f;
        [Tooltip("모두 ESC를 눌렀을 때 검게 덮이는 시간(초).")]
        [Min(0f)] public float SkipFadeSeconds = 0.8f;
        [Tooltip("타이틀이 나타나는 시간(초).")]
        [Min(0f)] public float TitleClearSeconds = 1f;

        [Header("크레딧 (컷마다 하나)")]
        public FEndingCredit[] Credits = Array.Empty<FEndingCredit>();
        public FEndingCreditStyle CreditStyle;

        [Header("장면 A 배경 소리")]
        public AudioClip HallAmbience;
        [Range(0f, 1f)] public float HallVolume = 0.4f;

        public float SceneASeconds
        {
            get
            {
                float Total = 0f;
                foreach (FEndingStageCut Cut in SceneA) Total += Cut.Camera.Seconds;
                return Total;
            }
        }

        public FEndingCredit CreditForCut(string Cut) => Array.Find(Credits, Each => Each.Cut == Cut);

        // -1이면 대사가 끝났다는 뜻이다
        public int ImageForLine(int Line)
        {
            FDialogueLine[] Lines = Dialogue != null ? Dialogue.Lines : null;
            if (Lines == null || Line < 0 || Line >= Lines.Length) return -1;
            return Array.FindIndex(Images, Each => Each.Id == Lines[Line].Cut);
        }

        public bool IsLastLineOfImage(int Line)
        {
            return ImageForLine(Line) >= 0 && ImageForLine(Line + 1) != ImageForLine(Line);
        }
    }
}
