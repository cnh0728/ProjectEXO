using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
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
        [Tooltip("이 시간(초) 이상 공중에 있다가 땅에 닿아야 착지 소리를 낸다 (계단·경사 떨림 방지).")]
        [SerializeField] private float LandMinAirTime = 0.3f;

        private AudioSource[] Voices;
        private AudioLowPassFilter[] LowPasses;
        private AudioHighPassFilter[] HighPasses;

        private EFeedbackCue[] VoiceCues = Array.Empty<EFeedbackCue>();
        private EFeedbackCue PlayingChargeCue;
        private int NextVoice;
        private Transform EffectsRoot;
        private readonly Dictionary<GameObject, Stack<GameObject>> Pools = new Dictionary<GameObject, Stack<GameObject>>();
        private readonly List<FActiveEffect> ActiveEffects = new List<FActiveEffect>(8);
        private readonly DelayedCueQueue Delayed = new DelayedCueQueue(8);
        private readonly List<ParticleSystem> TintScratch = new List<ParticleSystem>(4);
        private float[] LastPlayTime = Array.Empty<float>();

        private struct FActiveEffect
        {
            public GameObject Instance;
            public GameObject Prefab;
            public float ReturnTime;
        }

        public event Action<EFeedbackCue, Vector3> CueTriggered;

        public bool bHasData => Data != null;
        public Color ElementGlowColor { get; set; } = Color.white;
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
                Combat.StateChanged += OnCombatStateChanged;
                Combat.SwingStarted += OnSwingStarted;
                Combat.ProjectileFired += OnProjectileFired;
                Combat.ProjectileStuck += OnProjectileStuck;
            }

            if (Motor != null)
            {
                Motor.Jumped += OnJumped;
                Motor.Landed += OnLanded;
            }
        }

        private void OnDisable()
        {
            if (Combat != null)
            {
                Combat.AttackHit -= OnAttackHit;
                Combat.IncomingAttackJudged -= OnIncomingAttackJudged;
                Combat.StateChanged -= OnCombatStateChanged;
                Combat.SwingStarted -= OnSwingStarted;
                Combat.ProjectileFired -= OnProjectileFired;
                Combat.ProjectileStuck -= OnProjectileStuck;
            }

            if (Motor != null)
            {
                Motor.Jumped -= OnJumped;
                Motor.Landed -= OnLanded;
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

        public void Play(EFeedbackCue Cue) => Play(Cue, BodyCenter);

        public void Play(EFeedbackCue Cue, Vector3 WorldPosition) => Play(Cue, WorldPosition, -1f);

        public void Play(EFeedbackCue Cue, Vector3 WorldPosition, float Damage)
        {
            if (PlayInternal(Cue, WorldPosition, Damage))
            {
                CueTriggered?.Invoke(Cue, WorldPosition);
            }
        }

        public void PlayReplicated(EFeedbackCue Cue, Vector3 WorldPosition)
        {
            PlayInternal(Cue, WorldPosition, -1f);
        }

        public void PlayReplicated(EFeedbackCue Cue) => PlayReplicated(Cue, BodyCenter);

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

        private void OnJumped()
        {
            Play(EFeedbackCue.Jump, transform.position);
        }

        private void OnLanded(float AirTime)
        {
            if (AirTime >= LandMinAirTime) Play(EFeedbackCue.Land, transform.position);
        }

        private void OnSwingStarted(EPlayerSkill Skill)
        {
            Play(Combat.WeaponCues.SwingFor(Skill == EPlayerSkill.HeavyAttack));
        }

        private void OnProjectileFired(FProjectileLaunch Launch)
        {
            Play(Combat.WeaponCues.Release, Launch.Origin);
        }

        private void OnProjectileStuck(Vector3 Point)
        {
            PlayReplicated(EFeedbackCue.ArrowImpactWorld, Point);
        }

        private void OnAttackHit(FAttackHitEvent Hit)
        {
            EFeedbackCue Cue = ResolveHitCue(Combat.WeaponCues, in Hit, IsWeakPointHit(in Hit));
            Play(Cue, Hit.Point);
            if (Data != null && Data.TryGetEntry(Cue, out FFeedbackCueEntry Entry)) HitSlowMotion.Begin(Entry.SlowScale, Entry.SlowSeconds, Data.SlowMinInterval);
        }

        public static EFeedbackCue ResolveHitCue(in FWeaponFeedbackCues Cues, in FAttackHitEvent Hit, bool bWeakPoint)
        {
            EFeedbackCue Special = Hit.bEmpowered ? Cues.EmpoweredHit
                : bWeakPoint ? Cues.WeakPointHit
                : Hit.Skill == EPlayerSkill.DodgeAttack && Hit.bMarkCondition ? Cues.DodgeAttackHit
                : Hit.bComboFinisher ? Cues.ComboFinisherHit
                : EFeedbackCue.None;
            return Special != EFeedbackCue.None ? Special : Cues.HitFor(Hit.bEmpowered || Hit.Skill == EPlayerSkill.HeavyAttack);
        }

        private static bool IsWeakPointHit(in FAttackHitEvent Hit)
        {
            if (Hit.Skill != EPlayerSkill.Ranged || Hit.Target == null) return false;
            EnemyWeakPoint WeakPoint = Hit.Target.Owner.GetComponentInChildren<EnemyWeakPoint>();
            return WeakPoint != null && WeakPoint.IsActivePointHit(Hit.Point);
        }

        private void OnIncomingAttackJudged(FIncomingAttackJudgement Judgement)
        {
            switch (Judgement.Result)
            {
                case EIncomingAttackResult.Parried:
                    Play(EFeedbackCue.ParrySuccess, BodyCenter, Judgement.IncomingDamage);
                    break;
                case EIncomingAttackResult.Guarded:
                    Play(Judgement.bGuardBroken ? EFeedbackCue.GuardBreak : EFeedbackCue.GuardBlock, BodyCenter, Judgement.IncomingDamage);
                    break;
                case EIncomingAttackResult.Hit:
                    Play(EFeedbackCue.PlayerHurt, BodyCenter, Judgement.IncomingDamage);
                    break;
                case EIncomingAttackResult.Dodged:
                    if (Judgement.bPreciseDodge) Play(EFeedbackCue.PerfectDodge, BodyCenter);
                    break;
            }
        }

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

        private bool PlayInternal(EFeedbackCue Cue, Vector3 WorldPosition, float Damage)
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
            PlaySound(Entry, WorldPosition, Damage);
            SpawnEffect(Entry, WorldPosition);
            return true;
        }

        private void PlaySound(FFeedbackCueEntry Entry, Vector3 WorldPosition, float Damage)
        {
            FFeedbackSound Sound = Entry.SoundFor(Damage);
            AudioClip[] Clips = Sound.Clips;
            if (Clips == null || Clips.Length == 0 || Voices == null || Voices.Length == 0)
            {
                return;
            }

            AudioClip Clip = Clips.Length == 1 ? Clips[0] : Clips[UnityEngine.Random.Range(0, Clips.Length)];
            if (Clip == null)
            {
                return;
            }

            int Slot = NextVoice;
            for (int I = 0; I < Voices.Length; I++)
            {
                int Candidate = (NextVoice + I) % Voices.Length;
                if (!Voices[Candidate].isPlaying)
                {
                    Slot = Candidate;
                    break;
                }
            }

            AudioSource Voice = Voices[Slot];
            if (VoiceCues.Length != Voices.Length) VoiceCues = new EFeedbackCue[Voices.Length];
            VoiceCues[Slot] = Entry.Cue;
            NextVoice = (Slot + 1) % Voices.Length;
            Voice.transform.position = WorldPosition;
            Voice.pitch = RandomBetween(Sound.PitchMin, Sound.PitchMax);
            ApplyFilter(Slot, Sound.Filter);
            Voice.volume = Entry.Volume;
            Voice.clip = Clip;
            Voice.Play();
        }

        private void ApplyFilter(int Slot, in FFeedbackFilter Filter)
        {
            AudioLowPassFilter Low = LowPasses[Slot];
            Low.enabled = Filter.bUsesLowPass;
            if (Low.enabled)
            {
                Low.cutoffFrequency = RandomBetween(Filter.LowPassMin, Filter.LowPassMax);
                Low.lowpassResonanceQ = Filter.LowPassQ > 0f ? Filter.LowPassQ : 1f;
            }

            AudioHighPassFilter High = HighPasses[Slot];
            High.enabled = Filter.bUsesHighPass;
            if (High.enabled)
            {
                High.cutoffFrequency = RandomBetween(Filter.HighPassMin, Filter.HighPassMax);
            }
        }

        private static float RandomBetween(float A, float B)
        {
            if (A <= 0f) return B;
            if (B <= 0f || A == B) return A;
            return UnityEngine.Random.Range(Mathf.Min(A, B), Mathf.Max(A, B));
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

            if (Entry.bTintByElement)
            {
                Instance.GetComponentsInChildren(true, TintScratch);
                for (int I = 0; I < TintScratch.Count; I++)
                {
                    ParticleSystem.MainModule Main = TintScratch[I].main;
                    Main.startColor = ElementGlowColor;
                }
            }

            Instance.SetActive(true);
            if (Instance.TryGetComponent(out ParticleSystem Particles))
            {
                Particles.Clear(true);
                Particles.Play(true);
            }

            ActiveEffects.Add(new FActiveEffect { Instance = Instance, Prefab = Entry.VfxPrefab, ReturnTime = Time.time + Mathf.Max(0.05f, Entry.VfxLifetime) });
        }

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
            if (EffectsRoot == null) return; // 씬을 닫는 중 루트가 먼저 지워졌다 — 다시 만들면 씬 밖에 남는다
            Effect.Instance.transform.SetParent(EffectsRoot, false);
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
            LowPasses = new AudioLowPassFilter[Count];
            HighPasses = new AudioHighPassFilter[Count];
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
                LowPasses[I] = Child.AddComponent<AudioLowPassFilter>();
                LowPasses[I].enabled = false;
                HighPasses[I] = Child.AddComponent<AudioHighPassFilter>();
                HighPasses[I].enabled = false;
            }
        }
    }
}
