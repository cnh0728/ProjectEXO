using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using ProjectEXO.Save;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace ProjectEXO.Networking
{
    /// <summary>
    /// 플레이어 프리팹의 네트워크 진입점. 소유자 권한(owner authority) 이동·애니메이션 (Networking/README §4 #2):
    /// 소유자만 입력을 읽어 <see cref="PlayerCombatController"/>를 Tick하고, 위치·회전은 NetworkTransform(Owner),
    /// 애니메이션 파라미터·트리거는 NetworkAnimator(Owner)가 동기화한다. 원격 인스턴스는 입력을 끄고 보간만 한다.
    /// 전투 판정 분리(README §3): 내 공격 적중과 내가 받은 공격의 판정은 소유자가 내리고 결과만 호스트에 보고한다. HP는 호스트가 소유한다.
    /// 장비 슬롯은 소유자가 쓰는 NetworkVariable로 동기화하고, 투사체 발사는 다른 피어에 연출용으로만 전파한다.
    /// [2026-10-30 추가] 인벤토리(재화·소모품·해금 무기)는 호스트가 소유한다 (DEC-011). E 줍기 → 월드 아이템에 요청, R 사용 → 호스트가 회복.
    /// Gameplay 컴포넌트들은 네트워크를 모른다. 이 클래스만 NGO에 의존한다.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    [RequireComponent(typeof(PlayerInputReader))]
    [RequireComponent(typeof(PlayerCombatController))]
    public sealed class NetworkPlayer : NetworkBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");

        [SerializeField] private PlayerMotor Motor;
        [SerializeField] private PlayerInputReader InputReader;
        [SerializeField] private PlayerCombatController Combat;
        [SerializeField] private PlayerAnimatorDriver AnimatorDriver;
        [SerializeField] private NetworkAnimator NetAnimator;
        [SerializeField] private PlayerEquipment Equipment;
        // [2026-11-04 추가] 줍기 가능 아이템 테두리 강조 [임시] (DEC-034). 로컬 플레이어 화면에서만.
        [SerializeField] private PickupHighlightData PickupHighlightData;
        private WorldItem HighlightedPickup;

        [Header("스파이크 표시")]
        [SerializeField] private Renderer[] TintRenderers;
        [SerializeField] private Color HostColor = new Color(0.25f, 0.55f, 1f);
        [SerializeField] private Color GuestColor = new Color(1f, 0.45f, 0.3f);
        [SerializeField] private float SpawnSpacing = 2.5f;

        // [2026-11-04 변경] 인벤토리(재화·소모품·무기 보유)는 플레이어가 아니라 공유 PartyInventory가 가진다 (DESIGN-GAMEPLAY-INV-001).
        // InitialUnlockedWeaponMask·ConsumableSlotCapacity 필드 제거: 시작 무기는 PartyInventory.StartingItems, 최대 수량은 ItemData.MaxStack.

        // [2026-11-11 추가] 명식 → 스킬 5종 피해 배율 수치 (DA_SajuStat, 기획안 7장). 호스트가 HP 피해 공식의 "스킬 피해 보정"으로 읽는다 (DEC-059 ⑦).
        [Header("사주")]
        [SerializeField] private SajuStatData SajuStat;
        private bool bLoggedMissingSajuStat;

        [Header("사주 [개발 씬 전용] — 확정 명식이 없을 때만 쓰는 일주 (DEC-059)")]
        // [2026-11-11 변경] 정식 흐름은 메인 화면에서 확정한 명식(LocalPlayerProfile.ConfirmedSajuChart)을 쓴다.
        // 메인 화면을 거치지 않는 개발 씬(LV_DEV_*, /combat-smoke)은 확정 명식이 없으므로, 아래 날짜로 일주만 정하고 나머지는 무작위로 뽑는다.
        // 일간이 예전 임시식과 같아 스모크의 오행 기대값(2000-01-01: 호스트 무/토, 게스트 경/금)이 그대로 유지된다. 생년월일은 로컬에서만 쓴다.
        [SerializeField] private int BirthYear = 2000;
        [SerializeField] private int BirthMonth = 1;
        [SerializeField] private int BirthDay = 1;
        /// <summary>디버그: 클라이언트마다 일수를 2씩 더해 두 플레이어의 오행이 달라지게 한다 (2000-01-01: 호스트 무/토, 게스트 경/금).</summary>
        [SerializeField] private bool bDebugVaryBirthDayByClient = true;

        // [2026-11-01 추가] 사망·부활 (DEC-018). RespawnPosition은 Health보다 먼저 선언해 같은 틱에 먼저 반영되게 한다 (소유자가 부활 위치를 읽은 뒤 HP 변화를 처리).
        /// <summary>호스트가 정한 다음 부활/재시작 위치. 동료 부활은 쓰러진 자리, 전멸 재시작은 체크포인트.</summary>
        public readonly NetworkVariable<Vector3> RespawnPosition = new NetworkVariable<Vector3>(Vector3.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>동료 부활 게이지(초). 호스트가 올리고 HUD가 읽는다.</summary>
        public readonly NetworkVariable<float> ReviveProgress = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<float> Health = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>
        /// [2026-11-11 변경] 오행 1바이트(ElementValue, 소유자 쓰기) → 명식 8바이트 (DEC-059 ⑥, 개발자 승인). <see cref="SajuChartRules.Pack"/> 형식, 0 = 아직 없음.
        /// 소유자가 확정 명식을 <see cref="SubmitSajuChartRpc"/>로 보내면 호스트가 검증해서 쓴다 (호스트 쓰기 — 두 피어가 항상 같은 값을 본다).
        /// 오행·주스킬·배율은 모두 이 값에서 계산하므로 따로 보내지 않는다.
        /// </summary>
        public readonly NetworkVariable<ulong> SajuChartValue = new NetworkVariable<ulong>(0UL, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>장착 슬롯. 소유자가 쓰고 모든 피어가 같은 무기 프리팹을 붙인다.</summary>
        public readonly NetworkVariable<byte> EquippedSlot = new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        /// <summary>
        /// [2026-11-06 추가] DEC-045: 충전 자세 시작·끝. 소유자가 충전 상태가 바뀔 때만 쓴다. 원격은 이 값으로 상체 충전 자세를 스스로 진행한다
        /// (이전 DEC-044는 bIsCharging·ChargeTime을 NetworkAnimator로 매 틱 보냈다).
        /// </summary>
        public readonly NetworkVariable<FChargePoseSync> ChargePoseSync = new NetworkVariable<FChargePoseSync>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        // [2026-11-02 추가] 플레이어 식별 (DEC-022). 클라이언트 ID와 별개로 호스트가 배정·확정하며 모든 피어가 읽는다.
        /// <summary>참가 순서 슬롯 (1부터). 0은 미배정. 호스트가 빈 번호 중 가장 작은 값을 준다 (<see cref="PlayerIdentityRules.FindLowestFreeSlot"/>).</summary>
        public readonly NetworkVariable<byte> PlayerSlot = new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>확정 닉네임. 호스트가 <see cref="PlayerIdentityRules.ResolveNickname"/>로 정한다. 지금은 자동 이름 <c>Player {슬롯}</c>, 로비 입력이 생기면 요청값 검증 후 확정.</summary>
        public readonly NetworkVariable<FixedString64Bytes> Nickname = new NetworkVariable<FixedString64Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>호스트가 슬롯 배정 때 쓰는 재사용 버퍼 (할당 방지).</summary>
        private static readonly List<int> UsedSlotBuffer = new List<int>(4);

        private ThirdPersonFollowCamera FollowCamera;
        // [2026-11-09 추가] 피격 연출(카메라 셰이크·비네팅). 씬 Main Camera에 있고 소유자만 부르므로 로컬 화면에만 나온다. 동기화 없음.
        private HitFeedback HitFeedback;
        // [2026-11-02 추가] 연출 재생기 (사운드·이펙트). 소유자가 일으킨 큐는 다른 피어에 복제한다.
        private PlayerFeedbackPlayer Feedback;
        private MaterialPropertyBlock PropertyBlock;
        // [2026-11-11 변경] bElementFromSnapshot 제거: 명식은 호스트가 쓰고, 이미 확정된 명식은 SubmitSajuChartRpc가 덮어쓰지 않는다 (DEC-059)
        /// <summary>호스트가 잘못된 명식을 받았을 때 대신 뽑는 난수. 호스트에서만 만든다.</summary>
        private static System.Random ServerSajuRandom;

        public PlayerCombatController CombatController => Combat;
        /// <summary>[2026-11-02 추가] 참가 순서 슬롯 (1부터, 0 = 미배정).</summary>
        public int Slot => PlayerSlot.Value;
        public bool bIsDead => Health.Value <= 0f && IsSpawned;
        /// <summary>[2026-10-31 추가] 이 플레이어의 오행 (모든 피어에서 읽기 가능).</summary>
        public EFiveElement Element => TryGetSajuChart(out FSajuChart Chart, out _) ? Chart.DayMasterElement : EFiveElement.None;
        public EPlayerSkill PrimarySkill => SajuRules.GetPrimarySkill(Element);

        /// <summary>
        /// [2026-11-11 추가] 이 플레이어의 확정 명식 (모든 피어에서 읽기 가능, DEC-059). 아직 없으면 false.
        /// <paramref name="bBirthDayPillar"/> = 일주가 생년월일에서 왔는가 ("본명" 표시).
        /// </summary>
        public bool TryGetSajuChart(out FSajuChart Chart, out bool bBirthDayPillar)
        {
            return SajuChartRules.TryUnpack(SajuChartValue.Value, out Chart, out bBirthDayPillar);
        }

        /// <summary>
        /// [2026-11-11 추가] 이 플레이어 명식의 스킬 피해 배율 = HP 피해 공식의 "스킬 피해 보정" (기획안 5장, DEC-059 ⑦).
        /// 주스킬 +20% 임시 규칙(FCoopRuleConfig.PrimarySkillDamageBonus)을 대체한다. 명식에서 매번 다시 계산하므로 동기화하지 않는다 (모든 피어 같은 값).
        /// 명식이 아직 없거나 5종이 아닌 스킬이면 1. 수치 에셋이 빠졌으면 Error 로그 후 1.
        /// </summary>
        public float GetSkillDamageMultiplier(EPlayerSkill Skill)
        {
            if (!TryGetSajuChart(out FSajuChart Chart, out _))
            {
                return 1f;
            }

            if (SajuStat == null)
            {
                if (!bLoggedMissingSajuStat)
                {
                    bLoggedMissingSajuStat = true;
                    Debug.LogError($"{nameof(NetworkPlayer)}: {nameof(SajuStat)}(DA_SajuStat) is not assigned; skill damage multipliers fall back to 1.", this);
                }

                return 1f;
            }

            return SajuStat.GetSkillDamageMultiplier(Chart, Skill);
        }
        /// <summary>[2026-10-31 추가] 호스트가 배율을 구할 때 쓰는 복제된 장비 정의 (DEC-014).</summary>
        public WeaponDefinition CurrentWeaponDefinition => Equipment != null ? Equipment.CurrentDefinition : null;
        /// <summary>HUD용: 지금 E로 주울 수 있는 가장 가까운 아이템 (소유자만 갱신).</summary>
        public WorldItem NearbyPickup { get; private set; }

        // [2026-11-04 추가] 로컬(소유자) 플레이어 참조와 변경 알림. 인벤토리 UI(InventoryAccess)가 쓴다 — UI가 NetworkVariable을 직접 구독하지 않게.
        public static NetworkPlayer Local { get; private set; }
        public static event System.Action LocalStateChanged;

        /// <summary>현재 장착 슬롯의 아이템 ID (슬롯에 아이템이 연결돼 있지 않으면 0).</summary>
        public int EquippedItemId
        {
            get
            {
                ItemData Item = Equipment != null ? Equipment.GetSlotItem(EquippedSlot.Value) : null;
                return Item != null ? Item.Id : 0;
            }
        }

        private void Reset()
        {
            Motor = GetComponent<PlayerMotor>();
            InputReader = GetComponent<PlayerInputReader>();
            Combat = GetComponent<PlayerCombatController>();
            AnimatorDriver = GetComponent<PlayerAnimatorDriver>();
            NetAnimator = GetComponent<NetworkAnimator>();
            Equipment = GetComponent<PlayerEquipment>();
        }

        public override void OnNetworkSpawn()
        {
            ApplyOwnerTint();

            if (IsServer)
            {
                ServerAssignIdentity(); // [2026-11-02 추가] 슬롯·자동 닉네임 (DEC-022)
                Health.Value = Combat.CombatConfig.MaxHealth;
                // [2026-11-04 변경] 해금 마스크 초기화 제거: 시작 무기는 공유 PartyInventory가 자기 스폰에서 넣는다 (스폰 순서 무관)
                // [2026-11-01 추가] 이어하기: 저장된 스냅샷이 있으면 체크포인트·인벤토리·오행을 되살린다 (Phase F, DEC-019). 스폰 위치 계산보다 먼저.
                CheckpointSaveService.Instance?.ServerApplyToPlayer(this);
                // [2026-11-01 변경] 첫 스폰 위치는 활성 체크포인트에서 (이어하기면 저장된 인덱스, 아니면 0)
                RespawnPosition.Value = GetSpawnPosition(OwnerClientId);
            }

            // 장비는 모든 피어에서 같은 슬롯을 붙인다
            EquippedSlot.OnValueChanged += OnEquippedSlotChanged;
            // [2026-11-04 변경] 물약 사용 연출: 공유 수량은 누가 썼는지 알 수 없어, 호스트가 성공했을 때 NotifyItemUsedRpc로 사용자 오브젝트에서만 재생한다
            Feedback = GetComponent<PlayerFeedbackPlayer>();
            if (Equipment != null)
            {
                Equipment.Equip(EquippedSlot.Value);
            }

            // [2026-11-06 추가] DEC-045: 충전 자세 시작·끝 수신 (원격). 늦게 들어온 피어는 현재 값으로 바로 시작한다.
            ChargePoseSync.OnValueChanged += OnChargePoseSyncChanged;
            if (!IsOwner && ChargePoseSync.Value.bCharging)
            {
                ApplyRemoteChargePose(ChargePoseSync.Value);
            }

            if (!IsOwner)
            {
                InputReader.DisableInput();
                return;
            }

            Local = this; // [2026-11-04 추가] 인벤토리 UI가 참조하는 로컬 플레이어
            LocalStateChanged?.Invoke();

            // [2026-11-11 변경] 오행 직접 쓰기 → 확정 명식 8글자를 호스트에 보낸다 (DEC-059). 생년월일은 보내지 않는다.
            // 이어하기로 이미 명식이 정해졌으면 호스트가 이 요청을 무시한다.
            SubmitSajuChartRpc(ResolveLocalSajuChart());

            // [2026-11-02 추가] 로비 확장 지점: 로컬 프로필에 요청 닉네임이 있으면 호스트에 보낸다 (지금은 비어 있어 보내지 않음, DEC-022 ③)
            if (PlayerIdentityRules.TryNormalizeNickname(LocalPlayerProfile.RequestedNickname, out string Requested))
            {
                RequestNicknameRpc(new FixedString64Bytes(Requested));
            }

            if (NetAnimator != null)
            {
                AnimatorDriver.SetTriggerSink(new NetworkAnimatorTriggerSink(NetAnimator));
                // [2026-11-06 추가] DEC-045: 충전 클립 위치는 피어마다 스스로 진행하므로 NetworkAnimator 동기화에서 뺀다
                NetAnimator.EnableParameterSynchronization(PlayerAnimatorDriver.ChargeTimeHash, false);
                NetAnimator.EnableParameterSynchronization(PlayerAnimatorDriver.GuardPoseTimeHash, false); // [2026-11-13 추가] 가드 자세 위치도 장착 세트에서 각 피어가 쓴다
            }

            Combat.ChargePoseChanged += OnLocalChargePoseChanged; // [2026-11-06 추가] DEC-045

            // [2026-11-19 추가] 개발용 시작 지점의 바라보는 방향도 적용 (위치만 써서 뒤를 보고 시작했다). 아래 SetTarget이 이 방향으로 카메라를 맞춘다.
            // 정식 흐름에서는 덮어쓰기가 비어 있어 아무것도 하지 않는다.
            PartyRespawnManager StartParty = PartyRespawnManager.Instance;
            int StartIndex = StartParty != null && StartParty.IsSpawned ? StartParty.ActiveCheckpointIndex.Value : 0;
            if (Checkpoint.TryGetDebugStartYaw(StartIndex, out float StartYaw))
            {
                transform.rotation = Quaternion.Euler(0f, StartYaw, 0f);
            }

            TeleportLocal(GetSpawnPosition(OwnerClientId));

            InputReader.EnableInput();

            FollowCamera = FindFirstObjectByType<ThirdPersonFollowCamera>();
            if (FollowCamera != null)
            {
                FollowCamera.SetTarget(transform, InputReader);
            }
            else
            {
                Debug.LogWarning($"{nameof(NetworkPlayer)}: no {nameof(ThirdPersonFollowCamera)} in scene; movement will be world-relative.", this);
            }

            Combat.AttackHit += OnAttackHit;
            Combat.IncomingAttackJudged += OnIncomingAttackJudged;
            Combat.ProjectileFired += OnProjectileFired;
            Health.OnValueChanged += OnHealthChanged;
            if (Feedback != null) Feedback.CueTriggered += OnFeedbackCueTriggered; // [2026-11-02 추가]
            Combat.SetHealth(Health.Value, Time.time);

            // [2026-11-09 추가] 피격 연출은 로컬 카메라의 HitFeedback에만 알린다 (소유자 전용 분기 안). 시작 체력 비율로 저체력 비네팅 상태를 맞춘다.
            HitFeedback = FindFirstObjectByType<HitFeedback>();
            if (HitFeedback != null)
            {
                HitFeedback.Clear();
                HitFeedback.SetHealthRatio(ComputeHealthRatio(Health.Value));
            }
            else
            {
                // [2026-11-09 추가] 씬 카메라에 HitFeedback이 없으면 피격 연출이 조용히 빠진다 (사례: MPPM 클론이 옛 씬으로 Play한 호스트). 경고로 드러낸다.
                Debug.LogWarning($"{nameof(NetworkPlayer)}: no {nameof(HitFeedback)} in scene; hit feedback (shake/vignette) will not play on this client.", this);
            }
        }

        /// <summary>[2026-11-04 추가] E로 주울 대상이 바뀌면 이전 강조를 끄고 새 대상을 켠다 (DEC-034, 로컬 전용).</summary>
        private void SetPickupHighlight(WorldItem Target)
        {
            if (Target == HighlightedPickup)
            {
                return;
            }

            if (HighlightedPickup != null && HighlightedPickup.TryGetComponent(out PickupHighlight Old))
            {
                Old.SetOn(false, PickupHighlightData);
            }

            HighlightedPickup = Target;
            if (Target != null && PickupHighlightData != null)
            {
                if (!Target.TryGetComponent(out PickupHighlight Highlight))
                {
                    Highlight = Target.gameObject.AddComponent<PickupHighlight>();
                }

                Highlight.SetOn(true, PickupHighlightData);
            }
        }

        public override void OnNetworkDespawn()
        {
            EquippedSlot.OnValueChanged -= OnEquippedSlotChanged;
            ChargePoseSync.OnValueChanged -= OnChargePoseSyncChanged; // [2026-11-06 추가] DEC-045
            AnimatorDriver.EndChargePose();
            if (!IsOwner)
            {
                return;
            }

            Combat.ChargePoseChanged -= OnLocalChargePoseChanged;

            // [2026-11-04 추가] 로컬 UI 상태 정리: 인벤토리가 열린 채 접속이 끊겨도 커서·입력 차단이 남지 않게
            LocalUiFocus.SetInventoryOpen(false);
            if (Local == this)
            {
                Local = null;
                LocalStateChanged?.Invoke();
            }

            if (Feedback != null) Feedback.CueTriggered -= OnFeedbackCueTriggered;
            Combat.AttackHit -= OnAttackHit;
            Combat.IncomingAttackJudged -= OnIncomingAttackJudged;
            Combat.ProjectileFired -= OnProjectileFired;
            Health.OnValueChanged -= OnHealthChanged;

            InputReader.DisableInput();
            AnimatorDriver.SetTriggerSink(null);
            NearbyPickup = null;
            SetPickupHighlight(null);
            if (FollowCamera != null)
            {
                FollowCamera.ClearTarget();
                FollowCamera = null;
            }

            if (HitFeedback != null)
            {
                HitFeedback.Clear(); // [2026-11-09 추가] 이탈 뒤 붉은 비네팅·셰이크가 남지 않게
                HitFeedback = null;
            }
        }

        private void Update()
        {
            if (!IsSpawned || !IsOwner)
            {
                return;
            }

            NetworkSessionGate Gate = NetworkSessionGate.Instance;

            // [2026-11-04 추가] 인벤토리 I 토글 / Esc 닫기. 입력은 PlayerInputReader 한 곳에서만 읽는다. 열림 상태는 로컬 전용(LocalUiFocus).
            if (Gate != null && Gate.bIsStarted)
            {
                if (LocalUiFocus.bInventoryOpen && InputReader.bInventoryClosePressed)
                {
                    // [2026-11-09 변경] 아이템을 드래그하는 중이면 Esc는 인벤토리를 닫지 않고 드래그만 취소한다
                    if (LocalUiFocus.bItemDragging)
                    {
                        LocalUiFocus.RequestCancelItemDrag();
                    }
                    else
                    {
                        LocalUiFocus.SetInventoryOpen(false);
                    }
                }
                else if (InputReader.bInventoryPressed)
                {
                    LocalUiFocus.ToggleInventory();
                }
            }

            // [2026-11-04 변경] 인벤토리가 열려 있으면 전투·이동·줍기·무기 전환·R 입력을 읽지 않는다 (UI 버튼 요청은 별도 경로). Time.timeScale은 그대로.
            bool bCanAct = Gate != null && Gate.bIsStarted && !Combat.bIsDead && !LocalUiFocus.bInventoryOpen;
            float CameraYaw = FollowCamera != null && FollowCamera.bHasTarget ? FollowCamera.YawDegrees : transform.eulerAngles.y;
            Vector3 AimDirection = FollowCamera != null && FollowCamera.bHasTarget ? FollowCamera.Forward : transform.forward;

            FCombatInput Input = bCanAct
                ? InputReader.ReadCombatInput(CameraYaw, AimDirection)
                : new FCombatInput { CameraYawDegrees = CameraYaw, AimDirection = AimDirection };

            // [2026-11-04 추가] 활 조준 (DEC-032): 조준 중이면 카메라를 어깨 너머 시점으로, 발사는 조준선 지점을 향하게 한다. 로컬 전용(동기화 없음).
            if (FollowCamera != null && FollowCamera.bHasTarget)
            {
                // [2026-11-04 변경] 완충 후 장력 흔들림 세기도 넘긴다 (DEC-033) — 조준점이 실제로 흔들린다
                Combat.TryGetAimSway(out float SwayAmplitude, out float SwayFrequency);
                FollowCamera.SetAiming(bCanAct && Combat.bIsAiming, SwayAmplitude, SwayFrequency);
                Input.bHasAimPoint = FollowCamera.TryGetAimPoint(transform, out Input.AimPoint);
            }

            NearbyPickup = bCanAct ? WorldItem.FindNearestPickup(transform.position) : null;
            SetPickupHighlight(NearbyPickup);

            if (bCanAct)
            {
                // T: 시야각 안 가장 가까운 적에게 캐릭터 방향 고정 / 해제 (DEC-010·011)
                // [2026-10-30 변경] 원거리 장비 중에는 T를 무시한다 (DEC-012)
                if (InputReader.bLockOnPressed && Combat.LockOn != null && Combat.bCanLockOn)
                {
                    Combat.LockOn.Toggle(transform.position, AimDirection);
                }

                // 1/2: 무기 슬롯 전환 (해금된 슬롯만, 행동 중이 아닐 때만)
                if (Equipment != null && Combat.bCanSwapWeapon)
                {
                    if (InputReader.bEquipSlot1Pressed) TryEquipSlot(0);
                    else if (InputReader.bEquipSlot2Pressed) TryEquipSlot(1);
                }

                // E: 줍기 (근처 소모품·장비). 재화는 호스트가 자동 흡수한다
                if (InputReader.bInteractPressed && NearbyPickup != null && NearbyPickup.TryGetComponent(out NetworkWorldItem Pickup))
                {
                    Pickup.RequestPickupRpc();
                }

                // R: 소모품 사용 [2026-11-04 변경] 공유 회복약(기본 물약 ID)을 호스트에 요청
                if (InputReader.bUseItemPressed && Combat.bCanSwapWeapon)
                {
                    RequestUseItem(ItemIds.Potion);
                }
            }

            Combat.Tick(Time.time, Time.deltaTime, in Input);
        }

        // ---- [2026-11-04 변경] 무기 장착 (공유 인벤토리 보유 기준, DESIGN-GAMEPLAY-INV-001 §5·6) ----
        // 장착은 수량을 소비하지 않는다. EquippedSlot은 플레이어마다 독립이라 기본은 두 플레이어가 같은 무기를 동시에 장착할 수 있다 (DEC-023 ①).
        // [2026-11-08 변경] DEC-054 장비 점유(수량 기준): 보유 수량 = 동시에 장착할 수 있는 인원. 다른 플레이어가 장착 중인 수가 보유 수량 이상이면 장착할 수 없다 (쌍검 2개로 시작, 활은 주운 수만큼).
        //  점유는 동료가 다른 장비로 바꾸거나(해제) 접속을 끊어 스폰이 풀리면 사라진다. 사망 중 점유 유지 여부는 미정이라 기존 흐름(사망해도 EquippedSlot 유지)을 그대로 둔다.
        // 권한: EquippedSlot은 기존대로 소유자 쓰기(networking.md 승인 구조, 변경 없음). 검증은 두 겹이다.
        //  (1) 소유자 측 TryEquipSlot — 1·2 키와 UI 버튼이 같은 함수. 정상 클라이언트의 미보유·점유 중 장착을 막는다.
        //  (2) 호스트 측 OnEquippedSlotChanged → ServerValidateEquip — 미보유 슬롯 또는 보유 수량을 넘겨 점유된 장비로 바뀐 것을 감지하면 소유자에게 되돌리라고 요청한다.
        //      동시 요청은 호스트가 먼저 받은 쪽이 남고 늦게 받은 쪽이 되돌아간다 (호스트가 값 변경을 받은 순서).
        // 한계: 소유자 쓰기 변수이므로 악의적 클라이언트가 (1)을 우회하고 되돌림 요청(2)마저 무시하면 그 클라이언트 화면/동기화상 미보유 무기가
        // 보일 수 있다. 호스트가 값을 강제로 쓸 수 없는 구조라서이며, 완전 차단은 서버 권한 RPC 전환(Authority 변경, 개발자 승인 필요)이 있어야 한다.
        // 전투 수치(피해량 등)는 호스트가 계산하므로 이 우회가 피해량 조작으로 이어지지는 않는다.

        /// <summary>이 슬롯에 연결된 아이템을 공유 인벤토리가 보유하는가. 슬롯에 아이템이 없거나 인벤토리가 아직 없으면 false.</summary>
        public bool IsSlotOwned(int Slot)
        {
            ItemData Item = Equipment != null ? Equipment.GetSlotItem(Slot) : null;
            PartyInventory Inventory = PartyInventory.Instance;
            return Item != null && Inventory != null && Inventory.IsSpawned && Inventory.Has(Item.Id);
        }

        public bool HasWeaponSlotFor(int ItemId)
        {
            return Equipment != null && Equipment.TryGetSlotForItem(ItemId, out _);
        }

        /// <summary>
        /// [2026-11-08 변경] DEC-054: 이 슬롯의 장비를 다른 플레이어들이 보유 수량만큼 이미 장착 중인가 (소유자 검사·호스트 검증 공용).
        /// 스폰된 플레이어 오브젝트만 세므로 접속 종료(스폰 해제)로 점유가 풀린다. 플레이어는 최대 2명이라 순회 비용은 없다.
        /// </summary>
        public bool IsSlotLockedByOther(int Slot)
        {
            ItemData Item = Equipment != null ? Equipment.GetSlotItem(Slot) : null;
            PartyInventory Inventory = PartyInventory.Instance;
            if (Item == null || Inventory == null || !Inventory.IsSpawned || NetworkManager == null || NetworkManager.SpawnManager == null)
            {
                return false;
            }

            int OtherHolders = 0;
            IReadOnlyList<NetworkObject> Players = NetworkManager.SpawnManager.PlayerObjects;
            for (int I = 0; I < Players.Count; I++)
            {
                NetworkObject Candidate = Players[I];
                if (Candidate != null && Candidate != NetworkObject && Candidate.TryGetComponent(out NetworkPlayer Other) && Other.IsSpawned && Other.EquippedItemId == Item.Id)
                {
                    OtherHolders++;
                }
            }

            return InventoryRules.IsEquipLocked(Inventory.GetCount(Item.Id), OtherHolders, EquippedItemId == Item.Id);
        }

        /// <summary>
        /// [2026-11-09 추가] 호스트 검증용: 이 슬롯의 장비를 장착 중인 플레이어 수(자신 포함)가 보유 수량을 넘는가.
        /// <see cref="IsSlotLockedByOther"/>는 "장착하기 전" 소유자 검사라 자기 장착을 예외로 두지만, 호스트는 값이 바뀐 뒤 검증하므로 자신을 포함해 센다
        /// (2026-11-08 2인 Play에서 게스트의 우회 기록이 되돌려지지 않던 결함 수정).
        /// </summary>
        public bool IsSlotOverOccupied(int Slot)
        {
            ItemData Item = Equipment != null ? Equipment.GetSlotItem(Slot) : null;
            PartyInventory Inventory = PartyInventory.Instance;
            if (Item == null || Inventory == null || !Inventory.IsSpawned || NetworkManager == null || NetworkManager.SpawnManager == null)
            {
                return false;
            }

            int Holders = 0;
            IReadOnlyList<NetworkObject> Players = NetworkManager.SpawnManager.PlayerObjects;
            for (int I = 0; I < Players.Count; I++)
            {
                NetworkObject Candidate = Players[I];
                if (Candidate != null && Candidate.TryGetComponent(out NetworkPlayer Other) && Other.IsSpawned && Other.EquippedItemId == Item.Id)
                {
                    Holders++;
                }
            }

            return InventoryRules.IsEquipOverOccupied(Inventory.GetCount(Item.Id), Holders);
        }

        /// <summary>UI 장착 버튼: 아이템 ID로 슬롯을 찾아 <see cref="TryEquipSlot"/>과 같은 검증으로 장착한다.</summary>
        public bool TryEquipItem(int ItemId)
        {
            return Equipment != null && Equipment.TryGetSlotForItem(ItemId, out int Slot) && TryEquipSlot(Slot);
        }

        public bool TryEquipSlot(int Slot)
        {
            if (!IsSpawned || !IsOwner || Equipment == null || Slot < 0 || Slot >= Equipment.SlotCount || Combat.bIsDead || !Combat.bCanSwapWeapon)
            {
                return false;
            }

            if (!IsSlotOwned(Slot))
            {
                return false; // 공유 인벤토리에 없는 무기
            }

            if (IsSlotLockedByOther(Slot))
            {
                return false; // [2026-11-08 추가] DEC-054: 보유 수량만큼 이미 점유된 장비
            }

            EquippedSlot.Value = (byte)Slot;
            return true;
        }

        /// <summary>[2026-11-06 추가] DEC-045: 소유자의 충전 시작·끝을 한 번씩만 기록한다. 새 충전마다 순번을 올린다.</summary>
        private void OnLocalChargePoseChanged(FChargePoseState Pose)
        {
            byte Sequence = ChargePoseSync.Value.Sequence;
            if (Pose.bCharging)
            {
                Sequence = unchecked((byte)(Sequence + 1));
            }

            ChargePoseSync.Value = FChargePoseSync.From(Pose, Sequence);
        }

        private void OnChargePoseSyncChanged(FChargePoseSync Previous, FChargePoseSync Current)
        {
            if (!IsOwner)
            {
                ApplyRemoteChargePose(Current);
            }
        }

        /// <summary>원격: 받은 시각을 시작 시각으로 삼는다 (트리거·위치 보간과 같은 지연선상에서 재생).</summary>
        private void ApplyRemoteChargePose(in FChargePoseSync Sync)
        {
            if (Sync.bCharging)
            {
                AnimatorDriver.BeginChargePose(Time.time, Sync.FullChargeSeconds, Sync.StartRatio);
            }
            else
            {
                AnimatorDriver.EndChargePose();
            }
        }

        private void OnEquippedSlotChanged(byte Previous, byte Current)
        {
            Equipment?.Equip(Current);
            if (IsServer)
            {
                ServerValidateEquip(Current);
            }

            if (IsOwner)
            {
                LocalStateChanged?.Invoke();
            }
        }

        /// <summary>
        /// 호스트: 보유하지 않은 무기로 바뀌었거나 [2026-11-08 추가] 보유 수량을 넘겨 점유된 장비로 바뀌었으면(DEC-054) 소유자에게 기본 슬롯(0)으로 되돌리게 한다.
        /// 인벤토리가 아직 없으면 판단하지 않는다. 같은 장비를 두 명이 동시에 요청하면 호스트가 먼저 받은 변경은 통과하고 늦은 변경에서 상대가 장착 중으로 보여 되돌아간다.
        /// </summary>
        private void ServerValidateEquip(byte Slot)
        {
            PartyInventory Inventory = PartyInventory.Instance;
            if (Equipment == null || Inventory == null || !Inventory.IsSpawned)
            {
                return;
            }

            if (!IsSlotOwned(Slot))
            {
                Debug.LogWarning($"[NetworkPlayer] 보유하지 않은 무기 슬롯 {Slot} 장착 감지 (클라이언트 {OwnerClientId}) → 기본 슬롯으로 되돌림 요청", this);
                RevertEquipRpc();
                return;
            }

            // [2026-11-09 변경] 값이 바뀐 뒤의 검증이므로 자신을 포함해 센다 (IsSlotLockedByOther는 자기 장착을 예외로 둬 되돌림이 안 됐음)
            if (IsSlotOverOccupied(Slot))
            {
                Debug.LogWarning($"[NetworkPlayer] 보유 수량을 넘겨 점유된 장비 슬롯 {Slot} 장착 감지 (클라이언트 {OwnerClientId}, DEC-054) → 기본 슬롯으로 되돌림 요청", this);
                RevertEquipRpc();
            }
        }

        [Rpc(SendTo.Owner)]
        private void RevertEquipRpc()
        {
            EquippedSlot.Value = 0;
        }

        // ---- [2026-11-02 추가] 연출 복제 (소유자 → 다른 피어, 표시용) ----

        private void OnFeedbackCueTriggered(EFeedbackCue Cue, Vector3 Position)
        {
            if (!IsSpawned || NetworkManager == null || NetworkManager.ConnectedClientsList.Count <= 1) return;
            PlayFeedbackCueRpc(new FFeedbackCueMessage { Cue = (byte)Cue, Position = Position });
        }

        [Rpc(SendTo.NotMe)]
        private void PlayFeedbackCueRpc(FFeedbackCueMessage Msg)
        {
            Feedback?.PlayReplicated((EFeedbackCue)Msg.Cue, Msg.Position);
        }

        // ---- 보고 (소유자 → 호스트) ----

        private void OnAttackHit(FAttackHitEvent Hit)
        {
            if (Hit.Target == null || !Hit.Target.Owner.TryGetComponent(out NetworkObject TargetObject))
            {
                return;
            }

            ReportMeleeHitRpc(new FMeleeHitReportMessage
            {
                TargetNetworkObjectId = TargetObject.NetworkObjectId,
                AttackInstanceId = Hit.AttackInstanceId,
                Skill = (byte)Hit.Skill,
                ComboIndex = Hit.ComboIndex,
                bMarkCondition = Hit.bMarkCondition,
                ChargePercent = Hit.ChargePercent,
                Point = Hit.Point,
                bEmpowered = Hit.bEmpowered // [2026-11-13 추가] 패링 강화
            });
        }

        private void OnIncomingAttackJudged(FIncomingAttackJudgement Judgement)
        {
            if (Judgement.AttackerRoot == null || !Judgement.AttackerRoot.TryGetComponent(out NetworkObject AttackerObject))
            {
                return;
            }

            ReportIncomingAttackRpc(new FIncomingAttackReportMessage
            {
                AttackerNetworkObjectId = AttackerObject.NetworkObjectId,
                AttackInstanceId = Judgement.AttackInstanceId,
                Result = (byte)Judgement.Result,
                bPreciseDodge = Judgement.bPreciseDodge,
                GuardStamina = Judgement.GuardStamina // [2026-11-13 추가] 가드
            });
        }

        private void OnProjectileFired(FProjectileLaunch Launch)
        {
            FireProjectileRpc(new FProjectileLaunchMessage
            {
                AttackInstanceId = Launch.AttackInstanceId,
                Origin = Launch.Origin,
                Velocity = Launch.Velocity
            });
        }

        [Rpc(SendTo.Server)]
        private void ReportMeleeHitRpc(FMeleeHitReportMessage Msg)
        {
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(Msg.TargetNetworkObjectId, out NetworkObject Target)
                && Target.TryGetComponent(out NetworkEnemy Enemy))
            {
                // [2026-10-31 변경] 호스트가 이 플레이어의 설정·복제 장비 정의·오행을 직접 읽는다 (DEC-014, Phase B)
                Enemy.ServerApplyMeleeHit(this, in Msg);
            }
        }

        [Rpc(SendTo.Server)]
        private void ReportIncomingAttackRpc(FIncomingAttackReportMessage Msg)
        {
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(Msg.AttackerNetworkObjectId, out NetworkObject Attacker)
                && Attacker.TryGetComponent(out NetworkEnemy Enemy))
            {
                Enemy.ServerResolveIncomingAttack(this, in Msg);
            }
        }

        /// <summary>다른 피어는 같은 궤적의 연출용 투사체만 만든다. 판정은 발사자가 했다.</summary>
        [Rpc(SendTo.NotMe)]
        private void FireProjectileRpc(FProjectileLaunchMessage Msg)
        {
            Combat.SpawnCosmeticProjectile(Msg.Origin, Msg.Velocity);
        }

        // ---- [2026-11-02 추가] 플레이어 식별 (호스트 전용, DEC-022) ----

        /// <summary>
        /// 다른 스폰된 플레이어가 쓰는 슬롯을 빼고 가장 작은 번호를 배정하고 자동 닉네임을 확정한다.
        /// 별도 상태가 없어 세션 종료 리셋이 필요 없고, 퇴장한 플레이어의 슬롯은 자연히 비어 재접속 시 재사용된다.
        /// </summary>
        private void ServerAssignIdentity()
        {
            UsedSlotBuffer.Clear();
            IReadOnlyList<NetworkObject> Players = NetworkManager.SpawnManager.PlayerObjects;
            for (int I = 0; I < Players.Count; I++)
            {
                NetworkObject Po = Players[I];
                if (Po != null && Po != NetworkObject && Po.TryGetComponent(out NetworkPlayer Other) && Other.PlayerSlot.Value > 0)
                {
                    UsedSlotBuffer.Add(Other.PlayerSlot.Value);
                }
            }

            int Slot = PlayerIdentityRules.FindLowestFreeSlot(UsedSlotBuffer);
            PlayerSlot.Value = (byte)Mathf.Clamp(Slot, 1, 255);
            Nickname.Value = new FixedString64Bytes(PlayerIdentityRules.ResolveNickname(string.Empty, Slot));
        }

        /// <summary>소유자의 닉네임 요청. 호스트가 규칙으로 검증해 확정한다 (실패 시 자동 이름 유지). 로비 입력 UI가 생기면 이 경로를 그대로 쓴다.</summary>
        [Rpc(SendTo.Server)]
        private void RequestNicknameRpc(FixedString64Bytes Requested)
        {
            if (PlayerSlot.Value == 0)
            {
                return; // 아직 배정 전이면 무시 (OnNetworkSpawn 순서상 발생하지 않음)
            }

            Nickname.Value = new FixedString64Bytes(PlayerIdentityRules.ResolveNickname(Requested.ToString(), PlayerSlot.Value));
        }

        // ---- 호스트 소유 상태 ----

        public void ServerApplyDamage(float Damage)
        {
            if (!IsServer || Damage <= 0f)
            {
                return;
            }

            // [2026-11-18 추가] DEC-071 (개발자 결정): 컷씬 중에는 플레이어가 피해를 받지 않는다 — 조작이 잠겨 피할 수 없다.
            // 컷씬 잠금은 모든 피어가 같은 상태 값으로 걸므로 호스트의 잠금 여부가 곧 컷씬 진행 여부다. 두 플레이어 모두에게 적용된다.
            if (GameplayInputLock.bLocked)
            {
                return;
            }

            Health.Value = Mathf.Max(0f, Health.Value - Damage);
        }

        // [2026-11-04 변경] 아이템 획득(ServerReceiveItem)은 NetworkWorldItem → PartyInventory.ServerTryAdd로 이동했다 (공유 인벤토리).

        /// <summary>
        /// 소유자가 아이템 사용을 요청한다 (R 단축키·인벤토리 USE 버튼 공용). 아이템 ID만 보낸다 — 사용 수량(1)과 회복량은 호스트가 정한다.
        /// 클라이언트 측 사전 검사는 불필요한 RPC를 줄이는 용도일 뿐이고, 최종 판정은 호스트의 <see cref="UseItemRpc"/>.
        /// </summary>
        public bool RequestUseItem(int ItemId)
        {
            PartyInventory Inventory = PartyInventory.Instance;
            if (!IsSpawned || !IsOwner || Combat.bIsDead || ItemId <= 0 || ItemId > ushort.MaxValue
                || Inventory == null || !Inventory.IsSpawned || !Inventory.Has(ItemId))
            {
                return false;
            }

            UseItemRpc((ushort)ItemId);
            return true;
        }

        /// <summary>
        /// 호스트 검증: 요청자=이 오브젝트의 소유자(RequireOwnership 기본값), 카탈로그에 있는 사용 가능 소모품인지, 사망 여부, 공유 수량.
        /// 호스트가 RPC를 도착 순서대로 처리하므로 회복약 1개에 두 명이 동시에 눌러도 먼저 처리된 한 명만 성공한다.
        /// HP 회복은 이 RPC를 보낸 플레이어(이 오브젝트)에게만 적용한다. HP가 가득이어도 소비되는 기존 규칙 유지.
        /// </summary>
        [Rpc(SendTo.Server)]
        private void UseItemRpc(ushort ItemId)
        {
            PartyInventory Inventory = PartyInventory.Instance;
            if (Inventory == null || !Inventory.IsSpawned || Health.Value <= 0f)
            {
                return;
            }

            if (!Inventory.TryGetItem(ItemId, out ItemData Item) || !Item.bUsable || Item.Kind != EItemKind.Consumable)
            {
                return;
            }

            if (!Inventory.ServerTryConsume(ItemId, 1))
            {
                return; // 수량 0 (다른 플레이어가 먼저 썼음)
            }

            Health.Value = InventoryRules.ApplyHeal(Health.Value, Combat.CombatConfig.MaxHealth, Item.HealAmount);
            NotifyItemUsedRpc();
        }

        /// <summary>
        /// [2026-11-09 추가] 인벤토리 UI 드래그 드롭 요청. 아이템 ID와 수량만 보낸다 — 위치·차감·장비 점유 판정은 호스트가 한다.
        /// 클라이언트 측 사전 검사는 불필요한 RPC를 줄이는 용도이고 최종 판정은 호스트의 <see cref="DropItemRpc"/> → <see cref="PartyInventory.ServerTryDrop"/>.
        /// </summary>
        public bool RequestDropItem(int ItemId, int Amount)
        {
            PartyInventory Inventory = PartyInventory.Instance;
            if (!IsSpawned || !IsOwner || Combat.bIsDead || ItemId <= 0 || ItemId > ushort.MaxValue || Amount <= 0 || Amount > ushort.MaxValue
                || Inventory == null || !Inventory.IsSpawned || !Inventory.Has(ItemId))
            {
                return false;
            }

            DropItemRpc((ushort)ItemId, (ushort)Amount);
            return true;
        }

        /// <summary>호스트 검증: 요청자=이 오브젝트의 소유자(RequireOwnership 기본값). 위치는 호스트가 이 플레이어의 현재 위치로 계산한다 (클라이언트가 위치를 보내지 않는다).</summary>
        [Rpc(SendTo.Server)]
        private void DropItemRpc(ushort ItemId, ushort Amount)
        {
            PartyInventory Inventory = PartyInventory.Instance;
            if (Inventory == null || !Inventory.IsSpawned)
            {
                return;
            }

            Inventory.ServerTryDrop(this, ItemId, Amount);
        }

        /// <summary>사용 연출(사운드·이펙트)을 모든 피어에서 이 플레이어 위치에 재생한다. 표시 전용.</summary>
        [Rpc(SendTo.Everyone)]
        private void NotifyItemUsedRpc()
        {
            Feedback?.PlayReplicated(EFeedbackCue.ItemUse);
        }

        /// <summary>디버그 HUD의 부활 버튼. 소유자가 요청하면 호스트가 활성 체크포인트에서 재시작시킨다 (정식 경로는 동료 부활·전멸 재시작).</summary>
        public void RequestRespawn()
        {
            if (IsOwner)
            {
                RequestRespawnRpc();
            }
        }

        [Rpc(SendTo.Server)]
        private void RequestRespawnRpc()
        {
            // [2026-11-01 변경] 체크포인트 매니저가 있으면 그 규칙으로 (DEC-018)
            if (PartyRespawnManager.Instance != null)
            {
                PartyRespawnManager.Instance.ServerRespawnPlayerAtCheckpoint(this);
                return;
            }

            RespawnPosition.Value = GetSpawnPosition(OwnerClientId);
            Health.Value = Combat.CombatConfig.MaxHealth;
        }

        // ---- [2026-11-01 추가] 사망·부활 (호스트 전용, DEC-018) ----

        /// <summary>동료 부활: 쓰러진 자리에서 일어난다. 체력은 규칙 비율. [2026-11-04 변경] 물약 리필은 공유라 PartyRespawnManager가 한 번만 한다.</summary>
        public void ServerReviveInPlace(float NewHealth)
        {
            if (!IsServer || Health.Value > 0f) return;
            ReviveProgress.Value = 0f;
            RespawnPosition.Value = transform.position;
            Health.Value = Mathf.Max(1f, NewHealth);
        }

        /// <summary>전멸 재시작 또는 디버그 부활: 지정 위치에서 체력 전부로. [2026-11-04 변경] 물약 리필은 호출자(PartyRespawnManager)가 공유 인벤토리에 한 번만 적용.</summary>
        public void ServerRespawnAt(Vector3 Position)
        {
            if (!IsServer) return;
            ReviveProgress.Value = 0f;
            RespawnPosition.Value = Position;
            if (Health.Value > 0f)
            {
                // 살아 있는 플레이어도 체크포인트로 옮긴다 (전멸 재시작은 전원). HP를 0→max로 흔들지 않고 위치만 보낸다.
                Health.Value = Combat.CombatConfig.MaxHealth;
                TeleportOwnerRpc(Position);
                return;
            }

            Health.Value = Combat.CombatConfig.MaxHealth;
        }

        // ---- [2026-11-01 추가] 체크포인트 스냅샷 적용 (호스트 → 이 플레이어, Phase F, DEC-019) ----

        /// <summary>이어하기 스냅샷의 내 슬롯 값을 적용한다. 호스트 소유 값은 바로 쓰고, 소유자 소유 값(오행·장착 슬롯)은 소유자에게 보내 쓰게 한다.</summary>
        public void ServerApplySnapshot(FPlayerSnapshot Snapshot, FPartySnapshot Party)
        {
            if (!IsServer) return;
            // [2026-11-04 변경] 재화·무기 보유는 공유 PartyInventory.ServerApplySnapshot이 적용한다. 여기서는 플레이어별 값(오행·장착 슬롯)만.
            // 인벤토리 적용 시점과 무관하게 판정하도록 PartyInventory 대신 스냅샷의 보유 항목으로 슬롯 유효성을 본다.
            int Slot = Snapshot.EquippedSlot;
            ItemData SlotItem = Equipment != null ? Equipment.GetSlotItem(Slot) : null;
            if (Slot < 0 || Slot >= 8 || SlotItem == null || Party.GetCount(SlotItem.Id) <= 0) Slot = 0; // 보유하지 않은 슬롯이면 기본 무기
            // [2026-11-11 변경] 저장 당시 명식 유지 (DEC-019 ④ → DEC-059). 명식은 호스트 소유라 여기서 바로 쓴다.
            // 명식 필드가 없는 옛 파일(0)이나 깨진 값은 건너뛴다 — 그때는 소유자가 보낸 확정 명식(없으면 새 무작위)이 그대로 쓰인다. 옛 Element 값만으로는 명식을 되살릴 수 없다.
            ulong SavedChart = unchecked((ulong)Snapshot.SajuChart);
            if (SajuChartRules.TryUnpack(SavedChart, out _, out _))
            {
                SajuChartValue.Value = SavedChart;
            }

            ApplySnapshotOwnerValuesRpc((byte)Slot);
        }

        // ---- [2026-11-11 추가] 명식 확정 (DEC-059) ----

        /// <summary>
        /// 소유자가 호스트에 보낼 명식. 메인 화면에서 확정한 값이 있으면 그것, 없으면(개발 씬) 인스펙터 날짜로 일주만 정하고 나머지는 무작위.
        /// 인스펙터 날짜가 없는 날짜면 전부 무작위 (기획안 원안).
        /// </summary>
        private ulong ResolveLocalSajuChart()
        {
            ulong Confirmed = LocalPlayerProfile.ConfirmedSajuChart;
            if (SajuChartRules.TryUnpack(Confirmed, out _, out _))
            {
                return Confirmed;
            }

            System.Random Random = new System.Random(System.Guid.NewGuid().GetHashCode());
            if (!SajuChartRules.IsValidSolarDate(BirthYear, BirthMonth, BirthDay))
            {
                return SajuChartRules.Pack(SajuChartRules.Generate(Random), false);
            }

            int DayOffset = bDebugVaryBirthDayByClient ? (int)(OwnerClientId * 2) : 0;
            int DayPillar = SajuChartRules.ComputeDaySexagenaryIndex(BirthYear, BirthMonth, BirthDay) + DayOffset;
            // [2026-11-11 변경] 개발 씬은 일주 번호를 시드로 써서 매번 같은 명식이 나오게 한다 — 배율이 피해에 들어가므로 /combat-smoke 피해 기대값이 고정돼야 한다.
            return SajuChartRules.Pack(SajuChartRules.GenerateWithDayPillar(new System.Random(DayPillar), DayPillar), true);
        }

        /// <summary>
        /// 호스트: 명식은 한 번만 확정한다 (사망·재도전·재접속에도 유지 — 기획안 8장·11-2). 이미 있으면 무시.
        /// 받은 값이 유효한 60갑자가 아니거나 월간·시간이 규칙(4-4·4-5 표)과 다르면 버리고 호스트가 새로 뽑는다.
        /// </summary>
        [Rpc(SendTo.Server)]
        private void SubmitSajuChartRpc(ulong Packed, RpcParams Params = default)
        {
            // 자기 플레이어의 명식만 낼 수 있다
            if (Params.Receive.SenderClientId != OwnerClientId || SajuChartRules.TryUnpack(SajuChartValue.Value, out _, out _))
            {
                return;
            }

            if (!SajuChartRules.TryUnpack(Packed, out _, out _))
            {
                Debug.LogWarning($"{nameof(NetworkPlayer)}: client {OwnerClientId} sent an invalid saju chart (0x{Packed:X}); host generated a random one instead.", this);
                ServerSajuRandom ??= new System.Random(System.Guid.NewGuid().GetHashCode());
                Packed = SajuChartRules.Pack(SajuChartRules.Generate(ServerSajuRandom), false);
            }

            SajuChartValue.Value = Packed;
        }

        [Rpc(SendTo.Owner)]
        private void ApplySnapshotOwnerValuesRpc(byte Slot)
        {
            if (Equipment != null && Slot < Equipment.SlotCount)
            {
                EquippedSlot.Value = Slot;
            }
        }

        [Rpc(SendTo.Owner)]
        private void TeleportOwnerRpc(Vector3 Position)
        {
            TeleportLocal(Position);
        }

        private void TeleportLocal(Vector3 Position)
        {
            Motor.Teleport(Position);
            if (TryGetComponent(out NetworkTransform Transform))
            {
                Transform.Teleport(Position, transform.rotation, transform.localScale);
            }
        }

        private void OnHealthChanged(float Previous, float Current)
        {
            if (!IsOwner)
            {
                return;
            }

            // [2026-11-09 추가] 피격 연출: HP가 줄었으면 데미지 비율로 재생, 체력 비율은 항상 갱신(저체력 비네팅·회복 페이드). 소유자 분기 안이라 동료 피격은 영향 없음.
            if (HitFeedback != null)
            {
                if (Current < Previous && Previous > 0f)
                {
                    HitFeedback.Play(ComputeHealthRatio(Previous - Current));
                }

                HitFeedback.SetHealthRatio(ComputeHealthRatio(Current));
            }

            if (Previous <= 0f && Current > 0f && Combat.bIsDead)
            {
                // [2026-11-01 변경] 부활 위치는 호스트가 정한 RespawnPosition (동료 부활 = 제자리, 전멸 = 체크포인트)
                Combat.ResetForRespawn(Time.time);
                TeleportLocal(RespawnPosition.Value);
            }

            Combat.SetHealth(Current, Time.time);
        }

        /// <summary>[2026-11-09 추가] 체력(또는 체력 변화량)을 최대 체력 대비 비율로. 최대 체력이 0 이하면 0.</summary>
        private float ComputeHealthRatio(float Health)
        {
            float MaxHealth = Combat.CombatConfig.MaxHealth;
            return MaxHealth > 0f ? Health / MaxHealth : 0f;
        }

        // ---- 스파이크 보조 ----

        /// <summary>첫 스폰 위치. 활성 체크포인트(이어하기면 저장된 인덱스, 아니면 0)의 슬롯 위치, 없으면 클라이언트 ID 간격 규칙 [임시].</summary>
        private Vector3 GetSpawnPosition(ulong InClientId)
        {
            int Slot = InClientId == NetworkManager.ServerClientId ? 0 : 1;
            // [2026-11-01 변경] 이어하기로 활성 체크포인트가 올라가 있으면 거기서 시작 (Phase F, DEC-019)
            PartyRespawnManager Party = PartyRespawnManager.Instance;
            int Index = Party != null && Party.IsSpawned ? Party.ActiveCheckpointIndex.Value : 0;
            if (Checkpoint.TryGetSpawnPosition(Index, Slot, out Vector3 Position) || (Index != 0 && Checkpoint.TryGetSpawnPosition(0, Slot, out Position)))
            {
                return Position;
            }

            return new Vector3(InClientId * SpawnSpacing, 0.05f, 0f);
        }

        /// <summary>호스트/접속자를 머리 위 표식 색으로 구분한다. OwnerClientId는 모든 피어가 알고 있어 동기화가 필요 없다.</summary>
        private void ApplyOwnerTint()
        {
            if (TintRenderers == null || TintRenderers.Length == 0)
            {
                return;
            }

            PropertyBlock ??= new MaterialPropertyBlock();
            Color Tint = OwnerClientId == NetworkManager.ServerClientId ? HostColor : GuestColor;
            PropertyBlock.SetColor(BaseColorId, Tint);
            PropertyBlock.SetColor(LegacyColorId, Tint);

            foreach (Renderer TargetRenderer in TintRenderers)
            {
                if (TargetRenderer != null)
                {
                    TargetRenderer.SetPropertyBlock(PropertyBlock);
                }
            }
        }
    }
}
