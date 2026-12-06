using System.Collections.Generic;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    // UI 명세서 8장 HUD. 플레이어 연결은 CombatHud.Binding, 알림·줍기 안내는 CombatHud.Notices.
    [DisallowMultipleComponent]
    public sealed partial class CombatHud : MonoBehaviour
    {
        [Header("데이터 (UI 명세서 8장)")]
        [Tooltip("HUD 위치·크기·색·시간·문구 (DA_Hud).")]
        [SerializeField] private HudData Data;
        [Tooltip("키 칸 모양 (DA_UiCommon). 줍기 안내의 E 키에 쓴다.")]
        [SerializeField] private UiCommonData UiCommon;
        [Tooltip("알림·줍기 안내 글꼴 (본명조 KR_Serif SDF).")]
        [SerializeField] private TMP_FontAsset TextFont;

        [Header("레이아웃 (1920×1080 기준 px)")]
        [SerializeField] private Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
        [SerializeField] private Color TextColor = new Color(0.95f, 0.95f, 0.95f, 1f);

        [Header("동료 머리 위 이름표")]
        [SerializeField] private Vector2 NameplateSize = new Vector2(140f, 22f);
        [SerializeField] private float NameplateFontSize = 14f;
        [SerializeField] private float PartnerHeadOffset = 2.05f;
        [SerializeField] private float NameplateMaxDistance = 40f;
        [SerializeField] private Color NameplateBackgroundColor = new Color(0f, 0f, 0f, 0.45f);

        [Header("활 조준점")]
        [SerializeField] private float CrosshairDotSize = 4f;
        [SerializeField] private Color CrosshairColor = new Color(1f, 1f, 1f, 0.9f);
        [SerializeField] private float CrosshairRingDiameter = 40f;
        [SerializeField] private float CrosshairRingThickness = 2f;
        [SerializeField] private Color CrosshairRingColor = new Color(1f, 1f, 1f, 0.75f);
        [SerializeField] private Color CrosshairChargeColor = new Color(1f, 1f, 1f, 0.3f);

        [Header("락온 표시")]
        [SerializeField] private float LockOnDotSize = 6f;
        [SerializeField] private Color LockOnDotColor = new Color(1f, 1f, 1f, 0.95f);
        [SerializeField] private float LockOnRingDiameter = 22f;
        [SerializeField] private Color LockOnRingColor = new Color(1f, 1f, 1f, 0.6f);
        [Tooltip("대상이 바뀔 때 원이 이 배율에서 1배로 줄어든다.")]
        [SerializeField, Min(1f)] private float LockOnPopScale = 1.4f;
        [SerializeField, Min(0f)] private float LockOnPopSeconds = 0.12f;

        [Tooltip("연계 표식·건너뛰기 표시 글꼴. 한글이 들어 있는 TMP 폰트(KR_Sans SDF).")]
        [SerializeField] private TMP_FontAsset MarkFont;

        [Header("컷씬 레터박스")]
        [SerializeField] private int LetterboxSortingOrder = 100;
        private LetterboxLayer Letterbox;

        [Header("컷씬 건너뛰기 동의 표시 (오른쪽 아래)")]
        [SerializeField] private int SkipVoteSortingOrder = 101;
        [SerializeField] private string SkipVoteText = "건너뛰기";
        [SerializeField] private float SkipVoteFontSize = 22f;
        [SerializeField] private float SkipVoteSlotSize = 30f;
        [SerializeField] private float SkipVoteSlotGap = 8f;
        [Tooltip("화면 오른쪽 아래 모서리에서 떨어진 거리(px, 1920×1080 기준).")]
        [SerializeField] private Vector2 SkipVoteMargin = new Vector2(48f, 36f);
        [SerializeField] private Color SkipVoteBoxColor = new Color(1f, 1f, 1f, 0.85f);
        [SerializeField] private Color SkipVoteCheckColor = new Color(0.55f, 0.95f, 0.6f, 1f);
        private SkipVoteIndicator SkipVotes;

        private Canvas RootCanvas;
        private Canvas WorldMarkerCanvas;
        private AimCrosshair Crosshair;
        private LockOnMarker LockOnIndicator;
        private CoopMarkIndicator MarkIndicator;
        private UiGauge HealthGauge;
        private UiGauge StaminaGauge;
        private Image PlayerFrame;
        private EnemyHealthBarLayer EnemyLayer;
        private WorldNameplate PartnerNameplate;
        private HudToastStack Toasts;
        private HudPickupPrompt PickupPrompt;
        private NetworkPlayer LastGaugeOwner;
        private Camera ViewCamera;

        private static float Now => Time.unscaledTime;

        private void Awake()
        {
            if (!HudWidgets.bHasTmpResources)
            {
                Debug.LogWarning($"{nameof(CombatHud)}: TMP Essential Resources가 없어 글자 없이 게이지만 그립니다. Window > TextMeshPro > Import TMP Essential Resources 를 실행하세요.", this);
            }

            EnsureData();
            EnsureBuilt();
        }

        private void OnEnable()
        {
            SubscribeNotices();
            SubscribeDeath();
        }

        private void OnDisable()
        {
            UnsubscribeNotices();
            UnsubscribeDeath();
        }

        private void OnDestroy()
        {
            ClearBindings();
        }

        private void EnsureData()
        {
            if (Data == null)
            {
                Debug.LogError($"[{nameof(CombatHud)}] HudData(DA_Hud)가 비어 기본값으로 그린다.", this);
                Data = ScriptableObject.CreateInstance<HudData>();
            }

            if (UiCommon == null)
            {
                Debug.LogError($"[{nameof(CombatHud)}] UiCommonData(DA_UiCommon)가 비어 기본값으로 그린다.", this);
                UiCommon = ScriptableObject.CreateInstance<UiCommonData>();
            }

            if (Data.DeathScreen == null)
            {
                Debug.LogError($"[{nameof(CombatHud)}] DA_Hud의 DeathScreen(DA_DeathScreen)이 비어 기본값으로 그린다.", this);
                Data.DeathScreen = ScriptableObject.CreateInstance<DeathScreenData>();
            }
        }

        private void EnsureBuilt()
        {
            if (RootCanvas != null && WorldMarkerCanvas != null && EnemyLayer != null && PartnerNameplate != null && Crosshair != null && LockOnIndicator != null
                && MarkIndicator != null && Toasts != null && PickupPrompt != null && Letterbox != null && Letterbox.bIsValid && SkipVotes != null && SkipVotes.bIsValid
                && DeathView != null && DeathView.bIsValid)
            {
                return;
            }

            for (int I = transform.childCount - 1; I >= 0; I--)
            {
                Destroy(transform.GetChild(I).gameObject);
            }

            Build();
            SetOnline(false);
        }

        private void Build()
        {
            EnsureData();
            RootCanvas = HudWidgets.CreateOverlayCanvas(transform, "CombatHudCanvas", ReferenceResolution, 0);
            RectTransform CanvasRect = (RectTransform)RootCanvas.transform;

            Vector2 TopLeft = new Vector2(0f, 1f);
            bool bSharedFrame = Data.PlayerFrameSprite != null;
            HealthGauge = new UiGauge(CanvasRect, "HealthGauge", TopLeft, TopLeft, FigmaTopLeft(Data.HealthPosition), Data.HealthSize, Data.HealthColor, Data, !bSharedFrame);
            StaminaGauge = new UiGauge(CanvasRect, "StaminaGauge", TopLeft, TopLeft, FigmaTopLeft(Data.StaminaPosition), Data.StaminaSize, Data.StaminaColor, Data, !bSharedFrame);
            PlayerFrame = null;
            if (bSharedFrame)
            {
                RectTransform FrameRect = HudWidgets.CreateRect(CanvasRect, "PlayerFrame", TopLeft, TopLeft, TopLeft, FigmaTopLeft(Data.PlayerFramePosition), Data.PlayerFrameSize);
                PlayerFrame = HudWidgets.AddImage(FrameRect, Color.white);
                PlayerFrame.sprite = Data.PlayerFrameSprite;
                HealthGauge.UseFrame(PlayerFrame);
            }

            RectTransform WorldMarkerRect = HudWidgets.CreateStretchRect(CanvasRect, "WorldMarkers");
            WorldMarkerCanvas = WorldMarkerRect.gameObject.AddComponent<Canvas>();
            EnemyLayer = new EnemyHealthBarLayer(WorldMarkerRect, Data);
            PartnerNameplate = new WorldNameplate(WorldMarkerRect, NameplateSize, NameplateFontSize, TextColor, NameplateBackgroundColor);
            LockOnIndicator = new LockOnMarker(WorldMarkerRect, AimCrosshair.GetRingSprite(CrosshairRingThickness, CrosshairRingDiameter),
                LockOnDotSize, LockOnDotColor, LockOnRingDiameter, LockOnRingColor, LockOnPopScale, LockOnPopSeconds);
            MarkIndicator = new CoopMarkIndicator(WorldMarkerRect, Data, AimCrosshair.GetRingSprite(CrosshairRingThickness, CrosshairRingDiameter), MarkFont);
            PickupPrompt = new HudPickupPrompt(WorldMarkerRect, Data, UiCommon, TextFont);
            Crosshair = new AimCrosshair(CanvasRect, CrosshairDotSize, CrosshairColor, CrosshairRingDiameter, CrosshairRingThickness, CrosshairRingColor, CrosshairChargeColor);
            Toasts = new HudToastStack(CanvasRect, Data, TextFont);
            Letterbox = new LetterboxLayer(transform, LetterboxSortingOrder);
            SkipVotes = new SkipVoteIndicator(transform, ReferenceResolution, SkipVoteSortingOrder, MarkFont, SkipVoteText, SkipVoteFontSize,
                SkipVoteSlotSize, SkipVoteSlotGap, SkipVoteMargin, SkipVoteBoxColor, SkipVoteCheckColor, TextColor);
            BuildDeathScreens();
        }

        // Figma (left, top) in px -> anchoredPosition for a top-left anchored rect.
        private static Vector2 FigmaTopLeft(Vector2 Figma)
        {
            return new Vector2(Figma.x, -Figma.y);
        }

        private void Update()
        {
            EnsureBuilt();

            Letterbox.Tick(Mathf.Min(Time.unscaledDeltaTime, Time.maximumDeltaTime), Screen.height > 0 ? (float)Screen.width / Screen.height : 0f);
            SkipVotes.Tick();
            TickNotices();

            NetworkManager Manager = NetworkManager.Singleton;
            bool bOnline = Manager != null && Manager.IsListening && Manager.SpawnManager != null;
            if (!bOnline)
            {
                ClearBindings();
                SetOnline(false);
                HideDeathScreens();
                return;
            }

            if (CinematicScreen.bActive)
            {
                SetOnline(false);
                BindPlayers(Manager.SpawnManager);
                TickDeathScreens(true);
                return;
            }

            SetOnline(true);
            BindPlayers(Manager.SpawnManager);
            TickDeathScreens(false);
            UpdatePlayerGauges();
            UpdatePartnerDeath();
            PlayerCombatController LocalCombat = Local != null ? Local.CombatController : null;
            bool bCharging = LocalCombat != null && LocalCombat.CurrentState == EPlayerActionState.Charging;
            Crosshair.Tick(LocalCombat != null && LocalCombat.bIsAiming, bCharging ? LocalCombat.ChargeRatio : 1f);

            if (ViewCamera == null)
            {
                ViewCamera = Camera.main;
            }

            EnemyLayer.Tick(ViewCamera, Now);
            PartnerNameplate.Tick(ViewCamera, Partner != null ? Partner.transform : null, PartnerHeadOffset, NameplateMaxDistance);
            LockOnTarget LockedTarget = LocalCombat != null && LocalCombat.LockOn != null ? LocalCombat.LockOn.Current : null;
            LockOnIndicator.Tick(ViewCamera, LockedTarget, Time.unscaledDeltaTime);
            MarkIndicator.Tick(ViewCamera, FindMarkedBoss(), Manager.LocalClientId, Now);
            PickupPrompt.Tick(ViewCamera, Local != null && Local.NearbyPickup != null ? Local.NearbyPickup.transform : null);
        }

        // Link marks are shown on bosses only (spec 8-4, developer decision); mobs keep their marks off screen.
        private static NetworkEnemy FindMarkedBoss()
        {
            List<NetworkEnemy> Registry = NetworkEnemy.Registry;
            for (int I = 0; I < Registry.Count; I++)
            {
                NetworkEnemy Candidate = Registry[I];
                if (Candidate != null && Candidate.bHasMark && Candidate.TryGetComponent(out BossHealthBarSource _))
                {
                    return Candidate;
                }
            }

            return null;
        }

        private void SetOnline(bool bOnline)
        {
            if (RootCanvas.enabled != bOnline)
            {
                RootCanvas.enabled = bOnline;
            }

            if (WorldMarkerCanvas.enabled != bOnline)
            {
                WorldMarkerCanvas.enabled = bOnline;
            }

            if (!bOnline)
            {
                EnemyLayer.HideAll();
                PartnerNameplate.SetVisible(false);
                LockOnIndicator.SetVisible(false);
                MarkIndicator.Hide();
                PickupPrompt.SetVisible(false);
            }
        }

        private void UpdatePlayerGauges()
        {
            NetworkPlayer Owner = GaugeOwner;
            bool bHasOwner = Owner != null && Owner.CombatController != null;
            HealthGauge.SetActive(bHasOwner);
            StaminaGauge.SetActive(bHasOwner);
            if (PlayerFrame != null && PlayerFrame.gameObject.activeSelf != bHasOwner) PlayerFrame.gameObject.SetActive(bHasOwner);
            if (!bHasOwner)
            {
                return;
            }

            if (Owner != LastGaugeOwner)
            {
                // 관전으로 바꿀 때 내 HP에서 동료 HP로 줄어드는 구간을 그리지 않는다.
                LastGaugeOwner = Owner;
                HealthGauge.ResetRatio(HealthRatioOf(Owner));
                StaminaGauge.ResetRatio(Owner.StaminaRatio);
            }

            float HealthRatio = HealthRatioOf(Owner);
            HealthGauge.SetRatio(HealthRatio, Now);
            HealthGauge.SetDanger(HealthRatio > 0f && HealthRatio <= Data.DangerRatio);
            HealthGauge.Tick(Now);
            StaminaGauge.SetRatio(Owner.StaminaRatio, Now);
            StaminaGauge.Tick(Now);
        }

        private static float HealthRatioOf(NetworkPlayer Player)
        {
            float Max = Player.CombatController.CombatConfig.MaxHealth;
            return Max > 0f ? Mathf.Clamp01(Player.Health.Value / Max) : 0f;
        }
    }
}
