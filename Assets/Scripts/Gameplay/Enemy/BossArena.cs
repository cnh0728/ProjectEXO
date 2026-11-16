using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-16 추가] DEC-066 6-A단계: 보스 전투 구역 (몬스터 기획안 5-1 "보이지 않는 벽 안으로 첫 플레이어 진입 = 전투 시작", 3-2 "보스는 전투 이탈 없음").
    /// 이 오브젝트 위치를 중심으로 한 상자 영역(로컬 축 기준)이다. 씬 배치 데이터이며 네트워크를 모른다 —
    /// 호스트가 플레이어 위치로 <see cref="Contains"/>를 물어 전투를 시작하고, 보스 이동은 <see cref="ClampMotion"/>으로 구역 안에 가둔다.
    /// 플레이어를 가두는 벽(들어오기만 가능)은 이 컴포넌트가 하지 않는다 (다음 단계).
    /// </summary>
    public sealed class BossArena : MonoBehaviour
    {
        [Tooltip("구역 크기(m, 이 오브젝트의 로컬 축 기준). 중심은 이 오브젝트 위치. Y는 층을 구분할 높이 범위.")]
        [SerializeField] private Vector3 Size = new Vector3(10f, 6f, 10f);
        [Tooltip("보스가 구역 가장자리에서 떨어져 있어야 하는 거리(m). 보스 몸 반지름만큼 준다.")]
        [SerializeField] private float BossEdgeMargin = 0.5f;

        public Vector3 AreaSize => Size;

        /// <summary>월드 좌표가 구역 안인지 (가장자리 포함).</summary>
        public bool Contains(Vector3 WorldPosition)
        {
            Vector3 Local = transform.InverseTransformPoint(WorldPosition);
            return Mathf.Abs(Local.x) <= Size.x * 0.5f && Mathf.Abs(Local.y) <= Size.y * 0.5f && Mathf.Abs(Local.z) <= Size.z * 0.5f;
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

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.9f);
            Gizmos.DrawWireCube(Vector3.zero, Size);
        }
    }
}
