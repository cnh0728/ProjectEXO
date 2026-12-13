using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 충돌체를 쓰지 않는다: 트리거 상자는 적 시야 판정(SightBlockerMask = 전체)을 막는다.
    public sealed class ZoneAudioArea : MonoBehaviour
    {
        public static readonly List<ZoneAudioArea> All = new List<ZoneAudioArea>(8);

        [SerializeField] private ZoneAudioData Data;
        [Tooltip("구역 크기(m, 로컬 축, 가운데가 위치). 이웃 구역과 조금 겹쳐 두면 경계에서 소리가 떨리지 않는다.")]
        [SerializeField] private Vector3 Size = new Vector3(10f, 60f, 10f);
        [Tooltip("이 문이 한 번 열리면 소리가 커진다. 다시 닫혀도 유지한다.")]
        [SerializeField] private ProximityDoor Door;
        [Tooltip("전투·처치에 따라 소리를 줄일 보스.")]
        [SerializeField] private EnemyFeedbackPlayer Boss;

        private bool bDoorOpened;
        private float MusicWait;

        public ZoneAudioData AudioData => Data;
        public bool bDoorHasOpened => bDoorOpened;
        // 스폰 전 상태의 기본값은 Normal(전투 중)이라 상태를 받은 뒤에만 믿는다
        public bool bBossFight => Boss != null && Boss.bHasPresentedState && ZoneAudioRules.IsBossFight(Boss.PresentedState);
        public bool bBossDefeated => Boss != null && Boss.PresentedState == EEnemyState.Dead;
        public bool bMusicAllowed => !bBossFight && MusicWait <= 0f;

        private void Awake()
        {
            if (Data == null) Debug.LogError($"{name}: ZoneAudioData가 비어 있습니다.", this);
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public void Observe(float DeltaTime)
        {
            if (Door != null && Door.IsOpen) bDoorOpened = true;
            MusicWait = bBossFight && Data != null ? Data.MusicResumeDelay : Mathf.Max(0f, MusicWait - DeltaTime);
        }

        public bool Contains(Vector3 World)
        {
            Vector3 Local = Quaternion.Inverse(transform.rotation) * (World - transform.position);
            return Mathf.Abs(Local.x) <= Size.x * 0.5f && Mathf.Abs(Local.y) <= Size.y * 0.5f && Mathf.Abs(Local.z) <= Size.z * 0.5f;
        }

        // 지금 구역 안이면 그대로, 어느 구역에도 없으면(문틀·틈) 마지막 구역을 유지한다.
        public static ZoneAudioArea Resolve(ZoneAudioArea Current, Vector3 World)
        {
            if (Current != null && Current.isActiveAndEnabled && Current.Contains(World)) return Current;
            for (int I = 0; I < All.Count; I++)
            {
                if (All[I].Contains(World)) return All[I];
            }

            return Current;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.6f, 0.4f, 1f, 0.6f);
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, Size);
        }
    }
}
