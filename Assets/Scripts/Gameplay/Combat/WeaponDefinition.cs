using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>[2026-11-06 추가] DEC-046: 클립이 움직이는 무기 본 하나와, 장착 때 옮겨 붙일 인체 본.</summary>
    [System.Serializable]
    public struct FAnimatedWeaponBone
    {
        [Tooltip("무기 프리팹 안의 본. 이름이 클립의 본 경로 마지막 이름과 같아야 한다 (예: Bow_Root).")]
        public Transform Bone;
        [Tooltip("이 본을 바로 아래에 붙일 인체 본 (예: LeftHand = hand_l, UpperChest = spine_03).")]
        public HumanBodyBones Parent;
    }

    /// <summary>
    /// [2026-10-30 추가] 무기 프리팹(PF_Weapon_*)에 붙는 정의 컴포넌트 (DEC-014, B안).
    /// 장착되면 <see cref="PlayerEquipment"/>가 이 컴포넌트를 찾고, 컨트롤러는 <see cref="CreateStrategy"/>로 공격 전략을 받아 쓴다.
    /// 무기 수치도 여기에 직렬화되므로 "무기가 다르면 공격이 다르다"가 프리팹 교체만으로 성립한다.
    /// 호스트는 피해 배율을 구할 때도 같은 정의(모든 피어에 복제된 장비)를 쓴다. Phase C에서 DA_Weapon(SO)로 수치를 옮길 수 있다.
    /// </summary>
    public abstract class WeaponDefinition : MonoBehaviour
    {
        // [2026-11-03 추가] 무기 하나 = 프리팹 + 수치(DA_Weapon_*) + 애니메이션 세트(DA_AnimSet_*) (DEC-026·027).
        // 쌍검·양손검 등은 이 두 참조와 수치 에셋만 바꿔 붙인다. 비우면 플레이어 기본 세트·한 손 무기.
        [SerializeField] private PlayerAnimationSetData AnimationSetData;
        /// <summary>왼손에 함께 드는 무기 프리팹 (쌍검). 양손검·한 손 무기는 비운다. 자식 BladeBase/BladeTip 마커가 있으면 판정에도 쓴다.</summary>
        [SerializeField] private GameObject OffHandPrefab;

        /// <summary>
        /// [2026-11-06 추가] DEC-046: 캐릭터 클립이 직접 움직이는 무기 본 (예: 아처 활 = 왼손 아래 Bow_Root, 등 아래 Hoster_Bone 화살통).
        /// 장착하면 각 본을 지정한 인체 본 바로 아래로 옮겨 클립의 본 경로(…/hand_l/Bow_Root)와 맞추고, Animator를 다시 묶는다.
        /// 비우면 이전처럼 손 소켓에 고정 오프셋으로 붙는다.
        /// </summary>
        [SerializeField] private FAnimatedWeaponBone[] AnimatedBones = System.Array.Empty<FAnimatedWeaponBone>();

        public PlayerAnimationSetData AnimationSet => AnimationSetData;
        public GameObject OffHand => OffHandPrefab;
        public FAnimatedWeaponBone[] AnimatedWeaponBones => AnimatedBones;
        public bool bHasAnimatedBones => AnimatedBones != null && AnimatedBones.Length > 0;

        public abstract EWeaponType Type { get; }

        /// <summary>장착마다 새 전략 인스턴스를 만든다 (교체 시 1회 할당).</summary>
        public abstract IWeaponStrategy CreateStrategy();

        /// <summary>이 무기의 동작 배율. 무기가 모르는 스킬(반격·회피공격)은 false를 돌려 플레이어 설정이 맡는다.</summary>
        public abstract bool TryResolveMotionMultiplier(EPlayerSkill Skill, byte ComboIndex, bool bMarkCondition, byte ChargePercent, out float Multiplier);

        /// <summary>
        /// [2026-11-07 추가] DEC-051: 이 무기의 동작별 충격(넉백 거리·그로기 축적량). 배율과 같은 규칙으로, 무기가 모르는 스킬은 false를 돌려 플레이어 수치가 맡는다.
        /// 호스트가 적중 보고를 처리할 때 복제된 장비 정의에서 읽는다.
        /// </summary>
        public abstract bool TryResolveHitImpact(EPlayerSkill Skill, byte ComboIndex, bool bMarkCondition, byte ChargePercent, out FHitImpact Impact);

        /// <summary>다른 피어의 발사를 연출만 한다. 투사체가 없는 무기는 아무것도 하지 않는다.</summary>
        public virtual void SpawnCosmeticProjectile(Transform Owner, Vector3 Origin, Vector3 Velocity)
        {
        }
    }
}
