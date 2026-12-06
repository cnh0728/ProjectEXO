using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    // UI 명세서 3-4 공통 부품: Button01, 확인 팝업, 키 안내. 글꼴은 TMP를 참조하는 화면 쪽이 넘긴다.
    [CreateAssetMenu(fileName = "DA_UiCommon", menuName = "ProjectEXO/UI/Common")]
    public sealed class UiCommonData : ScriptableObject
    {
        [Header("Button01")]
        [Tooltip("흰 붓 자국. 상태별 색은 아래 색을 곱해서 낸다.")]
        public Sprite ButtonSprite;
        public Vector2 ButtonSize = new Vector2(278f, 62f);
        [Min(1f)] public float ButtonFontSize = 30f;
        public Color ButtonNormalColor = new Color32(0x2B, 0x26, 0x26, 0xF2);
        [Tooltip("마우스 올림·키보드 선택. 낮춘 인주색.")]
        public Color ButtonHoverColor = new Color32(0x7A, 0x2E, 0x26, 0xFF);
        public Color ButtonPressedColor = new Color32(0x14, 0x12, 0x11, 0xFF);
        public Color ButtonDisabledColor = new Color32(0x3A, 0x37, 0x33, 0x73);
        public Color ButtonTextColor = new Color32(0xE8, 0xDF, 0xCC, 0xFF);
        public Color ButtonDisabledTextColor = new Color32(0x6A, 0x64, 0x5B, 0xFF);
        [Tooltip("상태 색이 바뀌는 시간(초).")]
        [Min(0f)] public float ButtonFadeSeconds = 0.08f;

        [Header("창 연출 (UI 명세서 3-4)")]
        [Tooltip("창·팝업이 열리고 닫히는 시간(초). ESC 메뉴는 이 시간 동안 왼쪽에서 미끄러져 들어온다.")]
        [Min(0f)] public float WindowFadeSeconds = 0.15f;

        [Header("확인 팝업")]
        public Sprite PopupSprite;
        public Vector2 PopupSize = new Vector2(720f, 340f);
        [Tooltip("인벤토리(10)·튜토리얼(11)·시작 화면(100)보다 위.")]
        public int PopupSortingOrder = 200;
        [Tooltip("팝업 뒤 화면을 덮는 색 (뒤의 버튼은 눌리지 않는다).")]
        public Color PopupDimColor = new Color32(0x00, 0x00, 0x00, 0xA0);
        public Color PopupTextColor = new Color32(0x2B, 0x26, 0x26, 0xFF);
        [Min(1f)] public float PopupFontSize = 34f;
        [Tooltip("문구 줄의 세로 위치 (팝업 위에서 아래로).")]
        [Min(0f)] public float PopupMessageTop = 70f;
        public Vector2 PopupButtonSize = new Vector2(220f, 58f);
        [Tooltip("두 버튼 사이 간격.")]
        [Min(0f)] public float PopupButtonGap = 48f;
        [Tooltip("버튼 아랫변과 팝업 아랫변 사이.")]
        [Min(0f)] public float PopupButtonBottom = 60f;
        public string ConfirmLabel = "확인";
        public string CancelLabel = "취소";

        [Header("키 안내 (키 아이콘 + 문구)")]
        public Sprite KeySprite;
        [Min(1f)] public float KeySize = 64f;
        public Color KeyColor = new Color32(0xE4, 0xE0, 0xD6, 0xFF);
        public Color KeyTextColor = new Color32(0x1B, 0x1A, 0x18, 0xFF);
        [Min(1f)] public float KeyFontSize = 22f;
        [Min(1f)] public float HintFontSize = 30f;
        public Color HintTextColor = new Color32(0xE8, 0xDF, 0xCC, 0xFF);
        [Min(0f)] public float HintGap = 12f;
    }
}
