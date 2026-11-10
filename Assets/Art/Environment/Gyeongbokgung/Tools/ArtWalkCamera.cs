// [2026-11-10 추가] 아트씬을 사람 눈높이로 걸으며 확인하기 위한 에디터 전용 도구 (빌드에 포함 안 됨).
// 씬 파일을 수정하지 않도록, Play Mode에 들어가면 스스로 생성된다 (아트씬 + 플레이어 없음일 때만).
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ProjectEXO.Art.Tools
{
    [RequireComponent(typeof(CharacterController))]
    public class ArtWalkCamera : MonoBehaviour
    {
        // [2026-11-10 추가] 아트씬 이름 규칙(LV_ART_*)에서만 자동 생성. 개발 씬에는 끼어들지 않는다.
        const string ArtScenePrefix = "LV_ART_";

        // [2026-11-11 추가] 삼인칭 몸체를 플레이어 마네킹으로 (개발 에셋은 읽기만, 없으면 캡슐로 대체)
        const string MannequinModelPath = "Assets/Art/Characters/Mannequin/Models/SK_Mannequin.fbx";
        const string PlayerControllerPath = "Assets/Animation/Player/AC_Player.controller";
        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int GroundedHash = Animator.StringToHash("bIsGrounded");

        [Header("이동 (m, m/s)")]
        [SerializeField] float eyeHeight = 1.7f;
        [SerializeField] float walkSpeed = 3.5f;
        [SerializeField] float runSpeed = 8f;
        [SerializeField] float flySpeed = 15f;
        // [2026-11-11 변경] 4.5 → 8 (약 1.6 m), 공중 점프 1회 추가: 빠진 곳에서 나오기 위함
        [SerializeField] float jumpSpeed = 8f;
        [SerializeField] int airJumps = 1;
        [SerializeField] float gravity = -20f;
        [SerializeField] float turnSpeed = 720f;

        // [2026-11-10 추가] 삼인칭 확인용 (기본 삼인칭, V로 일인칭 전환)
        [Header("삼인칭 카메라 (m)")]
        [SerializeField] bool thirdPerson = true;
        [SerializeField] float cameraDistance = 4.5f;
        [SerializeField] float pivotHeight = 1.6f;
        [SerializeField] float shoulderOffset = 0.5f;
        [SerializeField] float cameraRadius = 0.25f;

        [Header("시점")]
        [SerializeField] float mouseSensitivity = 0.1f;

        CharacterController controller;
        Transform cam;
        GameObject body;
        Animator bodyAnimator;
        float yaw, pitch, verticalVelocity, currentDistance;
        bool flyMode;
        int airJumpsLeft;
        Vector3 spawnPosition; // [2026-11-11 추가] R키 복귀 지점

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoSpawn()
        {
            if (!SceneManager.GetActiveScene().name.StartsWith(ArtScenePrefix)) return;
            if (FindAnyObjectByType<CharacterController>() != null) return; // 이미 플레이어가 있으면 생성 안 함
            var mainCam = Camera.main;
            if (mainCam == null) return;

            var go = new GameObject("ArtWalker (Play Mode 전용)");
            Vector3 start = mainCam.transform.position;
            if (Physics.Raycast(start + Vector3.up * 2f, Vector3.down, out var hit, 500f, ~0, QueryTriggerInteraction.Ignore))
                start = hit.point;
            go.transform.position = start + Vector3.up * 0.05f;
            go.transform.rotation = Quaternion.Euler(0f, mainCam.transform.eulerAngles.y, 0f);

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.4f;
            cc.slopeLimit = 50f;

            var walker = go.AddComponent<ArtWalkCamera>();
            walker.cam = mainCam.transform;
        }

        void Start()
        {
            controller = GetComponent<CharacterController>();
            if (cam == null && Camera.main != null) cam = Camera.main.transform;
            cam.SetParent(null, true);
            yaw = transform.eulerAngles.y;
            currentDistance = cameraDistance;
            spawnPosition = transform.position;

            // [2026-11-11 변경] 캡슐 → 마네킹 (대기·달리기 애니메이션). 에셋이 없으면 1.8 m 캡슐
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MannequinModelPath);
            if (model != null)
            {
                body = Instantiate(model, transform);
                body.name = "Body (Mannequin)";
                body.transform.localPosition = Vector3.zero;
                body.transform.localRotation = Quaternion.identity;
                foreach (var col in body.GetComponentsInChildren<Collider>()) Destroy(col);
                bodyAnimator = body.GetComponent<Animator>();
                if (bodyAnimator == null) bodyAnimator = body.AddComponent<Animator>();
                bodyAnimator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(PlayerControllerPath);
                bodyAnimator.applyRootMotion = false; // 이동은 CharacterController가 담당
            }
            else
            {
                body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "Body (1.8m)";
                Destroy(body.GetComponent<Collider>());
                body.transform.SetParent(transform, false);
                body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                body.transform.localScale = new Vector3(0.6f, 0.9f, 0.6f);
            }
            SetBodyVisible(thirdPerson);

            LockCursor(true);
        }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || mouse == null) return;

            if (kb.escapeKey.wasPressedThisFrame) LockCursor(false);
            if (mouse.leftButton.wasPressedThisFrame) LockCursor(true);
            if (kb.fKey.wasPressedThisFrame) { flyMode = !flyMode; verticalVelocity = 0f; controller.detectCollisions = !flyMode; }
            if (kb.vKey.wasPressedThisFrame) { thirdPerson = !thirdPerson; SetBodyVisible(thirdPerson); }
            // [2026-11-11 추가] R: 시작 지점으로 복귀, 바닥 아래로 떨어지면(-20 m) 자동 복귀
            if (kb.rKey.wasPressedThisFrame || transform.position.y < -20f) Teleport(spawnPosition);

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 d = mouse.delta.ReadValue() * mouseSensitivity;
                yaw += d.x;
                pitch = Mathf.Clamp(pitch - d.y, -80f, 80f);
            }

            Vector2 input = new Vector2(
                (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0),
                (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0));
            input = Vector2.ClampMagnitude(input, 1f);

            Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 moveDir = yawRot * new Vector3(input.x, 0f, input.y);

            if (flyMode)
            {
                float up = (kb.eKey.isPressed ? 1 : 0) - (kb.qKey.isPressed ? 1 : 0);
                Vector3 move = Quaternion.Euler(pitch, yaw, 0f) * new Vector3(input.x, 0f, input.y) + Vector3.up * up;
                float speed = flySpeed * (kb.leftShiftKey.isPressed ? 3f : 1f);
                transform.position += move * speed * Time.deltaTime; // 비행 모드는 충돌 무시
                transform.rotation = yawRot;
                return;
            }

            // 일인칭: 몸이 시선 방향, 삼인칭: 몸이 이동 방향으로 회전
            if (!thirdPerson) transform.rotation = yawRot;
            else if (moveDir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(moveDir), turnSpeed * Time.deltaTime);

            float walk = kb.leftShiftKey.isPressed ? runSpeed : walkSpeed;
            if (controller.isGrounded)
            {
                verticalVelocity = -1f;
                airJumpsLeft = airJumps;
                if (kb.spaceKey.wasPressedThisFrame) verticalVelocity = jumpSpeed;
            }
            else if (kb.spaceKey.wasPressedThisFrame && airJumpsLeft > 0)
            {
                airJumpsLeft--;
                verticalVelocity = jumpSpeed; // [2026-11-11 추가] 공중 점프
            }
            verticalVelocity += gravity * Time.deltaTime;
            controller.Move((moveDir * walk + Vector3.up * verticalVelocity) * Time.deltaTime);

            // [2026-11-11 추가] 마네킹 애니메이션: Speed 0(대기)~1(달리기), 착지 여부
            if (bodyAnimator != null && bodyAnimator.runtimeAnimatorController != null)
            {
                float normalized = moveDir.magnitude * walk / runSpeed;
                bodyAnimator.SetFloat(SpeedHash, normalized, 0.1f, Time.deltaTime);
                bodyAnimator.SetBool(GroundedHash, controller.isGrounded);
            }
        }

        // 일인칭에서는 렌더러만 끄고 애니메이터는 계속 돌린다
        void SetBodyVisible(bool visible)
        {
            foreach (var r in body.GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
        }

        void LateUpdate()
        {
            if (cam == null) return;
            Quaternion viewRot = Quaternion.Euler(pitch, yaw, 0f);
            if (!thirdPerson)
            {
                cam.SetPositionAndRotation(transform.position + Vector3.up * eyeHeight, viewRot);
                return;
            }

            // 벽에 카메라가 묻히지 않도록 피벗에서 뒤로 SphereCast
            Vector3 pivot = transform.position + Vector3.up * pivotHeight;
            Vector3 back = viewRot * new Vector3(shoulderOffset, 0f, -cameraDistance);
            float target = back.magnitude;
            if (Physics.SphereCast(pivot, cameraRadius, back.normalized, out var hit, target, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider != controller)
                target = Mathf.Max(0.3f, hit.distance);
            currentDistance = target < currentDistance ? target : Mathf.MoveTowards(currentDistance, target, 8f * Time.deltaTime);
            cam.SetPositionAndRotation(pivot + back.normalized * currentDistance, viewRot);
        }

        void Teleport(Vector3 position)
        {
            controller.enabled = false; // CharacterController는 꺼야 위치가 바뀐다
            transform.position = position;
            controller.enabled = true;
            verticalVelocity = 0f;
        }

        void OnDisable() => LockCursor(false);

        static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
#endif
