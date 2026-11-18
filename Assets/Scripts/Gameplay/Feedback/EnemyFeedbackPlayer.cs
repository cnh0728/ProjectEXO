using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-18 추가] DEC-070: 적 연출(사운드 + 이펙트 + 유지 오브젝트) 재생기. 네트워크를 모른다.
    /// 연출 시점은 이미 모든 피어에 전달되는 신호만 쓴다 — 새 RPC·동기화 변수 없음:
    ///  1) 공격 준비·판정·빈틈 — <see cref="EnemyAttackPlayback.PhaseChanged"/> (각 피어가 공격 타임라인을 스스로 재생한다)
    ///  2) 상태 변화·피격·리셋 — Networking(NetworkEnemy)이 <see cref="NotifyStateChanged"/>·<see cref="NotifyHit"/>·<see cref="NotifyReset"/>로 알린다
    /// 무엇을 낼지는 전부 <see cref="EnemyFeedbackData"/>(DA_EnemyFeedback_*)에 있다. 정식 에셋이 오면 그 에셋의 참조만 바꾼다.
    /// 이 컴포넌트가 없는 적은 연출이 없을 뿐 동작은 같다 (금군·훈련 보스).
    /// 사운드는 AudioSource 몇 개를 돌려 쓰고, 이펙트는 프리팹별 풀에서 꺼내 수명 뒤 돌려보낸다 (PlayerFeedbackPlayer와 같은 방식).
    /// </summary>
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
        private readonly Dictionary<GameObject, Stack<GameObject>> Pools = new Dictionary<GameObject, Stack<GameObject>>();
        private readonly List<FActiveEffect> ActiveEffects = new List<FActiveEffect>(8);
        private readonly List<ISustainedCueVisual> SustainScratch = new List<ISustainedCueVisual>(2);
        private float[] LastCueTime = Array.Empty<float>();
        private GameObject[] SustainInstances = Array.Empty<GameObject>();
        private bool[] SustainOn = Array.Empty<bool>();
        // [2026-11-18 추가] DEC-074: 큐(EndOnCue)로 일찍 끈 줄 — 조건이 남아 있어도 다시 켜지 않는다 (전투 전 대기로 돌아가면 풀림)
        private bool[] SustainEnded = Array.Empty<bool>();

        private EEnemyState CurrentState;
        private bool bStateKnown;
        private bool bEnraged;

        public EnemyFeedbackData FeedbackData => Data;

        private void Reset()
        {
            Playback = GetComponent<EnemyAttackPlayback>();
            Brain = GetComponent<EnemyBrain>();
            AnimatorDriver = GetComponent<EnemyAnimatorDriver>();
        }

        private void Awake()
        {
            if (Playback == null) Playback = GetComponent<EnemyAttackPlayback>();
            if (Brain == null) Brain = GetComponent<EnemyBrain>();
            if (AnimatorDriver == null) AnimatorDriver = GetComponent<EnemyAnimatorDriver>();
            if (Data == null)
            {
                Debug.LogError("[EnemyFeedbackPlayer] EnemyFeedbackData(DA_EnemyFeedback_*)가 비어 있습니다. 연출이 재생되지 않습니다.", this);
                return;
            }

            SustainInstances = new GameObject[Data.Sustains.Length];
            SustainOn = new bool[Data.Sustains.Length];
            SustainEnded = new bool[Data.Sustains.Length]; // [2026-11-18 추가] DEC-074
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

        // ---- 신호 (Networking이 모든 피어에서 부른다) ----

        /// <summary>스폰 시점의 상태로 유지 연출만 맞춘다 (터지는 연출 없음).</summary>
        public void SyncState(EEnemyState State)
        {
            CurrentState = State;
            bStateKnown = true;
            bEnraged = false;
            ClearEndedSustains(); // [2026-11-18 추가] DEC-074
            ApplySustains();
        }

        public void NotifyStateChanged(EEnemyState Previous, EEnemyState Current)
        {
            bEnraged = EnemyCueRules.UpdateEnraged(bEnraged, Previous, Current);
            CurrentState = Current;
            bStateKnown = true;
            // [2026-11-18 추가] DEC-074: 재도전·컷씬 중 리셋으로 전투 전 대기에 돌아가면 벗은 가면을 다시 씌운다
            if (EnemyCueRules.ClearsEndedSustains(Current)) ClearEndedSustains();
            Play(EnemyCueRules.GetTransitionCue(Previous, Current), -1);
            ApplySustains();
        }

        /// <summary>HP가 줄었다.</summary>
        public void NotifyHit()
        {
            Play(EEnemyCue.Hit, -1);
        }

        /// <summary>리셋·재도전: 페이즈 연출을 처음으로 되돌린다.</summary>
        public void NotifyReset()
        {
            bEnraged = false;
            ClearEndedSustains(); // [2026-11-18 추가] DEC-074
            ApplySustains();
        }

        /// <summary>[2026-11-18 추가] DEC-071: 상태 변화가 아닌 시점(컷씬 단계 등)에서 연출을 직접 낸다. 무엇을 낼지는 같은 데이터(OneShots)에 있다.</summary>
        public void PlayCue(EEnemyCue Cue)
        {
            Play(Cue, -1);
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

        // ---- 한 번 터지는 연출 ----

        private void Play(EEnemyCue Cue, int AttackIndex)
        {
            if (Data == null || Cue == EEnemyCue.None || !isActiveAndEnabled)
            {
                return;
            }

            EndSustainsOnCue(Cue); // [2026-11-18 추가] DEC-074: 이 큐로 끝나는 유지 줄 (가면 벗기)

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

            // 공격별 칸에 내용이 있으면 공통 연출 대신 그것을 쓴다
            FEnemyCueEntry Override = AttackIndex >= 0 ? Data.GetAttackOverride(AttackIndex, Cue) : null;
            if (Override != null)
            {
                bPlayed = PlayEntry(Override, SinceLast);
            }
            else
            {
                for (int I = 0; I < Data.OneShots.Length; I++)
                {
                    FEnemyOneShotCue OneShot = Data.OneShots[I];
                    if (OneShot != null && OneShot.Cue == Cue && OneShot.Entry != null)
                    {
                        bPlayed |= PlayEntry(OneShot.Entry, SinceLast);
                    }
                }
            }

            if (bPlayed)
            {
                LastCueTime[Index] = Now;
            }
        }

        private bool PlayEntry(FEnemyCueEntry Entry, float SinceLast)
        {
            if (!Entry.bHasContent || SinceLast < Entry.MinInterval)
            {
                return false;
            }

            ResolveAnchor(Entry.Anchor, out Transform Parent, out Vector3 Position, out Quaternion Rotation);
            PlaySound(Entry, Position);
            SpawnEffect(Entry, Parent, Position, Rotation);
            return true;
        }

        /// <summary>기준 위치는 뼈 또는 루트, 오프셋·방향은 항상 루트 기준이다 (뼈마다 축이 달라 뼈 기준 오프셋은 모델을 바꾸면 틀어진다).</summary>
        private void ResolveAnchor(in FEnemyCueAnchor Anchor, out Transform Parent, out Vector3 Position, out Quaternion Rotation)
        {
            Transform Base = transform;
            if (Anchor.bUseBone)
            {
                Animator Model = AnimatorDriver != null ? AnimatorDriver.Animator : null;
                Transform Bone = Model != null && Model.isHuman ? Model.GetBoneTransform(Anchor.Bone) : null;
                if (Bone != null) Base = Bone;
            }

            Parent = Anchor.bFollow ? Base : null;
            Position = Base.position + transform.TransformVector(Anchor.Offset);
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

            if (Voices == null) CreateVoices(); // 소리가 있는 큐가 처음 날 때 만든다 (소리 없는 적은 AudioSource를 만들지 않는다)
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
            if (Instance.TryGetComponent(out ParticleSystem Particles))
            {
                Particles.Clear(true);
                Particles.Play(true);
            }

            ActiveEffects.Add(new FActiveEffect { Instance = Instance, Prefab = Entry.VfxPrefab, ReturnTime = Time.time + Mathf.Max(0.05f, Entry.VfxLifetime) });
        }

        // ---- 유지되는 연출 ----

        private void ApplySustains()
        {
            if (Data == null || !isActiveAndEnabled)
            {
                return;
            }

            // [2026-11-18 추가] DEC-074: 실행 중 스크립트 재로드 등으로 배열 길이가 어긋나도 오류 없이 맞춘다
            if (SustainEnded.Length != SustainOn.Length) Array.Resize(ref SustainEnded, SustainOn.Length);

            for (int I = 0; I < Data.Sustains.Length && I < SustainOn.Length; I++)
            {
                FEnemySustainCue Sustain = Data.Sustains[I];
                // [2026-11-18 변경] DEC-074: 큐로 일찍 끈 줄은 조건이 남아 있어도 켜지 않는다
                bool bWant = Sustain != null && Sustain.Prefab != null && !SustainEnded[I] && EnemyCueRules.IsSustainActive(Sustain.Sustain, CurrentState, bEnraged);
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
                    PlayEndEntry(Sustain); // [2026-11-18 추가] DEC-074: 조건이 끝나 꺼질 때의 연출 (가면을 쓴 채 전투가 시작되면 가면이 떨어진다)
                }
            }
        }

        /// <summary>[2026-11-18 추가] DEC-074: 이 큐로 끝나는 유지 줄을 끈다 — 켜져 있었으면 꺼지는 순간 연출을 낸다.</summary>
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

            // 스스로 사라지는 연출 (ISustainedCueVisual): 끝났다고만 알린다
            for (int I = 0; I < SustainScratch.Count; I++) SustainScratch[I].EndSustain();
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
                return; // 붙어 있던 뼈·적과 함께 파괴된 경우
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
