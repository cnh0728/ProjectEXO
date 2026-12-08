using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    // UI 명세서 8장 HUD. 좌표는 피그마 1920×1080 기준 왼쪽 위 원점(px). 글꼴은 TMP를 참조하는 CombatHud가 넘긴다.
    [CreateAssetMenu(fileName = "DA_Hud", menuName = "ProjectEXO/UI/Hud")]
    public sealed class HudData : ScriptableObject
    {
        [Header("게이지 공통 (8-4)")]
        [Tooltip("배경·채움·줄어든 구간에 쓰는 흰 단색 스프라이트.")]
        public Sprite GaugeSprite;
        [Tooltip("테두리 (흰색, 9분할). 비우면 테두리 없음.")]
        public Sprite GaugeFrameSprite;
        [Tooltip("줄어든 구간을 남기는 시간(초).")]
        [Min(0f)] public float LostHoldSeconds = 0.5f;
        [Tooltip("남긴 구간이 줄어드는 시간(초).")]
        [Min(0f)] public float LostDrainSeconds = 0.3f;
        [Tooltip("줄어든 구간 색 = 채움 색을 흰색 쪽으로 이만큼 섞은 옅은 색.")]
        [Range(0f, 1f)] public float LostLighten = 0.55f;
        public Color EmptyColor = new Color32(0x4A, 0x48, 0x45, 0xC8);
        public Color FrameColor = new Color32(0x14, 0x12, 0x11, 0xE6);
        public Color HealthColor = new Color32(0xB8, 0x4A, 0x4A, 0xFF);
        [Tooltip("기력·태세 게이지 색 (파랑).")]
        public Color StaminaColor = new Color32(0x4B, 0x8D, 0xBD, 0xFF);

        [Header("내 HP·기력 (E01·E02)")]
        public Vector2 HealthPosition = new Vector2(35f, 60f);
        public Vector2 HealthSize = new Vector2(620f, 36f);
        public Vector2 StaminaPosition = new Vector2(35f, 120f);
        public Vector2 StaminaSize = new Vector2(620f, 20f);
        [Tooltip("HP·기력을 한 판에 담는 테두리 (칸 자리는 투명, 색 그대로). 비우면 막대마다 GaugeFrameSprite를 쓴다.")]
        public Sprite PlayerFrameSprite;
        [Tooltip("통합 테두리의 왼쪽 위(px). 칸이 HealthPosition·StaminaPosition에 오도록 맞춘다.")]
        public Vector2 PlayerFramePosition;
        public Vector2 PlayerFrameSize;
        [Tooltip("이 비율 이하면 HP 테두리가 깜빡인다 (위험 상태).")]
        [Range(0f, 1f)] public float DangerRatio = 0.3f;
        public Color DangerFrameColor = new Color32(0xE0, 0x3A, 0x2E, 0xFF);
        [Tooltip("위험 상태 깜빡임 한 주기(초).")]
        [Min(0.05f)] public float DangerBlinkPeriod = 0.8f;
        [Tooltip("기력이 모자라 행동이 막혔을 때 기력 막대가 깜빡이는 시간(초).")]
        [Min(0f)] public float ShortBlinkSeconds = 0.3f;
        [Tooltip("그 시간 동안 깜빡이는 횟수.")]
        [Min(1)] public int ShortBlinkCount = 2;
        public Color ShortBlinkColor = new Color32(0xF2, 0xEC, 0xDC, 0xFF);

        [Header("일반몹 HP (E08)")]
        public Vector2 MobBarSize = new Vector2(280f, 16f);
        [Tooltip("머리 위 막대의 실제 폭(m). 막대는 적 위치의 월드 UI라 멀수록 작아진다. 높이는 MobBarSize 비율을 따른다.")]
        [Min(0.01f)] public float MobBarWorldWidth = 1.2f;
        [Tooltip("적 발밑에서 막대 아래쪽까지의 높이(m). 명세 TBD.")]
        public float MobHeadOffset = 2.1f;
        [Tooltip("이 거리(m)보다 먼 적은 막대를 숨긴다.")]
        public float MobMaxDistance = 40f;
        [Min(0)] public int MobBarInitialPool = 8;

        [Header("연계 표시 (E07)")]
        [Tooltip("원 지름(px). 초안 모양(DEC-164): 남은 시간 원 + 가운데 마름모 + 아래 글자.")]
        [Min(1f)] public float LinkMarkSize = 56f;
        [Min(1f)] public float LinkIconSize = 18f;
        [Min(1f)] public float LinkFontSize = 14f;
        [Tooltip("원 바탕(줄어든 자리) 색.")]
        public Color LinkTrackColor = new Color(1f, 1f, 1f, 0.18f);
        [Tooltip("내가 건 표식 색 (벚꽃색).")]
        public Color LinkMineColor = new Color(1f, 0.72f, 0.8f, 1f);
        [Tooltip("동료가 건 표식 색 (하늘색) — 내가 완성할 수 있는 표식.")]
        public Color LinkPartnerColor = new Color(0.55f, 0.86f, 0.95f, 1f);
        public string LinkMineText = "내 표식";
        public string LinkPartnerText = "동료 표식";
        [Tooltip("완성할 수 있는 쪽(동료가 건 표식) 화면에서만 켜지는 바깥 고리 색 (명세 E07).")]
        public Color LinkHighlightColor = new Color32(0xF4, 0xEA, 0xD0, 0xE6);
        [Tooltip("바깥 고리 크기 = 원 지름 × 이 값.")]
        [Min(1f)] public float LinkHighlightScale = 1.22f;
        [Min(1f)] public float LinkAppearScale = 1.35f;
        [Min(0f)] public float LinkAppearSeconds = 0.15f;
        [Tooltip("완성 시 이 배율까지 커지며 사라진다.")]
        [Min(1f)] public float LinkBurstScale = 1.8f;
        [Min(0f)] public float LinkBurstSeconds = 0.25f;
        [Min(0f)] public float LinkFadeSeconds = 0.25f;
        [Tooltip("표시가 사라질 때 남은 시간이 이보다 길면 완성으로 본다 (짧으면 시간 끝).")]
        [Min(0f)] public float LinkCompleteMinRemaining = 0.1f;

        [Header("알림 (E09)")]
        [Tooltip("알림 상자 (흰색, 9분할). 비우면 단색 사각형.")]
        public Sprite ToastSprite;
        public Vector2 ToastPosition = new Vector2(1406f, 595f);
        [Min(1f)] public float ToastWidth = 430f;
        [Min(1f)] public float ToastMinHeight = 68f;
        [Tooltip("글자 여백 (좌우, 위아래).")]
        public Vector2 ToastPadding = new Vector2(28f, 16f);
        [Min(0f)] public float ToastGap = 15f;
        [Min(1)] public int ToastMaxCount = 3;
        [Tooltip("최대 줄 수. 넘는 문구는 잘린다 (명세: 넘는 문구는 쓰지 않는다).")]
        [Min(1)] public int ToastMaxLines = 2;
        [Min(0f)] public float ToastSeconds = 3f;
        [Min(0f)] public float ToastFadeSeconds = 0.2f;
        [Min(1f)] public float ToastFontSize = 24f;
        public Color ToastBackColor = new Color32(0x0C, 0x0B, 0x0A, 0xC8);
        public Color ToastTextColor = Color.white;
        public Color ToastAlertColor = new Color32(0xE0, 0x4A, 0x3E, 0xFF);
        public string AllyDownText = "동료가 쓰러졌습니다.";
        [Tooltip("{0} = 아이템 이름, {1} = 을/를 (받침에 따라 자동).")]
        public string ItemPickupFormat = "{0}{1} 얻었습니다.";
        public string InventoryFullText = "인벤토리 슬롯이 꽉 찼습니다.";
        [Tooltip("{0} = 늘어난 뒤 장비 칸 수. 명세 표에는 없지만 유지 (2026-12-06 개발자 결정).")]
        public string SlotIncreasedFormat = "장착 칸 +1  (이제 {0}칸)";

        [Header("줍기 안내 (E10)")]
        public string PickupKey = "E";
        public string PickupLabel = "줍기";
        public Vector2 PickupSize = new Vector2(151f, 80f);
        public Color PickupBackColor = new Color32(0x14, 0x12, 0x11, 0xB4);
        [Tooltip("아이템 위치에서 안내 아래쪽까지의 높이(m).")]
        public float PickupHeightOffset = 0.5f;

        [Header("사망·전멸·보스 격파 (12~14장)")]
        [Tooltip("DA_DeathScreen.")]
        public DeathScreenData DeathScreen;
    }
}
