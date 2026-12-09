using System.Collections.Generic;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 어느 체크포인트가 활성인지는 호스트(PartyRespawnManager)가 소유하고, 이 컴포넌트는 위치·진입 영역만 제공한다. 네트워크를 모른다.
    public sealed class Checkpoint : MonoBehaviour
    {
        private static readonly List<Checkpoint> Registry = new List<Checkpoint>(8);

        [SerializeField] private int Index;
        [SerializeField] private Transform[] SpawnPoints = System.Array.Empty<Transform>();
        [SerializeField] private float SpawnSpacing = 2.5f;
        [Tooltip("이 영역(로컬 박스, 중심 = 이 오브젝트)에 살아 있는 플레이어가 들어오면 활성화된다. 0이면 진입으로 켜지지 않는다.")]
        [SerializeField] private Vector3 EntrySize = Vector3.zero;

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

        public bool ContainsEntry(Vector3 WorldPosition)
        {
            if (EntrySize.x <= 0f || EntrySize.y <= 0f || EntrySize.z <= 0f) return false;
            Vector3 Local = Quaternion.Inverse(transform.rotation) * (WorldPosition - transform.position);
            return Mathf.Abs(Local.x) <= EntrySize.x * 0.5f && Mathf.Abs(Local.y) <= EntrySize.y * 0.5f && Mathf.Abs(Local.z) <= EntrySize.z * 0.5f;
        }

        // 진입한 체크포인트 중 AfterIndex보다 큰 가장 큰 번호. 없으면 -1.
        public static int FindEnteredAfter(Vector3 WorldPosition, int AfterIndex)
        {
            int Best = -1;
            for (int I = 0; I < Registry.Count; I++)
            {
                Checkpoint Item = Registry[I];
                if (Item != null && Item.Index > AfterIndex && Item.Index > Best && Item.ContainsEntry(WorldPosition)) Best = Item.Index;
            }

            return Best;
        }

        public static Checkpoint Find(int InIndex)
        {
            for (int I = 0; I < Registry.Count; I++)
            {
                if (Registry[I] != null && Registry[I].Index == InIndex) return Registry[I];
            }

            return null;
        }

        // 개발 씬 부트스트랩만 시작 지점(0번)을 바꾼다. 정식 흐름(LV_MainMenu → LV_Game)에서는 비어 있다.
        private static Transform DebugStartOverride;

        public static void SetDebugStartOverride(Transform Point)
        {
            DebugStartOverride = Point;
        }

        // 시작 지점은 위치만 쓰여 회전이 무시됐기 때문에 개발용 시작 지점의 방향을 따로 준다.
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
            if (InIndex == 0 && DebugStartOverride != null)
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

            if (EntrySize.x > 0f && EntrySize.y > 0f && EntrySize.z > 0f)
            {
                Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
                Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.25f);
                Gizmos.DrawWireCube(Vector3.zero, EntrySize);
                Gizmos.matrix = Matrix4x4.identity;
            }
        }
    }
}
