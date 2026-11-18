using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// 새 Input System 액션 에셋에서 플레이어 입력을 읽는다 (activeInputHandler=1, 구 Input 클래스 금지).
    /// 에셋을 인스턴스별로 복제해 원격 플레이어 오브젝트와 상태를 공유하지 않는다. 소유자만 EnableInput을 호출한다.
    /// 기본 에셋은 Assets/InputSystem_Actions.inputactions의 Player 맵 (DEC-010 조작):
    /// Move / Look / Jump(Space) / Attack(LMB: 짧게 일반공격, 홀드 강공격·활 당기기) / Parry(RMB) / Dodge(Shift) / LockOn(T)
    /// / Previous(1)=무기 슬롯 1 / Next(2)=무기 슬롯 2. 달리기는 없다.
    /// </summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset ActionsTemplate;
        [SerializeField] private string ActionMapName = "Player";
        [SerializeField] private string MoveActionName = "Move";
        [SerializeField] private string LookActionName = "Look";
        [SerializeField] private string JumpActionName = "Jump";
        [SerializeField] private string AttackActionName = "Attack";
        [SerializeField] private string ParryActionName = "Parry";
        [SerializeField] private string DodgeActionName = "Dodge";
        [SerializeField] private string LockOnActionName = "LockOn";
        // [2026-10-30 변경] 무기 슬롯 전환은 템플릿의 Previous(1)/Next(2)를 재사용한다 (DEC-010 장비 시스템)
        [SerializeField] private string EquipSlot1ActionName = "Previous";
        [SerializeField] private string EquipSlot2ActionName = "Next";
        // [2026-10-30 추가] 아이템 줍기(E, 템플릿 Interact)·사용(R, 새 UseItem 액션) (DEC-011)
        [SerializeField] private string InteractActionName = "Interact";
        [SerializeField] private string UseItemActionName = "UseItem";
        // [2026-11-04 추가] 인벤토리 토글(I)·닫기(Esc). 키 읽기는 여기 한 곳에서만 한다 (DESIGN-GAMEPLAY-INV-001 §9)
        [SerializeField] private string InventoryActionName = "Inventory";
        [SerializeField] private string InventoryCloseActionName = "InventoryClose";

        private InputActionAsset Actions;
        private InputActionMap PlayerMap;
        private InputAction MoveAction;
        private InputAction LookAction;
        private InputAction JumpAction;
        private InputAction AttackAction;
        private InputAction ParryAction;
        private InputAction DodgeAction;
        private InputAction LockOnAction;
        private InputAction EquipSlot1Action;
        private InputAction EquipSlot2Action;
        private InputAction InteractAction;
        private InputAction UseItemAction;
        private InputAction InventoryAction;
        private InputAction InventoryCloseAction;

        public bool bIsInputEnabled { get; private set; }

        // [2026-11-18 추가] DEC-071: 컷씬 잠금(GameplayInputLock) 중에는 조작 입력을 전부 0으로 돌려준다. 입력 맵 자체는 켜 둔다 — 건너뛰기 키를 읽어야 한다.
        private bool bReading => bIsInputEnabled && !GameplayInputLock.bLocked;

        // [2026-11-18 변경] DEC-074: 잠금 직후에는 마지막 이동 입력을 서서히 줄여 넘긴다 — 뚝 멈추지 않고 한두 걸음 느려지며 멈춘다 (GameplayInputLock.CoastScale, 잠근 쪽이 시간을 정함)
        private Vector2 LastLiveMove;
        public Vector2 Move
        {
            get
            {
                if (bReading)
                {
                    LastLiveMove = MoveAction.ReadValue<Vector2>();
                    return LastLiveMove;
                }

                if (!bIsInputEnabled)
                {
                    LastLiveMove = Vector2.zero; // UI 등으로 입력이 꺼졌던 동안의 옛 입력으로 미끄러지지 않게
                    return Vector2.zero;
                }

                return LastLiveMove * GameplayInputLock.CoastScale;
            }
        }
        public Vector2 Look => bReading ? LookAction.ReadValue<Vector2>() : Vector2.zero;
        public bool bJumpPressed => bReading && JumpAction.WasPressedThisFrame();
        public bool bAttackPressed => bReading && AttackAction.WasPressedThisFrame();
        // [2026-10-30 변경] 좌클릭 홀드/릴리즈: 짧게 = 일반공격, 길게 = 강공격 충전(근거리) 또는 활 당기기(원거리)
        public bool bAttackHeld => bReading && AttackAction.IsPressed();
        // [2026-11-18 변경] DEC-071: 컷씬 잠금이 걸리는 순간 누르고 있던 공격은 놓은 것으로 처리한다 (충전 상태가 잠금 동안 남지 않게)
        public bool bAttackReleased => bIsInputEnabled && (GameplayInputLock.bLocked ? GameplayInputLock.bJustLocked : AttackAction.WasReleasedThisFrame());
        public bool bParryPressed => bReading && ParryAction.WasPressedThisFrame();
        // [2026-11-13 추가] 가드: 우클릭을 누르고 있는 동안 가드 유지
        public bool bGuardHeld => bReading && ParryAction.IsPressed();
        public bool bDodgePressed => bReading && DodgeAction.WasPressedThisFrame();
        public bool bLockOnPressed => bReading && LockOnAction.WasPressedThisFrame();
        public bool bEquipSlot1Pressed => bReading && EquipSlot1Action.WasPressedThisFrame();
        public bool bEquipSlot2Pressed => bReading && EquipSlot2Action.WasPressedThisFrame();
        public bool bInteractPressed => bReading && InteractAction.WasPressedThisFrame();
        public bool bUseItemPressed => bReading && UseItemAction.WasPressedThisFrame();
        public bool bInventoryPressed => bReading && InventoryAction.WasPressedThisFrame();
        public bool bInventoryClosePressed => bReading && InventoryCloseAction.WasPressedThisFrame();

        /// <summary>전투 컨트롤러가 한 프레임에 읽는 입력 묶음. 조준 방향은 카메라를 아는 호출자가 채운다.</summary>
        public FCombatInput ReadCombatInput(float CameraYawDegrees, Vector3 AimDirection)
        {
            return new FCombatInput
            {
                Move = Move,
                bJump = bJumpPressed,
                bAttack = bAttackPressed,
                bAttackHeld = bAttackHeld,
                bAttackReleased = bAttackReleased,
                bParry = bParryPressed,
                bGuardHeld = bGuardHeld,
                bDodge = bDodgePressed,
                CameraYawDegrees = CameraYawDegrees,
                AimDirection = AimDirection
            };
        }

        public void EnableInput()
        {
            if (bIsInputEnabled)
            {
                return;
            }

            if (Actions == null)
            {
                if (ActionsTemplate == null)
                {
                    Debug.LogError($"{nameof(PlayerInputReader)}: ActionsTemplate is not assigned.", this);
                    return;
                }

                Actions = Instantiate(ActionsTemplate);
                Actions.name = ActionsTemplate.name + " (Instance)";
                PlayerMap = Actions.FindActionMap(ActionMapName, true);
                MoveAction = PlayerMap.FindAction(MoveActionName, true);
                LookAction = PlayerMap.FindAction(LookActionName, true);
                JumpAction = PlayerMap.FindAction(JumpActionName, true);
                AttackAction = PlayerMap.FindAction(AttackActionName, true);
                ParryAction = PlayerMap.FindAction(ParryActionName, true);
                DodgeAction = PlayerMap.FindAction(DodgeActionName, true);
                LockOnAction = PlayerMap.FindAction(LockOnActionName, true);
                EquipSlot1Action = PlayerMap.FindAction(EquipSlot1ActionName, true);
                EquipSlot2Action = PlayerMap.FindAction(EquipSlot2ActionName, true);
                InteractAction = PlayerMap.FindAction(InteractActionName, true);
                UseItemAction = PlayerMap.FindAction(UseItemActionName, true);
                InventoryAction = PlayerMap.FindAction(InventoryActionName, true);
                InventoryCloseAction = PlayerMap.FindAction(InventoryCloseActionName, true);
            }

            PlayerMap.Enable();
            bIsInputEnabled = true;
        }

        public void DisableInput()
        {
            if (!bIsInputEnabled)
            {
                return;
            }

            PlayerMap?.Disable();
            bIsInputEnabled = false;
        }

        // [2026-11-18 추가] DEC-071: 컷씬 잠금 중 건너뛰기 키(임시: 인벤토리 닫기 = Esc). 키 읽기는 이 클래스 한 곳에서만 한다.
        private void Update()
        {
            if (bIsInputEnabled && GameplayInputLock.bLocked && InventoryCloseAction.WasPressedThisFrame())
            {
                GameplayInputLock.RaiseSkipPressed();
            }
        }

        private void OnDisable()
        {
            DisableInput();
        }

        private void OnDestroy()
        {
            if (Actions != null)
            {
                Destroy(Actions);
                Actions = null;
            }
        }
    }
}
