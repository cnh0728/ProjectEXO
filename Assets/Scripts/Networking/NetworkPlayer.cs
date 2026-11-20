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
        [SerializeField] private PickupHighlightData PickupHighlightData;
        private WorldItem HighlightedPickup;

        [Header("스파이크 표시")]
        [SerializeField] private Renderer[] TintRenderers;
        [SerializeField] private Color HostColor = new Color(0.25f, 0.55f, 1f);
        [SerializeField] private Color GuestColor = new Color(1f, 0.45f, 0.3f);
        [SerializeField] private float SpawnSpacing = 2.5f;

        [Header("사주")]
        [SerializeField] private SajuStatData SajuStat;
        private bool bLoggedMissingSajuStat;

        [Header("사주 [개발 씬 전용] — 확정 명식이 없을 때만 쓰는 일주 (DEC-059)")]
        [SerializeField] private int BirthYear = 2000;
        [SerializeField] private int BirthMonth = 1;
        [SerializeField] private int BirthDay = 1;
        [SerializeField] private bool bDebugVaryBirthDayByClient = true;

        public readonly NetworkVariable<Vector3> RespawnPosition = new NetworkVariable<Vector3>(Vector3.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<float> ReviveProgress = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<float> Health = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<ulong> SajuChartValue = new NetworkVariable<ulong>(0UL, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<byte> EquippedSlot = new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<FChargePoseSync> ChargePoseSync = new NetworkVariable<FChargePoseSync>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        public readonly NetworkVariable<byte> PlayerSlot = new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<FixedString64Bytes> Nickname = new NetworkVariable<FixedString64Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private static readonly List<int> UsedSlotBuffer = new List<int>(4);

        private ThirdPersonFollowCamera FollowCamera;
        private HitFeedback HitFeedback;
        private PlayerFeedbackPlayer Feedback;
        private MaterialPropertyBlock PropertyBlock;
        private static System.Random ServerSajuRandom;

        public PlayerCombatController CombatController => Combat;
        public int Slot => PlayerSlot.Value;
        public bool bIsDead => Health.Value <= 0f && IsSpawned;
        public EFiveElement Element => TryGetSajuChart(out FSajuChart Chart, out _) ? Chart.DayMasterElement : EFiveElement.None;
        public EPlayerSkill PrimarySkill => SajuRules.GetPrimarySkill(Element);

        public bool TryGetSajuChart(out FSajuChart Chart, out bool bBirthDayPillar)
        {
            return SajuChartRules.TryUnpack(SajuChartValue.Value, out Chart, out bBirthDayPillar);
        }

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
        public WeaponDefinition CurrentWeaponDefinition => Equipment != null ? Equipment.CurrentDefinition : null;
        public WorldItem NearbyPickup { get; private set; }

        public static NetworkPlayer Local { get; private set; }
        public static event System.Action LocalStateChanged;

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
                ServerAssignIdentity();
                Health.Value = Combat.CombatConfig.MaxHealth;
                CheckpointSaveService.Instance?.ServerApplyToPlayer(this);
                RespawnPosition.Value = GetSpawnPosition(OwnerClientId);
            }

            EquippedSlot.OnValueChanged += OnEquippedSlotChanged;
            Feedback = GetComponent<PlayerFeedbackPlayer>();
            if (Equipment != null)
            {
                Equipment.Equip(EquippedSlot.Value);
            }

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

            Local = this;
            LocalStateChanged?.Invoke();

            SubmitSajuChartRpc(ResolveLocalSajuChart());

            if (PlayerIdentityRules.TryNormalizeNickname(LocalPlayerProfile.RequestedNickname, out string Requested))
            {
                RequestNicknameRpc(new FixedString64Bytes(Requested));
            }

            if (NetAnimator != null)
            {
                AnimatorDriver.SetTriggerSink(new NetworkAnimatorTriggerSink(NetAnimator));
                NetAnimator.EnableParameterSynchronization(PlayerAnimatorDriver.ChargeTimeHash, false);
                NetAnimator.EnableParameterSynchronization(PlayerAnimatorDriver.GuardPoseTimeHash, false);
            }

            Combat.ChargePoseChanged += OnLocalChargePoseChanged;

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
            if (Feedback != null) Feedback.CueTriggered += OnFeedbackCueTriggered;
            Combat.SetHealth(Health.Value, Time.time);

            HitFeedback = FindFirstObjectByType<HitFeedback>();
            if (HitFeedback != null)
            {
                HitFeedback.Clear();
                HitFeedback.SetHealthRatio(ComputeHealthRatio(Health.Value));
            }
            else
            {
                Debug.LogWarning($"{nameof(NetworkPlayer)}: no {nameof(HitFeedback)} in scene; hit feedback (shake/vignette) will not play on this client.", this);
            }
        }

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
            ChargePoseSync.OnValueChanged -= OnChargePoseSyncChanged;
            AnimatorDriver.EndChargePose();
            if (!IsOwner)
            {
                return;
            }

            Combat.ChargePoseChanged -= OnLocalChargePoseChanged;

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
                HitFeedback.Clear();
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

            if (Gate != null && Gate.bIsStarted)
            {
                if (LocalUiFocus.bInventoryOpen && InputReader.bInventoryClosePressed)
                {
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

            bool bCanAct = Gate != null && Gate.bIsStarted && !Combat.bIsDead && !LocalUiFocus.bInventoryOpen;
            float CameraYaw = FollowCamera != null && FollowCamera.bHasTarget ? FollowCamera.YawDegrees : transform.eulerAngles.y;
            Vector3 AimDirection = FollowCamera != null && FollowCamera.bHasTarget ? FollowCamera.Forward : transform.forward;

            FCombatInput Input = bCanAct
                ? InputReader.ReadCombatInput(CameraYaw, AimDirection)
                : new FCombatInput { CameraYawDegrees = CameraYaw, AimDirection = AimDirection };

            if (FollowCamera != null && FollowCamera.bHasTarget)
            {
                Combat.TryGetAimSway(out float SwayAmplitude, out float SwayFrequency);
                FollowCamera.SetAiming(bCanAct && Combat.bIsAiming, SwayAmplitude, SwayFrequency);
                Input.bHasAimPoint = FollowCamera.TryGetAimPoint(transform, out Input.AimPoint);
            }

            NearbyPickup = bCanAct ? WorldItem.FindNearestPickup(transform.position) : null;
            SetPickupHighlight(NearbyPickup);

            if (bCanAct)
            {
                if (InputReader.bLockOnPressed && Combat.LockOn != null && Combat.bCanLockOn)
                {
                    Combat.LockOn.Toggle(transform.position, AimDirection);
                }

                if (Equipment != null && Combat.bCanSwapWeapon)
                {
                    if (InputReader.bEquipSlot1Pressed) TryEquipSlot(0);
                    else if (InputReader.bEquipSlot2Pressed) TryEquipSlot(1);
                }

                if (InputReader.bInteractPressed && NearbyPickup != null && NearbyPickup.TryGetComponent(out NetworkWorldItem Pickup))
                {
                    Pickup.RequestPickupRpc();
                }

                if (InputReader.bUseItemPressed && Combat.bCanSwapWeapon)
                {
                    RequestUseItem(ItemIds.Potion);
                }
            }

            Combat.Tick(Time.time, Time.deltaTime, in Input);
        }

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
                return false;
            }

            if (IsSlotLockedByOther(Slot))
            {
                return false;
            }

            EquippedSlot.Value = (byte)Slot;
            return true;
        }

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
                bEmpowered = Hit.bEmpowered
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
                GuardStamina = Judgement.GuardStamina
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

        [Rpc(SendTo.NotMe)]
        private void FireProjectileRpc(FProjectileLaunchMessage Msg)
        {
            Combat.SpawnCosmeticProjectile(Msg.Origin, Msg.Velocity);
        }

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

        [Rpc(SendTo.Server)]
        private void RequestNicknameRpc(FixedString64Bytes Requested)
        {
            if (PlayerSlot.Value == 0)
            {
                return;
            }

            Nickname.Value = new FixedString64Bytes(PlayerIdentityRules.ResolveNickname(Requested.ToString(), PlayerSlot.Value));
        }

        public void ServerApplyDamage(float Damage)
        {
            if (!IsServer || Damage <= 0f)
            {
                return;
            }

            if (GameplayInputLock.bLocked)
            {
                return;
            }

            Health.Value = Mathf.Max(0f, Health.Value - Damage);
        }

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
                return;
            }

            Health.Value = InventoryRules.ApplyHeal(Health.Value, Combat.CombatConfig.MaxHealth, Item.HealAmount);
            NotifyItemUsedRpc();
        }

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

        [Rpc(SendTo.Everyone)]
        private void NotifyItemUsedRpc()
        {
            Feedback?.PlayReplicated(EFeedbackCue.ItemUse);
        }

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
            if (PartyRespawnManager.Instance != null)
            {
                PartyRespawnManager.Instance.ServerRespawnPlayerAtCheckpoint(this);
                return;
            }

            RespawnPosition.Value = GetSpawnPosition(OwnerClientId);
            Health.Value = Combat.CombatConfig.MaxHealth;
        }

        public void ServerReviveInPlace(float NewHealth)
        {
            if (!IsServer || Health.Value > 0f) return;
            ReviveProgress.Value = 0f;
            RespawnPosition.Value = transform.position;
            Health.Value = Mathf.Max(1f, NewHealth);
        }

        public void ServerRespawnAt(Vector3 Position)
        {
            if (!IsServer) return;
            ReviveProgress.Value = 0f;
            RespawnPosition.Value = Position;
            if (Health.Value > 0f)
            {
                Health.Value = Combat.CombatConfig.MaxHealth;
                TeleportOwnerRpc(Position);
                return;
            }

            Health.Value = Combat.CombatConfig.MaxHealth;
        }

        public void ServerApplySnapshot(FPlayerSnapshot Snapshot, FPartySnapshot Party)
        {
            if (!IsServer) return;
            int Slot = Snapshot.EquippedSlot;
            ItemData SlotItem = Equipment != null ? Equipment.GetSlotItem(Slot) : null;
            if (Slot < 0 || Slot >= 8 || SlotItem == null || Party.GetCount(SlotItem.Id) <= 0) Slot = 0;
            ulong SavedChart = unchecked((ulong)Snapshot.SajuChart);
            if (SajuChartRules.TryUnpack(SavedChart, out _, out _))
            {
                SajuChartValue.Value = SavedChart;
            }

            ApplySnapshotOwnerValuesRpc((byte)Slot);
        }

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
            return SajuChartRules.Pack(SajuChartRules.GenerateWithDayPillar(new System.Random(DayPillar), DayPillar), true);
        }

        [Rpc(SendTo.Server)]
        private void SubmitSajuChartRpc(ulong Packed, RpcParams Params = default)
        {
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
                Combat.ResetForRespawn(Time.time);
                TeleportLocal(RespawnPosition.Value);
                Feedback?.Play(EFeedbackCue.Revive);
            }

            Combat.SetHealth(Current, Time.time);
        }

        private float ComputeHealthRatio(float Health)
        {
            float MaxHealth = Combat.CombatConfig.MaxHealth;
            return MaxHealth > 0f ? Health / MaxHealth : 0f;
        }

        private Vector3 GetSpawnPosition(ulong InClientId)
        {
            int Slot = InClientId == NetworkManager.ServerClientId ? 0 : 1;
            PartyRespawnManager Party = PartyRespawnManager.Instance;
            int Index = Party != null && Party.IsSpawned ? Party.ActiveCheckpointIndex.Value : 0;
            if (Checkpoint.TryGetSpawnPosition(Index, Slot, out Vector3 Position) || (Index != 0 && Checkpoint.TryGetSpawnPosition(0, Slot, out Position)))
            {
                return Position;
            }

            return new Vector3(InClientId * SpawnSpacing, 0.05f, 0f);
        }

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
