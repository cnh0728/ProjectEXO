using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public struct FIntroWideShot
    {
        [Tooltip("두 캐릭터 가운데(또는 나 혼자)에서 내 캐릭터 정면 방향으로 떨어진 거리(m).")]
        public float Distance;
        [Tooltip("발 기준 카메라 높이(m).")]
        public float Height;
        [Tooltip("발 기준 바라보는 높이(m).")]
        public float LookHeight;
        public float FieldOfView;
    }

    [Serializable]
    public struct FIntroCloseUp
    {
        [Tooltip("머리 뼈에서 캐릭터 정면 방향으로 떨어진 거리(m).")]
        public float Distance;
        [Tooltip("머리 뼈 기준 카메라·바라보는 점 높이 보정(m).")]
        public float HeightOffset;
        [Tooltip("얼굴을 화면 한쪽으로 보내는 카메라 좌우 회전(도). 내 얼굴은 왼쪽, 동료 얼굴은 오른쪽에 온다 (명세 6-8).")]
        public float ScreenYawDegrees;
        public float FieldOfView;
    }

    // UI 명세서 5장 다이얼로그·6장 사주 확인의 배치·시간·문구·카메라 (DEC-166). 좌표는 1920×1080 왼쪽 위 기준.
    [CreateAssetMenu(fileName = "DA_IntroUi", menuName = "ProjectEXO/UI/Intro UI")]
    public sealed class IntroUiData : ScriptableObject
    {
        [Header("흐름")]
        public IntroDialogueData Dialogue;
        [Tooltip("컷·세트·촛불·소리 (인트로 기획안). 비우면 예전처럼 플레이어를 비추는 넓은 구도 하나로 대사만 보인다.")]
        public IntroCutData Cuts;
        [Tooltip("이 체크포인트 번호까지에서 시작한 판만 도입을 보여 준다 (이어하기는 건너뜀).")]
        [Min(0)] public int MaxIntroCheckpointIndex;
        [Tooltip("로딩이 끝난 뒤 내 캐릭터·파티 상태를 기다리는 최대 시간(초). 넘으면 도입 없이 게임으로 간다.")]
        [Min(0f)] public float PlayerWaitSeconds = 5f;
        [Tooltip("두 화면의 캔버스 정렬 순서. HUD 위, 사망 화면(150)·로딩(160) 아래.")]
        public int SortingOrder = 120;
        [Tooltip("먼저 끝낸 플레이어에게 보이는 문구 (대화 끝, 준비 완료 공통).")]
        public string WaitingText = "동료를 기다리는 중";
        [Tooltip("ESC 스킵을 먼저 누른 사람의 스킵 안내 (기획안 8장). 다시 누르면 취소.")]
        public string SkipWaitingText = "동료를 기다리는 중";
        [Tooltip("도입 동안 HUD를 숨기는 컷씬 화면 설정. 화면비 1 = 레터박스 띠 없음.")]
        public FCinematicScreenConfig Screen = new FCinematicScreenConfig { LetterboxAspect = 1f, LetterboxInSeconds = 0f, LetterboxOutSeconds = 0f };

        [Header("다이얼로그 (명세 5장)")]
        public Rect BackgroundRect = new Rect(0f, 617f, 1920f, 463f);
        [Tooltip("아래로 갈수록 진해지는 그라데이션 (UI_Dialogue_BG).")]
        public Sprite BackgroundSprite;
        public Color BackgroundColor = new Color32(0x0B, 0x0A, 0x09, 0xE6);
        [Min(0f)] public float FadeInSeconds = 0.3f;
        [Tooltip("명세 89×39(가운데 정렬)는 세 글자만 들어가 같은 가운데에서 폭만 넓혔다.")]
        public Rect SpeakerRect = new Rect(660f, 728f, 600f, 39f);
        [Min(1f)] public float SpeakerFontSize = 30f;
        public Color SpeakerColor = new Color32(0xE8, 0xDF, 0xCC, 0xFF);
        public Rect DividerRect = new Rect(720f, 779f, 480f, 2f);
        public Sprite DividerSprite;
        public Color DividerColor = new Color32(0xE8, 0xDF, 0xCC, 0x8C);
        public Rect TextRect = new Rect(375f, 803f, 1170f, 140f);
        [Min(1f)] public float TextFontSize = 30f;
        public Color TextColor = new Color32(0xE8, 0xDF, 0xCC, 0xFF);
        public Rect SkipHintRect = new Rect(1669f, 982f, 194f, 64f);
        public string SkipKey = "ESC";
        public string SkipText = "스킵하기";
        public string[] AdvanceBindings = { "<Mouse>/leftButton", "<Keyboard>/space" };
        public string[] SkipBindings = { "<Keyboard>/escape" };
        [Tooltip("마지막 대사 뒤 연타가 사주 확인 버튼으로 넘어가지 않게 입력을 받지 않는 시간(초).")]
        [Min(0f)] public float EndInputGuardSeconds = 0.3f;

        [Header("사주 확인 (명세 6장) — 패널")]
        public Vector2 PanelSize = new Vector2(588f, 856f);
        public Vector2 MyPanelPosition = new Vector2(1068f, 112f);
        public Vector2 PartnerPanelPosition = new Vector2(264f, 112f);
        [Tooltip("패널 쪽 화면을 어둡게 덮는 가로 그라데이션 (패널 쪽이 진함). 피그마는 위치용이라 게임 화면 위 가독성을 위해 더했다.")]
        public Sprite ShadeSprite;
        [Min(0f)] public float ShadeWidth = 1150f;
        public Color ShadeColor = new Color32(0x0B, 0x0A, 0x09, 0xD9);
        [Tooltip("전환 중(카메라 이동) 패널을 숨기는 동안 그늘도 같이 걷히는 시간(초).")]
        [Min(0f)] public float ShadeFadeSeconds = 0.2f;

        [Header("사주 확인 — 제목·속성·주스킬")]
        public Rect TitleRect = new Rect(0f, 0f, 370f, 67f);
        [Min(1f)] public float TitleFontSize = 52f;
        public Color TitleColor = new Color32(0xE8, 0xDF, 0xCC, 0xFF);
        public string MyTitle = "내 사주";
        public string PartnerTitle = "상대 사주";
        public Rect ElementRect = new Rect(0f, 79f, 107f, 43f);
        public string ElementLabel = "속성";
        public Rect SkillRect = new Rect(143f, 79f, 227f, 43f);
        public string SkillLabel = "주스킬";
        [Min(1f)] public float InfoFontSize = 30f;
        public Color InfoLabelColor = new Color32(0x9C, 0x93, 0x85, 0xFF);

        [Header("사주 확인 — 명식 여덟 글자")]
        public Vector2 CellOrigin = new Vector2(0f, 158f);
        public Vector2 CellSize = new Vector2(120f, 112f);
        public Vector2 CellGap = new Vector2(36f, 36f);
        [Tooltip("글자 칸 테두리 (UI_Saju_Cell, 9분할 흰 선).")]
        public Sprite CellSprite;
        public Color CellFrameColor = new Color32(0xE8, 0xDF, 0xCC, 0x59);
        public Color CellFillColor = new Color32(0x0B, 0x0A, 0x09, 0x73);
        [Tooltip("일간 칸 테두리 굵기 배율 (9분할 pixelsPerUnitMultiplier — 작을수록 굵다).")]
        [Range(0.1f, 1f)] public float DayStemFrameScale = 0.4f;
        [Tooltip("일간 칸 테두리를 칸 밖으로 키우는 거리 (굵은 획이 한글 읽기를 덮지 않게).")]
        [Min(0f)] public float DayStemFrameOutset = 12f;
        [Min(1f)] public float HanjaFontSize = 64f;
        [Min(1f)] public float ReadingFontSize = 22f;
        [Tooltip("한글 읽기를 칸 오른쪽 아래에서 띄우는 거리.")]
        public Vector2 ReadingInset = new Vector2(8f, 4f);

        [Header("사주 확인 — 오행 배율 막대")]
        public Vector2 BarOrigin = new Vector2(0f, 454f);
        [Min(1f)] public float BarRowStep = 63f;
        [Min(1f)] public float BarRowHeight = 43f;
        [Min(0f)] public float BarX = 60f;
        public Vector2 BarSize = new Vector2(527f, 16f);
        [Min(1f)] public float BarHanjaFontSize = 30f;
        public Color BarTrackColor = new Color32(0xE8, 0xDF, 0xCC, 0x1F);
        [Tooltip("주스킬 막대 뒤 빛 (부드러운 9분할 스프라이트).")]
        public Sprite BarGlowSprite;
        [Min(0f)] public float GlowPadding = 16f;
        [Range(0f, 1f)] public float GlowAlpha = 0.75f;
        [Min(0f)] public float BarFillSeconds = 0.4f;

        [Header("사주 확인 — 버튼")]
        public Vector2 SwitchButtonPosition = new Vector2(0f, 794f);
        public Vector2 ReadyButtonPosition = new Vector2(310f, 794f);
        public string SwitchToPartnerLabel = "상대 사주 확인";
        public string SwitchToMineLabel = "내 사주 확인";
        public string ReadyLabel = "준비하기";
        [Tooltip("전환 버튼을 눌렀을 때 카메라가 다른 얼굴로 가는 시간(초). 이동 중 패널은 숨긴다.")]
        [Min(0f)] public float SwitchSeconds = 0.8f;

        [Header("카메라")]
        public FIntroWideShot DialogueShot = new FIntroWideShot { Distance = 4.2f, Height = 1.6f, LookHeight = 1.35f, FieldOfView = 40f };
        public FIntroCloseUp CloseUp = new FIntroCloseUp { Distance = 0.95f, HeightOffset = 0.02f, ScreenYawDegrees = 12f, FieldOfView = 34f };
        [Tooltip("다이얼로그 카메라에서 내 얼굴로 다가가는 시간(초). 명세에 값이 없어 전환과 같게 둔다.")]
        [Min(0f)] public float EnterSeconds = 0.8f;
        [Tooltip("도입이 끝나고 플레이어 시점으로 돌아가는 시간(초).")]
        [Min(0f)] public float ReleaseSeconds = 0.5f;
        [Tooltip("머리 뼈를 못 찾을 때 발 기준 머리 높이(m).")]
        [Min(0f)] public float FallbackHeadHeight = 1.6f;
    }
}
