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
    public sealed partial class NetworkPlayer : NetworkBehaviour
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
        public EPlayerSkill PrimarySkill => ResolvedPrimarySkill;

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
                PartyInventory.Instance?.ServerGrantStartingItemsWhenSynchronized(this);
                RespawnPosition.Value = GetSpawnPosition(OwnerClientId);
            }

            EquippedSlot.OnValueChanged += OnEquippedSlotChanged;
            Feedback = GetComponent<PlayerFeedbackPlayer>();
            if (Equipment != null)
            {
                Equipment.Equip(EquippedSlot.Value);
            }

            OnAccessoriesSpawn();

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
            Combat.CrouchChanged += OnLocalCrouchChanged;
            Combat.BellRung += OnLocalBellRung;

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
            OnAccessoriesDespawn();
            AnimatorDriver.EndChargePose();
            if (!IsOwner)
            {
                return;
            }

            Combat.ChargePoseChanged -= OnLocalChargePoseChanged;
            Combat.CrouchChanged -= OnLocalCrouchChanged;
            Combat.BellRung -= OnLocalBellRung;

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
            if (IsSpawned && IsServer)
            {
                ServerTickCombatState(Time.time);
                ServerTickStealth(Time.deltaTime);
            }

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
                // The tutorial modal closes only from its own button so a habitual Esc does not skip it.
                else if (LocalUiFocus.bModalOpen)
                {
                }
                else if (InputReader.bMenuPressed && !LocalUiFocus.bInventoryOpen && !LocalUiFocus.bInventoryClosedThisFrame)
                {
                    Hud.GameMenuView.HandleMenuKey();
                }
                else if (InputReader.bInventoryPressed && !LocalUiFocus.bMenuOpen)
                {
                    LocalUiFocus.ToggleInventory();
                }
            }

            bool bCanAct = Gate != null && Gate.bIsStarted && !Combat.bIsDead && !LocalUiFocus.bAnyPanelOpen && !LocalUiFocus.bModalClosedThisFrame;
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

                if (InputReader.bInteractPressed && NearbyPickup != null && NearbyPickup.TryGetComponent(out NetworkWorldItem Pickup))
                {
                    Pickup.RequestPickupRpc();
                }

                if (InputReader.bUseItemPressed && Combat.bCanSwapWeapon)
                {
                    RequestUseItem(ItemIds.Potion);
                }
            }

            ApplyScriptedRun(ref Input);
            Combat.Tick(Time.time, Time.deltaTime, in Input);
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
