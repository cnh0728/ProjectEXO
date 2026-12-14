using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FTutorialStep
    {
        [Tooltip("키 상자에 적을 글자. 여러 개면 한 줄에 나란히 놓고 설명은 그 아래 줄로 내린다.")]
        public string[] Keys = Array.Empty<string>();
        [TextArea(2, 4)] public string Description = "";
        [Tooltip("조건이 반만 맞거나 시도가 실패했을 때 대신 보여줄 문구 (예: 엄폐물 뒤에 섰지만 앉지 않음, 너무 일찍 피함). 비우면 안 바꾼다.")]
        [TextArea(1, 3)] public string PartialDescription = "";
        public ETutorialCondition Condition = ETutorialCondition.None;
        [Tooltip("몇 번 채워야 완료인지.")]
        [Min(1)] public int Target = 1;
        [Tooltip("이 요소가 가르치는 스킬. 내 주스킬과 같으면 주스킬 표시를 붙인다. None이면 표시 없음.")]
        public EPlayerSkill Skill = EPlayerSkill.None;
        [Tooltip("성공했을 때 체크 줄 문구. 비우면 공통 완료 문구. 실패가 쌓여 넘어갈 때는 공통 문구.")]
        public string SuccessText = "";
        [Tooltip("성공했을 때 한 번 더 재생할 성공 이펙트 (기획 3-7 강조 재생). None이면 없음.")]
        public EFeedbackCue SuccessCue = EFeedbackCue.None;
        [Tooltip("이 요소가 시작될 때 자동으로 장착할 무기 아이템 ID (활 = 11). 0이면 안 바꾼다. 갖고 있지 않으면 이 요소를 건너뛴다.")]
        [Min(0)] public int EquipItemId;
        [Tooltip("진행도 점으로 세지 않는 안내 (동료 대기, 금군 처치 등).")]
        public bool bExtra;
        [Tooltip("이 요소가 StepTimeoutSeconds 안에 안 끝나면 완료로 치고 넘어간다. 금군이나 동료 때문에 막힐 수 있는 요소에 켠다.")]
        public bool bAutoPass;
        [Tooltip("이 요소 동안 내 튜토리얼 금군이 하는 일 (호스트가 따른다).")]
        public FTutorialMobCue Mob = new FTutorialMobCue();
    }

    [Serializable]
    public sealed class FTutorialMobCue
    {
        public ETutorialMobAction Action = ETutorialMobAction.Hold;
        [Tooltip("Attack: 금군 공격 번호 (DA_Enemy_Mob01 Attacks 순서, 0 = A01 기본 베기, 3 = A04 돌진 베기).")]
        [Min(0)] public int AttackIndex;
        [Tooltip("Attack: 공격 시작 간격 (초).")]
        [Min(0.5f)] public float Interval = 3f;
        [Tooltip("Attack: 플레이어가 이보다 멀면 다가간다. KeepDistance: 플레이어와 이 거리를 둔다 (m).")]
        [Min(0f)] public float Distance = 2f;
        [Tooltip("이 요소에 오면 TUT03을 마친 것으로 본다 (동료 대기).")]
        public bool bCoopDone;
        [Tooltip("HP 하한을 풀어 처치할 수 있게 한다.")]
        public bool bKillable;
    }

    [Serializable]
    public sealed class FTutorialGroup
    {
        [Tooltip("기획 단계 ID (TUT01 등). 화면에는 나오지 않는다.")]
        public string Id = "";
        [Tooltip("창 맨 위에 보이는 단계 이름.")]
        public string Title = "";
        [Tooltip("요소 하나 = 진행도 점 하나.")]
        public FTutorialStep[] Steps = Array.Empty<FTutorialStep>();
        [Tooltip("전투 단계 (TUT03): 판정 완화·주스킬 줄을 켜고, 앞 단계 중 튜토리얼 금군을 때리면 이 단계로 건너뛴다.")]
        public bool bCombat;
    }

    [CreateAssetMenu(fileName = "DA_TutorialQuests", menuName = "ProjectEXO/UI/Tutorial Quests")]
    public sealed class TutorialQuestData : ScriptableObject
    {
        [Header("단계 (위에서부터 순서대로)")]
        public FTutorialGroup[] Groups = Array.Empty<FTutorialGroup>();

        [Header("시작·취소·건너뛰기")]
        [Tooltip("시작 시 활성 체크포인트가 이 값보다 크면(이어하기 등) 튜토리얼을 띄우지 않는다.")]
        [Min(0)] public int MaxStartCheckpointIndex = 0;
        [Tooltip("내 플레이어가 이 영역에 들어가면 첫 안내를 띄운다.")]
        public ETutorialArea StartArea = ETutorialArea.GateG01;
        [Tooltip("내 플레이어가 이 영역에 들어가면 남은 안내를 모두 완료 처리하고 닫는다.")]
        public ETutorialArea CancelArea = ETutorialArea.GateG02;
        [Tooltip("Input System 바인딩 경로. 안내가 떠 있을 때 길게 누르면 남은 안내를 모두 건너뛴다.")]
        public string SkipBinding = "<Keyboard>/f1";
        [Min(0.1f)] public float SkipHoldSeconds = 1f;
        [Tooltip("창 맨 아래 작은 글씨. SkipBinding을 바꾸면 같이 고친다. 비우면 안 보인다.")]
        public string SkipHintText = "F1 길게: 건너뛰기";

        [Header("체력 안내 (TUT00)")]
        [Tooltip("체력 안내를 보여 주는 시간 (초). 지나면 다음 안내로 넘어간다.")]
        [Min(0.5f)] public float HealthReadSeconds = 5f;
        [Tooltip("안내가 뜬 뒤 주머니 끈 시범을 시작하기까지 (초).")]
        [Min(0f)] public float HealthDemoDelay = 1.5f;
        [Tooltip("시범에서 끈을 줄여 두는 시간 (초). 실제 체력은 그대로다.")]
        [Min(0f)] public float HealthDemoSeconds = 1.5f;
        [Tooltip("시범에서 보이는 끈 길이 (비율).")]
        [Range(0f, 1f)] public float HealthDemoRatio = 0.5f;

        [Header("판정")]
        [Tooltip("방울 유인 완료: 내 튜토리얼 금군이 방울 친 자리에서 이 거리(m, 수평) 안에 오면.")]
        [Min(0.1f)] public float LureArriveDistance = 2.5f;
        [Tooltip("전투 단계 동안 내 튜토리얼 금군에게만 적용하는 판정 완화 (기획 6-5). 콤보 허용 구간은 대상 구분 없이 더한다.")]
        public FJudgementAssist Assist = new FJudgementAssist { LightComboGraceBonus = 0.4f, ParryWindowScale = 2f, PreciseDodgeWindowScale = 2f };
        [Tooltip("백어택 판정 각도 (도, 등 뒤 전체 각). 일반은 DA_PlayerCombat 90.")]
        [Range(0f, 360f)] public float BackAttackArcDegrees = 180f;
        [Tooltip("약점 적중 반경 (m, 가슴 뼈 기준). 보스 약점 0.3의 2배.")]
        [Min(0.05f)] public float WeakPointHitRadius = 0.6f;
        [Tooltip("특수 공격 실패가 이만큼 쌓이면 이펙트 없이 다음 요소로 넘어간다.")]
        [Min(1)] public int MaxFailures = 5;
        [Tooltip("bAutoPass 요소를 자동으로 넘기기까지 (초). 안내 창이 보이는 시간만 센다.")]
        [Min(5f)] public float StepTimeoutSeconds = 60f;
        [Tooltip("성공 이펙트를 다시 재생하기까지 (초).")]
        [Min(0f)] public float SuccessReplayDelay = 0.5f;

        [Header("튜토리얼 금군 (호스트)")]
        [Tooltip("TUT01 대기 자리: 엄폐물 영역에서 금군 정찰 A 지점 쪽으로 이 거리 (m, 기획 3-4). 방울 반경 15m 안이어야 한다.")]
        [Min(1f)] public float MobStartDistance = 10f;
        [Tooltip("방울 요소가 시작되기 이만큼(초) 전에 친 방울도 인정한다. 완료 표시 시간(CompleteHoldSeconds)보다 길어야 한다.")]
        [Min(0f)] public float BellEarlySeconds = 3f;
        [Tooltip("튜토리얼 금군이 플레이어에게 주는 피해 배율 (기획: 0).")]
        [Min(0f)] public float MobDamageScale = 0f;
        [Tooltip("처치 가능해지기 전 HP 하한 (최대 HP 비율).")]
        [Range(0f, 1f)] public float MobHealthFloor = 0.1f;
        [Tooltip("처치하면 반드시 떨어지는 아이템 수 (Z02 보장 드롭 횟수에 포함).")]
        [Min(0)] public int MobDropCount = 1;
        [Tooltip("이동 목표와 이만큼(m) 안이면 도착으로 본다. KeepDistance는 이 범위를 넘게 벗어날 때만 다시 자리를 잡는다.")]
        [Min(0.1f)] public float MobArriveDistance = 0.5f;
        [Tooltip("공격 전에 플레이어 쪽으로 이 각도(도) 안까지 돌아야 휘두른다.")]
        [Range(1f, 180f)] public float MobAttackFacingDegrees = 30f;
        [Tooltip("Attack: 이 시간(초) 동안 공격을 시작하지 못하면 플레이어 앞으로 옮긴다. 공격 간격(Interval)보다 길어야 한다.")]
        [Min(1f)] public float MobStuckSeconds = 8f;

        [Header("주스킬 표시")]
        [Tooltip("전투 단계 이름 아래 줄. {0} = 스킬 이름.")]
        public string PrimaryLabelFormat = "내 주스킬: {0}";
        [Tooltip("EPlayerSkill 순서 (None, 일반공격, 강공격, 반격, 회피공격, 원거리).")]
        public string[] SkillNames = { "", "일반공격", "강공격", "반격", "회피공격", "원거리 공격" };
        public string PrimaryTag = "주스킬";
        [TextArea(1, 3)] public string PrimaryNote = "내 주스킬입니다. 연계에 쓰면 태세가 더 많이 깎입니다";
        [Tooltip("사주 확인 화면의 주스킬 강조와 같은 노란색.")]
        public Color PrimaryColor = new Color32(0xF2, 0xC9, 0x4C, 0xFF);

        [Header("창 모양 (1920×1080 기준)")]
        [Tooltip("키 상자·모달 확인 버튼을 ESC 메뉴와 같은 모양으로 그린다 (DA_UiCommon).")]
        public UiCommonData UiCommon;
        [Tooltip("화면 왼쪽 가장자리에서 창까지 거리. 창은 화면 세로 가운데에 맞춘다.")]
        public float PanelLeft = 35f;
        public float PanelWidth = 420f;
        public Vector2 Padding = new Vector2(24f, 20f);
        [Tooltip("왼쪽 창·말풍선 바탕 (흰 스프라이트에 PanelColor를 곱한다). 좌우만 9-slice.")]
        public Sprite PanelSprite;
        public Color PanelColor = new Color32(0x50, 0x50, 0x50, 0xF2);
        public float TitleFontSize = 18f;
        public Color TitleColor = new Color32(0xDD, 0xDD, 0xDD, 0xFF);
        public float BodyFontSize = 22f;
        [Tooltip("설명 글을 굵게 (왼쪽 창·말풍선·보스 안내 창). 본명조·본고딕 가변 글꼴이 가장 가는 굵기로 들어가 있어 필요하다.")]
        public bool bBoldBody = true;
        public Color BodyColor = Color.white;
        public float KeyFontSize = 20f;
        public float KeyHeight = 48f;
        public Sprite DotFilled;
        public Sprite DotEmpty;
        public float DotSize = 13f;
        public Sprite CheckSprite;
        public Color CheckColor = new Color32(0x7E, 0xE0, 0x8A, 0xFF);

        [Header("인벤토리 안 말풍선 (TUT04)")]
        [Tooltip("인벤토리(정렬 10) 위에 그리는 정렬 순서.")]
        public int BubbleSortingOrder = 11;
        public float BubbleWidth = 400f;
        [Tooltip("가리키는 칸과 말풍선 사이 거리.")]
        public float BubbleGap = 14f;
        [Tooltip("가리킬 칸을 못 찾았을 때 화면 오른쪽 아래에서의 거리.")]
        public Vector2 BubbleFallbackOffset = new Vector2(40f, 120f);
        [Tooltip("스테이터스 안내처럼 화면 아래 가운데에 놓는 말풍선의 아래 여백 (피그마 TUT05-4).")]
        [Min(0f)] public float BubbleBottomOffset = 72f;
        public Color HighlightColor = new Color32(0xF2, 0xC9, 0x4C, 0xFF);
        public float HighlightThickness = 4f;
        [Tooltip("전투 중이라 장착·교체를 못 할 때 말풍선 문구.")]
        public string InventoryCombatText = "싸우는 중에는 장착할 수 없습니다";

        [Header("완료·마무리")]
        [Tooltip("요소 완료 때 체크 줄에 쓰는 문구.")]
        public string CompleteText = "완료";
        [Tooltip("체크 표시를 보여 주는 시간 (초, 실제 시간). 그 뒤 다음 안내로 바뀐다.")]
        [Min(0f)] public float CompleteHoldSeconds = 0.8f;
        [Tooltip("모든 단계를 마친 뒤 마지막 단계 이름 아래에 띄우는 문구.")]
        public string FinishText = "사냥을 시작하세요";
        [Min(0f)] public float FinishSeconds = 3f;

        [Header("보스 안내 창 (TUT06, DEC-197)")]
        [Tooltip("보스별 안내. 각자 정한 영역에 처음 들어갈 때 한 번 띄운다.")]
        public BossGuideData[] BossGuides = Array.Empty<BossGuideData>();
        [Tooltip("마지막 장의 버튼 문구. 누르면 닫힌다.")]
        public string ModalConfirmLabel = "확인";
        [Tooltip("마지막 장이 아닐 때의 버튼 문구. 누르면 다음 장으로 넘어간다.")]
        public string ModalNextLabel = "다음";
        [Tooltip("확인·다음 버튼과 같은 Input System 바인딩. Esc는 넣지 않는다 (습관적으로 눌러 안 읽고 닫히지 않게).")]
        public string[] ModalConfirmBindings = { "<Keyboard>/enter", "<Keyboard>/numpadEnter", "<Keyboard>/space", "<Gamepad>/buttonSouth" };
        public string[] ModalPreviousBindings = { "<Keyboard>/a", "<Keyboard>/leftArrow", "<Gamepad>/leftShoulder" };
        public string[] ModalNextBindings = { "<Keyboard>/d", "<Keyboard>/rightArrow", "<Gamepad>/rightShoulder" };
        [Tooltip("화살표 아래 키 상자 글자.")]
        public string ModalPreviousKey = "A";
        public string ModalNextKey = "D";
        [Tooltip("튜토리얼 말풍선(11) 위.")]
        public int ModalSortingOrder = 12;
        public Sprite ModalWindowSprite;
        public Vector2 ModalWindowSize = new Vector2(1240f, 912f);
        [Tooltip("창 위 끝에서 제목까지 (금줄 아래).")]
        public float ModalTopPadding = 44f;
        [Tooltip("제목·머리띠·그림·점·본문·버튼 사이 간격.")]
        public float ModalGap = 12f;
        public float ModalTextWidth = 1080f;
        public Color ModalDimColor = new Color(0f, 0f, 0f, 0.5f);
        [Tooltip("창 그림의 바탕색과 같은 값. 창 그림이 비었을 때 쓰고, 글자 대비 검사 기준이 된다.")]
        public Color ModalColor = new Color32(0x0E, 0x0D, 0x0C, 0xFF);
        public float ModalTitleFontSize = 36f;
        public Color ModalTitleColor = Color.white;
        public Sprite ModalTagSprite;
        public Vector2 ModalTagSize = new Vector2(398f, 56f);
        public float ModalTagFontSize = 26f;
        [Tooltip("설명 그림을 두르는 액자 (9분할).")]
        public Sprite ModalFrameSprite;
        [Tooltip("그림 바깥으로 나오는 액자 두께.")]
        public float ModalFrameThickness = 14f;
        public Vector2 ModalImageSize = new Vector2(800f, 450f);
        [Tooltip("장수 점 사이 간격. 점 그림·크기는 왼쪽 창과 같다.")]
        public float ModalDotGap = 10f;
        public float ModalBodyFontSize = 24f;
        public Color ModalBodyColor = Color.white;
        [Tooltip("본문 줄 사이 간격 (TMP lineSpacing, em 1/100).")]
        public float ModalBodyLineSpacing = 30f;
        [Tooltip("본문 칸 높이 (3줄 기준). 장을 넘겨도 버튼 자리가 움직이지 않는다.")]
        public float ModalBodyHeight = 112f;
        public Vector2 ModalButtonSize = new Vector2(278f, 62f);
        public float ModalButtonFontSize = 38f;
        [Tooltip("오른쪽을 가리키는 화살표. 왼쪽은 뒤집어 쓴다.")]
        public Sprite ModalArrowSprite;
        public Vector2 ModalArrowSize = new Vector2(50f, 80f);
        [Tooltip("창 가운데에서 화살표까지 가로 거리.")]
        public float ModalArrowOffset = 500f;
        public Color ModalArrowColor = new Color(1f, 1f, 1f, 0.8f);
        public Color ModalArrowHoverColor = Color.white;
        public Color ModalArrowDisabledColor = new Color(1f, 1f, 1f, 0.15f);
        public float ModalKeySize = 40f;

        [Header("첫 연계 안내 (TUT06)")]
        [Tooltip("보스(BossHealthBarSource)에 연계 표시가 처음 생길 때 튜토리얼 창에 한 번 띄운다.")]
        public string CoopHintTitle = "협동 연계";
        [Tooltip("표시를 내가 만들었을 때.")]
        public string CoopHintMakerText = "동료가 표시를 이어받을 차례입니다";
        [Tooltip("동료가 표시를 만들었을 때.")]
        public string CoopHintPartnerText = "동료가 만든 표시를 특수 공격으로 이어받으세요";
        [Min(0.5f)] public float CoopHintSeconds = 3f;

        [Header("동료 깨우기 안내 (DEC-176)")]
        [Tooltip("살아 있는 내 화면에서 동료가 처음 쓰러질 때 튜토리얼 창에 한 번 띄운다.")]
        public string ReviveHintTitle = "동료 깨우기";
        [Tooltip("{0} = 부활 반경(m), {1} = 머무는 시간(초). 값은 DA_RespawnRules.")]
        public string ReviveHintFormat = "쓰러진 동료 곁 {0}m 안에 {1}초 머물면 동료가 일어납니다";
        [Min(0.5f)] public float ReviveHintSeconds = 5f;

        [Header("소리 (비우면 소리 없음)")]
        [Tooltip("새 단계(그룹)가 시작될 때.")]
        public AudioClip AppearClip;
        [Range(0f, 1f)] public float AppearVolume = 0.6f;
        public AudioClip CompleteClip;
        [Range(0f, 1f)] public float CompleteVolume = 0.85f;
    }
}
