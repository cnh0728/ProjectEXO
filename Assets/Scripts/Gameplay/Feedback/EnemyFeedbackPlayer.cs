using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class EnemyFeedbackPlayer : MonoBehaviour
    {
        [SerializeField] private EnemyFeedbackData Data;
        [SerializeField] private EnemyAttackPlayback Playback;
        [SerializeField] private EnemyBrain Brain;
        [SerializeField] private EnemyAnimatorDriver AnimatorDriver;

        private struct FActiveEffect
        {
            public GameObject Instance;
            public GameObject Prefab;
            public float ReturnTime;
        }

        private AudioSource[] Voices;
        private int NextVoice;
        private Transform EffectsRoot;
        private Vector3 HomePosition;
        private Quaternion HomeRotation = Quaternion.identity;
        private readonly Dictionary<GameObject, Stack<GameObject>> Pools = new Dictionary<GameObject, Stack<GameObject>>();
        private readonly List<FActiveEffect> ActiveEffects = new List<FActiveEffect>(8);
        private readonly List<ISustainedCueVisual> SustainScratch = new List<ISustainedCueVisual>(2);
        private float[] LastCueTime = Array.Empty<float>();
        private GameObject[] SustainInstances = Array.Empty<GameObject>();
        private bool[] SustainOn = Array.Empty<bool>();
        private bool[] SustainEnded = Array.Empty<bool>();
        private readonly Quaternion[] RestBoneInRoot = new Quaternion[(int)HumanBodyBones.LastBone];
        private readonly bool[] bHasRestBone = new bool[(int)HumanBodyBones.LastBone];

        private EEnemyState CurrentState;
        private bool bStateKnown;
        private bool bEnraged;
        private bool bHasPlayerHitCue;
        private bool bHasCoopHitCue;
        private Color? EffectTint;
        private readonly List<ParticleSystem> TintScratch = new List<ParticleSystem>(4);

        public EnemyFeedbackData FeedbackData => Data;
        public EEnemyState PresentedState => CurrentState;
        public bool bHasPresentedState => bStateKnown;

        private void Reset()
        {
            Playback = GetComponent<EnemyAttackPlayback>();
            Brain = GetComponent<EnemyBrain>();
            AnimatorDriver = GetComponent<EnemyAnimatorDriver>();
        }

        private void Awake()
        {
            // 씬에 놓인 자리가 전투 전 대기 자리다 — 재도전 리셋도 이 자리로 돌아온다
            HomePosition = transform.position;
            HomeRotation = transform.rotation;
            if (Playback == null) Playback = GetComponent<EnemyAttackPlayback>();
            if (Brain == null) Brain = GetComponent<EnemyBrain>();
            if (AnimatorDriver == null) AnimatorDriver = GetComponent<EnemyAnimatorDriver>();
            CaptureRestPose();
            if (Data == null)
            {
                Debug.LogError("[EnemyFeedbackPlayer] EnemyFeedbackData(DA_EnemyFeedback_*)가 비어 있습니다. 연출이 재생되지 않습니다.", this);
                return;
            }

            SustainInstances = new GameObject[Data.Sustains.Length];
            SustainOn = new bool[Data.Sustains.Length];
            SustainEnded = new bool[Data.Sustains.Length];
            for (int I = 0; I < Data.OneShots.Length; I++)
            {
                FEnemyOneShotCue OneShot = Data.OneShots[I];
                if (OneShot == null || OneShot.Entry == null || !OneShot.Entry.bHasContent)
                {
                    continue;
                }

                bHasPlayerHitCue |= OneShot.Cue == EEnemyCue.PlayerHit;
                bHasCoopHitCue |= OneShot.Cue == EEnemyCue.CoopHit;
            }
        }

        private void OnEnable()
        {
            if (Playback != null) Playback.PhaseChanged += OnAttackPhaseChanged;
            if (bStateKnown) ApplySustains();
        }

        private void OnDisable()
        {
            if (Playback != null) Playback.PhaseChanged -= OnAttackPhaseChanged;
            ReturnAllEffects();
            for (int I = 0; I < SustainInstances.Length; I++)
            {
                SustainOn[I] = false;
                if (SustainInstances[I] != null) SustainInstances[I].SetActive(false);
            }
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
            if (ActiveEffects.Count == 0)
            {
                return;
            }

            float Now = Time.time;
            for (int I = ActiveEffects.Count - 1; I >= 0; I--)
            {
                if (Now >= ActiveEffects[I].ReturnTime)
                {
                    ReturnEffect(ActiveEffects[I]);
                    ActiveEffects.RemoveAt(I);
                }
            }
        }

        public void SyncState(EEnemyState State)
        {
            CurrentState = State;
            bStateKnown = true;
            bEnraged = false;
            ClearEndedSustains();
            ApplySustains();
        }

        public void NotifyStateChanged(EEnemyState Previous, EEnemyState Current)
        {
            bEnraged = EnemyCueRules.UpdateEnraged(bEnraged, Previous, Current);
            CurrentState = Current;
            bStateKnown = true;
            if (EnemyCueRules.ClearsEndedSustains(Current)) ClearEndedSustains();
            Play(EnemyCueRules.GetTransitionCue(Previous, Current), -1);
            ApplySustains();
        }

        public void NotifyHit()
        {
            Play(EEnemyCue.Hit, -1);
        }

        public bool WantsHitPoint(bool bRanged, Vector3 WorldPosition)
        {
            if (Data == null || (!bHasPlayerHitCue && !bHasCoopHitCue) || (bRanged && !Data.bRangedHitsPlayHitPoint))
            {
                return false;
            }

            return EnemyHitPointRules.IsWithin(WorldPosition, transform.position, Data.PlayerHitMaxDistance, out _);
        }

        public void NotifyConfirmedHit(Vector3 WorldPosition, bool bCoopCompleted)
        {
            EEnemyCue Cue = bCoopCompleted && bHasCoopHitCue ? EEnemyCue.CoopHit : EEnemyCue.PlayerHit;
            Play(Cue, -1, HumanBodyBones.LastBone, true, WorldPosition);
        }

        public void NotifyMarkHit(Vector3 WorldPosition, Color Tint)
        {
            EffectTint = Tint;
            Play(EEnemyCue.MarkHit, -1, HumanBodyBones.LastBone, true, WorldPosition);
            EffectTint = null;
        }

        public void NotifyReset()
        {
            bEnraged = false;
            ClearEndedSustains();
            ApplySustains();
        }

        public void PlayCue(EEnemyCue Cue)
        {
            Play(Cue, -1);
        }

        public void PlayCueAtBone(EEnemyCue Cue, HumanBodyBones AtBone)
        {
            Play(Cue, -1, AtBone);
        }

        private void OnAttackPhaseChanged(EEnemyAttackPhase Phase)
        {
            EEnemyCue Cue;
            switch (Phase)
            {
                case EEnemyAttackPhase.Windup: Cue = EEnemyCue.AttackWindup; break;
                case EEnemyAttackPhase.Active: Cue = EEnemyCue.AttackActive; break;
                case EEnemyAttackPhase.Recovery: Cue = EEnemyCue.AttackRecovery; break;
                default: return;
            }

            Play(Cue, FindAttackIndex(Playback.CurrentAttack));
        }

        private int FindAttackIndex(FEnemyAttackDefinition Attack)
        {
            FEnemyAttackDefinition[] Attacks = Brain != null && Brain.CombatConfig != null ? Brain.CombatConfig.Attacks : null;
            for (int I = 0; Attack != null && Attacks != null && I < Attacks.Length; I++)
            {
                if (ReferenceEquals(Attacks[I], Attack))
                {
                    return I;
                }
            }

            return -1;
        }

        private void Play(EEnemyCue Cue, int AttackIndex, HumanBodyBones AtBone = HumanBodyBones.LastBone, bool bAtPoint = false, Vector3 Point = default)
        {
            if (Data == null || Cue == EEnemyCue.None || !isActiveAndEnabled)
            {
                return;
            }

            EndSustainsOnCue(Cue);

            int Index = (int)Cue;
            if (LastCueTime.Length <= Index)
            {
                int OldLength = LastCueTime.Length;
                Array.Resize(ref LastCueTime, Index + 1);
                for (int I = OldLength; I < LastCueTime.Length; I++) LastCueTime[I] = float.NegativeInfinity;
            }

            float Now = Time.time;
            float SinceLast = Now - LastCueTime[Index];
            bool bPlayed = false;

            FEnemyCueEntry Override = AttackIndex >= 0 ? Data.GetAttackOverride(AttackIndex, Cue) : null;
            if (Override != null)
            {
                bPlayed = PlayEntry(Override, SinceLast, AtBone, bAtPoint, Point);
            }
            else
            {
                for (int I = 0; I < Data.OneShots.Length; I++)
                {
                    FEnemyOneShotCue OneShot = Data.OneShots[I];
                    if (OneShot != null && OneShot.Cue == Cue && OneShot.Entry != null)
                    {
                        bPlayed |= PlayEntry(OneShot.Entry, SinceLast, AtBone, bAtPoint, Point);
                    }
                }
            }

            if (bPlayed)
            {
                LastCueTime[Index] = Now;
            }
        }

        private bool PlayEntry(FEnemyCueEntry Entry, float SinceLast, HumanBodyBones AtBone = HumanBodyBones.LastBone, bool bAtPoint = false, Vector3 Point = default)
        {
            if (Entry.bMuted || !Entry.bHasContent || SinceLast < Entry.MinInterval)
            {
                return false;
            }

            FEnemyCueAnchor Anchor = Entry.Anchor;
            if (Anchor.bUseBone && AtBone != HumanBodyBones.LastBone) Anchor.Bone = AtBone;
            ResolveAnchor(Anchor, out Transform Parent, out Vector3 Position, out Quaternion Rotation);
            if (bAtPoint)
            {
                Parent = null;
                Position = Point;
                Rotation = EnemyHitPointRules.ResolveOutward(Point, transform.position, transform.rotation);
            }

            PlaySound(Entry, Position);
            SpawnEffect(Entry, Parent, Position, Rotation);
            return true;
        }

        private void CaptureRestPose()
        {
            Animator Model = AnimatorDriver != null ? AnimatorDriver.Animator : null;
            if (Model == null || !Model.isHuman)
            {
                return;
            }

            Quaternion ToRoot = Quaternion.Inverse(transform.rotation);
            for (int I = 0; I < RestBoneInRoot.Length; I++)
            {
                Transform Bone = Model.GetBoneTransform((HumanBodyBones)I);
                bHasRestBone[I] = Bone != null;
                if (Bone != null) RestBoneInRoot[I] = ToRoot * Bone.rotation;
            }
        }

        private void ResolveAnchor(in FEnemyCueAnchor Anchor, out Transform Parent, out Vector3 Position, out Quaternion Rotation)
        {
            if (Anchor.bAtHome)
            {
                Parent = null;
                Position = EnemyCueAnchorMath.ResolveAtHome(HomePosition, HomeRotation, transform.lossyScale, Anchor.Offset);
                Rotation = HomeRotation;
                return;
            }

            Transform Bone = null;
            if (Anchor.bUseBone)
            {
                Animator Model = AnimatorDriver != null ? AnimatorDriver.Animator : null;
                Bone = Model != null && Model.isHuman ? Model.GetBoneTransform(Anchor.Bone) : null;
            }

            Parent = Anchor.bFollow ? (Bone != null ? Bone : transform) : null;
            Vector3 WorldOffset = transform.TransformVector(Anchor.Offset);
            int BoneIndex = (int)Anchor.Bone;
            if (Bone != null && BoneIndex >= 0 && BoneIndex < bHasRestBone.Length && bHasRestBone[BoneIndex])
            {
                EnemyCueAnchorMath.ResolveOnBone(Bone.position, Bone.rotation, transform.rotation, RestBoneInRoot[BoneIndex], WorldOffset, out Position, out Rotation);
                return;
            }

            Position = (Bone != null ? Bone.position : transform.position) + WorldOffset;
            Rotation = transform.rotation;
        }

        private void PlaySound(FEnemyCueEntry Entry, Vector3 WorldPosition)
        {
            if (!Entry.bHasSound)
            {
                return;
            }

            AudioClip Clip = Entry.Clips.Length == 1 ? Entry.Clips[0] : Entry.Clips[UnityEngine.Random.Range(0, Entry.Clips.Length)];
            if (Clip == null)
            {
                return;
            }

            if (Voices == null) CreateVoices();
            AudioSource Voice = Voices[NextVoice];
            NextVoice = (NextVoice + 1) % Voices.Length;
            Voice.transform.position = WorldPosition;
            Voice.pitch = UnityEngine.Random.Range(Mathf.Min(Entry.PitchMin, Entry.PitchMax), Mathf.Max(Entry.PitchMin, Entry.PitchMax));
            Voice.volume = Entry.Volume;
            Voice.clip = Clip;
            Voice.Play();
        }

        private void SpawnEffect(FEnemyCueEntry Entry, Transform Parent, Vector3 Position, Quaternion Rotation)
        {
            if (!Entry.bHasVfx)
            {
                return;
            }

            GameObject Instance = Rent(Entry.VfxPrefab);
            Instance.transform.SetParent(Parent != null ? Parent : GetEffectsRoot(), true);
            Instance.transform.SetPositionAndRotation(Position, Rotation);
            Instance.SetActive(true);
            if (EffectTint.HasValue)
            {
                Instance.GetComponentsInChildren(true, TintScratch);
                for (int I = 0; I < TintScratch.Count; I++)
                {
                    ParticleSystem.MainModule Main = TintScratch[I].main;
                    Main.startColor = EffectTint.Value;
                }
            }

            if (Instance.TryGetComponent(out ParticleSystem Particles))
            {
                Particles.Clear(true);
                Particles.Play(true);
            }

            ActiveEffects.Add(new FActiveEffect { Instance = Instance, Prefab = Entry.VfxPrefab, ReturnTime = Time.time + Mathf.Max(0.05f, Entry.VfxLifetime) });
        }

        private void ApplySustains()
        {
            if (Data == null || !isActiveAndEnabled)
            {
                return;
            }

            if (SustainEnded.Length != SustainOn.Length) Array.Resize(ref SustainEnded, SustainOn.Length);

            for (int I = 0; I < Data.Sustains.Length && I < SustainOn.Length; I++)
            {
                FEnemySustainCue Sustain = Data.Sustains[I];
                bool bWant = Sustain != null && Sustain.Prefab != null && !Sustain.bMuted && !SustainEnded[I] && EnemyCueRules.IsSustainActive(Sustain.Sustain, CurrentState, bEnraged);
                if (bWant == SustainOn[I])
                {
                    continue;
                }

                SustainOn[I] = bWant;
                if (bWant)
                {
                    BeginSustain(I, Sustain);
                }
                else
                {
                    EndSustain(I);
                    PlayEndEntry(Sustain);
                }
            }
        }

        private void EndSustainsOnCue(EEnemyCue Cue)
        {
            for (int I = 0; I < Data.Sustains.Length && I < SustainEnded.Length && I < SustainOn.Length; I++)
            {
                FEnemySustainCue Sustain = Data.Sustains[I];
                if (Sustain == null || Sustain.EndOnCue != Cue || SustainEnded[I])
                {
                    continue;
                }

                SustainEnded[I] = true;
                if (SustainOn[I])
                {
                    SustainOn[I] = false;
                    EndSustain(I);
                    PlayEndEntry(Sustain);
                }
            }
        }

        private void ClearEndedSustains()
        {
            for (int I = 0; I < SustainEnded.Length; I++) SustainEnded[I] = false;
        }

        private void PlayEndEntry(FEnemySustainCue Sustain)
        {
            if (Sustain.EndEntry != null && Sustain.EndEntry.bHasContent)
            {
                PlayEntry(Sustain.EndEntry, float.PositiveInfinity);
            }
        }

        private void BeginSustain(int Index, FEnemySustainCue Sustain)
        {
            GameObject Instance = SustainInstances[Index];
            if (Instance == null)
            {
                Instance = Instantiate(Sustain.Prefab);
                Instance.name = Sustain.Prefab.name;
                SustainInstances[Index] = Instance;
            }

            ResolveAnchor(Sustain.Anchor, out Transform Parent, out Vector3 Position, out Quaternion Rotation);
            Instance.transform.SetParent(Parent != null ? Parent : GetEffectsRoot(), true);
            Instance.transform.SetPositionAndRotation(Position, Rotation);
            Instance.SetActive(true);
            Instance.GetComponents(SustainScratch);
            for (int I = 0; I < SustainScratch.Count; I++) SustainScratch[I].BeginSustain();
        }

        private void EndSustain(int Index)
        {
            GameObject Instance = SustainInstances[Index];
            if (Instance == null)
            {
                return;
            }

            Instance.GetComponents(SustainScratch);
            if (SustainScratch.Count == 0)
            {
                Instance.SetActive(false);
                return;
            }

            for (int I = 0; I < SustainScratch.Count; I++) SustainScratch[I].EndSustain();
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
            int Count = Mathf.Clamp(Data.AudioVoices, 1, 8);
            Voices = new AudioSource[Count];
            for (int I = 0; I < Count; I++)
            {
                GameObject Child = new GameObject($"AudioVoice_{I}");
                Child.transform.SetParent(transform, false);
                AudioSource Source = Child.AddComponent<AudioSource>();
                Source.playOnAwake = false;
                Source.loop = false;
                Source.spatialBlend = Data.SpatialBlend;
                Source.rolloffMode = AudioRolloffMode.Linear;
                Source.minDistance = Data.MinDistance;
                Source.maxDistance = Data.MaxDistance;
                Source.dopplerLevel = 0f;
                Voices[I] = Source;
            }
        }
    }
}
