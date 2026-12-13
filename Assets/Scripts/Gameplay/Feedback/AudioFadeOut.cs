using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 주인이 먼저 지워지는 소리를 떼어 내 마저 줄이고 스스로 사라진다.
    [RequireComponent(typeof(AudioSource))]
    public sealed class AudioFadeOut : MonoBehaviour
    {
        private AudioSource Source;
        private float Speed;

        public static void Detach(AudioSource Source, float Seconds)
        {
            if (Source == null || !Source.isPlaying || Source.volume <= 0f || Seconds <= 0f) return;
            Source.transform.SetParent(null, true);
            DontDestroyOnLoad(Source.gameObject);
            AudioFadeOut Fade = Source.gameObject.AddComponent<AudioFadeOut>();
            Fade.Source = Source;
            Fade.Speed = Source.volume / Seconds;
        }

        private void Update()
        {
            Source.volume = Mathf.MoveTowards(Source.volume, 0f, Speed * Time.unscaledDeltaTime);
            if (Source.volume <= 0f) Destroy(gameObject);
        }
    }
}
