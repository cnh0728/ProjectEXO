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

        // [2026-11-18 추가] 개발 편의(개발자 지시 "플레이 시작 지점을 경회루 입구로"): 개발 씬 부트스트랩이 시작 지점(0번)만 다른 위치로 바꾼다.
        // 정식 흐름(LV_MainMenu → LV_Game)에서는 아무도 설정하지 않아 비어 있다 — 체크포인트 배치는 그대로다.
        private static Transform DebugStartOverride;

        /// <summary>[2026-11-18 추가] 개발용 시작 지점 덮어쓰기. null이면 해제.</summary>
        public static void SetDebugStartOverride(Transform Point)
        {
            DebugStartOverride = Point;
        }

        /// <summary>
        /// [2026-11-19 추가] 개발용 시작 지점이 바라보는 방향(Y). 개발자 지적 "Y 180을 줘도 뒤를 보고 시작" — 시작 지점은 위치만 쓰여 회전이 무시됐다.
        /// 덮어쓰기가 없거나(정식 흐름) 0번이 아니면 false — 기존 동작과 같다.
        /// </summary>
        public static bool TryGetDebugStartYaw(int InIndex, out float Yaw)
        {
            Yaw = 0f;
            if (InIndex != 0 || DebugStartOverride == null)
            {
                return false;
            }

            Yaw = DebugStartOverride.eulerAngles.y;
            return true;
        }

        public static bool TryGetSpawnPosition(int InIndex, int Slot, out Vector3 Position)
        {
            Checkpoint Found = Find(InIndex);
            if (InIndex == 0 && DebugStartOverride != null) // [2026-11-18 추가] 개발용 시작 지점 (슬롯 간격은 원래 0번 체크포인트 값)
            {
                Position = DebugStartOverride.position + DebugStartOverride.right * (Slot * (Found != null ? Found.SpawnSpacing : 2.5f));
                return true;
            }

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
