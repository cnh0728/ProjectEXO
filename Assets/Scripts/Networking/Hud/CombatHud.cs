using System.Collections.Generic;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking.Hud
{
    [DisallowMultipleComponent]
    public sealed class CombatHud : MonoBehaviour
    {
        [Header("레이아웃 (1920×1080 기준 px)")]
        [SerializeField] private Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
        [SerializeField] private Vector2 TopLeftMargin = new Vector2(24f, 24f);
        [SerializeField] private float PlayerBarWidth = 360f;
        [SerializeField] private float NicknameHeight = 22f;
        [SerializeField] private float HealthBarHeight = 22f;
        [SerializeField] private float StaminaBarHeight = 12f;
        [SerializeField] private float BarSpacing = 6f;
        [SerializeField] private float PartnerSpacing = 14f;
        [SerializeField] private float PartnerBarWidth = 300f;
        [SerializeField] private float PartnerNicknameHeight = 18f;
        [SerializeField] private float PartnerBarHeight = 14f;
        [SerializeField] private float NicknameFontSize = 16f;
        [SerializeField] private float PlayerFontSize = 14f;
        [SerializeField] private float SmallFontSize = 11f;

        [Header("색상")]
        [SerializeField] private Color HealthColor = new Color32(0xB8, 0x4A, 0x4A, 0xFF);
        [SerializeField] private Color StaminaColor = new Color32(0x4B, 0x8D, 0xBD, 0xFF);
        [SerializeField] private Color PartnerHealthColor = new Color32(0xB8, 0x4A, 0x4A, 0xD9);
        [SerializeField] private Color BackgroundColor = new Color(0f, 0f, 0f, 0.55f);
        [SerializeField] private Color DeadColor = new Color(0.45f, 0.45f, 0.45f, 1f);
        [SerializeField] private Color TextColor = new Color(0.95f, 0.95f, 0.95f, 1f);

        [Header("적 HP 바")]
        [SerializeField] private Vector2 EnemyBarSize = new Vector2(110f, 8f);
        [SerializeField] private Color EnemyHealthColor = new Color32(0xC4, 0x44, 0x3A, 0xFF);
        [SerializeField] private float EnemyHeadOffset = 2.1f;
        [SerializeField] private float EnemyMaxDistance = 40f;
        [SerializeField] private int EnemyBarInitialPool = 8;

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

        [Header("연계 표식 (화면 하단 고정)")]
        [Tooltip("화면 아래 가운데에서 표식 표시 중심까지의 높이(px). 보스 게이지가 들어올 자리를 비워 둔다.")]
        [SerializeField] private float MarkBottomOffset = 170f;
        [SerializeField] private float MarkDiameter = 56f;
        [SerializeField] private float MarkIconSize = 18f;
        [SerializeField] private float MarkFontSize = 14f;
        [Tooltip("표식 글자 폰트. 한글이 들어 있는 TMP 폰트(KR_Sans SDF)를 넣는다. 비우면 TMP 기본 폰트(한글 없음 → 네모로 보임).")]
        [SerializeField] private TMP_FontAsset MarkFont;
        [Tooltip("표식이 붙은 적을 찾는 최대 거리(m). 락온 대상이 표식을 가지고 있으면 거리와 무관하게 그 적을 보여 준다.")]
        [SerializeField] private float MarkMaxDistance = 30f;
        [SerializeField] private Color MarkTrackColor = new Color(1f, 1f, 1f, 0.18f);
        [SerializeField] private Color MarkMineColor = new Color(1f, 0.72f, 0.8f, 1f);
        [SerializeField] private Color MarkPartnerColor = new Color(0.55f, 0.86f, 0.95f, 1f);
        [SerializeField] private string MarkMineText = "내 표식";
        [SerializeField] private string MarkPartnerText = "동료 표식";
        [SerializeField, Min(1f)] private float MarkPopScale = 1.35f;
        [SerializeField, Min(0f)] private float MarkPopSeconds = 0.15f;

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
        private TextMeshProUGUI NicknameLabel;
        private TextMeshProUGUI PartnerNicknameLabel;
        private HudGauge HealthGauge;
        private HudGauge StaminaGauge;
        private HudGauge PartnerGauge;
        private EnemyHealthBarLayer EnemyLayer;
        private WorldNameplate PartnerNameplate;
        private Camera ViewCamera;

        private NetworkPlayer Local;
        private NetworkPlayer Partner;
        private NetworkVariable<FixedString64Bytes> SubscribedLocalNickname;
        private NetworkVariable<FixedString64Bytes> SubscribedPartnerNickname;

        private void Awake()
        {
            if (!HudWidgets.bHasTmpResources)
            {
                Debug.LogWarning($"{nameof(CombatHud)}: TMP Essential Resources가 없어 닉네임·숫자 라벨 없이 게이지만 그립니다. Window > TextMeshPro > Import TMP Essential Resources 를 실행하세요.", this);
            }

            EnsureBuilt();
        }

        private void OnDestroy()
        {
            UnsubscribeNickname(ref SubscribedLocalNickname, OnLocalNicknameChanged);
            UnsubscribeNickname(ref SubscribedPartnerNickname, OnPartnerNicknameChanged);
        }

        private void EnsureBuilt()
        {
            if (RootCanvas != null && WorldMarkerCanvas != null && EnemyLayer != null && PartnerNameplate != null && Crosshair != null && LockOnIndicator != null
                && MarkIndicator != null && Letterbox != null && Letterbox.bIsValid && SkipVotes != null && SkipVotes.bIsValid)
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
            RootCanvas = HudWidgets.CreateOverlayCanvas(transform, "CombatHudCanvas", ReferenceResolution, 0);
            RectTransform CanvasRect = (RectTransform)RootCanvas.transform;

            float Y = -TopLeftMargin.y;
            NicknameLabel = HudWidgets.CreateTopLeftLabel(CanvasRect, "Nickname", new Vector2(TopLeftMargin.x, Y), new Vector2(PlayerBarWidth, NicknameHeight), NicknameFontSize, TextColor);
            Y -= NicknameHeight;

            HealthGauge = new HudGauge(CanvasRect, "HealthGauge", new Vector2(TopLeftMargin.x, Y), new Vector2(PlayerBarWidth, HealthBarHeight),
                HealthColor, BackgroundColor, DeadColor, TextColor, PlayerFontSize, "HP");
            Y -= HealthBarHeight + BarSpacing;

            StaminaGauge = new HudGauge(CanvasRect, "StaminaGauge", new Vector2(TopLeftMargin.x, Y), new Vector2(PlayerBarWidth, StaminaBarHeight),
                StaminaColor, BackgroundColor, DeadColor, TextColor, SmallFontSize, null);
            Y -= StaminaBarHeight + PartnerSpacing;

            PartnerNicknameLabel = HudWidgets.CreateTopLeftLabel(CanvasRect, "PartnerNickname", new Vector2(TopLeftMargin.x, Y), new Vector2(PartnerBarWidth, PartnerNicknameHeight), PlayerFontSize, TextColor);
            Y -= PartnerNicknameHeight;

            PartnerGauge = new HudGauge(CanvasRect, "PartnerGauge", new Vector2(TopLeftMargin.x, Y), new Vector2(PartnerBarWidth, PartnerBarHeight),
                PartnerHealthColor, BackgroundColor, DeadColor, TextColor, SmallFontSize, "ALLY");

            RectTransform WorldMarkerRect = HudWidgets.CreateStretchRect(CanvasRect, "WorldMarkers");
            WorldMarkerCanvas = WorldMarkerRect.gameObject.AddComponent<Canvas>();
            EnemyLayer = new EnemyHealthBarLayer(WorldMarkerRect, EnemyBarSize, EnemyHealthColor, BackgroundColor, EnemyBarInitialPool);
            PartnerNameplate = new WorldNameplate(WorldMarkerRect, NameplateSize, NameplateFontSize, TextColor, NameplateBackgroundColor);
            LockOnIndicator = new LockOnMarker(WorldMarkerRect, AimCrosshair.GetRingSprite(CrosshairRingThickness, CrosshairRingDiameter),
                LockOnDotSize, LockOnDotColor, LockOnRingDiameter, LockOnRingColor, LockOnPopScale, LockOnPopSeconds);
            Crosshair = new AimCrosshair(CanvasRect, CrosshairDotSize, CrosshairColor, CrosshairRingDiameter, CrosshairRingThickness, CrosshairRingColor, CrosshairChargeColor);
            MarkIndicator = new CoopMarkIndicator(CanvasRect, AimCrosshair.GetRingSprite(CrosshairRingThickness, CrosshairRingDiameter), MarkBottomOffset, MarkDiameter, MarkIconSize, MarkFontSize, MarkFont,
                MarkTrackColor, MarkMineColor, MarkPartnerColor, MarkMineText, MarkPartnerText, MarkPopScale, MarkPopSeconds);
            Letterbox = new LetterboxLayer(transform, LetterboxSortingOrder);
            SkipVotes = new SkipVoteIndicator(transform, ReferenceResolution, SkipVoteSortingOrder, MarkFont, SkipVoteText, SkipVoteFontSize,
                SkipVoteSlotSize, SkipVoteSlotGap, SkipVoteMargin, SkipVoteBoxColor, SkipVoteCheckColor, TextColor);
        }

        private void Update()
        {
            EnsureBuilt();

            Letterbox.Tick(Mathf.Min(Time.unscaledDeltaTime, Time.maximumDeltaTime), Screen.height > 0 ? (float)Screen.width / Screen.height : 0f);
            SkipVotes.Tick();

            NetworkManager Manager = NetworkManager.Singleton;
            bool bOnline = Manager != null && Manager.IsListening && Manager.SpawnManager != null;
            if (!bOnline)
            {
                ClearBindings();
                SetOnline(false);
                return;
            }

            if (CinematicScreen.bActive)
            {
                SetOnline(false);
                BindPlayers(Manager.SpawnManager);
                return;
            }

            SetOnline(true);
            BindPlayers(Manager.SpawnManager);
            UpdatePlayerGauges();
            UpdatePartnerGauge();
            PlayerCombatController LocalCombat = Local != null ? Local.CombatController : null;
            bool bCharging = LocalCombat != null && LocalCombat.CurrentState == EPlayerActionState.Charging;
            Crosshair.Tick(LocalCombat != null && LocalCombat.bIsAiming, bCharging ? LocalCombat.ChargeRatio : 1f);

            if (ViewCamera == null)
            {
                ViewCamera = Camera.main;
            }

            EnemyLayer.Tick(ViewCamera, EnemyHeadOffset, EnemyMaxDistance);
            PartnerNameplate.Tick(ViewCamera, Partner != null ? Partner.transform : null, PartnerHeadOffset, NameplateMaxDistance);
            LockOnTarget LockedTarget = LocalCombat != null && LocalCombat.LockOn != null ? LocalCombat.LockOn.Current : null;
            LockOnIndicator.Tick(ViewCamera, LockedTarget, Time.unscaledDeltaTime);
            MarkIndicator.Tick(FindMarkedEnemy(LockedTarget), Manager.LocalClientId, Time.unscaledDeltaTime);
        }

        private NetworkEnemy FindMarkedEnemy(LockOnTarget LockedTarget)
        {
            if (LockedTarget != null && LockedTarget.TryGetComponent(out NetworkEnemy Locked) && Locked.bHasMark)
            {
                return Locked;
            }

            if (Local == null)
            {
                return null;
            }

            Vector3 From = Local.transform.position;
            float BestSqr = MarkMaxDistance * MarkMaxDistance;
            NetworkEnemy Best = null;
            List<NetworkEnemy> Registry = NetworkEnemy.Registry;
            for (int I = 0; I < Registry.Count; I++)
            {
                NetworkEnemy Candidate = Registry[I];
                if (Candidate == null || !Candidate.bHasMark)
                {
                    continue;
                }

                float Sqr = (Candidate.transform.position - From).sqrMagnitude;
                if (Sqr <= BestSqr)
                {
                    BestSqr = Sqr;
                    Best = Candidate;
                }
            }

            return Best;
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
                MarkIndicator.SetVisible(false);
            }
        }

        private void ClearBindings()
        {
            if (Local != null || SubscribedLocalNickname != null)
            {
                Local = null;
                UnsubscribeNickname(ref SubscribedLocalNickname, OnLocalNicknameChanged);
            }

            if (Partner != null || SubscribedPartnerNickname != null)
            {
                Partner = null;
                UnsubscribeNickname(ref SubscribedPartnerNickname, OnPartnerNicknameChanged);
            }
        }

        private void BindPlayers(NetworkSpawnManager SpawnManager)
        {
            if (!IsValidLocal(Local))
            {
                NetworkPlayer NewLocal = FindLocalPlayer(SpawnManager);
                if (NewLocal != Local || (NewLocal == null && SubscribedLocalNickname != null))
                {
                    if (Local != null || SubscribedLocalNickname != null)
                    {
                        Debug.Log($"[{nameof(CombatHud)}] 로컬 플레이어 해제 (디스폰 또는 소유권 불일치)", this);
                    }

                    Local = NewLocal;
                    RebindNickname(ref SubscribedLocalNickname, Local, OnLocalNicknameChanged, NicknameLabel, null);
                    if (Local != null)
                    {
                        Debug.Log($"[{nameof(CombatHud)}] 로컬 플레이어 바인딩: clientId={Local.OwnerClientId}, slot={Local.Slot}, nick={Local.Nickname.Value}, isOwner={Local.IsOwner}, isHost={Local.IsHost}, localClientId={SpawnManager.NetworkManager.LocalClientId}", this);
                    }
                }
            }

            if (Partner != null && !IsValidPartner(Partner, Local))
            {
                Debug.Log($"[{nameof(CombatHud)}] 동료 해제: clientId={Partner.OwnerClientId}, slot={Partner.Slot} (디스폰 또는 소유권 불일치)", this);
                Partner = null;
                RebindNickname(ref SubscribedPartnerNickname, null, OnPartnerNicknameChanged, PartnerNicknameLabel, PartnerNameplate);
            }
            else if (Partner == null && SubscribedPartnerNickname != null)
            {
                RebindNickname(ref SubscribedPartnerNickname, null, OnPartnerNicknameChanged, PartnerNicknameLabel, PartnerNameplate);
            }

            if (Partner == null && Local != null)
            {
                IReadOnlyList<NetworkObject> Players = SpawnManager.PlayerObjects;
                for (int I = 0; I < Players.Count; I++)
                {
                    NetworkObject Candidate = Players[I];
                    if (Candidate != null && Candidate.TryGetComponent(out NetworkPlayer Other) && IsValidPartner(Other, Local))
                    {
                        Partner = Other;
                        RebindNickname(ref SubscribedPartnerNickname, Partner, OnPartnerNicknameChanged, PartnerNicknameLabel, PartnerNameplate);
                        Debug.Log($"[{nameof(CombatHud)}] 동료 바인딩: clientId={Partner.OwnerClientId}, slot={Partner.Slot}, nick={Partner.Nickname.Value}, isOwner={Partner.IsOwner}", this);
                        break;
                    }
                }
            }
        }

        private static NetworkPlayer FindLocalPlayer(NetworkSpawnManager SpawnManager)
        {
            NetworkObject LocalObject = SpawnManager.GetLocalPlayerObject();
            if (LocalObject != null && LocalObject.IsLocalPlayer && LocalObject.TryGetComponent(out NetworkPlayer FromLookup) && IsValidLocal(FromLookup))
            {
                return FromLookup;
            }

            IReadOnlyList<NetworkObject> Players = SpawnManager.PlayerObjects;
            for (int I = 0; I < Players.Count; I++)
            {
                NetworkObject Candidate = Players[I];
                if (Candidate != null && Candidate.IsLocalPlayer && Candidate.TryGetComponent(out NetworkPlayer Player) && IsValidLocal(Player))
                {
                    return Player;
                }
            }

            return null;
        }

        private static bool IsValidLocal(NetworkPlayer Player)
        {
            return Player != null && Player.IsSpawned && Player.IsOwner;
        }

        private static bool IsValidPartner(NetworkPlayer Player, NetworkPlayer LocalPlayer)
        {
            return Player != null && Player.IsSpawned && !Player.IsOwner && Player != LocalPlayer;
        }

        private void UpdatePlayerGauges()
        {
            bool bHasLocal = Local != null && Local.CombatController != null;
            HealthGauge.SetActive(bHasLocal);
            StaminaGauge.SetActive(bHasLocal);
            SetLabelActive(NicknameLabel, bHasLocal);
            if (!bHasLocal)
            {
                return;
            }

            PlayerCombatController Combat = Local.CombatController;
            FPlayerCombatConfig Config = Combat.CombatConfig;
            HealthGauge.Set(Local.Health.Value, Config.MaxHealth);
            StaminaGauge.Set(Combat.Stamina, Config.MaxStamina);
        }

        private void UpdatePartnerGauge()
        {
            bool bHasPartner = Partner != null && Partner.CombatController != null;
            PartnerGauge.SetActive(bHasPartner);
            SetLabelActive(PartnerNicknameLabel, bHasPartner);
            if (!bHasPartner)
            {
                return;
            }

            PartnerGauge.Set(Partner.Health.Value, Partner.CombatController.CombatConfig.MaxHealth, Partner.bIsDead);
        }

        private void RebindNickname(ref NetworkVariable<FixedString64Bytes> Subscribed, NetworkPlayer Player,
            NetworkVariable<FixedString64Bytes>.OnValueChangedDelegate Handler, TextMeshProUGUI Label, WorldNameplate Nameplate)
        {
            UnsubscribeNickname(ref Subscribed, Handler);
            if (Player == null)
            {
                return;
            }

            Subscribed = Player.Nickname;
            Subscribed.OnValueChanged += Handler;
            ApplyNickname(Subscribed.Value, Label, Nameplate);
        }

        private static void UnsubscribeNickname(ref NetworkVariable<FixedString64Bytes> Subscribed, NetworkVariable<FixedString64Bytes>.OnValueChangedDelegate Handler)
        {
            if (Subscribed != null)
            {
                Subscribed.OnValueChanged -= Handler;
                Subscribed = null;
            }
        }

        private void OnLocalNicknameChanged(FixedString64Bytes Previous, FixedString64Bytes Current)
        {
            ApplyNickname(Current, NicknameLabel, null);
        }

        private void OnPartnerNicknameChanged(FixedString64Bytes Previous, FixedString64Bytes Current)
        {
            ApplyNickname(Current, PartnerNicknameLabel, PartnerNameplate);
        }

        private static void ApplyNickname(FixedString64Bytes Value, TextMeshProUGUI Label, WorldNameplate Nameplate)
        {
            string Text = Value.ToString();
            if (Label != null)
            {
                Label.SetText(Text);
            }

            Nameplate?.SetText(Text);
        }

        private static void SetLabelActive(TextMeshProUGUI Label, bool bActive)
        {
            if (Label != null && Label.gameObject.activeSelf != bActive)
            {
                Label.gameObject.SetActive(bActive);
            }
        }
    }
}
