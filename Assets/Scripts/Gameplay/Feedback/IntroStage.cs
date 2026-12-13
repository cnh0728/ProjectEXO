using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 인트로 침전 세트 (인트로 기획안 4-2). 흐름 관리자가 인트로 동안만 만들고 지운다. 촛불·환경음·밤 분위기만 맡는다.
    public sealed class IntroStage : MonoBehaviour
    {
        [Header("형제 대역 (형 = 호스트, 아우 = 참가자)")]
        [SerializeField] private Transform ElderBody;
        [SerializeField] private Transform ElderHead;
        [SerializeField] private Transform YoungerBody;
        [SerializeField] private Transform YoungerHead;

        [Header("연출")]
        [SerializeField] private Light[] Candles = System.Array.Empty<Light>();
        [Tooltip("촛불이 꺼지면 숨길 불꽃 오브젝트.")]
        [SerializeField] private GameObject[] Flames = System.Array.Empty<GameObject>();
        [Tooltip("밤 앰비언트·후처리. 처음엔 꺼 두고 Begin에서 켠다.")]
        [SerializeField] private StageMoodOverride Mood;
        [SerializeField] private AudioSource AmbienceSource;
        [SerializeField] private AudioSource CandleSource;
        [SerializeField] private AudioSource SfxSource;

        private float[] BaseIntensity;
        private float FlickerAmount;
        private float FlickerSpeed;
        private float CandleScale = 1f;
        private float FlickerScale = 1f;
        private float AmbienceVolume;
        private float CandleVolume;
        private float SoundGain;
        private float SoundTarget;
        private float SoundSeconds;

        public Transform GetBody(bool bElder) => bElder ? ElderBody : YoungerBody;
        public Transform GetHead(bool bElder) => bElder ? ElderHead : YoungerHead;

        public void Begin(IntroCutData Cuts)
        {
            FlickerAmount = Cuts.FlickerAmount;
            FlickerSpeed = Cuts.FlickerSpeed;
            CaptureCandles();
            if (Mood != null)
            {
                Mood.gameObject.SetActive(true);
                Mood.BeginSustain();
            }

            AmbienceVolume = Cuts.AmbienceVolume;
            CandleVolume = Cuts.CandleVolume;
            SoundGain = 0f;
            StartLoop(AmbienceSource, Cuts.Ambience);
            StartLoop(CandleSource, Cuts.CandleSound);
            FadeSound(1f, Cuts.AmbienceFadeInSeconds);
        }

        public void FadeSound(float Target, float Seconds)
        {
            SoundTarget = Target;
            SoundSeconds = Seconds;
        }

        // 세트가 지워지면 소리도 끊기므로 먼저 떼어 낸다.
        public void ReleaseSound(float Seconds)
        {
            AudioFadeOut.Detach(AmbienceSource, Seconds);
            AudioFadeOut.Detach(CandleSource, Seconds);
        }

        private static void StartLoop(AudioSource Source, AudioClip Clip)
        {
            if (Source == null || Clip == null) return;
            Source.clip = Clip;
            Source.volume = 0f;
            Source.loop = true;
            Source.Play();
        }

        private void TickSound()
        {
            SoundGain = SustainedMusicPlaylist.StepGain(SoundGain, SoundTarget, SoundSeconds, Time.unscaledDeltaTime);
            if (AmbienceSource != null) AmbienceSource.volume = AmbienceVolume * SoundGain;
            if (CandleSource != null) CandleSource.volume = Mathf.Clamp01(CandleVolume * CandleScale) * SoundGain;
            if (SoundGain > 0f || SoundTarget > 0f) return;
            if (AmbienceSource != null) AmbienceSource.Stop();
            if (CandleSource != null) CandleSource.Stop();
        }

        public void SetCandles(float Scale, float Flicker)
        {
            CandleScale = Mathf.Max(0f, Scale);
            FlickerScale = Mathf.Max(0f, Flicker);
            bool bLit = CandleScale > 0.02f;
            foreach (GameObject Flame in Flames)
            {
                if (Flame != null && Flame.activeSelf != bLit) Flame.SetActive(bLit);
            }
        }

        public void PlayOneShot(AudioClip Clip, float Volume)
        {
            if (SfxSource != null && Clip != null) SfxSource.PlayOneShot(Clip, Volume);
        }

        private void CaptureCandles()
        {
            if (BaseIntensity != null) return;
            BaseIntensity = new float[Candles.Length];
            for (int I = 0; I < Candles.Length; I++) BaseIntensity[I] = Candles[I] != null ? Candles[I].intensity : 0f;
        }

        private void Update()
        {
            if (BaseIntensity == null) return;
            TickSound();
            float T = Time.time * FlickerSpeed;
            for (int I = 0; I < Candles.Length; I++)
            {
                if (Candles[I] == null) continue;
                // Each candle samples its own noise row so the pair does not pulse together.
                float Noise = (Mathf.PerlinNoise(T, I * 7.31f) - 0.5f) * 2f;
                Candles[I].intensity = BaseIntensity[I] * CandleScale * Mathf.Max(0f, 1f + Noise * FlickerAmount * FlickerScale);
            }
        }
    }
}
