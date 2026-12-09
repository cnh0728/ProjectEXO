using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Networking.Hud
{
    // No collider on purpose: a trigger box would block enemy sight linecasts (SightBlockerMask = everything).
    public sealed class TutorialArea : MonoBehaviour
    {
        public static readonly List<TutorialArea> All = new List<TutorialArea>();

        [SerializeField] private ETutorialArea Kind = ETutorialArea.None;
        [Tooltip("이 영역을 쓰는 플레이어 번호 (1 = 호스트, 2 = 참가자). 0이면 누구나.")]
        [SerializeField] private byte PlayerSlot;
        [Tooltip("영역 크기 (m, 이 오브젝트의 로컬 축 기준, 가운데가 위치).")]
        [SerializeField] private Vector3 Size = new Vector3(3f, 3f, 1.5f);
        [Tooltip("이 영역 담당 튜토리얼 금군 (엄폐물 영역만).")]
        [SerializeField] private NetworkEnemy TutorialMob;
        [Tooltip("안내 중에만 켜는 바닥 표시 (엄폐물 영역만).")]
        [SerializeField] private GameObject Marker;
        [Tooltip("전투 단계 약점 요소 동안 담당 금군 가슴에 붙여 보여 줄 약점 표시 (엄폐물 영역만).")]
        [SerializeField] private GameObject WeakPointMarker;
        [Tooltip("이 문이 열리면 '문으로 가세요' 요소를 완료한다 (문 영역만). 비우면 영역에 들어갈 때 완료.")]
        [SerializeField] private ProjectEXO.Gameplay.ProximityDoor Door;

        public ETutorialArea AreaKind => Kind;
        public NetworkEnemy Mob => TutorialMob;
        public ProjectEXO.Gameplay.ProximityDoor GateDoor => Door;
        public GameObject WeakPoint => WeakPointMarker;

        private void OnEnable()
        {
            All.Add(this);
            SetMarkerVisible(false);
            if (WeakPointMarker != null) WeakPointMarker.SetActive(false);
        }

        private void OnDisable() => All.Remove(this);

        public bool IsFor(int Slot) => PlayerSlot == 0 || PlayerSlot == Slot;
        public bool IsOwnedBy(int Slot) => PlayerSlot != 0 && PlayerSlot == Slot;

        public bool Contains(Vector3 World)
        {
            Vector3 Local = Quaternion.Inverse(transform.rotation) * (World - transform.position);
            return Mathf.Abs(Local.x) <= Size.x * 0.5f && Mathf.Abs(Local.y) <= Size.y * 0.5f && Mathf.Abs(Local.z) <= Size.z * 0.5f;
        }

        public void SetMarkerVisible(bool bVisible)
        {
            if (Marker != null && Marker.activeSelf != bVisible) Marker.SetActive(bVisible);
        }

        public static TutorialArea Find(ETutorialArea Kind, int Slot)
        {
            for (int I = 0; I < All.Count; I++)
            {
                if (All[I].Kind == Kind && All[I].IsFor(Slot)) return All[I];
            }

            return null;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Kind == ETutorialArea.Cover ? new Color(1f, 0.8f, 0f, 0.6f) : new Color(0.2f, 0.8f, 1f, 0.4f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, Size);
        }
    }
}
