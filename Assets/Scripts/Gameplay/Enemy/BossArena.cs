using System.Collections.Generic;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-16 추가] DEC-066 6-A단계: 보스 전투 구역 (몬스터 기획안 5-1 "보이지 않는 벽 안으로 첫 플레이어 진입 = 전투 시작", 3-2 "보스는 전투 이탈 없음").
    /// 이 오브젝트 위치를 중심으로 한 상자 영역(로컬 축 기준)이다. 씬 배치 데이터이며 네트워크를 모른다 —
    /// 호스트가 플레이어 위치로 <see cref="Contains"/>를 물어 전투를 시작하고, 보스 이동은 <see cref="ClampMotion"/>으로 구역 안에 가둔다.
    /// [2026-11-16 변경] 6-B단계: 플레이어를 가두는 벽(들어오기만 가능)과 보스의 우선 영역(미니보스 1: 꽃자리)을 더했다.
    /// 벽은 물리 콜라이더가 아니라 이동량 제한이다 — 잠긴 구역 안에 있는 플레이어의 이동만 자르므로 밖에서는 자유롭게 들어온다.
    /// 잠금 여부는 보스 상태를 아는 쪽(Networking)이 모든 피어에서 <see cref="SetPlayersLocked"/>로 알려 준다.
    /// </summary>
    public sealed class BossArena : MonoBehaviour
    {
        [Tooltip("구역 크기(m, 이 오브젝트의 로컬 축 기준). 중심은 이 오브젝트 위치. Y는 층을 구분할 높이 범위.")]
        [SerializeField] private Vector3 Size = new Vector3(10f, 6f, 10f);
        [Tooltip("보스가 구역 가장자리에서 떨어져 있어야 하는 거리(m). 보스 몸 반지름만큼 준다.")]
        [SerializeField] private float BossEdgeMargin = 0.5f;
        // [2026-11-16 추가] 6-B단계
        [Tooltip("전투 중 플레이어가 구역 가장자리에서 떨어져 있어야 하는 거리(m). 플레이어 몸 반지름만큼 준다.")]
        [SerializeField] private float PlayerEdgeMargin = 0.3f;
        [Tooltip("보스의 우선 영역(미니보스 1: 꽃자리) 중심. 구역 중심 기준 로컬 수평 위치(x, z).")]
        [SerializeField] private Vector2 StageCenter = Vector2.zero;
        [Tooltip("우선 영역 크기(m, 로컬 x·z). 0이면 우선 영역 없음. 높이 범위는 구역과 같다.")]
        [SerializeField] private Vector2 StageSize = Vector2.zero;

        /// <summary>[2026-11-16 추가] 6-B단계: 지금 플레이어를 가두고 있는 구역들. 플레이어 이동(매 프레임)이 순회하므로 목록으로 둔다 (할당 없음).</summary>
        private static readonly List<BossArena> LockedArenas = new List<BossArena>(2);

        public Vector3 AreaSize => Size;
        public bool bHasStage => StageSize.x > 0f && StageSize.y > 0f;
        // [2026-11-18 추가] DEC-070 연출 2: 꽃자리 표시(BossStageVisual)가 판정 영역과 같은 값으로 모양을 만들도록 읽기 전용으로 내보낸다
        /// <summary>우선 영역 중심 (구역 중심 기준 로컬 x, z).</summary>
        public Vector2 StageCenterLocal => StageCenter;
        /// <summary>우선 영역 크기 (로컬 x, z, m).</summary>
        public Vector2 StageArea => StageSize;
        /// <summary>[2026-11-16 추가] 6-B단계: 전투 중이라 구역 안 플레이어가 나가지 못하는 상태인지.</summary>
        public bool bPlayersLocked { get; private set; }

        /// <summary>월드 좌표가 구역 안인지 (가장자리 포함).</summary>
        public bool Contains(Vector3 WorldPosition)
        {
            Vector3 Local = transform.InverseTransformPoint(WorldPosition);
            return Mathf.Abs(Local.x) <= Size.x * 0.5f && Mathf.Abs(Local.y) <= Size.y * 0.5f && Mathf.Abs(Local.z) <= Size.z * 0.5f;
        }

        /// <summary>[2026-11-16 추가] 6-B단계: 월드 좌표가 우선 영역(꽃자리) 안인지 (가장자리 포함, 높이는 구역 범위). 우선 영역이 없으면 항상 false.</summary>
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

        /// <summary>
        /// 보스의 이번 틱 이동량을 구역 안으로 제한한다 (수평만, 높이 이동은 그대로). 이동 뒤 위치가 가장자리 여유 안쪽이 되게 자른다.
        /// 이미 구역 밖에 있으면 안쪽으로 끌어오는 이동만 남는다.
        /// </summary>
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

        /// <summary>
        /// [2026-11-16 추가] 6-B단계: 전투 중 벽을 켜고 끈다 (모든 피어에서 보스 상태가 바뀔 때 호출). 같은 값으로 여러 번 불러도 된다.
        /// </summary>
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

        /// <summary>
        /// [2026-11-16 추가] 6-B단계: 플레이어의 이번 프레임 이동량을 잠긴 전투 구역에 맞춰 자른다 (수평만). 잠긴 구역이 없거나 플레이어가 구역 밖이면 그대로 돌려준다 —
        /// 밖에서 안으로 들어오는 이동은 막지 않는다(들어오기만 가능). 안에 있으면 가장자리 여유 바깥으로 나가는 이동만 자르고, 안쪽으로 끌어오지는 않는다.
        /// </summary>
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
        }
    }
}
