using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>[2026-11-02 추가] 큐 하나의 연출 정의. 클립은 여러 개면 무작위, 이펙트는 프리팹 1개.</summary>
    [Serializable]
    public sealed class FFeedbackCueEntry
    {
        public EFeedbackCue Cue;

        [Header("사운드")]
        public AudioClip[] Clips = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float Volume = 1f;
        public float PitchMin = 0.95f;
        public float PitchMax = 1.05f;

        [Header("이펙트")]
        public GameObject VfxPrefab;
        [Tooltip("생성 뒤 이 시간(초)이 지나면 풀로 돌려보낸다.")]
        public float VfxLifetime = 1.5f;
        [Tooltip("켜면 플레이어에 붙어서 따라다닌다 (회복 빛 등). 끄면 월드 위치에 남는다 (먼지·불꽃).")]
        public bool bAttachToPlayer;
        [Tooltip("재생 위치 기준 오프셋. bAlignToPlayerForward면 플레이어 방향 기준.")]
        public Vector3 LocalOffset;
        public bool bAlignToPlayerForward;

        [Header("제한")]
        [Tooltip("같은 큐가 이 간격(초) 안에 다시 오면 무시한다 (애니메이션 이벤트 + 코드 훅 중복 방지).")]
        public float MinInterval = 0.03f;

        public bool bHasSound => Clips != null && Clips.Length > 0;
        public bool bHasVfx => VfxPrefab != null;
    }

    /// <summary>
    /// [2026-11-02 추가] 플레이어 연출 큐 테이블 (ScriptableObject). 기획자가 클립·프리팹·볼륨·피치·수명을 인스펙터에서 바꾼다.
    /// 에셋: Assets/Data/Feedback/DA_PlayerFeedbackCues.asset. 재생은 Gameplay의 PlayerFeedbackPlayer.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectEXO/Feedback/Player Feedback Cues", fileName = "DA_PlayerFeedbackCues")]
    public sealed class FeedbackCueData : ScriptableObject
    {
        [SerializeField] private FFeedbackCueEntry[] Entries = Array.Empty<FFeedbackCueEntry>();

        private FFeedbackCueEntry[] Lookup;

        public int EntryCount => Entries != null ? Entries.Length : 0;

        public bool TryGetEntry(EFeedbackCue Cue, out FFeedbackCueEntry Entry)
        {
            EnsureLookup();
            int Index = (int)Cue;
            Entry = Index > 0 && Index < Lookup.Length ? Lookup[Index] : null;
            return Entry != null;
        }

        private void EnsureLookup()
        {
            if (Lookup != null)
            {
                return;
            }

            int Max = 0;
            for (int I = 0; Entries != null && I < Entries.Length; I++)
            {
                if (Entries[I] != null) Max = Math.Max(Max, (int)Entries[I].Cue);
            }

            Lookup = new FFeedbackCueEntry[Max + 1];
            for (int I = 0; Entries != null && I < Entries.Length; I++)
            {
                FFeedbackCueEntry E = Entries[I];
                if (E == null || E.Cue == EFeedbackCue.None) continue;
                if (Lookup[(int)E.Cue] != null)
                {
                    Debug.LogWarning($"[FeedbackCueData] 큐 {E.Cue}가 두 번 정의됨. 뒤의 항목을 씁니다.", this);
                }

                Lookup[(int)E.Cue] = E;
            }
        }

        private void OnValidate()
        {
            Lookup = null;
        }
    }
}
