using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public struct FZoneAudioLayer
    {
        [Tooltip("반복 재생할 소리. 다음 구역에도 같은 클립·시작 위치가 있으면 끊지 않고 볼륨만 바꾼다.")]
        public AudioClip Clip;
        [Range(0f, 1f)] public float Volume;
        [Tooltip("재생을 시작할 위치(초). 같은 클립을 겹쳐 틀 때 서로 다르게 둔다.")]
        [Min(0f)] public float StartOffset;
        [Tooltip("구역에 들어오고 나갈 때의 페이드(초).")]
        [Min(0f)] public float FadeSeconds;
        [Tooltip("구역의 문·보스에 따른 볼륨 변화 (ZoneAudioArea에 문·보스를 연결해야 한다).")]
        public FZoneAudioReaction Reaction;
    }

    [CreateAssetMenu(menuName = "ProjectEXO/Audio/Zone Audio", fileName = "DA_ZoneAudio_")]
    public sealed class ZoneAudioData : ScriptableObject
    {
        [Header("배경 사운드 (2D)")]
        public FZoneAudioLayer[] Layers = Array.Empty<FZoneAudioLayer>();

        [Header("화로·등롱 (3D) — 볼륨은 각 ZoneAudioEmitter의 AudioSource")]
        [Min(0f)] public float EmitterFadeSeconds = 2f;

        [Header("구역 BGM")]
        [Tooltip("SustainedMusicPlaylist 프리팹. 볼륨·페이드·겹침은 프리팹에 있다. 비우면 BGM 없음.")]
        public GameObject MusicPrefab;
        [Tooltip("보스 등장 연출이 시작될 때 BGM이 0까지 작아지는 시간(초).")]
        [Min(0f)] public float MusicBossFadeSeconds = 2f;
        [Tooltip("보스 전투가 끝난 뒤 BGM을 다시 틀기까지의 시간(초). 전투곡 페이드 아웃 길이에 맞춘다.")]
        [Min(0f)] public float MusicResumeDelay = 2.5f;

        [Header("체크포인트 재시작·엔딩")]
        [Tooltip("화면이 전환될 때 모든 소리를 0까지 내리는 시간(초). DA_RespawnRules의 RestartFadeSeconds보다 길면 덜 꺼진 채 다시 시작한다.")]
        [Min(0f)] public float SilenceFadeSeconds = 0.5f;
    }
}
