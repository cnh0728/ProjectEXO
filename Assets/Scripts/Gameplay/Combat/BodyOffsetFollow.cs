using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 클립이 몸을 루트에서 멀리 옮기는 공격(자반뒤집기)에서 피격 영역·락온 조준점이 보이는 몸에 남게 한다.
    // 기준 본의 위치는 동기화되는 공격 시간으로 정해지므로 피어마다 같은 자리가 된다.
    [DefaultExecutionOrder(100)]
    public sealed class BodyOffsetFollow : MonoBehaviour
    {
        [Tooltip("따라갈 몸 본 (골반). 이 본이 기준 자세에서 수평으로 벗어난 만큼 이 오브젝트를 옮긴다.")]
        [SerializeField] private Transform Body;
        [Tooltip("벗어남을 재는 기준 (적 루트). 비우면 최상위 Transform.")]
        [SerializeField] private Transform Root;
        [Tooltip("이보다 적게 벗어나면 옮기지 않는다 (m). 대기·걷기의 몸 흔들림에 피격 영역이 떨리지 않게 한다.")]
        [SerializeField, Min(0f)] private float DeadZone = 0.25f;

        private Vector3 RestLocal;
        private Vector3 BodyRestLocal;
        private bool bReady;

        public Transform BodyBone => Body;
        public float DeadZoneMeters => DeadZone;

        private void Awake()
        {
            if (Root == null) Root = transform.root;
            if (Body == null)
            {
                Debug.LogError($"[BodyOffsetFollow] {name}: 따라갈 본이 비어 있어 제자리에 둡니다.", this);
                return;
            }

            RestLocal = Root.InverseTransformPoint(transform.position);
            BodyRestLocal = Root.InverseTransformPoint(Body.position);
            bReady = true;
        }

        private void LateUpdate()
        {
            if (!bReady)
            {
                return;
            }

            transform.position = Root.TransformPoint(RestLocal + Offset(Root.InverseTransformPoint(Body.position) - BodyRestLocal, DeadZone));
        }

        public static Vector3 Offset(Vector3 BodyDelta, float DeadZone)
        {
            BodyDelta.y = 0f;
            float Distance = BodyDelta.magnitude;
            return Distance <= DeadZone ? Vector3.zero : BodyDelta * ((Distance - DeadZone) / Distance);
        }
    }
}
