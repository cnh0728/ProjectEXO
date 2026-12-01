using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 유지 연출 줄이 켜지면 곡 목록을 처음부터 이어 틀고, 꺼지면 줄여서 멈춘다. 마지막 곡이 끝나면 반복하지 않는다
    public sealed class SustainedMusicPlaylist : MonoBehaviour, ISustainedCueVisual
    {
        [Tooltip("순서대로 이어 트는 곡. 마지막 곡이 끝나면 조용해진다.")]
        [SerializeField] private AudioClip[] Tracks = new AudioClip[0];
        [Range(0f, 1f)] [SerializeField] private float Volume = 0.5f;
        [Tooltip("전투가 시작될 때 0에서 Volume까지 커지는 시간(초).")]
        [SerializeField] private float FadeInSeconds = 3f;
        [Tooltip("전투가 끝날 때 0까지 작아지는 시간(초).")]
        [SerializeField] private float FadeOutSeconds = 4f;
        [Tooltip("곡과 곡 사이를 겹쳐 넘기는 시간(초).")]
        [SerializeField] private float CrossfadeSeconds = 4f;

        private readonly AudioSource[] Sources = new AudioSource[2];
        private readonly float[] SourceGains = new float[2];
        private int CurrentSource;
        private int TrackIndex = -1;
        private float MasterGain;
        private bool bEnding;

        public AudioClip[] TrackList => Tracks;

        private void Awake()
        {
            for (int I = 0; I < Sources.Length; I++)
            {
                AudioSource Source = gameObject.AddComponent<AudioSource>();
                Source.playOnAwake = false;
                Source.loop = false;
                Source.spatialBlend = 0f;
                Source.volume = 0f;
                Sources[I] = Source;
            }
        }

        public void BeginSustain()
        {
            bEnding = false;
            MasterGain = 0f;
            StopAll();
            if (Tracks.Length == 0) return;

            CurrentSource = 0;
            StartTrack(0, CurrentSource, 1f);
        }

        public void EndSustain()
        {
            bEnding = true;
        }

        public static bool ShouldStartNext(float PlayTime, float ClipLength, float Crossfade, bool bHasNext)
        {
            return bHasNext && PlayTime >= ClipLength - Mathf.Max(0f, Crossfade);
        }

        public static float StepGain(float Current, float Target, float Seconds, float DeltaTime)
        {
            return Seconds > 0f ? Mathf.MoveTowards(Current, Target, DeltaTime / Seconds) : Target;
        }

        // 히트스톱 등으로 timeScale이 바뀌어도 음악 페이드는 실제 시간으로 흐른다
        private void Update()
        {
            float DeltaTime = Time.unscaledDeltaTime;
            MasterGain = bEnding ? StepGain(MasterGain, 0f, FadeOutSeconds, DeltaTime) : StepGain(MasterGain, 1f, FadeInSeconds, DeltaTime);
            if (bEnding && MasterGain <= 0f)
            {
                StopAll();
                gameObject.SetActive(false);
                return;
            }

            AudioSource Current = Sources[CurrentSource];
            if (Current.isPlaying && Current.clip != null && ShouldStartNext(Current.time, Current.clip.length, CrossfadeSeconds, TrackIndex + 1 < Tracks.Length))
            {
                CurrentSource = 1 - CurrentSource;
                StartTrack(TrackIndex + 1, CurrentSource, 0f);
            }

            for (int I = 0; I < Sources.Length; I++)
            {
                float Target = I == CurrentSource ? 1f : 0f;
                SourceGains[I] = StepGain(SourceGains[I], Target, CrossfadeSeconds, DeltaTime);
                if (I != CurrentSource && SourceGains[I] <= 0f && Sources[I].isPlaying) Sources[I].Stop();
                Sources[I].volume = Volume * MasterGain * SourceGains[I];
            }
        }

        private void OnDisable()
        {
            StopAll();
        }

        private void StartTrack(int Index, int SourceIndex, float StartGain)
        {
            TrackIndex = Index;
            AudioSource Source = Sources[SourceIndex];
            Source.clip = Tracks[Index];
            SourceGains[SourceIndex] = StartGain;
            Source.volume = 0f;
            if (Source.clip != null) Source.Play();
        }

        private void StopAll()
        {
            for (int I = 0; I < Sources.Length; I++)
            {
                if (Sources[I] == null) continue;
                Sources[I].Stop();
                SourceGains[I] = 0f;
            }

            TrackIndex = -1;
        }
    }
}
