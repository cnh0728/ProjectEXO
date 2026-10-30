using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// 새 Input System 액션 에셋에서 플레이어 입력을 읽는다 (activeInputHandler=1, 구 Input 클래스 금지).
    /// 에셋을 인스턴스별로 복제해 원격 플레이어 오브젝트와 상태를 공유하지 않는다. 소유자만 EnableInput을 호출한다.
    /// 기본 에셋은 템플릿 Assets/InputSystem_Actions.inputactions의 Player 맵 (Move/Look/Jump/Sprint).
    /// </summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset ActionsTemplate;
        [SerializeField] private string ActionMapName = "Player";
        [SerializeField] private string MoveActionName = "Move";
        [SerializeField] private string LookActionName = "Look";
        [SerializeField] private string JumpActionName = "Jump";
        [SerializeField] private string SprintActionName = "Sprint";

        private InputActionAsset Actions;
        private InputActionMap PlayerMap;
        private InputAction MoveAction;
        private InputAction LookAction;
        private InputAction JumpAction;
        private InputAction SprintAction;

        public bool bIsInputEnabled { get; private set; }

        public Vector2 Move => bIsInputEnabled ? MoveAction.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 Look => bIsInputEnabled ? LookAction.ReadValue<Vector2>() : Vector2.zero;
        public bool bSprint => bIsInputEnabled && SprintAction.IsPressed();
        public bool bJumpPressed => bIsInputEnabled && JumpAction.WasPressedThisFrame();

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
                SprintAction = PlayerMap.FindAction(SprintActionName, true);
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
