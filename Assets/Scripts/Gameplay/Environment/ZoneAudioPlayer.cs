using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 내 캐릭터가 있는 구역의 소리를 이 화면에서만 튼다. 같은 소리는 채널 하나를 함께 써서 구역을 넘어도 끊기지 않는다.
    [DisallowMultipleComponent]
    public sealed class ZoneAudioPlayer : MonoBehaviour
    {
        private sealed class FChannel
        {
            public AudioClip Clip;
            public float StartOffset;
            public AudioSource Source;
            public float Volume;
            public float Target;
            public float Speed;
            public float LeaveSeconds;
            public bool bWanted;
        }

        private readonly List<FChannel> Channels = new List<FChannel>(16);
        private readonly Dictionary<GameObject, SustainedMusicPlaylist> Music = new Dictionary<GameObject, SustainedMusicPlaylist>(2);
        private ZoneAudioArea Current;
        private ZoneAudioArea Played;
        private SustainedMusicPlaylist CurrentMusic;

        public void Tick(Vector3 ListenerBody, bool bActive, float DeltaTime)
        {
            for (int I = 0; I < ZoneAudioArea.All.Count; I++) ZoneAudioArea.All[I].Observe(DeltaTime);

            if (bActive) Current = ZoneAudioArea.Resolve(Current, ListenerBody);
            ZoneAudioArea Area = bActive ? Current : null;
            ZoneAudioData Data = Area != null ? Area.AudioData : null;
            float SilenceSeconds = Current != null && Current.AudioData != null ? Current.AudioData.SilenceFadeSeconds : 0f;

            TickLayers(Area, Data, bActive, SilenceSeconds, DeltaTime);
            TickMusic(Area, Data, bActive, SilenceSeconds);
            float EmitterSeconds = bActive ? (Data != null ? Data.EmitterFadeSeconds : 0f) : SilenceSeconds;
            for (int I = 0; I < ZoneAudioEmitter.All.Count; I++) ZoneAudioEmitter.All[I].Tick(Area, EmitterSeconds, DeltaTime);
            Played = Area;
        }

        private void TickLayers(ZoneAudioArea Area, ZoneAudioData Data, bool bActive, float SilenceSeconds, float DeltaTime)
        {
            for (int I = 0; I < Channels.Count; I++) Channels[I].bWanted = false;

            bool bEntered = Area != Played;
            for (int I = 0; Data != null && I < Data.Layers.Length; I++)
            {
                FZoneAudioLayer Layer = Data.Layers[I];
                if (Layer.Clip == null) continue;
                FChannel Channel = GetChannel(Layer.Clip, Layer.StartOffset);
                Channel.bWanted = true;
                Channel.LeaveSeconds = Layer.FadeSeconds;
                float Target = ZoneAudioRules.ResolveVolume(Layer.Reaction, Layer.Volume, Layer.FadeSeconds, Area.bDoorHasOpened, Area.bBossFight, Area.bBossDefeated, out float ReactionSeconds);
                SetTarget(Channel, Target, bEntered ? Layer.FadeSeconds : ReactionSeconds);
            }

            for (int I = 0; I < Channels.Count; I++)
            {
                FChannel Channel = Channels[I];
                if (!Channel.bWanted) SetTarget(Channel, 0f, bActive ? Channel.LeaveSeconds : SilenceSeconds);
                if (Channel.Volume == Channel.Target) continue;

                Channel.Volume = ZoneAudioRules.StepVolume(Channel.Volume, Channel.Target, Channel.Speed, DeltaTime);
                Channel.Source.volume = Channel.Volume;
                if (Channel.Volume <= 0f)
                {
                    Channel.Source.Stop();
                }
                else if (!Channel.Source.isPlaying)
                {
                    Channel.Source.time = Mathf.Min(Channel.StartOffset, Channel.Clip.length * 0.99f);
                    Channel.Source.Play();
                }
            }
        }

        private void TickMusic(ZoneAudioArea Area, ZoneAudioData Data, bool bActive, float SilenceSeconds)
        {
            SustainedMusicPlaylist Wanted = Data != null && Data.MusicPrefab != null && Area.bMusicAllowed ? GetMusic(Data.MusicPrefab) : null;
            if (Wanted == CurrentMusic) return;

            if (CurrentMusic != null)
            {
                if (!bActive) CurrentMusic.EndSustain(SilenceSeconds);
                else if (Area == Played && Data != null) CurrentMusic.EndSustain(Data.MusicBossFadeSeconds);
                else CurrentMusic.EndSustain();
            }

            CurrentMusic = Wanted;
            if (Wanted != null)
            {
                Wanted.gameObject.SetActive(true);
                Wanted.ResumeSustain();
            }
        }

        private static void SetTarget(FChannel Channel, float Target, float Seconds)
        {
            if (Channel.Target == Target) return;
            Channel.Speed = ZoneAudioRules.FadeSpeed(Channel.Volume, Channel.Target, Target, Seconds);
            Channel.Target = Target;
        }

        private FChannel GetChannel(AudioClip Clip, float StartOffset)
        {
            for (int I = 0; I < Channels.Count; I++)
            {
                if (Channels[I].Clip == Clip && Channels[I].StartOffset == StartOffset) return Channels[I];
            }

            AudioSource Source = gameObject.AddComponent<AudioSource>();
            Source.playOnAwake = false;
            Source.loop = true;
            Source.spatialBlend = 0f;
            Source.volume = 0f;
            Source.clip = Clip;
            FChannel Created = new FChannel { Clip = Clip, StartOffset = StartOffset, Source = Source };
            Channels.Add(Created);
            return Created;
        }

        private SustainedMusicPlaylist GetMusic(GameObject Prefab)
        {
            if (Music.TryGetValue(Prefab, out SustainedMusicPlaylist Found)) return Found;
            GameObject Instance = Instantiate(Prefab, transform);
            Instance.name = Prefab.name;
            if (!Instance.TryGetComponent(out Found)) Debug.LogError($"{Prefab.name}: SustainedMusicPlaylist가 없습니다.", Prefab);
            Music.Add(Prefab, Found);
            return Found;
        }
    }
}
