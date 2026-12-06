using System.Collections.Generic;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 씬 배치 데이터라 네트워크를 모른다. 벽은 콜라이더가 아니라 이동량 제한이라 밖에서는 자유롭게 들어온다
    public sealed class BossArena : MonoBehaviour
    {
        [Tooltip("구역 크기(m, 이 오브젝트의 로컬 축 기준). 중심은 이 오브젝트 위치. Y는 층을 구분할 높이 범위.")]
        [SerializeField] private Vector3 Size = new Vector3(10f, 6f, 10f);
        [Tooltip("보스가 구역 가장자리에서 떨어져 있어야 하는 거리(m). 보스 몸 반지름만큼 준다.")]
        [SerializeField] private float BossEdgeMargin = 0.5f;
        [Tooltip("전투 중 플레이어가 구역 가장자리에서 떨어져 있어야 하는 거리(m). 플레이어 몸 반지름만큼 준다.")]
        [SerializeField] private float PlayerEdgeMargin = 0.3f;
        [Tooltip("보스의 우선 영역(미니보스 1: 꽃자리) 중심. 구역 중심 기준 로컬 수평 위치(x, z).")]
        [SerializeField] private Vector2 StageCenter = Vector2.zero;
        [Tooltip("우선 영역 크기(m, 로컬 x·z). 0이면 우선 영역 없음. 높이 범위는 구역과 같다.")]
        [SerializeField] private Vector2 StageSize = Vector2.zero;

        [Header("페이즈 전환으로 옮겨 올 때 (EnemyBrain.PhaseArenas에 넣은 구역만)")]
        [Tooltip("플레이어 도착 지점. 접속 순서대로 하나씩, 모자라면 처음부터 다시 쓴다. 지점의 앞 방향을 바라본다.")]
        [SerializeField] private Transform[] PlayerEntryPoints = System.Array.Empty<Transform>();
        [Tooltip("보스 도착 지점. 지점의 앞 방향을 바라본다.")]
        [SerializeField] private Transform BossEntryPoint;

        [Header("첫 회 전환 연출 (보스 페이즈 PlayerRunOutSeconds·BossLeapSeconds)")]
        [Tooltip("옮겨 오기 전 전장에서 플레이어가 달려 나갈 목표. 접속 순서대로, 모자라면 반복.")]
        [SerializeField] private Transform[] PlayerRunOutPoints = System.Array.Empty<Transform>();
        [Tooltip("이동 시각에 플레이어가 나타나 도착 지점까지 달리기 시작하는 곳. 비면 도착 지점으로 바로 옮긴다.")]
        [SerializeField] private Transform[] PlayerRunStartPoints = System.Array.Empty<Transform>();
        [Tooltip("이동 시각에 보스가 옮겨져 도착 지점으로 뛰어드는 곳. 비면 도착 지점으로 바로 옮긴다.")]
        [SerializeField] private Transform BossLeapStartPoint;
        [Tooltip("페이즈 전환 컷의 구역 지점 샷이 번호로 가리키는 카메라·바라볼 지점.")]
        [SerializeField] private Transform[] CutPoints = System.Array.Empty<Transform>();

        // 플레이어 이동이 매 프레임 순회하므로 목록으로 둔다 (할당 없음)
        private static readonly List<BossArena> LockedArenas = new List<BossArena>(2);

        public Vector3 AreaSize => Size;
        public bool bHasStage => StageSize.x > 0f && StageSize.y > 0f;
        public Vector2 StageCenterLocal => StageCenter;
        public Vector2 StageArea => StageSize;
        public bool bPlayersLocked { get; private set; }
        public int PlayerEntryCount => PlayerEntryPoints != null ? PlayerEntryPoints.Length : 0;
        public Transform BossEntry => BossEntryPoint;

        public Transform BossLeapStart => BossLeapStartPoint;
        public int CutPointCount => CutPoints != null ? CutPoints.Length : 0;

        public Transform GetPlayerEntry(int Index) => PickRepeating(PlayerEntryPoints, Index);
        public Transform GetPlayerRunOut(int Index) => PickRepeating(PlayerRunOutPoints, Index);
        public Transform GetPlayerRunStart(int Index) => PickRepeating(PlayerRunStartPoints, Index);

        public Transform GetCutPoint(int Index)
        {
            return CutPoints != null && Index >= 0 && Index < CutPoints.Length ? CutPoints[Index] : null;
        }

        private static Transform PickRepeating(Transform[] Points, int Index)
        {
            int Count = Points != null ? Points.Length : 0;
            return Count > 0 && Index >= 0 ? Points[Index % Count] : null;
        }

        public bool Contains(Vector3 WorldPosition)
        {
            Vector3 Local = transform.InverseTransformPoint(WorldPosition);
            return Mathf.Abs(Local.x) <= Size.x * 0.5f && Mathf.Abs(Local.y) <= Size.y * 0.5f && Mathf.Abs(Local.z) <= Size.z * 0.5f;
        }

        public bool ContainsStage(Vector3 WorldPosition)
        {
            if (!bHasStage)
            {
                return false;
            }

            Vector3 Local = transform.InverseTransformPoint(WorldPosition);
            return Mathf.Abs(Local.y) <= Size.y * 0.5f
                && Mathf.Abs(Local.x - StageCenter.x) <= StageSize.x * 0.5f
                && Mathf.Abs(Local.z - StageCenter.y) <= StageSize.y * 0.5f;
        }

        // 이미 구역 밖이면 안쪽으로 끌어오는 이동만 남는다
        public Vector3 ClampMotion(Vector3 WorldPosition, Vector3 Motion)
        {
            Vector3 Target = transform.InverseTransformPoint(WorldPosition + Motion);
            float HalfX = Mathf.Max(0f, Size.x * 0.5f - BossEdgeMargin);
            float HalfZ = Mathf.Max(0f, Size.z * 0.5f - BossEdgeMargin);
            Target.x = Mathf.Clamp(Target.x, -HalfX, HalfX);
            Target.z = Mathf.Clamp(Target.z, -HalfZ, HalfZ);

            Vector3 Clamped = transform.TransformPoint(Target) - WorldPosition;
            Clamped.y = Motion.y;
            return Clamped;
        }

        public void SetPlayersLocked(bool bLocked)
        {
            if (bPlayersLocked == bLocked)
            {
                return;
            }

            bPlayersLocked = bLocked;
            if (bLocked)
            {
                LockedArenas.Add(this);
            }
            else
            {
                LockedArenas.Remove(this);
            }
        }

        // 밖에서 안으로 들어오는 이동은 막지 않는다(들어오기만 가능)
        public static Vector3 ClampPlayerMotion(Vector3 WorldPosition, Vector3 Motion)
        {
            for (int I = LockedArenas.Count - 1; I >= 0; I--)
            {
                BossArena Arena = LockedArenas[I];
                if (Arena == null)
                {
                    LockedArenas.RemoveAt(I); // OnDisable 없이 파괴된 구역(에디터 등)이 목록에 남지 않게
                    continue;
                }

                if (Arena.Contains(WorldPosition))
                {
                    Motion = Arena.ClampPlayerMotionInside(WorldPosition, Motion);
                }
            }

            return Motion;
        }

        private Vector3 ClampPlayerMotionInside(Vector3 WorldPosition, Vector3 Motion)
        {
            Vector3 Current = transform.InverseTransformPoint(WorldPosition);
            Vector3 Target = transform.InverseTransformPoint(WorldPosition + Motion);
            float HalfX = Mathf.Max(0f, Size.x * 0.5f - PlayerEdgeMargin);
            float HalfZ = Mathf.Max(0f, Size.z * 0.5f - PlayerEdgeMargin);
            // 막 들어와 가장자리 여유 띠에 서 있는 플레이어를 안쪽으로 순간 이동시키지 않도록, 지금 위치보다 바깥으로 가는 것만 막는다
            Target.x = Mathf.Clamp(Target.x, Mathf.Min(-HalfX, Current.x), Mathf.Max(HalfX, Current.x));
            Target.z = Mathf.Clamp(Target.z, Mathf.Min(-HalfZ, Current.z), Mathf.Max(HalfZ, Current.z));

            Vector3 Clamped = transform.TransformPoint(Target) - WorldPosition;
            Clamped.y = Motion.y;
            return Clamped;
        }

        private void OnDisable()
        {
            SetPlayersLocked(false); // 씬 언로드·비활성 시 잠긴 목록에 파괴된 참조가 남지 않게
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.9f);
            Gizmos.DrawWireCube(Vector3.zero, Size);
            if (bHasStage)
            {
                Gizmos.color = new Color(1f, 0.3f, 0.7f, 0.9f);
                Gizmos.DrawWireCube(new Vector3(StageCenter.x, 0f, StageCenter.y), new Vector3(StageSize.x, Size.y, StageSize.y));
            }

            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.9f);
            for (int I = 0; I < PlayerEntryCount; I++)
            {
                if (PlayerEntryPoints[I] != null) Gizmos.DrawRay(PlayerEntryPoints[I].position, PlayerEntryPoints[I].forward);
            }

            if (BossEntryPoint != null)
            {
                Gizmos.color = new Color(1f, 0.1f, 0.1f, 0.9f);
                Gizmos.DrawRay(BossEntryPoint.position, BossEntryPoint.forward * 2f);
            }
        }
    }
}
