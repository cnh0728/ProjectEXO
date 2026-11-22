using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-70)]
    public sealed class BossTwitch : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash(EnemyAnimatorDriver.SpeedParameter);

        [SerializeField] private BossTwitchData Data;
        [SerializeField] private Animator BodyAnimator;
        [SerializeField] private EnemyAttackPlayback Playback;
        [SerializeField] private BossIntroPlayer Intro;
        [SerializeField] private BossFinisherPlayer Finisher;

        private Transform[][] PoseBones;
        private float[] PoseWeights;
        private float[] PoseMaxDelay;
        private int SuppressTagHash;
        private bool bHasSuppressTag;
        private bool bHasSpeedParam;
        private bool bReady;
        private System.Random Rng;
        private int ActivePose = -1;
        private int LastPose = -1;
        private float TwitchStart;
        private float TwitchHold;
        private float TwitchScale;
        private float NextTwitchTime = -1f;

        public bool bIsReady => bReady;
        public bool bIsTwitching => ActivePose >= 0;
        public int CurrentPose => ActivePose;
        public BossTwitchData TwitchData => Data;
        public Animator Body => BodyAnimator;

        private void Awake()
        {
            bReady = Build();
        }

        private void OnDisable()
        {
            ActivePose = -1;
            NextTwitchTime = -1f;
        }

        private bool Build()
        {
            if (Data == null || BodyAnimator == null || BodyAnimator.avatar == null || !BodyAnimator.avatar.isHuman)
            {
                Debug.LogError($"[{nameof(BossTwitch)}] {name}: 데이터 또는 Humanoid Animator가 비어 있어 경련을 끕니다.", this);
                return false;
            }

            FBossTwitchConfig Config = Data.Config;
            FBossTwitchPose[] Poses = Config.Poses ?? System.Array.Empty<FBossTwitchPose>();
            PoseBones = new Transform[Poses.Length][];
            PoseWeights = new float[Poses.Length];
            PoseMaxDelay = new float[Poses.Length];
            for (int P = 0; P < Poses.Length; P++)
            {
                FBossTwitchBone[] Bones = Poses[P] != null && Poses[P].Bones != null ? Poses[P].Bones : System.Array.Empty<FBossTwitchBone>();
                PoseBones[P] = new Transform[Bones.Length];
                PoseWeights[P] = Poses[P] != null ? Poses[P].Weight : 0f;
                for (int B = 0; B < Bones.Length; B++)
                {
                    PoseBones[P][B] = Bones[B] != null ? BodyAnimator.GetBoneTransform(Bones[B].Bone) : null;
                    if (Bones[B] != null) PoseMaxDelay[P] = Mathf.Max(PoseMaxDelay[P], Bones[B].Delay);
                }
            }

            bHasSuppressTag = !string.IsNullOrEmpty(Config.SuppressTag);
            SuppressTagHash = bHasSuppressTag ? Animator.StringToHash(Config.SuppressTag) : 0;
            bHasSpeedParam = false;
            if (BodyAnimator.runtimeAnimatorController != null)
            {
                AnimatorControllerParameter[] Parameters = BodyAnimator.parameters;
                for (int I = 0; I < Parameters.Length; I++)
                {
                    if (Parameters[I].nameHash == SpeedHash && Parameters[I].type == AnimatorControllerParameterType.Float)
                    {
                        bHasSpeedParam = true;
                        break;
                    }
                }
            }

            Rng = new System.Random(GetInstanceID());
            return true;
        }

        private void LateUpdate()
        {
            if (!bReady) return;
            Tick(Time.time);
        }

        public void Tick(float Now)
        {
            FBossTwitchConfig Config = Data.Config;
            if (IsSuppressed())
            {
                ActivePose = -1;
                NextTwitchTime = -1f;
                return;
            }

            if (NextTwitchTime < 0f)
            {
                NextTwitchTime = Now + Range(Config.IntervalMin, Config.IntervalMax);
            }

            if (ActivePose >= 0 && Now - TwitchStart >= BossTwitchRules.Duration(Config.SnapSeconds, TwitchHold, Config.ReleaseSeconds, PoseMaxDelay[ActivePose]))
            {
                ActivePose = -1;
            }

            bool bAttacking = Playback != null && Playback.bIsPlaying;
            if (ActivePose < 0 && !bAttacking && Now >= NextTwitchTime)
            {
                Begin(Now, Config);
            }

            if (ActivePose >= 0)
            {
                Apply(Now, Config);
            }
        }

        private bool IsSuppressed()
        {
            if (Intro != null && Intro.bIsRunning) return true;
            if (Finisher != null && Finisher.bIsRunning) return true;
            if (!bHasSuppressTag || !BodyAnimator.isActiveAndEnabled || BodyAnimator.runtimeAnimatorController == null) return false;
            if (BodyAnimator.GetCurrentAnimatorStateInfo(0).tagHash == SuppressTagHash) return true;
            return BodyAnimator.IsInTransition(0) && BodyAnimator.GetNextAnimatorStateInfo(0).tagHash == SuppressTagHash;
        }

        private void Begin(float Now, FBossTwitchConfig Config)
        {
            NextTwitchTime = Now + Range(Config.IntervalMin, Config.IntervalMax);
            int Pose = BossTwitchRules.PickWeighted(PoseWeights, PoseWeights.Length, (float)Rng.NextDouble(), LastPose);
            if (Pose < 0) return;
            ActivePose = Pose;
            LastPose = Pose;
            TwitchStart = Now;
            TwitchHold = Range(Config.HoldMin, Config.HoldMax);
            TwitchScale = Range(Config.ScaleMin, Config.ScaleMax);
        }

        private void Apply(float Now, FBossTwitchConfig Config)
        {
            float Since = Now - TwitchStart;
            float Speed = bHasSpeedParam ? BodyAnimator.GetFloat(SpeedHash) : 0f;
            float Amplitude = TwitchScale * BossTwitchRules.MoveScale(Speed, Config.MovingFullSpeed, Config.MovingScale);
            Quaternion Root = transform.rotation;
            Quaternion RootInverse = Quaternion.Inverse(Root);
            FBossTwitchBone[] Bones = Config.Poses[ActivePose].Bones;
            Transform[] Targets = PoseBones[ActivePose];
            for (int B = 0; B < Targets.Length; B++)
            {
                if (Targets[B] == null) continue;
                float Weight = BossTwitchRules.Envelope(Since - Bones[B].Delay, Config.SnapSeconds, Config.Overshoot, TwitchHold, Config.ReleaseSeconds) * Amplitude;
                if (Weight <= 0f) continue;
                Targets[B].rotation = Root * Quaternion.Euler(Bones[B].Euler * Weight) * RootInverse * Targets[B].rotation;
            }
        }

        private float Range(float Min, float Max)
        {
            if (Max <= Min) return Min;
            return Min + (float)Rng.NextDouble() * (Max - Min);
        }
    }
}
