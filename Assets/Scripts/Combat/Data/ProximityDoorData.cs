using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FProximityDoorConfig
    {
        [Tooltip("플레이어가 문 중심에서 이 거리(m) 안에 들어오면 연다.")]
        public float OpenRadius = 6f;
        [Tooltip("열린 뒤에는 모든 플레이어가 이 거리(m) 밖으로 나가야 닫는다. OpenRadius보다 커야 한다.")]
        public float CloseRadius = 8f;
        [Tooltip("다 열리는 데 걸리는 시간(초).")]
        public float OpenSeconds = 1.2f;
        [Tooltip("다 닫히는 데 걸리는 시간(초).")]
        public float CloseSeconds = 1.5f;
        [Tooltip("플레이어 거리 확인 간격(초).")]
        public float CheckInterval = 0.2f;
        public AudioClip OpenClip;
        public AudioClip CloseClip;
    }

    [CreateAssetMenu(fileName = "DA_ProximityDoor", menuName = "ProjectEXO/Environment/Proximity Door Data")]
    public sealed class ProximityDoorData : ScriptableObject
    {
        [SerializeField] private FProximityDoorConfig Config = new FProximityDoorConfig();
        public FProximityDoorConfig Settings => Config;
    }
}
