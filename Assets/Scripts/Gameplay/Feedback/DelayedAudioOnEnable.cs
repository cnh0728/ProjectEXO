using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 유지 연출 프리팹 안에서 파티클 startDelay와 같은 시점에 소리를 맞춘다 (AudioSource에는 켜질 때 지연이 없다).
    [RequireComponent(typeof(AudioSource))]
    public sealed class DelayedAudioOnEnable : MonoBehaviour
    {
        [Tooltip("켜진 뒤 소리를 낼 때까지(초).")]
        [Min(0f)] [SerializeField] private float Delay;

        public float DelaySeconds => Delay;

        private void OnEnable()
        {
            GetComponent<AudioSource>().PlayDelayed(Delay);
        }
    }
}
