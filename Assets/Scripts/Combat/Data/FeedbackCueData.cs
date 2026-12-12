using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public struct FFeedbackFilter
    {
        [Tooltip("이 주파수(Hz) 위의 고음을 깎는다. 재생마다 Min~Max 사이에서 무작위. 둘 다 0이면 쓰지 않는다.")]
        public float LowPassMin;
        public float LowPassMax;
        [Tooltip("저역 통과 공진. 1이면 평탄하고, 클수록 차단 주파수 근처가 솟아 묵직해진다. 0이면 1.")]
        public float LowPassQ;
        [Tooltip("이 주파수(Hz) 아래의 저음을 깎는다. 재생마다 Min~Max 사이에서 무작위. 둘 다 0이면 쓰지 않는다.")]
        public float HighPassMin;
        public float HighPassMax;

        public bool bUsesLowPass => LowPassMin > 0f || LowPassMax > 0f;
        public bool bUsesHighPass => HighPassMin > 0f || HighPassMax > 0f;

        public FFeedbackFilter Over(in FFeedbackFilter Base)
        {
            FFeedbackFilter Result = this;
            if (!bUsesLowPass)
            {
                Result.LowPassMin = Base.LowPassMin;
                Result.LowPassMax = Base.LowPassMax;
            }

            if (LowPassQ <= 0f) Result.LowPassQ = Base.LowPassQ;
            if (!bUsesHighPass)
            {
                Result.HighPassMin = Base.HighPassMin;
                Result.HighPassMax = Base.HighPassMax;
            }

            return Result;
        }
    }

    [Serializable]
    public struct FWeaponFeedbackCues
    {
        [Tooltip("약공격·회피공격 판정이 열릴 때.")]
        public EFeedbackCue Swing;
        [Tooltip("강공격 판정이 열릴 때. None이면 Swing.")]
        public EFeedbackCue HeavySwing;
        [Tooltip("내 공격이 적에 적중.")]
        public EFeedbackCue Hit;
        [Tooltip("강공격·패링 강화 공격이 적중. None이면 Hit.")]
        public EFeedbackCue HeavyHit;
        [Tooltip("패링 성공 뒤 강화된 공격이 적중. None이면 HeavyHit.")]
        public EFeedbackCue EmpoweredHit;
        [Tooltip("정밀 회피 뒤 회피공격이 적중. None이면 Hit.")]
        public EFeedbackCue DodgeAttackHit;
        [Tooltip("일반공격 콤보 마지막 타가 적중. None이면 Hit.")]
        public EFeedbackCue ComboFinisherHit;
        [Tooltip("원거리 공격이 켜져 있는 약점에 적중. None이면 Hit.")]
        public EFeedbackCue WeakPointHit;
        [Tooltip("투사체 발사.")]
        public EFeedbackCue Release;

        public EFeedbackCue SwingFor(bool bHeavy) => bHeavy && HeavySwing != EFeedbackCue.None ? HeavySwing : Swing;
        public EFeedbackCue HitFor(bool bHeavy) => bHeavy && HeavyHit != EFeedbackCue.None ? HeavyHit : Hit;
    }

    public readonly struct FFeedbackSound
    {
        public readonly AudioClip[] Clips;
        public readonly float PitchMin;
        public readonly float PitchMax;
        public readonly FFeedbackFilter Filter;

        public FFeedbackSound(AudioClip[] Clips, float PitchMin, float PitchMax, in FFeedbackFilter Filter)
        {
            this.Clips = Clips;
            this.PitchMin = PitchMin;
            this.PitchMax = PitchMax;
            this.Filter = Filter;
        }
    }

    [Serializable]
    public sealed class FFeedbackClipTier
    {
        [Tooltip("받은 공격 피해가 이 값 이상이면 이 단계를 쓴다.")]
        public float MinDamage;
        [Tooltip("비워 두면 기본 Clips를 이 단계의 피치·필터로 낸다 (기준 소리 하나로 무거움/가벼움 표현).")]
        public AudioClip[] Clips = Array.Empty<AudioClip>();
        [Tooltip("0이면 기본 항목의 피치를 쓴다.")]
        public float PitchMin;
        public float PitchMax;
        [Tooltip("0인 값은 기본 항목의 필터를 쓴다.")]
        public FFeedbackFilter Filter;
    }

    [Serializable]
    public sealed class FFeedbackCueEntry
    {
        public EFeedbackCue Cue;

        [Header("사운드")]
        public AudioClip[] Clips = Array.Empty<AudioClip>();
        [Tooltip("피해량별 단계 (가드·패링 등). 피해가 MinDamage 이상인 단계 중 가장 높은 단계를 쓰고, 어느 단계에도 못 미치거나 피해를 모르면 기본 값을 쓴다.")]
        public FFeedbackClipTier[] DamageTiers = Array.Empty<FFeedbackClipTier>();
        [Range(0f, 1f)] public float Volume = 1f;
        public float PitchMin = 0.95f;
        public float PitchMax = 1.05f;
        [Tooltip("재생마다 음색을 조금씩 바꾸는 필터. 0이면 쓰지 않는다.")]
        public FFeedbackFilter Filter;

        [Header("이펙트")]
        public GameObject VfxPrefab;
        [Tooltip("생성 뒤 이 시간(초)이 지나면 풀로 돌려보낸다.")]
        public float VfxLifetime = 1.5f;
        [Tooltip("켜면 플레이어에 붙어서 따라다닌다 (회복 빛 등). 끄면 월드 위치에 남는다 (먼지·불꽃).")]
        public bool bAttachToPlayer;
        [Tooltip("재생 위치 기준 오프셋. bAlignToPlayerForward면 플레이어 방향 기준.")]
        public Vector3 LocalOffset;
        public bool bAlignToPlayerForward;
        [Tooltip("켜면 파티클 시작 색을 플레이어의 오행 색으로 칠한다. 프리팹의 색·텍스처는 흰색이어야 한다.")]
        public bool bTintByElement;

        [Header("제한")]
        [Tooltip("같은 큐가 이 간격(초) 안에 다시 오면 무시한다 (애니메이션 이벤트 + 코드 훅 중복 방지).")]
        public float MinInterval = 0.03f;

        [Header("타격 슬로우")]
        [Tooltip("이 큐로 적중했을 때 때린 사람 화면이 느려지는 실제 시간(초). 0이면 쓰지 않는다.")]
        [Min(0f)] public float SlowSeconds;
        [Tooltip("느려지는 동안의 배속. 끝나면 밀린 시간만큼 건너뛴다.")]
        [Range(0.01f, 1f)] public float SlowScale = 0.1f;

        public bool bHasSound
        {
            get
            {
                if (HasClips(Clips)) return true;
                for (int I = 0; DamageTiers != null && I < DamageTiers.Length; I++)
                {
                    if (DamageTiers[I] != null && HasClips(DamageTiers[I].Clips)) return true;
                }

                return false;
            }
        }

        public bool bHasVfx => VfxPrefab != null;

        public FFeedbackSound SoundFor(float Damage)
        {
            FFeedbackClipTier Tier = Damage >= 0f ? TierFor(Damage) : null;
            if (Tier == null)
            {
                return new FFeedbackSound(Clips, PitchMin, PitchMax, Filter);
            }

            return new FFeedbackSound(
                HasClips(Tier.Clips) ? Tier.Clips : Clips,
                Tier.PitchMin > 0f ? Tier.PitchMin : PitchMin,
                Tier.PitchMax > 0f ? Tier.PitchMax : PitchMax,
                Tier.Filter.Over(Filter));
        }

        private FFeedbackClipTier TierFor(float Damage)
        {
            FFeedbackClipTier Best = null;
            for (int I = 0; DamageTiers != null && I < DamageTiers.Length; I++)
            {
                FFeedbackClipTier Tier = DamageTiers[I];
                if (Tier == null || Damage < Tier.MinDamage) continue;
                if (Best == null || Tier.MinDamage > Best.MinDamage) Best = Tier;
            }

            return Best;
        }

        private static bool HasClips(AudioClip[] List) => List != null && List.Length > 0;
    }

    [CreateAssetMenu(menuName = "ProjectEXO/Feedback/Player Feedback Cues", fileName = "DA_PlayerFeedbackCues")]
    public sealed class FeedbackCueData : ScriptableObject
    {
        [SerializeField] private FFeedbackCueEntry[] Entries = Array.Empty<FFeedbackCueEntry>();
        [Tooltip("타격 슬로우가 다시 나오기까지의 최소 간격(실제 초).")]
        [SerializeField, Min(0f)] private float SlowMotionMinInterval = 0.5f;

        public float SlowMinInterval => SlowMotionMinInterval;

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
