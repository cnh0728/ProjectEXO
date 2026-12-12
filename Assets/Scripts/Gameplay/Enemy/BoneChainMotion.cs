using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 상모 끈 판정 체인을 데이터 곡선으로 돌린다. 공격 중에는 이미 동기화되는 공격 경과 시간을 읽어 피어마다 같은 자세가 된다.
    // 본은 Animator가 움직이지 않는 별도 체인이라 Animator 뒤(LateUpdate)에 방향만 정한다. 끝 흔들림(MagicaCloth)은 이 체인의 자식이라 따라온다.
    public sealed class BoneChainMotion : MonoBehaviour
    {
        [Tooltip("뿌리 → 끝 순서의 판정 체인 본 (EnemyStrikeChain과 같은 본). 각 본의 자식은 로컬 +Z 방향으로 놓여 있어야 한다.")]
        [SerializeField] private Transform[] Bones = new Transform[0];
        [Tooltip("방향 기준 (적 루트). 회전각 0 = 이 Transform의 정면.")]
        [SerializeField] private Transform Reference;
        [SerializeField] private EnemyAttackPlayback Playback;
        [SerializeField] private EnemyBrain Brain;
        [SerializeField] private EnemyAnimatorDriver AnimatorDriver;
        [Tooltip("등장 컷씬. 비우면 부모에서 찾는다 (없는 적은 컷씬용 움직임 없이 그대로).")]
        [SerializeField] private BossIntroPlayer Intro;
        [Tooltip("두뇌(EnemyBrain)가 없을 때 쓰는 움직임 (시험 프리팹용).")]
        [SerializeField] private BoneChainMotionData StandaloneMotion;
        [Tooltip("끈 방향에 맞춰 고개·상체를 움직이는 컴포넌트 (없으면 몸은 클립 그대로).")]
        [SerializeField] private BoneChainBodyFollow BodyFollow;

        private BoneChainMotionData Current;
        private FEnemyAttackDefinition CurrentAttack;
        private float ModeStartTime;
        private float IntroMotionTime = -1f;
        private float SwitchTime = float.NegativeInfinity;
        private float BlendSeconds;
        private Quaternion[] BlendFrom = new Quaternion[0];

        public bool bPreFight => AnimatorDriver != null && AnimatorDriver.bIsPreFight;
        public int BoneCount => Bones != null ? Bones.Length : 0;

        private void Awake()
        {
            if (Reference == null) Reference = transform.root;
            if (Playback == null) Playback = GetComponentInParent<EnemyAttackPlayback>();
            if (Brain == null) Brain = GetComponentInParent<EnemyBrain>();
            if (AnimatorDriver == null) AnimatorDriver = GetComponentInParent<EnemyAnimatorDriver>();
            if (Intro == null) Intro = GetComponentInParent<BossIntroPlayer>();
            BlendFrom = new Quaternion[BoneCount];
        }

        private void LateUpdate()
        {
            Apply(Time.time);
        }

        public void Apply(float Now)
        {
            if (BoneCount < 2 || Reference == null)
            {
                return;
            }

            ResolveMotion(out BoneChainMotionData Motion, out FEnemyAttackDefinition Attack);
            if (Motion != Current || Attack != CurrentAttack)
            {
                BeginSwitch(Motion, Attack, Now);
            }

            float MotionTime = Attack != null ? Playback.GetElapsed(Now) : IntroMotionTime >= 0f ? IntroMotionTime : Now - ModeStartTime;

            float Alpha = Combat.Core.BoneChainMotionRules.BlendAlpha(Now - SwitchTime, BlendSeconds);
            if (BodyFollow != null)
            {
                BodyFollow.Apply(Motion, MotionTime, Alpha, Reference);
            }

            if (Motion == null)
            {
                return;
            }

            Quaternion Basis = Reference.rotation;
            Vector3 Up = Reference.up;
            float SagFloor = Motion.SagFloor(HeightAbove(Bones[0], Reference), MeasureLength(Bones));
            for (int I = 0; I < Bones.Length; I++)
            {
                Transform Bone = Bones[I];
                if (Bone == null)
                {
                    continue;
                }

                Motion.Evaluate(MotionTime, Mathf.Min(I, Bones.Length - 2), out float X, out float Y, out float Z, SagFloor, Bones.Length - 2);
                Vector3 Direction = Basis * new Vector3(X, Y, Z);
                Quaternion Target = Quaternion.LookRotation(Direction, Mathf.Abs(Vector3.Dot(Direction, Up)) > 0.99f ? Reference.forward : Up);
                Bone.rotation = Alpha >= 1f ? Target : Quaternion.Slerp(BlendFrom[I], Target, Alpha);
            }
        }

        public static float HeightAbove(Transform Bone, Transform Ground)
        {
            return Bone != null ? Vector3.Dot(Bone.position - Ground.position, Ground.up) : 0f;
        }

        // 마지막 본 뒤의 구간 길이는 알 수 없어 앞 구간과 같다고 본다 (본 간격이 고른 끈)
        public static float MeasureLength(Transform[] Chain)
        {
            float Length = 0f;
            float Last = 0f;
            for (int I = 0; I + 1 < Chain.Length; I++)
            {
                if (Chain[I] == null || Chain[I + 1] == null) continue;
                Last = Vector3.Distance(Chain[I].position, Chain[I + 1].position);
                Length += Last;
            }

            return Length + Last;
        }

        private void ResolveMotion(out BoneChainMotionData Motion, out FEnemyAttackDefinition Attack)
        {
            IntroMotionTime = -1f;
            if (Intro != null && Intro.bIsRunning && Intro.IntroData != null)
            {
                float Elapsed = Intro.Elapsed;
                BoneChainMotionData IntroMotion = Intro.IntroData.GetChainMotion(Elapsed, out float BeatTime);
                if (IntroMotion != null)
                {
                    Attack = null;
                    Motion = IntroMotion;
                    IntroMotionTime = Elapsed - BeatTime;
                    return;
                }
            }

            Attack = Playback != null && Playback.bIsPlaying ? Playback.CurrentAttack : null;
            if (Attack != null && Attack.ChainMotion != null)
            {
                Motion = Attack.ChainMotion;
                return;
            }

            Attack = null;
            FEnemyCombatConfig Config = Brain != null ? Brain.CombatConfig : null;
            Motion = Config != null ? (bPreFight && Config.ChainMotionPreFight != null ? Config.ChainMotionPreFight : Config.ChainMotionDefault) : StandaloneMotion;
        }

        private void BeginSwitch(BoneChainMotionData Motion, FEnemyAttackDefinition Attack, float Now)
        {
            if (BlendFrom.Length != BoneCount)
            {
                BlendFrom = new Quaternion[BoneCount];
            }

            for (int I = 0; I < Bones.Length; I++)
            {
                BlendFrom[I] = Bones[I] != null ? Bones[I].rotation : Quaternion.identity;
            }

            if (BodyFollow != null)
            {
                BodyFollow.BeginSwitch();
            }

            BlendSeconds = Current != null && Motion != null ? Motion.BlendSeconds : 0f;
            Current = Motion;
            CurrentAttack = Attack;
            ModeStartTime = Now;
            SwitchTime = Now;
        }
    }
}
