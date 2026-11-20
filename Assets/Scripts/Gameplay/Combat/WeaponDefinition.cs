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
