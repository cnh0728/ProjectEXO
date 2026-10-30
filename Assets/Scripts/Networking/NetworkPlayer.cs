using ProjectEXO.Gameplay;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace ProjectEXO.Networking
{
    /// <summary>
    /// 플레이어 프리팹의 네트워크 진입점. 소유자 권한(owner authority) 이동 (Networking/README §4 #2):
    /// 소유자만 입력을 읽어 PlayerMotor/PlayerAnimatorDriver를 Tick하고, 위치·회전은 NetworkTransform(AuthorityMode=Owner),
    /// 애니메이션 파라미터는 NetworkAnimator(AuthorityMode=Owner)가 동기화한다. 원격 인스턴스는 입력을 끄고 보간만 한다.
    /// Gameplay 컴포넌트들은 네트워크를 모른다. 이 클래스만 NGO에 의존한다.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    [RequireComponent(typeof(PlayerInputReader))]
    [RequireComponent(typeof(PlayerAnimatorDriver))]
    public sealed class NetworkPlayer : NetworkBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");

        [SerializeField] private PlayerMotor Motor;
        [SerializeField] private PlayerInputReader InputReader;
        [SerializeField] private PlayerAnimatorDriver AnimatorDriver;

        [Header("스파이크 표시")]
        [SerializeField] private Renderer[] TintRenderers;
        [SerializeField] private Color HostColor = new Color(0.25f, 0.55f, 1f);
        [SerializeField] private Color GuestColor = new Color(1f, 0.45f, 0.3f);
        [SerializeField] private float SpawnSpacing = 2.5f;

        private ThirdPersonFollowCamera FollowCamera;
        private MaterialPropertyBlock PropertyBlock;

        private void Reset()
        {
            Motor = GetComponent<PlayerMotor>();
            InputReader = GetComponent<PlayerInputReader>();
            AnimatorDriver = GetComponent<PlayerAnimatorDriver>();
            TintRenderers = GetComponentsInChildren<Renderer>();
        }

        public override void OnNetworkSpawn()
        {
            ApplyOwnerTint();

            if (!IsOwner)
            {
                InputReader.DisableInput();
                return;
            }

            Vector3 SpawnPosition = GetSpawnPosition(OwnerClientId);
            Motor.Teleport(SpawnPosition);
            if (TryGetComponent(out NetworkTransform Transform))
            {
                Transform.Teleport(SpawnPosition, transform.rotation, transform.localScale);
            }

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
        }

        public override void OnNetworkDespawn()
        {
            if (!IsOwner)
            {
                return;
            }

            InputReader.DisableInput();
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
            bool bCanMove = Gate != null && Gate.bIsStarted;

            Vector2 Move = bCanMove ? InputReader.Move : Vector2.zero;
            bool bSprint = bCanMove && InputReader.bSprint;
            bool bJump = bCanMove && InputReader.bJumpPressed;
            float CameraYaw = FollowCamera != null && FollowCamera.bHasTarget ? FollowCamera.YawDegrees : transform.eulerAngles.y;

            float DeltaTime = Time.deltaTime;
            Motor.Tick(Move, bSprint, bJump, CameraYaw, DeltaTime);
            AnimatorDriver.Tick(DeltaTime);
        }

        /// <summary>NGO는 모든 플레이어를 프리팹 위치에 스폰하므로 클라이언트 ID로 간격을 둔다. 스파이크용 임시 규칙.</summary>
        private Vector3 GetSpawnPosition(ulong InClientId)
        {
            return new Vector3(InClientId * SpawnSpacing, 0.05f, 0f);
        }

        /// <summary>호스트/접속자를 색으로 구분한다. OwnerClientId는 모든 피어가 알고 있어 동기화가 필요 없다.</summary>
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
