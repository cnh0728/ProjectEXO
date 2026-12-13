using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed class SustainedMusicPlaylist : MonoBehaviour, ISustainedCueVisual
    {
        [Tooltip("순서대로 이어 트는 곡. 반복을 끄면 마지막 곡이 끝난 뒤 조용해진다.")]
        [SerializeField] private AudioClip[] Tracks = new AudioClip[0];
        [Tooltip("켜면 마지막 곡 뒤에 첫 곡으로 겹쳐 넘어가 계속 튼다. 곡이 하나면 같은 곡이 겹치므로 클립을 Streaming으로 두지 않는다.")]
        [SerializeField] private bool bLoop;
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
        private float EndSeconds;

        public AudioClip[] TrackList => Tracks;
        public bool bLoops => bLoop;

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
            EndSustain(FadeOutSeconds);
        }

        public void EndSustain(float Seconds)
        {
            EndSeconds = Seconds;
            bEnding = true;
        }

        // 아직 꺼지는 중이면 듣던 자리에서 다시 키운다. 보스전은 재도전 때 처음부터 틀어야 해서 BeginSustain을 쓴다.
        public void ResumeSustain()
        {
            if (TrackIndex >= 0 && Sources[CurrentSource].isPlaying) bEnding = false;
            else BeginSustain();
        }

        public static bool ShouldStartNext(float PlayTime, float ClipLength, float Crossfade, bool bHasNext)
        {
            return bHasNext && PlayTime >= ClipLength - Mathf.Max(0f, Crossfade);
        }

        public static int GetNextTrack(int Current, int Count, bool bInLoop)
        {
            if (Current + 1 < Count) return Current + 1;
            return bInLoop && Count > 0 ? 0 : -1;
        }

        public static float StepGain(float Current, float Target, float Seconds, float DeltaTime)
        {
            return Seconds > 0f ? Mathf.MoveTowards(Current, Target, DeltaTime / Seconds) : Target;
        }

        // 히트스톱 등으로 timeScale이 바뀌어도 음악 페이드는 실제 시간으로 흐른다
        private void Update()
        {
            float DeltaTime = Time.unscaledDeltaTime;
            MasterGain = bEnding ? StepGain(MasterGain, 0f, EndSeconds, DeltaTime) : StepGain(MasterGain, 1f, FadeInSeconds, DeltaTime);
            if (bEnding && MasterGain <= 0f)
            {
                StopAll();
                gameObject.SetActive(false);
                return;
            }

            AudioSource Current = Sources[CurrentSource];
            int NextTrack = GetNextTrack(TrackIndex, Tracks.Length, bLoop);
            if (Current.isPlaying && Current.clip != null && ShouldStartNext(Current.time, Current.clip.length, CrossfadeSeconds, NextTrack >= 0))
            {
                CurrentSource = 1 - CurrentSource;
                StartTrack(NextTrack, CurrentSource, 0f);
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
