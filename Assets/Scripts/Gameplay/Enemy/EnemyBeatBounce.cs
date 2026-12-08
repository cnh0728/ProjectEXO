using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 어깨·팔은 덧입힘 층이, 골반 들썩임은 이 컴포넌트가 맡는다. 다리 굽힘을 덧입히면 이미 굽힌 자세에서 발이 들리므로
    // 골반을 내리고 발목을 제자리에 묶어 무릎이 따라 굽게 한다. 끈이 머리에 달려 있어 BoneChainMotion보다 먼저 돈다.
    // 박자 위상은 피어마다 다르다 — 끈 뿌리 높이가 Dip만큼 어긋날 수 있으나 판정은 호스트 것만 쓴다.
    [DefaultExecutionOrder(-100)]
    public sealed class EnemyBeatBounce : MonoBehaviour
    {
        public const string LayerName = "Beat";
        public const string SpeedParameter = "BeatSpeed";
        public const string StopStateTag = "BeatStop";
        private const float BeatsPerClip = 2f;

        private static readonly int SpeedHash = Animator.StringToHash(SpeedParameter);
        private static readonly int GroggyHash = Animator.StringToHash(EnemyAnimatorDriver.GroggyParameter);
        private static readonly int StopTagHash = Animator.StringToHash(StopStateTag);

        [SerializeField] private Animator TargetAnimator;
        [SerializeField] private EnemyBeatData Data;

        private int Layer = -1;
        private float Weight;
        private float Speed = 1f;
        private bool bEnraged;
        private Transform Hips;
        private readonly Transform[] Upper = new Transform[2];
        private readonly Transform[] Lower = new Transform[2];
        private readonly Transform[] Foot = new Transform[2];
        private readonly Vector3[] Ankle = new Vector3[2];
        private readonly Quaternion[] FootRotation = new Quaternion[2];

        public EnemyBeatData BeatData => Data;

        private void Awake()
        {
            if (TargetAnimator != null)
            {
                Layer = TargetAnimator.GetLayerIndex(LayerName);
            }

            if (Data != null)
            {
                Weight = Data.Weight;
                Speed = Data.Bpm / Data.ClipBpm;
            }
        }

        public void SetEnraged(bool bInEnraged)
        {
            bEnraged = bInEnraged;
        }

        private void Update()
        {
            if (Layer < 0 || Data == null)
            {
                return;
            }

            bool bStopped = TargetAnimator.GetBool(GroggyHash)
                || TargetAnimator.GetCurrentAnimatorStateInfo(0).tagHash == StopTagHash
                || TargetAnimator.GetNextAnimatorStateInfo(0).tagHash == StopTagHash;
            float Delta = Time.deltaTime;
            Weight = Mathf.MoveTowards(Weight, bStopped ? 0f : Data.Weight, Data.FadeSeconds > 0f ? Delta / Data.FadeSeconds : 1f);
            float TargetSpeed = (bEnraged ? Data.EnragedBpm : Data.Bpm) / Data.ClipBpm;
            Speed = Mathf.MoveTowards(Speed, TargetSpeed, Data.TempoSeconds > 0f ? Delta / Data.TempoSeconds : 10f);
            TargetAnimator.SetLayerWeight(Layer, Weight);
            TargetAnimator.SetFloat(SpeedHash, Speed);
        }

        private void LateUpdate()
        {
            if (Layer < 0 || Data == null || Weight <= 0f)
            {
                return;
            }

            ApplyBody(TargetAnimator.GetCurrentAnimatorStateInfo(Layer).normalizedTime * BeatsPerClip, Weight);
        }

        public void ApplyBody(float Beats, float InWeight)
        {
            if (!EnsureBones())
            {
                return;
            }

            float LegLength = 0f;
            Vector3 Up = transform.up;
            for (int I = 0; I < 2; I++)
            {
                Ankle[I] = Foot[I].position;
                FootRotation[I] = Foot[I].rotation;
                LegLength = Mathf.Max(LegLength, Vector3.Distance(Upper[I].position, Lower[I].position) + Vector3.Distance(Lower[I].position, Ankle[I]));
            }

            EnemyBeatRules.Offsets(Beats, out float Dip, out float Sway);
            Hips.position += (-Up * (Dip * Data.Dip) + TargetAnimator.transform.right * (Sway * Data.Sway)) * (LegLength * InWeight);

            for (int I = 0; I < 2; I++)
            {
                Vector3 Root = Upper[I].position;
                Vector3 Knee = Lower[I].position;
                float UpperLength = Vector3.Distance(Root, Knee);
                float LowerLength = Vector3.Distance(Knee, Foot[I].position);
                Vector3 NewKnee = EnemyBeatRules.SolveKnee(Root, Ankle[I], Knee, UpperLength, LowerLength);
                Upper[I].rotation = Quaternion.FromToRotation(Knee - Root, NewKnee - Root) * Upper[I].rotation;
                Lower[I].rotation = Quaternion.FromToRotation(Foot[I].position - Lower[I].position, Ankle[I] - Lower[I].position) * Lower[I].rotation;
                Foot[I].rotation = FootRotation[I];
            }
        }

        private bool EnsureBones()
        {
            if (Hips != null)
            {
                return true;
            }

            if (TargetAnimator == null || !TargetAnimator.isHuman)
            {
                return false;
            }

            Hips = TargetAnimator.GetBoneTransform(HumanBodyBones.Hips);
            Upper[0] = TargetAnimator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            Upper[1] = TargetAnimator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            Lower[0] = TargetAnimator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            Lower[1] = TargetAnimator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            Foot[0] = TargetAnimator.GetBoneTransform(HumanBodyBones.LeftFoot);
            Foot[1] = TargetAnimator.GetBoneTransform(HumanBodyBones.RightFoot);
            return Hips != null && Upper[0] != null && Upper[1] != null && Lower[0] != null && Lower[1] != null && Foot[0] != null && Foot[1] != null;
        }
    }
}
