using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 네트워크 없이 피어마다 동기화된 플레이어 위치로 각자 여닫는다
    [DisallowMultipleComponent]
    public sealed class ProximityDoor : MonoBehaviour
    {
        [SerializeField] private ProximityDoorData Data;
        [Tooltip("문짝(경첩이 피벗). 씬에 놓인 회전이 닫힌 각도다.")]
        [SerializeField] private Transform[] Leaves = new Transform[0];
        [Tooltip("문짝별 열린 각도 — 닫힌 회전에 더하는 로컬 오일러 각(도). Leaves와 같은 순서.")]
        [SerializeField] private Vector3[] OpenEulers = new Vector3[0];
        [Tooltip("이 오브젝트가 켜져 있는 동안은 플레이어가 가까워도 닫는다(보스 전투 잠금). 비워도 된다.")]
        [SerializeField] private GameObject ForceCloseWhile;
        [SerializeField] private AudioSource Audio;

        // shortcut: 플레이어 레이어가 없어 Default 전체를 훑는다, 문 주변 충돌체가 64개를 넘으면 플레이어 레이어를 만든다
        private static readonly Collider[] Buffer = new Collider[64];

        private Quaternion[] ClosedRotations;
        private bool bOpen;
        private float Progress;
        private float NextCheckTime;

        public bool IsOpen => bOpen;
        public ProximityDoorData DoorData => Data;
        public int LeafCount => Leaves.Length;

        private void Awake()
        {
            if (Data == null) Debug.LogError($"{name}: ProximityDoorData가 비어 있습니다.", this);
            ClosedRotations = new Quaternion[Leaves.Length];
            for (int I = 0; I < Leaves.Length; I++) ClosedRotations[I] = Leaves[I].localRotation;
        }

        private void Update()
        {
            if (Data == null) return;
            FProximityDoorConfig Cfg = Data.Settings;

            if (Time.time >= NextCheckTime)
            {
                NextCheckTime = Time.time + Cfg.CheckInterval;
                bool bForceClosed = ForceCloseWhile != null && ForceCloseWhile.activeInHierarchy;
                bool bNext = !bForceClosed && ProximityDoorRules.ShouldBeOpen(bOpen, NearestPlayerSqrDistance(Mathf.Max(Cfg.OpenRadius, Cfg.CloseRadius)), Cfg.OpenRadius, Cfg.CloseRadius);
                if (bNext != bOpen)
                {
                    bOpen = bNext;
                    AudioClip Clip = bOpen ? Cfg.OpenClip : Cfg.CloseClip;
                    if (Audio != null && Clip != null) Audio.PlayOneShot(Clip);
                }
            }

            float Next = ProximityDoorRules.StepProgress(Progress, bOpen, Time.deltaTime, Cfg.OpenSeconds, Cfg.CloseSeconds);
            if (Next == Progress) return;
            Progress = Next;
            float Eased = Mathf.SmoothStep(0f, 1f, Progress);
            for (int I = 0; I < Leaves.Length; I++)
            {
                Quaternion Closed = ClosedRotations[I];
                Vector3 Open = I < OpenEulers.Length ? OpenEulers[I] : Vector3.zero;
                Leaves[I].localRotation = Quaternion.Slerp(Closed, Closed * Quaternion.Euler(Open), Eased);
            }
        }

        private float NearestPlayerSqrDistance(float Radius)
        {
            Vector3 Center = transform.position;
            int Count = Physics.OverlapSphereNonAlloc(Center, Radius, Buffer, ~0, QueryTriggerInteraction.Ignore);
            float Nearest = float.MaxValue;
            for (int I = 0; I < Count; I++)
            {
                if (!(Buffer[I] is CharacterController) || !Buffer[I].TryGetComponent(out PlayerMotor _)) continue;
                Nearest = Mathf.Min(Nearest, (Buffer[I].transform.position - Center).sqrMagnitude);
            }
            return Nearest;
        }
    }
}
