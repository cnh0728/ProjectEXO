using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [CreateAssetMenu(fileName = "DA_LobbyUi", menuName = "ProjectEXO/UI/Lobby UI")]
    public sealed class LobbyUiData : ScriptableObject
    {
        [Header("바탕 (로비·끝·설정 패널 공통)")]
        public Sprite Background;
        public Color BackgroundColor = Color.white;
        [Tooltip("가장자리를 어둡게 덮는 그림. 비우면 덮지 않는다.")]
        public Sprite Vignette;
        public Color VignetteColor = Color.white;
        [Tooltip("제목 아래 구분선.")]
        public Sprite OrnamentLine;
        public Color OrnamentColor = new Color32(0x5A, 0x55, 0x52, 0xFF);
        public Vector2 OrnamentSize = new Vector2(520f, 2f);
        [Tooltip("구분선 가운데 마름모 색 (주사색).")]
        public Color AccentColor = new Color32(0xA3, 0x26, 0x26, 0xFF);
        [Min(0f)] public float AccentSize = 12f;
        [Tooltip("로비 열의 너비(1920×1080 기준). 두 갈래 묶음이 들어갈 만큼. 버튼은 Button01 크기.")]
        [Min(100f)] public float ColumnWidth = 960f;
        [Tooltip("명식(사주 입력·결과) 화면 바탕. 비우면 씬에 놓인 바탕 그대로다.")]
        public Sprite SajuBackdrop;
        public Color SajuBackdropColor = Color.white;

        [Header("로비 글자")]
        public string Eyebrow = "同 行";
        [Min(1f)] public float EyebrowFontSize = 22f;
        public Color EyebrowColor = new Color32(0x85, 0x80, 0x7A, 0xFF);
        public string Title = "동행을 청하라";
        [Min(1f)] public float TitleFontSize = 54f;
        public Color TitleColor = new Color32(0xD8, 0xD4, 0xCC, 0xFF);
        public string CodeLabel = "부적 글자";
        [Tooltip("방을 연 쪽에서 코드 이름 뒤에 붙는 안내.")]
        public string HostCodeHint = " — 동행에게 알려 주라";
        [Min(1f)] public float LabelFontSize = 20f;
        public Color LabelColor = new Color32(0x85, 0x80, 0x7A, 0xFF);
        [Min(1f)] public float StatusFontSize = 22f;
        public Color StatusColor = new Color32(0xA0, 0x9A, 0x93, 0xFF);

        [Header("부적 글자 칸 (참가 코드)")]
        public Sprite CodeCellSprite;
        public Color CodeCellFrameColor = new Color32(0x5A, 0x55, 0x52, 0xCC);
        public Color CodeCellBackColor = new Color32(0x15, 0x13, 0x13, 0xE6);
        public Vector2 CodeCellSize = new Vector2(68f, 82f);
        [Min(0f)] public float CodeCellGap = 14f;
        [Min(1f)] public float CodeFontSize = 42f;
        public Color CodeColor = new Color32(0xD8, 0xD4, 0xCC, 0xFF);

        [Header("입력칸 (상자 없이 밑줄)")]
        public Color InputTextColor = new Color32(0xD8, 0xD4, 0xCC, 0xFF);
        public Color InputPlaceholderColor = new Color32(0x8F, 0x8A, 0x84, 0xFF);
        public Color InputLineColor = new Color32(0x5A, 0x55, 0x52, 0xFF);
        [Min(0.5f)] public float InputLineThickness = 2f;
        [Min(1f)] public float InputFontSize = 30f;
        [Min(1f)] public float PlaceholderFontSize = 24f;
        public string NameLabel = "이름";
        public string NamePlaceholder = "비워 두면 자동으로 정한다";
        [Min(50f)] public float NameFieldWidth = 340f;
        [Tooltip("부적 글자 칸이 비었을 때 보이는 빈칸 표시. 입력 글자와 같은 간격으로 놓인다.")]
        public string JoinPlaceholder = "______";
        [Min(50f)] public float CodeFieldWidth = 240f;
        [Tooltip("부적 글자 입력의 글자 사이 간격(TMP characterSpacing).")]
        public float CodeCharacterSpacing = 30f;

        [Header("두 갈래 (굿판을 연다 / 굿판에 든다)")]
        [Tooltip("두 갈래 묶음 전체 크기. 버튼은 아래쪽에 맞춘다.")]
        public Vector2 ChoiceSize = new Vector2(960f, 270f);
        [Tooltip("가운데에서 각 갈래 중심까지 거리.")]
        [Min(0f)] public float ChoiceOffset = 250f;
        public string HostMark = "開";
        public string HostDesc = "새 굿판을 차리고\n부적 글자를 받는다";
        public string JoinMark = "入";
        public string JoinDesc = "받은 부적 글자를 적으라";
        public string OrMark = "或";
        [Min(1f)] public float MarkFontSize = 34f;
        [Min(1f)] public float DescFontSize = 20f;
        public Color MarkColor = new Color32(0x85, 0x80, 0x7A, 0xFF);
        public Color DescColor = new Color32(0xA0, 0x9A, 0x93, 0xFF);
        public Color ChoiceDividerColor = new Color32(0x3A, 0x36, 0x34, 0xFF);

        [Header("물러난다 (작은 글자 버튼)")]
        [Min(1f)] public float LeaveFontSize = 22f;
        public Color LeaveColor = new Color32(0x85, 0x80, 0x7A, 0xFF);
        public Color LeaveHoverColor = new Color32(0xD8, 0xD4, 0xCC, 0xFF);
        [Tooltip("물러난다 위 빈 간격.")]
        [Min(0f)] public float LeaveGap = 48f;

        [Header("로비 버튼")]
        public string HostLabel = "굿판을 연다";
        public string JoinLabel = "굿판에 든다";
        public string StartLabel = "굿을 올린다";
        public string LeaveLabel = "‹  물러난다";

        [Header("로비 상태 문구")]
        public string CreatingStatus = "굿판을 차리는 중…";
        public string JoiningStatus = "굿판으로 드는 중…";
        [Tooltip("{0} = 지금 모인 수, {1} = 시작에 필요한 수.")]
        public string WaitingFormat = "동행을 기다리는 중 ({0}/{1})";
        public string ReadyStatus = "두 박수가 모였다. 굿을 올릴 수 있다.";
        public string JoinedStatus = "굿판에 들었다. 판을 연 이가 굿을 올리길 기다린다…";
        [Tooltip("{0} = 오류 내용.")]
        public string FailedFormat = "부름이 닿지 않았다 — {0}";

        [Header("로비 명식 (DEC-192: 둘이 모인 뒤 각자 적는다)")]
        public string OwnSajuPendingStatus = "명식을 고해야 굿을 올릴 수 있다.";
        public string PartnerSajuPendingStatus = "동행이 명식을 고하는 중…";
        [Tooltip("{0} = 동행의 일주 두 글자 (오행 색).")]
        public string PartnerSajuFormat = "동행의 일주   {0}";
        [Min(1f)] public float PartnerSajuFontSize = 30f;
        public string SajuWriteLabel = "명식을 고하라";
        public string SajuRewriteLabel = "다시 고한다";

        [Header("끝 화면 (엔딩·연결 끊김)")]
        public Sprite EndingSeal;
        public Sprite DisconnectSeal;
        [Tooltip("도장 그림은 흰색 인주 결만 담고 색은 여기서 입힌다.")]
        public Color SealColor = new Color32(0x5A, 0x1E, 0x1B, 0xD9);
        public Vector2 SealSize = new Vector2(150f, 150f);
        [Min(1f)] public float EndTitleFontSize = 44f;
        [Min(1f)] public float EndBodyFontSize = 28f;
        public Color EndBodyColor = new Color32(0xC9, 0xC5, 0xBE, 0xFF);
        public string EndingTitle = "넋을 모셔 왔다";
        public string EndingBody = "두 사람의 길은 여기서 한 번 멈춘다.\n굿판을 거두고 처음 자리로 돌아간다.";
        public string DisconnectTitle = "굿판이 흩어졌다";
        public string DisconnectBody = "판을 연 이와의 인연이 끊어졌다.\n처음 자리로 돌아간다.";
        public string ReturnLabel = "돌아간다";
        [Tooltip("게임 밖에서 연결이 끊겨 시작 화면으로 돌아왔을 때 상태 문구.")]
        public string MainDisconnectedStatus = "동행과의 인연이 끊어졌다.";
    }
}
