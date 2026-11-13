using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-02 추가] 플레이어 연출(사운드 + 이펙트) 재생기. 네트워크를 모른다.
    /// 큐가 들어오는 길 세 가지:
    ///  1) 코드 훅 — 점프(PlayerMotor.Jumped), 적중(PlayerCombatController.AttackHit), 패링 성공·정밀 회피(IncomingAttackJudged). 소유자에서만 발생.
    ///  2) 애니메이션 이벤트 — 클립 타임라인에 <see cref="FeedbackAnimEventReceiver"/>의 PlayCue("Jump") 같은 이벤트를 찍는다(anim notify).
    ///     NetworkAnimator가 클립을 모든 피어에서 재생하므로 각 피어가 스스로 재생하고 전파하지 않는다.
    ///  3) 지연 예약 — PlayDelayed(cue, 초)로 코드 타이밍에 맞춰 예약 (<see cref="DelayedCueQueue"/>).
    /// 소유자가 직접 일으킨 큐는 <see cref="CueTriggered"/>로 알리고, Networking(NetworkPlayer)이 다른 피어에 보내 <see cref="PlayReplicated"/>로 재생한다.
    /// 사운드는 AudioSource 몇 개를 돌려 쓰고(피치 변화 때문에 PlayOneShot 공유 금지), 이펙트는 프리팹별 풀에서 꺼내 수명 뒤 돌려보낸다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerFeedbackPlayer : MonoBehaviour
    {
        [SerializeField] private FeedbackCueData Data;
        [SerializeField] private PlayerCombatController Combat;
        [SerializeField] private PlayerMotor Motor;

        [Header("사운드")]
        [SerializeField] private int AudioVoices = 3;
        [SerializeField, Range(0f, 1f)] private float SpatialBlend = 1f;
        [SerializeField] private float MinDistance = 2f;
        [SerializeField] private float MaxDistance = 30f;

        [Header("위치")]
        [Tooltip("위치를 따로 주지 않은 큐(패링·회피·아이템)의 기준 높이.")]
        [SerializeField] private float BodyCenterHeight = 1.1f;

        private AudioSource[] Voices;
        // [2026-11-04 추가] 각 보이스가 지금 어떤 큐를 내는지 (충전 큐를 멈추기 위해, DEC-033)
        private EFeedbackCue[] VoiceCues = Array.Empty<EFeedbackCue>();
        private EFeedbackCue PlayingChargeCue;
        private int NextVoice;
        private Transform EffectsRoot;
        private readonly Dictionary<GameObject, Stack<GameObject>> Pools = new Dictionary<GameObject, Stack<GameObject>>();
        private readonly List<FActiveEffect> ActiveEffects = new List<FActiveEffect>(8);
        private readonly DelayedCueQueue Delayed = new DelayedCueQueue(8);
        private float[] LastPlayTime = Array.Empty<float>();

        private struct FActiveEffect
        {
            public GameObject Instance;
            public GameObject Prefab;
            public float ReturnTime;
        }

        /// <summary>이 플레이어가 직접 일으킨 큐(소유자). Networking이 다른 피어에 전파한다. 애니메이션 이벤트·수신 재생은 올리지 않는다.</summary>
        public event Action<EFeedbackCue, Vector3> CueTriggered;

        public bool bHasData => Data != null;
        public Vector3 BodyCenter => transform.position + Vector3.up * BodyCenterHeight;

        private void Reset()
        {
            Combat = GetComponent<PlayerCombatController>();
            Motor = GetComponent<PlayerMotor>();
        }

        private void Awake()
        {
            if (Combat == null) Combat = GetComponent<PlayerCombatController>();
            if (Motor == null) Motor = GetComponent<PlayerMotor>();
            if (Data == null)
            {
                Debug.LogError("[PlayerFeedbackPlayer] FeedbackCueData(DA_PlayerFeedbackCues)가 비어 있습니다. 연출이 재생되지 않습니다.", this);
            }

            CreateVoices();
        }

        private void OnEnable()
        {
            if (Combat != null)
            {
                Combat.AttackHit += OnAttackHit;
                Combat.IncomingAttackJudged += OnIncomingAttackJudged;
                Combat.StateChanged += OnCombatStateChanged; // [2026-11-04 추가] 충전 연출 (DEC-033)
            }

            if (Motor != null)
            {
                Motor.Jumped += OnJumped;
            }
        }

        private void OnDisable()
        {
            if (Combat != null)
            {
                Combat.AttackHit -= OnAttackHit;
                Combat.IncomingAttackJudged -= OnIncomingAttackJudged;
                Combat.StateChanged -= OnCombatStateChanged;
            }

            if (Motor != null)
            {
                Motor.Jumped -= OnJumped;
            }

            Delayed.Clear();
            ReturnAllEffects();
        }

        private void OnDestroy()
        {
            if (EffectsRoot != null)
            {
                Destroy(EffectsRoot.gameObject);
            }
        }

        private void Update()
        {
            float Now = Time.time;
            while (Delayed.TryPopDue(Now, out FDelayedCue Item))
            {
                if (Item.bReplicate) Play(Item.Cue, Item.Position);
                else PlayReplicated(Item.Cue, Item.Position);
            }

            for (int I = ActiveEffects.Count - 1; I >= 0; I--)
            {
                if (Now >= ActiveEffects[I].ReturnTime)
                {
                    ReturnEffect(ActiveEffects[I]);
                    ActiveEffects.RemoveAt(I);
                }
            }
        }

        // ---- 공개 API ----

        /// <summary>소유자 코드에서 큐를 일으킨다. 재생되면 CueTriggered로 전파를 요청한다.</summary>
        public void Play(EFeedbackCue Cue) => Play(Cue, BodyCenter);

        public void Play(EFeedbackCue Cue, Vector3 WorldPosition)
        {
            if (PlayInternal(Cue, WorldPosition))
            {
                CueTriggered?.Invoke(Cue, WorldPosition);
            }
        }

        /// <summary>다른 피어에서 받았거나 애니메이션 이벤트로 온 큐: 이 피어에서만 재생하고 전파하지 않는다.</summary>
        public void PlayReplicated(EFeedbackCue Cue, Vector3 WorldPosition)
        {
            PlayInternal(Cue, WorldPosition);
        }

        public void PlayReplicated(EFeedbackCue Cue) => PlayReplicated(Cue, BodyCenter);

        /// <summary>코드 타이밍 예약 (anim notify 대용). 가득 차면 false.</summary>
        public bool PlayDelayed(EFeedbackCue Cue, float DelaySeconds, bool bReplicate = true)
        {
            return PlayDelayed(Cue, DelaySeconds, BodyCenter, bReplicate);
        }

        public bool PlayDelayed(EFeedbackCue Cue, float DelaySeconds, Vector3 WorldPosition, bool bReplicate = true)
        {
            FDelayedCue Item = new FDelayedCue
            {
                Cue = Cue,
                DueTime = Time.time + Mathf.Max(0f, DelaySeconds),
                Position = WorldPosition,
                bReplicate = bReplicate
            };
            return Delayed.TryAdd(in Item);
        }

        // ---- 코드 훅 (소유자에서만 발생) ----

        private void OnJumped()
        {
            Play(EFeedbackCue.Jump, transform.position);
        }

        private void OnAttackHit(FAttackHitEvent Hit)
        {
            Play(EFeedbackCue.AttackHit, Hit.Point);
        }

        private void OnIncomingAttackJudged(FIncomingAttackJudgement Judgement)
        {
            switch (Judgement.Result)
            {
                case EIncomingAttackResult.Parried:
                    Play(EFeedbackCue.ParrySuccess, BodyCenter);
                    break;
                case EIncomingAttackResult.Guarded:
                    Play(EFeedbackCue.GuardBlock, BodyCenter); // [2026-11-13 추가] 가드 성공 효과음·이펙트 (가드 브레이크 포함 — 막는 소리는 난다)
                    break;
                case EIncomingAttackResult.Dodged:
                    if (Judgement.bPreciseDodge) Play(EFeedbackCue.PerfectDodge, BodyCenter);
                    break;
            }
        }

        /// <summary>
        /// [2026-11-04 추가] 충전 연출 (DEC-033): 충전에 들어가면 무기의 충전 큐(활시위 당기기 등)를 재생하고, 충전을 벗어나면(발사·취소·피격) 멈춘다.
        /// 멈춤은 이 피어에서만 한다 — 다른 피어는 짧은 소리를 끝까지 재생한다.
        /// </summary>
        private void OnCombatStateChanged(EPlayerActionState State)
        {
            if (State == EPlayerActionState.Charging)
            {
                EFeedbackCue Cue = Combat.ActiveChargeCue;
                if (Cue != EFeedbackCue.None)
                {
                    PlayingChargeCue = Cue;
                    Play(Cue);
                }

                return;
            }

            if (PlayingChargeCue != EFeedbackCue.None)
            {
                StopCue(PlayingChargeCue);
                PlayingChargeCue = EFeedbackCue.None;
            }
        }

        /// <summary>[2026-11-04 추가] 이 큐로 재생 중인 소리를 멈춘다 (이펙트는 그대로).</summary>
        public void StopCue(EFeedbackCue Cue)
        {
            if (Voices == null)
            {
                return;
            }

            for (int I = 0; I < Voices.Length && I < VoiceCues.Length; I++)
            {
                if (VoiceCues[I] == Cue && Voices[I] != null && Voices[I].isPlaying)
                {
                    Voices[I].Stop();
                    VoiceCues[I] = EFeedbackCue.None;
                }
            }
        }

        // ---- 재생 ----

        private bool PlayInternal(EFeedbackCue Cue, Vector3 WorldPosition)
        {
            if (Data == null || Cue == EFeedbackCue.None || !Data.TryGetEntry(Cue, out FFeedbackCueEntry Entry))
            {
                return false;
            }

            int Index = (int)Cue;
            if (LastPlayTime.Length <= Index)
            {
                Array.Resize(ref LastPlayTime, Index + 1);
                for (int I = 0; I < LastPlayTime.Length; I++) if (LastPlayTime[I] == 0f) LastPlayTime[I] = float.NegativeInfinity;
            }

            float Now = Time.time;
            if (Now - LastPlayTime[Index] < Entry.MinInterval)
            {
                return false;
            }

            LastPlayTime[Index] = Now;
            PlaySound(Entry, WorldPosition);
            SpawnEffect(Entry, WorldPosition);
            return true;
        }

        private void PlaySound(FFeedbackCueEntry Entry, Vector3 WorldPosition)
        {
            if (!Entry.bHasSound || Voices == null || Voices.Length == 0)
            {
                return;
            }

            AudioClip Clip = Entry.Clips.Length == 1 ? Entry.Clips[0] : Entry.Clips[UnityEngine.Random.Range(0, Entry.Clips.Length)];
            if (Clip == null)
            {
                return;
            }

            AudioSource Voice = Voices[NextVoice];
            if (VoiceCues.Length != Voices.Length) VoiceCues = new EFeedbackCue[Voices.Length];
            VoiceCues[NextVoice] = Entry.Cue; // [2026-11-04 추가] StopCue용 기록
            NextVoice = (NextVoice + 1) % Voices.Length;
            Voice.transform.position = WorldPosition;
            Voice.pitch = UnityEngine.Random.Range(Mathf.Min(Entry.PitchMin, Entry.PitchMax), Mathf.Max(Entry.PitchMin, Entry.PitchMax));
            Voice.volume = Entry.Volume;
            Voice.clip = Clip;
            Voice.Play();
        }

        private void SpawnEffect(FFeedbackCueEntry Entry, Vector3 WorldPosition)
        {
            if (!Entry.bHasVfx)
            {
                return;
            }

            GameObject Instance = Rent(Entry.VfxPrefab);
            Vector3 Offset = Entry.bAlignToPlayerForward ? transform.TransformDirection(Entry.LocalOffset) : Entry.LocalOffset;
            Quaternion Rotation = Entry.bAlignToPlayerForward ? transform.rotation : Quaternion.identity;
            if (Entry.bAttachToPlayer)
            {
                Instance.transform.SetParent(transform, false);
                Instance.transform.localPosition = Entry.LocalOffset;
                Instance.transform.localRotation = Quaternion.identity;
            }
            else
            {
                Instance.transform.SetParent(GetEffectsRoot(), false);
                Instance.transform.SetPositionAndRotation(WorldPosition + Offset, Rotation);
            }

            Instance.SetActive(true);
            if (Instance.TryGetComponent(out ParticleSystem Particles))
            {
                Particles.Clear(true);
                Particles.Play(true);
            }

            ActiveEffects.Add(new FActiveEffect { Instance = Instance, Prefab = Entry.VfxPrefab, ReturnTime = Time.time + Mathf.Max(0.05f, Entry.VfxLifetime) });
        }

        // ---- 풀 ----

        private GameObject Rent(GameObject Prefab)
        {
            if (Pools.TryGetValue(Prefab, out Stack<GameObject> Stack) && Stack.Count > 0)
            {
                GameObject Reused = Stack.Pop();
                if (Reused != null) return Reused;
            }

            GameObject Created = Instantiate(Prefab, GetEffectsRoot());
            Created.name = Prefab.name;
            Created.SetActive(false);
            return Created;
        }

        private void ReturnEffect(in FActiveEffect Effect)
        {
            if (Effect.Instance == null)
            {
                return;
            }

            if (Effect.Instance.TryGetComponent(out ParticleSystem Particles))
            {
                Particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            Effect.Instance.SetActive(false);
            Effect.Instance.transform.SetParent(GetEffectsRoot(), false);
            if (!Pools.TryGetValue(Effect.Prefab, out Stack<GameObject> Stack))
            {
                Stack = new Stack<GameObject>(4);
                Pools.Add(Effect.Prefab, Stack);
            }

            Stack.Push(Effect.Instance);
        }

        private void ReturnAllEffects()
        {
            for (int I = 0; I < ActiveEffects.Count; I++) ReturnEffect(ActiveEffects[I]);
            ActiveEffects.Clear();
        }

        private Transform GetEffectsRoot()
        {
            if (EffectsRoot == null)
            {
                EffectsRoot = new GameObject($"{name}_FX").transform;
            }

            return EffectsRoot;
        }

        private void CreateVoices()
        {
            int Count = Mathf.Clamp(AudioVoices, 1, 8);
            Voices = new AudioSource[Count];
            for (int I = 0; I < Count; I++)
            {
                GameObject Child = new GameObject($"AudioVoice_{I}");
                Child.transform.SetParent(transform, false);
                AudioSource Source = Child.AddComponent<AudioSource>();
                Source.playOnAwake = false;
                Source.loop = false;
                Source.spatialBlend = SpatialBlend;
                Source.rolloffMode = AudioRolloffMode.Linear;
                Source.minDistance = MinDistance;
                Source.maxDistance = MaxDistance;
                Source.dopplerLevel = 0f;
                Voices[I] = Source;
            }
        }
    }
}
