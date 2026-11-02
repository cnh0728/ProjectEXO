using System.Collections.Generic;
using ProjectEXO.Combat.Core;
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

        [Header("스파이크 표시")]
        [SerializeField] private Renderer[] TintRenderers;
        [SerializeField] private Color HostColor = new Color(0.25f, 0.55f, 1f);
        [SerializeField] private Color GuestColor = new Color(1f, 0.45f, 0.3f);
        [SerializeField] private float SpawnSpacing = 2.5f;

        [Header("인벤토리 [임시]")]
        /// <summary>시작 시 해금된 무기 슬롯 비트마스크 (bit0 = 슬롯 0 검). 활은 월드에서 주워 해금한다.</summary>
        [SerializeField] private byte InitialUnlockedWeaponMask = 1;
        [SerializeField] private byte ConsumableSlotCapacity = 5;

        [Header("사주 [임시 개발용] — 생년월일은 로컬에서만 쓰고 오행만 동기화 (DEC-004)")]
        // [2026-10-31 추가] Phase B. 실제 입력 UI가 생기기 전까지 인스펙터 값으로 대신한다.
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
        /// <summary>[2026-10-31 추가] 소유자가 로컬 생년월일로 계산해 쓰는 오행. 호스트는 이 값으로 주스킬 보정·태세 보너스를 계산한다.</summary>
        public readonly NetworkVariable<byte> ElementValue = new NetworkVariable<byte>((byte)EFiveElement.None, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        /// <summary>장착 슬롯. 소유자가 쓰고 모든 피어가 같은 무기 프리팹을 붙인다.</summary>
        public readonly NetworkVariable<byte> EquippedSlot = new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        // [2026-10-30 추가] 호스트 소유 인벤토리 (DEC-011)
        public readonly NetworkVariable<int> Currency = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<byte> ConsumableCount = new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<float> ConsumableHealAmount = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<byte> UnlockedWeaponMask = new NetworkVariable<byte>(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        // [2026-11-02 추가] 플레이어 식별 (DEC-022). 클라이언트 ID와 별개로 호스트가 배정·확정하며 모든 피어가 읽는다.
        /// <summary>참가 순서 슬롯 (1부터). 0은 미배정. 호스트가 빈 번호 중 가장 작은 값을 준다 (<see cref="PlayerIdentityRules.FindLowestFreeSlot"/>).</summary>
        public readonly NetworkVariable<byte> PlayerSlot = new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>확정 닉네임. 호스트가 <see cref="PlayerIdentityRules.ResolveNickname"/>로 정한다. 지금은 자동 이름 <c>Player {슬롯}</c>, 로비 입력이 생기면 요청값 검증 후 확정.</summary>
        public readonly NetworkVariable<FixedString64Bytes> Nickname = new NetworkVariable<FixedString64Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>호스트가 슬롯 배정 때 쓰는 재사용 버퍼 (할당 방지).</summary>
        private static readonly List<int> UsedSlotBuffer = new List<int>(4);

        private ThirdPersonFollowCamera FollowCamera;
        // [2026-11-02 추가] 연출 재생기 (사운드·이펙트). 소유자가 일으킨 큐는 다른 피어에 복제한다.
        private PlayerFeedbackPlayer Feedback;
        private MaterialPropertyBlock PropertyBlock;
        // [2026-11-01 추가] 이어하기 스냅샷의 오행이 적용됐으면 생년월일 재계산으로 덮어쓰지 않는다 (Phase F, DEC-019 ④)
        private bool bElementFromSnapshot;

        public PlayerCombatController CombatController => Combat;
        /// <summary>[2026-11-02 추가] 참가 순서 슬롯 (1부터, 0 = 미배정).</summary>
        public int Slot => PlayerSlot.Value;
        public bool bIsDead => Health.Value <= 0f && IsSpawned;
        /// <summary>[2026-10-31 추가] 이 플레이어의 오행 (모든 피어에서 읽기 가능).</summary>
        public EFiveElement Element => (EFiveElement)ElementValue.Value;
        public EPlayerSkill PrimarySkill => SajuRules.GetPrimarySkill(Element);
        /// <summary>[2026-10-31 추가] 호스트가 배율을 구할 때 쓰는 복제된 장비 정의 (DEC-014).</summary>
        public WeaponDefinition CurrentWeaponDefinition => Equipment != null ? Equipment.CurrentDefinition : null;
        /// <summary>HUD용: 지금 E로 주울 수 있는 가장 가까운 아이템 (소유자만 갱신).</summary>
        public WorldItem NearbyPickup { get; private set; }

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
                UnlockedWeaponMask.Value = InitialUnlockedWeaponMask;
                // [2026-11-01 추가] 이어하기: 저장된 스냅샷이 있으면 체크포인트·인벤토리·오행을 되살린다 (Phase F, DEC-019). 스폰 위치 계산보다 먼저.
                CheckpointSaveService.Instance?.ServerApplyToPlayer(this);
                // [2026-11-01 변경] 첫 스폰 위치는 활성 체크포인트에서 (이어하기면 저장된 인덱스, 아니면 0)
                RespawnPosition.Value = GetSpawnPosition(OwnerClientId);
            }

            // 장비는 모든 피어에서 같은 슬롯을 붙인다
            EquippedSlot.OnValueChanged += OnEquippedSlotChanged;
            // [2026-11-02 추가] 물약 사용 연출: 개수가 줄어드는 것을 모든 피어가 보므로 RPC 없이 각자 재생
            Feedback = GetComponent<PlayerFeedbackPlayer>();
            ConsumableCount.OnValueChanged += OnConsumableCountChanged;
            if (Equipment != null)
            {
                Equipment.Equip(EquippedSlot.Value);
            }

            if (!IsOwner)
            {
                InputReader.DisableInput();
                return;
            }

            // [2026-10-31 추가] 생년월일 → 오행은 로컬에서 한 번만 계산하고 결과만 동기화한다 (Combat_Player.md §5.1, §11-8)
            if (!bElementFromSnapshot)
            {
                int DayOffset = bDebugVaryBirthDayByClient ? (int)(OwnerClientId * 2) : 0;
                ElementValue.Value = (byte)SajuRules.ComputeElement(BirthYear, BirthMonth, BirthDay + DayOffset);
            }

            // [2026-11-02 추가] 로비 확장 지점: 로컬 프로필에 요청 닉네임이 있으면 호스트에 보낸다 (지금은 비어 있어 보내지 않음, DEC-022 ③)
            if (PlayerIdentityRules.TryNormalizeNickname(LocalPlayerProfile.RequestedNickname, out string Requested))
            {
                RequestNicknameRpc(new FixedString64Bytes(Requested));
            }

            if (NetAnimator != null)
            {
                AnimatorDriver.SetTriggerSink(new NetworkAnimatorTriggerSink(NetAnimator));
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
        }

        public override void OnNetworkDespawn()
        {
            EquippedSlot.OnValueChanged -= OnEquippedSlotChanged;
            ConsumableCount.OnValueChanged -= OnConsumableCountChanged;
            if (!IsOwner)
            {
                return;
            }

            if (Feedback != null) Feedback.CueTriggered -= OnFeedbackCueTriggered;
            Combat.AttackHit -= OnAttackHit;
            Combat.IncomingAttackJudged -= OnIncomingAttackJudged;
            Combat.ProjectileFired -= OnProjectileFired;
            Health.OnValueChanged -= OnHealthChanged;

            InputReader.DisableInput();
            AnimatorDriver.SetTriggerSink(null);
            NearbyPickup = null;
            bElementFromSnapshot = false;
            if (FollowCamera != null)
            {
                FollowCamera.ClearTarget();
                FollowCamera = null;
            }
        }

        private void Update()
        {
            if (!IsSpawned || !IsOwner)
            {
                return;
            }

            NetworkSessionGate Gate = NetworkSessionGate.Instance;
            bool bCanAct = Gate != null && Gate.bIsStarted && !Combat.bIsDead;
            float CameraYaw = FollowCamera != null && FollowCamera.bHasTarget ? FollowCamera.YawDegrees : transform.eulerAngles.y;
            Vector3 AimDirection = FollowCamera != null && FollowCamera.bHasTarget ? FollowCamera.Forward : transform.forward;

            FCombatInput Input = bCanAct
                ? InputReader.ReadCombatInput(CameraYaw, AimDirection)
                : new FCombatInput { CameraYawDegrees = CameraYaw, AimDirection = AimDirection };

            NearbyPickup = bCanAct ? WorldItem.FindNearestPickup(transform.position) : null;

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

                // R: 소모품 사용
                if (InputReader.bUseItemPressed && ConsumableCount.Value > 0 && Combat.bCanSwapWeapon)
                {
                    UseConsumableRpc();
                }
            }

            Combat.Tick(Time.time, Time.deltaTime, in Input);
        }

        private void TryEquipSlot(int Slot)
        {
            if (Equipment == null || Slot < 0 || Slot >= Equipment.SlotCount)
            {
                return;
            }

            if ((UnlockedWeaponMask.Value & (1 << Slot)) == 0)
            {
                return; // 아직 줍지 않은 장비
            }

            EquippedSlot.Value = (byte)Slot;
        }

        private void OnEquippedSlotChanged(byte Previous, byte Current)
        {
            Equipment?.Equip(Current);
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

        private void OnConsumableCountChanged(byte Previous, byte Current)
        {
            if (Current < Previous) Feedback?.PlayReplicated(EFeedbackCue.ItemUse); // 줄어들 때만 = 사용 (줍기·리필은 늘어남)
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
                Point = Hit.Point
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
                bPreciseDodge = Judgement.bPreciseDodge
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

            Health.Value = Mathf.Max(0f, Health.Value - Damage);
        }

        /// <summary>[2026-10-30 추가] 월드 아이템이 호스트에서 검증을 마치고 넘겨 준다 (DEC-011).</summary>
        public void ServerReceiveItem(FItemDefinition Item)
        {
            if (!IsServer || Item == null)
            {
                return;
            }

            switch (Item.Kind)
            {
                case EItemKind.Currency:
                    Currency.Value += Mathf.Max(0, Item.Amount);
                    break;
                case EItemKind.Consumable:
                    // 소모품 슬롯은 한 종류만 둔다 [임시]. 회복량은 마지막에 주운 아이템 기준
                    ConsumableHealAmount.Value = Item.HealAmount;
                    ConsumableCount.Value = (byte)Mathf.Min(ConsumableSlotCapacity, ConsumableCount.Value + Mathf.Max(1, Item.Amount));
                    break;
                case EItemKind.Equipment:
                    if (Item.Amount >= 0 && Item.Amount < 8)
                    {
                        UnlockedWeaponMask.Value = (byte)(UnlockedWeaponMask.Value | (1 << Item.Amount));
                    }
                    break;
            }
        }

        [Rpc(SendTo.Server)]
        private void UseConsumableRpc()
        {
            if (ConsumableCount.Value == 0 || Health.Value <= 0f)
            {
                return;
            }

            ConsumableCount.Value--;
            Health.Value = Mathf.Min(Combat.CombatConfig.MaxHealth, Health.Value + Mathf.Max(0f, ConsumableHealAmount.Value));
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

        /// <summary>동료 부활: 쓰러진 자리에서 일어난다. 체력은 규칙 비율, 물약은 리필.</summary>
        public void ServerReviveInPlace(float NewHealth, FReviveRuleConfig Rules)
        {
            if (!IsServer || Health.Value > 0f) return;
            ReviveProgress.Value = 0f;
            RespawnPosition.Value = transform.position;
            ServerRefillConsumables(Rules);
            Health.Value = Mathf.Max(1f, NewHealth);
        }

        /// <summary>전멸 재시작 또는 디버그 부활: 지정 위치에서 체력 전부로.</summary>
        public void ServerRespawnAt(Vector3 Position, FReviveRuleConfig Rules)
        {
            if (!IsServer) return;
            ReviveProgress.Value = 0f;
            RespawnPosition.Value = Position;
            ServerRefillConsumables(Rules);
            if (Health.Value > 0f)
            {
                // 살아 있는 플레이어도 체크포인트로 옮긴다 (전멸 재시작은 전원). HP를 0→max로 흔들지 않고 위치만 보낸다.
                Health.Value = Combat.CombatConfig.MaxHealth;
                TeleportOwnerRpc(Position);
                return;
            }

            Health.Value = Combat.CombatConfig.MaxHealth;
        }

        private void ServerRefillConsumables(FReviveRuleConfig Rules)
        {
            ConsumableCount.Value = (byte)Mathf.Clamp(PartyRules.ResolveConsumableCount(ConsumableCount.Value, ConsumableSlotCapacity, Rules), 0, 255);
            ConsumableHealAmount.Value = PartyRules.ResolveConsumableHeal(ConsumableHealAmount.Value, Rules);
        }

        // ---- [2026-11-01 추가] 체크포인트 스냅샷 적용 (호스트 → 이 플레이어, Phase F, DEC-019) ----

        /// <summary>이어하기 스냅샷의 내 슬롯 값을 적용한다. 호스트 소유 값은 바로 쓰고, 소유자 소유 값(오행·장착 슬롯)은 소유자에게 보내 쓰게 한다.</summary>
        public void ServerApplySnapshot(FPlayerSnapshot Snapshot)
        {
            if (!IsServer) return;
            UnlockedWeaponMask.Value = (byte)((Snapshot.UnlockedWeaponMask | InitialUnlockedWeaponMask) & 0xFF); // 기본 무기는 항상 해금
            Currency.Value = Mathf.Max(0, Snapshot.Currency);
            ConsumableHealAmount.Value = Mathf.Max(0f, Snapshot.ConsumableHealAmount);
            int Slot = Snapshot.EquippedSlot;
            if (Slot < 0 || Slot >= 8 || (UnlockedWeaponMask.Value & (1 << Slot)) == 0) Slot = 0; // 해금 안 된 슬롯이면 기본 무기
            byte Element = Snapshot.Element > (int)EFiveElement.None && Snapshot.Element <= (int)EFiveElement.Water ? (byte)Snapshot.Element : (byte)EFiveElement.None;
            ApplySnapshotOwnerValuesRpc(Element, (byte)Slot);
        }

        [Rpc(SendTo.Owner)]
        private void ApplySnapshotOwnerValuesRpc(byte Element, byte Slot)
        {
            if (Element != (byte)EFiveElement.None)
            {
                ElementValue.Value = Element; // 저장 당시 오행 유지 (DEC-019 ④)
                bElementFromSnapshot = true;
            }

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

            if (Previous <= 0f && Current > 0f && Combat.bIsDead)
            {
                // [2026-11-01 변경] 부활 위치는 호스트가 정한 RespawnPosition (동료 부활 = 제자리, 전멸 = 체크포인트)
                Combat.ResetForRespawn(Time.time);
                TeleportLocal(RespawnPosition.Value);
            }

            Combat.SetHealth(Current, Time.time);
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
