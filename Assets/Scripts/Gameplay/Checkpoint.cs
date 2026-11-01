using System.Collections.Generic;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-01 추가] 체크포인트 (DEC-018). 씬에 배치하고 인덱스를 매긴다. 0번은 시작 지점, 그 뒤는 중간보스 처치 후 활성화되는 지점.
    /// 어느 체크포인트가 활성인지는 호스트(PartyRespawnManager)가 소유하고, 이 컴포넌트는 위치만 제공한다. 네트워크를 모른다.
    /// </summary>
    public sealed class Checkpoint : MonoBehaviour
    {
        private static readonly List<Checkpoint> Registry = new List<Checkpoint>(4);

        [SerializeField] private int Index;
        /// <summary>플레이어 슬롯별 스폰 위치. 비어 있으면 이 오브젝트 위치에서 오른쪽으로 <see cref="SpawnSpacing"/>씩 띄운다.</summary>
        [SerializeField] private Transform[] SpawnPoints = System.Array.Empty<Transform>();
        [SerializeField] private float SpawnSpacing = 2.5f;

        public int CheckpointIndex => Index;

        private void OnEnable()
        {
            if (!Registry.Contains(this)) Registry.Add(this);
        }

        private void OnDisable()
        {
            Registry.Remove(this);
        }

        public Vector3 GetSpawnPosition(int Slot)
        {
            if (SpawnPoints != null && SpawnPoints.Length > 0)
            {
                Transform Point = SpawnPoints[Mathf.Clamp(Slot, 0, SpawnPoints.Length - 1)];
                if (Point != null) return Point.position;
            }

            return transform.position + transform.right * (Slot * SpawnSpacing);
        }

        public static Checkpoint Find(int InIndex)
        {
            for (int I = 0; I < Registry.Count; I++)
            {
                if (Registry[I] != null && Registry[I].Index == InIndex) return Registry[I];
            }

            return null;
        }

        public static bool TryGetSpawnPosition(int InIndex, int Slot, out Vector3 Position)
        {
            Checkpoint Found = Find(InIndex);
            if (Found == null)
            {
                Position = Vector3.zero;
                return false;
            }

            Position = Found.GetSpawnPosition(Slot);
            return true;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, 0.5f);
            for (int Slot = 0; Slot < 2; Slot++)
            {
                Gizmos.DrawWireCube(GetSpawnPosition(Slot) + Vector3.up * 0.9f, new Vector3(0.5f, 1.8f, 0.5f));
            }
        }
    }
}
