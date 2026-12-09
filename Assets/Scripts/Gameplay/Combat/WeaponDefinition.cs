using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    [System.Serializable]
    public struct FAnimatedWeaponBone
    {
        [Tooltip("무기 프리팹 안의 본. 이름이 클립의 본 경로 마지막 이름과 같아야 한다 (예: Bow_Root).")]
        public Transform Bone;
        [Tooltip("이 본을 바로 아래에 붙일 인체 본 (예: LeftHand = hand_l, UpperChest = spine_03).")]
        public HumanBodyBones Parent;
        // shortcut: 값은 지금 플레이어 모델(SK_Hero_Musa) 기준, 모델을 바꾸면 다시 계산 (Player_MusaModel.md §8)
        [Tooltip("켜면 붙인 뒤 아래 위치·각도(인체 본 기준)로 둔다. 클립의 본 경로가 모델 뼈 이름과 달라 클립이 이 본을 움직이지 못할 때 쓴다.")]
        public bool bUseLocalPose;
        public Vector3 LocalPosition;
        public Vector3 LocalEulerAngles;
    }

    public abstract class WeaponDefinition : MonoBehaviour
    {
        [SerializeField] private PlayerAnimationSetData AnimationSetData;
        [SerializeField] private GameObject OffHandPrefab;

        [SerializeField] private FAnimatedWeaponBone[] AnimatedBones = System.Array.Empty<FAnimatedWeaponBone>();

        public PlayerAnimationSetData AnimationSet => AnimationSetData;
        public GameObject OffHand => OffHandPrefab;
        public FAnimatedWeaponBone[] AnimatedWeaponBones => AnimatedBones;
        public bool bHasAnimatedBones => AnimatedBones != null && AnimatedBones.Length > 0;

        public abstract EWeaponType Type { get; }

        public abstract IWeaponStrategy CreateStrategy();

        public abstract bool TryResolveMotionMultiplier(EPlayerSkill Skill, byte ComboIndex, bool bMarkCondition, byte ChargePercent, out float Multiplier);

        public abstract bool TryResolveHitImpact(EPlayerSkill Skill, byte ComboIndex, bool bMarkCondition, byte ChargePercent, out FHitImpact Impact);

        public virtual Projectile SpawnCosmeticProjectile(Transform Owner, Vector3 Origin, Vector3 Velocity)
        {
            return null;
        }
    }
}
