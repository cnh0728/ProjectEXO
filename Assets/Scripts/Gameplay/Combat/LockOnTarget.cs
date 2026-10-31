using System.Collections.Generic;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>락온 대상 표식. 적 루트에 붙이고 조준점(가슴 높이)을 지정한다. 활성 목록은 정적 레지스트리로 관리해 탐색 할당을 피한다.</summary>
    public sealed class LockOnTarget : MonoBehaviour
    {
        public static readonly List<LockOnTarget> Registry = new List<LockOnTarget>(8);

        [SerializeField] private Transform AimPoint;
        [SerializeField] private float AimHeight = 1.2f;

        public bool bIsTargetable { get; set; } = true;

        public Vector3 AimPosition => AimPoint != null ? AimPoint.position : transform.position + Vector3.up * AimHeight;

        private void OnEnable()
        {
            if (!Registry.Contains(this))
            {
                Registry.Add(this);
            }
        }

        private void OnDisable()
        {
            Registry.Remove(this);
        }
    }
}
