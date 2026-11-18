using System.Collections.Generic;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking.Hud
{
    /// <summary>
    /// [2026-11-02 추가] 1차 필수 전투 HUD (DEC-021). 좌상단에 내 닉네임·HP·기력, 그 아래 동료 닉네임·HP(사망 표시), 적 머리 위 HP 바, 동료 머리 위 이름표.
    /// 씬에 빈 오브젝트 1개에 붙이면 Awake에서 Canvas 계층을 코드로 만든다 (프리팹 없음, DEC-021 ②).
    /// 데이터는 전부 기존 것을 읽기만 한다: 내 HP·동료 HP = <see cref="NetworkPlayer.Health"/>(호스트 쓰기 NetworkVariable),
    /// 최대치 = <see cref="PlayerCombatController.CombatConfig"/>(DA_PlayerCombat), 기력 = <see cref="PlayerCombatController.Stamina"/>(소유자 로컬 값),
    /// 적 HP = <see cref="NetworkEnemy.Health"/>, 닉네임 = <see cref="NetworkPlayer.Nickname"/>(호스트 확정, DEC-022). 게임 로직·네트워크 로직은 없다.
    /// 기존 <see cref="CombatDebugHud"/>(우상단 IMGUI)는 그대로 둔다.
    /// 플레이어 참조는 매 프레임 유효성을 확인해 퇴장·재접속 시 자동으로 다시 바인딩한다 (<see cref="NetworkSpawnManager.PlayerObjects"/>는 모든 피어에서 읽을 수 있다).
    /// 값은 매 프레임 비교해 바뀐 프레임에만 UI를 갱신하고, 닉네임은 NetworkVariable 변경 콜백으로만 텍스트를 다시 쓴다.
    /// [2026-11-02 변경] 도메인 리로드·클론 환경 대비: 생성은 <see cref="EnsureBuilt"/>로 지연 보장, 로컬 바인딩 시 진단 로그 1회 (DEC-022 ⑥).
    /// [2026-11-02 변경] 로컬/동료 구분을 소유권으로 매 프레임 검증한다: 로컬 = IsSpawned && IsOwner(=이 클라이언트가 조종), 동료 = IsSpawned && !IsOwner.
    /// 한 번 잡은 참조에 고정되지 않으며, 소유권이 맞지 않으면 즉시 다시 찾는다. 바인딩·해제는 Info 로그로 남겨 두 화면의 참조를 콘솔에서 대조할 수 있게 한다.
    /// </summary>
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
        /// <summary>적 루트 기준 바 위치(m). PF_Enemy의 CharacterController 높이 1.8m 기준으로 머리 위.</summary>
        [SerializeField] private float EnemyHeadOffset = 2.1f;
        [SerializeField] private float EnemyMaxDistance = 40f;
        [SerializeField] private int EnemyBarInitialPool = 8;

        [Header("동료 머리 위 이름표")]
        [SerializeField] private Vector2 NameplateSize = new Vector2(140f, 22f);
        [SerializeField] private float NameplateFontSize = 14f;
        /// <summary>플레이어 루트 기준 이름표 위치(m). PF_Player의 CharacterController 높이 1.8m 기준.</summary>
        [SerializeField] private float PartnerHeadOffset = 2.05f;
        [SerializeField] private float NameplateMaxDistance = 40f;
        [SerializeField] private Color NameplateBackgroundColor = new Color(0f, 0f, 0f, 0.45f);

        // [2026-11-04 추가] 활 조준점 (DEC-032). [2026-11-04 변경] DEC-035: 점 하나만. DEC-037: 점 + 바깥 원 + 줄어드는 차징 원
        [Header("활 조준점")]
        [SerializeField] private float CrosshairDotSize = 4f;
        [SerializeField] private Color CrosshairColor = new Color(1f, 1f, 1f, 0.9f);
        [SerializeField] private float CrosshairRingDiameter = 40f;
        [SerializeField] private float CrosshairRingThickness = 2f;
        [SerializeField] private Color CrosshairRingColor = new Color(1f, 1f, 1f, 0.75f);
        /// <summary>차징 원: 반투명 연한 원. 차징 0 = 바깥 원 크기 → 1 = 사라짐.</summary>
        [SerializeField] private Color CrosshairChargeColor = new Color(1f, 1f, 1f, 0.3f);

        // [2026-11-18 추가] DEC-073: 컷씬 레터박스 Canvas의 그리기 순서 (전투 HUD 0보다 위). 띠 높이·시간은 컷씬 데이터(DA_BossIntroCamera_*)에 있다
        [Header("컷씬 레터박스")]
        [SerializeField] private int LetterboxSortingOrder = 100;
        private LetterboxLayer Letterbox;

        private Canvas RootCanvas;
        // [2026-11-11 추가] 매 프레임 위치가 바뀌는 적 HP 바·동료 이름표 전용 하위 Canvas. 이 레이어가 움직여도 HUD 나머지(닉네임·게이지)는 다시 배칭되지 않는다.
        private Canvas WorldMarkerCanvas;
        private AimCrosshair Crosshair;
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
        // 닉네임 변경 구독은 NetworkVariable 객체로 들고 있어야 소유 오브젝트가 파괴돼도 안전하게 해제할 수 있다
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

        /// <summary>Canvas 계층이 없으면 만든다. 도메인 리로드 뒤 비직렬화 참조가 비면 남은 자식을 지우고 다시 만든다.</summary>
        private void EnsureBuilt()
        {
            // [2026-11-08 변경] Play 중 도메인 리로드 뒤에는 오브젝트 참조(RootCanvas)는 살아남지만 일반 C# 객체(EnemyLayer 등)는 비므로
            // RootCanvas만 보면 재생성을 건너뛰어 SetOnline에서 매 프레임 NullReferenceException이 났다. 비직렬화 객체도 함께 검사한다.
            // [2026-11-11 변경] 하위 Canvas(WorldMarkerCanvas)도 함께 검사한다
            // [2026-11-18 변경] DEC-073: 레터박스도 함께 검사한다
            if (RootCanvas != null && WorldMarkerCanvas != null && EnemyLayer != null && PartnerNameplate != null && Crosshair != null
                && Letterbox != null && Letterbox.bIsValid)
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

            // 내 닉네임 → HP → 기력
            float Y = -TopLeftMargin.y;
            NicknameLabel = HudWidgets.CreateTopLeftLabel(CanvasRect, "Nickname", new Vector2(TopLeftMargin.x, Y), new Vector2(PlayerBarWidth, NicknameHeight), NicknameFontSize, TextColor);
            Y -= NicknameHeight;

            HealthGauge = new HudGauge(CanvasRect, "HealthGauge", new Vector2(TopLeftMargin.x, Y), new Vector2(PlayerBarWidth, HealthBarHeight),
                HealthColor, BackgroundColor, DeadColor, TextColor, PlayerFontSize, "HP");
            Y -= HealthBarHeight + BarSpacing;

            StaminaGauge = new HudGauge(CanvasRect, "StaminaGauge", new Vector2(TopLeftMargin.x, Y), new Vector2(PlayerBarWidth, StaminaBarHeight),
                StaminaColor, BackgroundColor, DeadColor, TextColor, SmallFontSize, null);
            Y -= StaminaBarHeight + PartnerSpacing;

            // 동료 닉네임 → 동료 HP
            PartnerNicknameLabel = HudWidgets.CreateTopLeftLabel(CanvasRect, "PartnerNickname", new Vector2(TopLeftMargin.x, Y), new Vector2(PartnerBarWidth, PartnerNicknameHeight), PlayerFontSize, TextColor);
            Y -= PartnerNicknameHeight;

            PartnerGauge = new HudGauge(CanvasRect, "PartnerGauge", new Vector2(TopLeftMargin.x, Y), new Vector2(PartnerBarWidth, PartnerBarHeight),
                PartnerHealthColor, BackgroundColor, DeadColor, TextColor, SmallFontSize, "ALLY");

            // [2026-11-11 변경] 적 HP 바·동료 이름표는 매 프레임 위치가 바뀌므로 하위 Canvas "WorldMarkers"에 둔다 (UI 배칭 작업, 개발자 승인).
            // 하위 Canvas가 없으면 바가 움직일 때마다 HUD Canvas 전체가 다시 배칭된다. 대신 하위 Canvas는 따로 그려져 배치가 +2 (이미지·글자) 된다.
            // WorldMarkers는 루트 Canvas를 꽉 채우는 stretch Rect(피벗 중앙)라 스크린 → 로컬 좌표 변환 결과가 루트 Canvas 기준과 같다. 그리는 순서(게이지 위, 조준선 아래)도 그대로다.
            RectTransform WorldMarkerRect = HudWidgets.CreateStretchRect(CanvasRect, "WorldMarkers");
            WorldMarkerCanvas = WorldMarkerRect.gameObject.AddComponent<Canvas>();
            EnemyLayer = new EnemyHealthBarLayer(WorldMarkerRect, EnemyBarSize, EnemyHealthColor, BackgroundColor, EnemyBarInitialPool);
            PartnerNameplate = new WorldNameplate(WorldMarkerRect, NameplateSize, NameplateFontSize, TextColor, NameplateBackgroundColor);
            Crosshair = new AimCrosshair(CanvasRect, CrosshairDotSize, CrosshairColor, CrosshairRingDiameter, CrosshairRingThickness, CrosshairRingColor, CrosshairChargeColor);
            // [2026-11-18 추가] DEC-073: 레터박스는 HUD Canvas 밖의 전용 Canvas — HUD를 숨겨도 남는다
            Letterbox = new LetterboxLayer(transform, LetterboxSortingOrder);
        }

        private void Update()
        {
            EnsureBuilt();

            // [2026-11-18 추가] DEC-073: 레터박스는 세션 여부와 관계없이 돌린다 (세션이 끊겨도 띠가 빠져나가게). 평소에는 첫 줄에서 바로 돌아온다.
            // [2026-11-18 변경] 한 프레임 시간에 상한을 둔다 — 컷씬이 시작되는 프레임이 길면(연출 생성 등) 띠가 밀려 들어오지 않고 한 번에 나타났다 (1인 Play에서 확인)
            Letterbox.Tick(Mathf.Min(Time.unscaledDeltaTime, Time.maximumDeltaTime), Screen.height > 0 ? (float)Screen.width / Screen.height : 0f);

            NetworkManager Manager = NetworkManager.Singleton;
            bool bOnline = Manager != null && Manager.IsListening && Manager.SpawnManager != null;
            if (!bOnline)
            {
                ClearBindings();
                SetOnline(false);
                return;
            }

            // [2026-11-18 추가] DEC-073: 컷씬 화면 동안 전투 HUD 전체를 숨긴다 (Canvas만 끈다 — 다시 만들지 않는다).
            // 플레이어 바인딩은 유지하고, 게이지·적 체력 바·이름표·조준점 갱신은 건너뛴다. 끝나면 다음 프레임에 그대로 다시 보인다.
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
            // [2026-11-04 추가] 로컬 플레이어가 활을 당기는 동안만 조준선 (DEC-032)
            PlayerCombatController LocalCombat = Local != null ? Local.CombatController : null;
            // 차징 중이 아니면(발사 직후 등) 차징 원은 숨긴다 → 비율 1로 넘김
            bool bCharging = LocalCombat != null && LocalCombat.CurrentState == EPlayerActionState.Charging;
            Crosshair.Tick(LocalCombat != null && LocalCombat.bIsAiming, bCharging ? LocalCombat.ChargeRatio : 1f);

            if (ViewCamera == null)
            {
                ViewCamera = Camera.main;
            }

            EnemyLayer.Tick(ViewCamera, EnemyHeadOffset, EnemyMaxDistance);
            PartnerNameplate.Tick(ViewCamera, Partner != null ? Partner.transform : null, PartnerHeadOffset, NameplateMaxDistance);
        }

        private void SetOnline(bool bOnline)
        {
            if (RootCanvas.enabled != bOnline)
            {
                RootCanvas.enabled = bOnline;
            }

            // [2026-11-11 추가] 하위 Canvas도 같이 끈다. 루트만 꺼도 하위가 루트로 승격되지 않음(isRootCanvas=false)을 편집 모드에서 확인했지만,
            // 표시 여부를 이 함수 한 곳에서 명시적으로 맞춰 둔다.
            if (WorldMarkerCanvas.enabled != bOnline)
            {
                WorldMarkerCanvas.enabled = bOnline;
            }

            if (!bOnline)
            {
                EnemyLayer.HideAll();
                PartnerNameplate.SetVisible(false);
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

        /// <summary>
        /// 내 플레이어와 동료 플레이어 참조. 매 프레임 소유권으로 검증한다 (로컬 = IsOwner, 동료 = !IsOwner).
        /// 디스폰(퇴장)·소유권 불일치면 즉시 해제하고 다음 프레임부터 다시 찾는다(재접속). 바뀌면 닉네임 구독을 옮긴다.
        /// [2026-11-02 변경] GetLocalPlayerObject 한 번 결과에 고정하지 않고 <see cref="NetworkObject.IsLocalPlayer"/>/<see cref="NetworkBehaviour.IsOwner"/>로 검증 (문제 A 대응).
        /// </summary>
        private void BindPlayers(NetworkSpawnManager SpawnManager)
        {
            // ---- 로컬: 이 클라이언트가 소유한 플레이어 오브젝트만 ----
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
                        // 진단용 1회 로그: 어느 클라이언트가 어떤 플레이어 오브젝트에 HUD를 붙였는지 (두 화면 대조용, DEC-022 ⑥)
                        Debug.Log($"[{nameof(CombatHud)}] 로컬 플레이어 바인딩: clientId={Local.OwnerClientId}, slot={Local.Slot}, nick={Local.Nickname.Value}, isOwner={Local.IsOwner}, isHost={Local.IsHost}, localClientId={SpawnManager.NetworkManager.LocalClientId}", this);
                    }
                }
            }

            // ---- 동료: 스폰돼 있고 내가 소유하지 않은 플레이어 오브젝트 ----
            if (Partner != null && !IsValidPartner(Partner, Local))
            {
                Debug.Log($"[{nameof(CombatHud)}] 동료 해제: clientId={Partner.OwnerClientId}, slot={Partner.Slot} (디스폰 또는 소유권 불일치)", this);
                Partner = null;
                RebindNickname(ref SubscribedPartnerNickname, null, OnPartnerNicknameChanged, PartnerNicknameLabel, PartnerNameplate);
            }
            else if (Partner == null && SubscribedPartnerNickname != null)
            {
                // 동료 오브젝트가 파괴돼 유니티 null이 된 경우: 구독만 남아 있으므로 정리
                RebindNickname(ref SubscribedPartnerNickname, null, OnPartnerNicknameChanged, PartnerNicknameLabel, PartnerNameplate);
            }

            // 내 캐릭터를 아직 모르면 동료를 고르지 않는다 (자기 자신을 동료로 잡는 것 방지)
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

        /// <summary>로컬 플레이어: NGO의 로컬 플레이어 조회 결과가 실제로 내 소유인지 확인하고, 아니면 목록에서 IsLocalPlayer인 오브젝트를 찾는다.</summary>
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

        /// <summary>로컬 조건: 스폰됨 + 이 클라이언트가 소유 (호스트 여부와 무관).</summary>
        private static bool IsValidLocal(NetworkPlayer Player)
        {
            return Player != null && Player.IsSpawned && Player.IsOwner;
        }

        /// <summary>동료 조건: 스폰됨 + 내가 소유하지 않음 + 로컬과 다른 오브젝트.</summary>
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

        // ---- 닉네임 구독 (변경 시에만 텍스트 갱신) ----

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
            // 변경 시에만 호출되므로 여기서의 문자열 변환 1회는 허용한다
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
