using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    // UI 명세서 12 사망 · 13 전멸 · 14 보스 격파. 좌표는 1920×1080 피그마 왼쪽 위 기준.
    [CreateAssetMenu(fileName = "DA_DeathScreen", menuName = "ProjectEXO/UI/Death Screen Data")]
    public sealed class DeathScreenData : ScriptableObject
    {
        [Header("화면 덮개 (DTH_E01·WIP_E01·BDF_E01)")]
        public Color OverlayColor = new Color(0f, 0f, 0f, 0.6f);
        [Min(0f)] public float OverlayFadeSeconds = 1f;
        [Tooltip("사망·전멸·격파 화면 캔버스 순서. 인벤토리·메뉴 위, 확인 팝업(200) 아래.")]
        public int SortingOrder = 150;

        [Header("큰 문구 (잠식·전멸)")]
        public string DeathTitle = "잠식";
        public Vector2 DeathTitlePosition = new Vector2(849f, 351f);
        public string WipeTitle = "전멸";
        public Vector2 WipeTitlePosition = new Vector2(850f, 351f);
        public Vector2 TitleSize = new Vector2(221f, 145f);
        [Tooltip("상자 크기에 맞춰 줄어드는 최대 글자 크기.")]
        [Min(1f)] public float TitleFontSize = 120f;
        public Color TitleColor = new Color32(0xC8, 0x32, 0x2A, 0xFF);

        [Header("쓰러뜨린 적 (DTH_E03)")]
        [Tooltip("{0} = 적 표시 이름. 조사 \"에게\"는 고정 (12-4).")]
        public string KillerFormat = "{0}에게 정신이 잠식당했습니다.";
        [Tooltip("표시 이름이 비어 있는 적에게 쓰러졌을 때.")]
        public string UnknownKillerName = "적";
        public Vector2 KillerPosition = new Vector2(697f, 529f);
        public Vector2 KillerSize = new Vector2(525f, 44f);
        [Min(1f)] public float KillerFontSize = 32f;

        [Header("버튼 (DTH_E04·WIP_E03, Button01)")]
        public Vector2 ButtonPosition = new Vector2(821f, 746f);
        [Min(0f)] public float ButtonDelaySeconds = 1f;
        public string SpectateLabel = "동료 시점 확인하기";
        public string ReviveLabel = "부활하기";
        public string WaitingLabel = "동료를 기다리는 중";
        public string PartnerReadyText = "동료가 준비했습니다";
        public Vector2 PartnerReadyPosition = new Vector2(760f, 696f);
        public Vector2 PartnerReadySize = new Vector2(400f, 40f);
        [Min(1f)] public float PartnerReadyFontSize = 26f;
        public Color PartnerReadyColor = new Color32(0xE8, 0xDF, 0xCC, 0xFF);

        [Header("관전 (12-5)")]
        public string SpectateText = "동료 시점";
        public Vector2 SpectatePosition = new Vector2(810f, 24f);
        public Vector2 SpectateSize = new Vector2(300f, 48f);
        [Min(1f)] public float SpectateFontSize = 30f;
        public Color SpectateColor = new Color32(0xE8, 0xDF, 0xCC, 0xFF);

        [Header("동료 부활 게이지 (DEC-176)")]
        [Tooltip("쓰러진 사람 화면. {0} = 0~100.")]
        public string RevivedFormat = "동료가 깨우는 중 {0}%";
        [Tooltip("살리는 사람 화면. {0} = 0~100.")]
        public string ReviverFormat = "동료를 깨우는 중 {0}%";
        public Vector2 RevivePosition = new Vector2(710f, 640f);
        public Vector2 ReviveSize = new Vector2(500f, 44f);
        [Min(1f)] public float ReviveFontSize = 30f;
        public Color ReviveColor = new Color32(0xE8, 0xDF, 0xCC, 0xFF);

        [Header("보스 격파 (BDF)")]
        public string DefeatText = "퇴마 성공";
        public Vector2 DefeatPosition = new Vector2(724f, 411f);
        public Vector2 DefeatSize = new Vector2(472f, 145f);
        [Min(1f)] public float DefeatFontSize = 120f;
        public Color DefeatColor = Color.white;
        [Tooltip("나타나서 사라질 때까지 (14-5 \"3초 뒤 자동으로 사라짐\").")]
        [Min(0f)] public float DefeatSeconds = 3f;
        [Min(0f)] public float DefeatFadeSeconds = 0.5f;

        [Header("재도전 로딩 (13-5, 4단계 로딩 화면 전 임시 검은 화면)")]
        public Color LoadingColor = Color.black;
        [Tooltip("복귀한 뒤 검은 화면이 걷히는 시간. 덮는 시간은 DA_RespawnRules RestartFadeSeconds.")]
        [Min(0f)] public float LoadingRevealSeconds = 0.5f;
    }
}
