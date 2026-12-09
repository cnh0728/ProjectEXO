using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 화면 전용이라 피어마다 따로 돈다. 컷씬이 도는 동안과 그 뒤 출렁임이 잦아들 때까지만 계산한다.
    // 실행 순서: 발 위치를 바꾸는 EnemyBeatBounce(-100) 뒤에 읽어야 한다
    [DisallowMultipleComponent]
    public sealed class RopeSagUnderFeet : MonoBehaviour
    {
        [SerializeField] private RopeSagData Data;
        [Tooltip("줄 조절 뼈. 줄 방향(이 Transform의 로컬 X) 순서대로, 서로 부모·자식이 아닌 뼈.")]
        [SerializeField] private Transform[] Bones = new Transform[0];
        [Tooltip("이 컷씬이 도는 동안 그 보스의 발이 줄을 누른다. 씬에 놓인 줄에서 채운다 (프리팹에서는 비워 둔다).")]
        [SerializeField] private BossIntroPlayer Walker;

        private Vector3[] RestLocal = new Vector3[0];
        private Vector3[] RestInRoot = new Vector3[0];
        private float[] Offsets = new float[0];
        private float[] Velocities = new float[0];
        private float[] Targets = new float[0];
        private readonly Transform[] Feet = new Transform[2];
        private bool bSettling;

        public RopeSagData SagData => Data;
        public int BoneCount => Bones != null ? Bones.Length : 0;

        private void Awake()
        {
            if (Data == null) Debug.LogError($"{name}: RopeSagData가 비어 있습니다.", this);
            int Count = BoneCount;
            RestLocal = new Vector3[Count];
            RestInRoot = new Vector3[Count];
            Offsets = new float[Count];
            Velocities = new float[Count];
            Targets = new float[Count];
            for (int I = 0; I < Count; I++)
            {
                RestLocal[I] = Bones[I].localPosition;
                RestInRoot[I] = transform.InverseTransformPoint(Bones[I].position);
            }
        }

        private void OnEnable()
        {
            if (Walker != null) Walker.Started += OnWalkerStarted;
        }

        private void OnDisable()
        {
            if (Walker != null) Walker.Started -= OnWalkerStarted;
            Restore();
        }

        private void OnWalkerStarted()
        {
            Feet[0] = null;
            Feet[1] = null;
            Animator[] Animators = Walker.GetComponentsInChildren<Animator>(false); // 꺼진 대체 모델의 발을 잡지 않는다
            for (int I = 0; I < Animators.Length; I++)
            {
                if (Animators[I].isHuman)
                {
                    Feet[0] = Animators[I].GetBoneTransform(HumanBodyBones.LeftFoot);
                    Feet[1] = Animators[I].GetBoneTransform(HumanBodyBones.RightFoot);
                    break;
                }
            }

            bSettling = true;
        }

        private void LateUpdate()
        {
            if (!bSettling || Data == null || BoneCount < 2)
            {
                return;
            }

            FRopeSagConfig Cfg = Data.Settings;
            bool bWalking = Walker != null && Walker.bIsRunning;
            for (int I = 0; I < Targets.Length; I++) Targets[I] = 0f;
            for (int F = 0; bWalking && F < Feet.Length; F++)
            {
                if (Feet[F] != null) Press(transform.InverseTransformPoint(Feet[F].position - transform.up * Cfg.SoleOffset), Cfg);
            }

            bool bResting = !bWalking;
            float Delta = Time.deltaTime;
            for (int I = 0; I < Bones.Length; I++)
            {
                RopeSagRules.Step(ref Offsets[I], ref Velocities[I], Targets[I], Cfg.Stiffness, Cfg.Damping, Delta);
                Bones[I].position = transform.TransformPoint(RestInRoot[I] + Vector3.down * Offsets[I]);
                bResting &= RopeSagRules.IsAtRest(Offsets[I], Velocities[I], Cfg.RestEpsilon);
            }

            if (bResting)
            {
                Restore();
            }
        }

        private void Press(Vector3 Sole, FRopeSagConfig Cfg)
        {
            int Last = Bones.Length - 1;
            if (Sole.x <= RestInRoot[0].x || Sole.x >= RestInRoot[Last].x)
            {
                return; // 끝 뼈 바깥은 기둥에 묶인 구간이라 처지지 않는다
            }

            int Left = 0;
            while (Left < Last - 1 && RestInRoot[Left + 1].x <= Sole.x) Left++;
            float Fraction = Mathf.InverseLerp(RestInRoot[Left].x, RestInRoot[Left + 1].x, Sole.x);
            float RopeHeight = Mathf.Lerp(RestInRoot[Left].y, RestInRoot[Left + 1].y, Fraction);
            float RopeSide = Mathf.Lerp(RestInRoot[Left].z, RestInRoot[Left + 1].z, Fraction);
            float Depth = RopeSagRules.FootDepth(RopeHeight, Sole.y, Sole.z - RopeSide, Cfg.SideRadius, Cfg.MaxDepth);
            if (Depth <= 0f)
            {
                return;
            }

            RopeSagRules.SplitDepth(Depth, Fraction, out float Near, out float Far);
            Targets[Left] = Mathf.Max(Targets[Left], Near);
            Targets[Left + 1] = Mathf.Max(Targets[Left + 1], Far);
        }

        private void Restore()
        {
            bSettling = false;
            for (int I = 0; I < Bones.Length && I < RestLocal.Length; I++)
            {
                if (Bones[I] != null) Bones[I].localPosition = RestLocal[I];
                Offsets[I] = 0f;
                Velocities[I] = 0f;
            }
        }
    }
}
