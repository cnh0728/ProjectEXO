using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [CreateAssetMenu(fileName = "DA_StartFlowUi", menuName = "ProjectEXO/UI/Start Flow UI")]
    public sealed class StartFlowUiData : ScriptableObject
    {
        [Header("시작 화면 (UI 명세서 4장)")]
        public Sprite TitleBackground;
        [Tooltip("제목 로고. 비우면 로고 칸을 비운다.")]
        public Sprite Logo;
        [Tooltip("1920×1080 기준 로고 칸 (왼쪽 위 x, y, 폭, 높이). 그림 비율은 유지한다.")]
        public Rect LogoRect = new Rect(636f, 148f, 648f, 300f);
        [Min(0f)] public float LogoFadeInSeconds = 1f;
        [Tooltip("버튼 왼쪽 위 위치 (게임 시작·설정·게임 종료 순). 크기는 DA_UiCommon의 Button01.")]
        public Vector2[] ButtonPositions = { new Vector2(821f, 639f), new Vector2(821f, 725f), new Vector2(821f, 811f) };
        [Tooltip("게임 시작을 누른 뒤 시작 화면이 사라지는 시간(초).")]
        [Min(0f)] public float PlayFadeOutSeconds = 0.3f;
        [Tooltip("1920×1080 기준 상태 문구 칸 (연결 끊김 안내 등). 명세에 없어 버튼 아래에 둔다.")]
        public Rect StatusRect = new Rect(560f, 893f, 800f, 40f);

        [Header("로비·끝 화면 (DEC-189)")]
        [Tooltip("DA_LobbyUi. 비우면 로비·끝 화면은 씬에 만들어진 예전 모양 그대로다.")]
        public LobbyUiData Lobby;

        [Header("로딩 화면 (UI 명세서 7장)")]
        public Sprite LoadingBackground;
        public string LoadingText = "불러오는 중";
        [Tooltip("1920×1080 기준 문구 칸 (왼쪽 위 x, y, 폭, 높이).")]
        public Rect LoadingTextRect = new Rect(560f, 755f, 800f, 21f);
        [Min(1f)] public float LoadingFontSize = 21f;
        public Color LoadingTextColor = new Color32(0xEC, 0xE3, 0xCF, 0xFF);
        [Min(0)] public int DotCount = 3;
        [Tooltip("점이 하나씩 늘어나는 간격(초). 명세에 값이 없어 정한 값 (DEC-162 승인).")]
        [Min(0.05f)] public float DotStepSeconds = 0.4f;
        [Tooltip("1920×1080 기준 진행 막대 칸 (왼쪽 위 x, y, 폭, 높이).")]
        public Rect ProgressRect = new Rect(560f, 788f, 800f, 11f);
        public Color ProgressTrackColor = new Color32(0x00, 0x00, 0x00, 0x8C);
        public Color ProgressFillColor = new Color32(0xEC, 0xE3, 0xCF, 0xFF);
        [Tooltip("진행률이 늘 때 막대가 따라 채워지는 시간(초).")]
        [Min(0f)] public float ProgressFillSeconds = 0.2f;
        [Tooltip("로딩 화면을 최소한 이만큼은 보여 준다(초).")]
        [Min(0f)] public float MinLoadingSeconds = 0.5f;
        [Tooltip("진행률 가중치: 레벨 씬 로드.")]
        [Min(0f)] public float LevelWeight = 0.5f;
        [Tooltip("진행률 가중치: 아트 씬(Additive) 로드.")]
        [Min(0f)] public float ArtWeight = 0.4f;
        [Tooltip("진행률 가중치: 내 캐릭터 생성.")]
        [Min(0f)] public float SpawnWeight = 0.1f;
        [Tooltip("로딩 글귀(LoadingTips)를 보일지. 명세 7장에는 글귀가 없다.")]
        public bool bShowTips;
        [Tooltip("1920×1080 기준 글귀 칸. bShowTips일 때만 쓴다.")]
        public Rect TipRect = new Rect(360f, 840f, 1200f, 40f);
        [Tooltip("레벨이 준비된 뒤 내 캐릭터 생성을 기다리는 최대 시간(초). 넘으면 로딩 화면을 닫는다.")]
        [Min(0f)] public float SpawnWaitSeconds = 5f;
        [Tooltip("로딩 화면 캔버스 정렬 순서. 사망·재시작 화면(DeathScreen 150)보다 위.")]
        public int LoadingSortingOrder = 160;
    }
}
