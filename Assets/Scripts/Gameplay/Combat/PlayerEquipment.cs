using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// 무기 슬롯 하나. 프리팹은 손 소켓 아래에 붙으며, 자식 `BladeBase`/`BladeTip`(근거리) 또는 `Muzzle`(원거리) 마커로 판정·발사 위치를 알린다.
    /// [2026-10-30 변경] 무기 종류·수치·전략은 프리팹의 <see cref="WeaponDefinition"/>이 가진다. 슬롯의 Type 필드는 제거 (출처 하나로, DEC-014).
    /// </summary>
    [Serializable]
    public sealed class FWeaponSlot
    {
        public string Name = "Sword";
        public GameObject Prefab;
        /// <summary>소켓 기준 추가 오프셋 (손 모델이 바뀌면 여기서 맞춘다).</summary>
        public Vector3 LocalPositionOffset;
        public Vector3 LocalEulerOffset;
        public float BladeRadius = 0.2f;
        /// <summary>
        /// [2026-10-30 추가] 손 본 로컬 공간에서 칼날(+Y)이 향할 축. 0이면 (손 − 팔뚝) 방향을 쓴다.
        /// 생성 클립의 가드 자세에서 칼날이 정면을 보도록 역산한 값을 넣는다 (Combat_Spike.md §5).
        /// </summary>
        public Vector3 HandLocalBladeAxis;

        // [2026-11-03 추가] 왼손 무기(쌍검) 장착 보정 (DEC-026). 왼손 프리팹은 무기 정의(WeaponDefinition.OffHand)가 정한다.
        public Vector3 OffHandLocalPositionOffset;
        public Vector3 OffHandLocalEulerOffset;
        /// <summary>왼손 본 로컬 공간의 칼날 축. 0이면 (왼손 − 왼팔뚝) 방향.</summary>
        public Vector3 OffHandLocalBladeAxis;
        // [2026-11-04 추가] 이 슬롯이 어떤 아이템(DA_Item_*)의 무기인지. 공유 인벤토리 보유 여부 = 장착 가능 여부 (DESIGN-GAMEPLAY-INV-001 §5).
        // 아이템 → 무기 방향 참조는 Combat.Data가 Gameplay를 볼 수 없어서 슬롯 쪽이 아이템을 가리킨다.
        public ProjectEXO.Combat.Data.ItemData Item;
    }

    /// <summary>
    /// [2026-10-30 추가] 장비 시스템 (DEC-002 "장비 교체로 근거리/원거리 결정", DEC-010).
    /// 손 소켓(오른손 본)에 슬롯의 무기 프리팹을 붙이고 <see cref="WeaponTrace"/>에 칼날 마커를 넘긴다.
    /// 무기 방향은 장착 순간의 (손 − 팔뚝) 방향을 +Y(칼날)로 삼아 맞춘다. 생성 리그마다 손 본 축이 달라 본 축에 의존하지 않기 위함이다.
    /// 어떤 슬롯을 들었는지는 소유자가 정하고 Networking이 모든 피어에 Equip을 호출한다.
    /// [2026-11-03 변경] 무기 정의가 왼손 프리팹을 주면(쌍검) 왼손 소켓에도 붙이고 그 칼날을 판정에 더한다. 양손검·한 손 무기는 왼손을 비운다 (DEC-026).
    /// </summary>
    public sealed class PlayerEquipment : MonoBehaviour
    {
        [SerializeField] private Transform HandSocket;
        [SerializeField] private Transform ForeArmReference;
        // [2026-11-03 추가] 왼손 소켓 (HumanBodyBones.LeftHand / LeftLowerArm). 비어 있으면 왼손 무기를 붙이지 않는다.
        [SerializeField] private Transform OffHandSocket;
        [SerializeField] private Transform OffHandForeArmReference;
        [SerializeField] private WeaponTrace Weapon;
        [SerializeField] private FWeaponSlot[] Slots = Array.Empty<FWeaponSlot>();

        private GameObject CurrentInstance;
        private GameObject OffHandInstance;
        private Transform MuzzleMarker;

        public int CurrentSlot { get; private set; } = -1;
        public int SlotCount => Slots != null ? Slots.Length : 0;
        public FWeaponSlot Current => CurrentSlot >= 0 && CurrentSlot < SlotCount ? Slots[CurrentSlot] : null;
        /// <summary>[2026-10-30 추가] 장착한 무기 프리팹의 정의 컴포넌트. 컨트롤러가 여기서 전략을 받는다 (DEC-014). 없으면 null.</summary>
        public WeaponDefinition CurrentDefinition { get; private set; }
        public EWeaponType CurrentType => CurrentDefinition != null ? CurrentDefinition.Type : EWeaponType.Melee;
        public Transform MuzzleOrigin => MuzzleMarker != null ? MuzzleMarker : HandSocket;

        public event Action<int> Equipped;

        // [2026-11-04 추가] 슬롯 ↔ 아이템 매핑 조회 (장착 검증·인벤토리 UI가 쓴다)
        public ProjectEXO.Combat.Data.ItemData GetSlotItem(int Index)
        {
            return Index >= 0 && Index < SlotCount && Slots[Index] != null ? Slots[Index].Item : null;
        }

        public bool TryGetSlotForItem(int ItemId, out int Index)
        {
            for (int I = 0; I < SlotCount; I++)
            {
                ProjectEXO.Combat.Data.ItemData SlotItem = Slots[I] != null ? Slots[I].Item : null;
                if (SlotItem != null && SlotItem.Id == ItemId)
                {
                    Index = I;
                    return true;
                }
            }

            Index = -1;
            return false;
        }

        public void Configure(Transform InHandSocket, Transform InForeArm, WeaponTrace InWeapon, FWeaponSlot[] InSlots)
        {
            HandSocket = InHandSocket;
            ForeArmReference = InForeArm;
            Weapon = InWeapon;
            Slots = InSlots ?? Array.Empty<FWeaponSlot>();
        }

        public bool Equip(int Index)
        {
            if (Index < 0 || Index >= SlotCount || HandSocket == null)
            {
                return false;
            }

            if (CurrentInstance != null)
            {
                Destroy(CurrentInstance);
                CurrentInstance = null;
                MuzzleMarker = null;
                CurrentDefinition = null;
            }

            if (OffHandInstance != null)
            {
                Destroy(OffHandInstance);
                OffHandInstance = null;
            }

            FWeaponSlot Slot = Slots[Index];
            CurrentSlot = Index;

            Transform BladeBase = null;
            Transform BladeTip = null;
            if (Slot.Prefab != null)
            {
                CurrentInstance = Instantiate(Slot.Prefab, HandSocket);
                CurrentInstance.name = Slot.Prefab.name;
                // [2026-10-30 추가] 무기 정의(전략·수치)는 프리팹에서 가져온다 (DEC-014)
                CurrentDefinition = CurrentInstance.GetComponent<WeaponDefinition>();
                if (CurrentDefinition == null)
                {
                    Debug.LogError($"[PlayerEquipment] '{Slot.Prefab.name}'에 WeaponDefinition이 없습니다. 공격이 비활성화됩니다.", this);
                }

                // [2026-11-03 변경] 손 정렬은 왼손과 같은 코드를 쓰도록 Mount로 뺐다
                Mount(CurrentInstance.transform, HandSocket, ForeArmReference, Slot.HandLocalBladeAxis, Slot.LocalPositionOffset, Slot.LocalEulerOffset);

                foreach (Transform Child in CurrentInstance.GetComponentsInChildren<Transform>(true))
                {
                    if (Child.name == "BladeBase") BladeBase = Child;
                    else if (Child.name == "BladeTip") BladeTip = Child;
                    else if (Child.name == "Muzzle") MuzzleMarker = Child;
                }
            }

            // [2026-11-03 추가] 왼손 무기 (쌍검)
            Transform OffHandBase = null;
            Transform OffHandTip = null;
            GameObject OffHandPrefab = CurrentDefinition != null ? CurrentDefinition.OffHand : null;
            if (OffHandPrefab != null && OffHandSocket != null)
            {
                OffHandInstance = Instantiate(OffHandPrefab, OffHandSocket);
                OffHandInstance.name = OffHandPrefab.name;
                Mount(OffHandInstance.transform, OffHandSocket, OffHandForeArmReference, Slot.OffHandLocalBladeAxis, Slot.OffHandLocalPositionOffset, Slot.OffHandLocalEulerOffset);
                FindBladeMarkers(OffHandInstance.transform, out OffHandBase, out OffHandTip);
            }
            else if (OffHandPrefab != null)
            {
                Debug.LogError($"[PlayerEquipment] '{OffHandPrefab.name}' 왼손 무기를 붙일 OffHandSocket이 비어 있습니다.", this);
            }

            if (Weapon != null)
            {
                Weapon.ConfigureBlade(BladeBase != null ? BladeBase : HandSocket, BladeTip, Slot.BladeRadius);
                Weapon.ConfigureOffHandBlade(OffHandBase, OffHandTip);
            }

            Equipped?.Invoke(Index);
            return true;
        }

        /// <summary>
        /// 칼날(+Y)을 손이 뻗은 방향에 맞춘다. 이후에는 손 본의 자식이라 애니메이션을 그대로 따른다.
        /// 슬롯이 손 로컬 축을 지정하면 그 축을, 아니면 (손 − 팔뚝) 방향을 쓴다.
        /// </summary>
        private static void Mount(Transform Instance, Transform Socket, Transform ForeArm, Vector3 HandLocalAxis, Vector3 PositionOffset, Vector3 EulerOffset)
        {
            if (HandLocalAxis.sqrMagnitude > 0.0001f)
            {
                // [2026-11-04 변경] 손 로컬 축이 있으면 회전 전체를 손 본 기준으로 고정한다. 이전에는 월드 기준 FromTo라 칼날 축 둘레 비틀림이
                // 장착 순간의 손 자세에 따라 달라졌다. 이제 EulerOffset(칼날 축 둘레 비틀림)이 자세와 무관하게 같은 결과를 낸다.
                Instance.rotation = Socket.rotation * Quaternion.FromToRotation(Vector3.up, HandLocalAxis.normalized) * Quaternion.Euler(EulerOffset);
            }
            else
            {
                Vector3 Along = ForeArm != null ? Socket.position - ForeArm.position : Socket.forward;
                if (Along.sqrMagnitude < 0.0001f)
                {
                    Along = Socket.forward;
                }

                Instance.rotation = Quaternion.FromToRotation(Vector3.up, Along.normalized) * Quaternion.Euler(EulerOffset);
            }

            Instance.position = Socket.position + Instance.rotation * PositionOffset;
            // 모델 루트가 확대(1.75배)돼 있어도 무기 프리팹은 미터 단위 그대로 보이게 부모 스케일을 상쇄한다
            Vector3 ParentScale = Socket.lossyScale;
            Instance.localScale = new Vector3(
                ParentScale.x != 0f ? 1f / ParentScale.x : 1f,
                ParentScale.y != 0f ? 1f / ParentScale.y : 1f,
                ParentScale.z != 0f ? 1f / ParentScale.z : 1f);
        }

        private static void FindBladeMarkers(Transform Root, out Transform BladeBase, out Transform BladeTip)
        {
            BladeBase = null;
            BladeTip = null;
            foreach (Transform Child in Root.GetComponentsInChildren<Transform>(true))
            {
                if (Child.name == "BladeBase") BladeBase = Child;
                else if (Child.name == "BladeTip") BladeTip = Child;
            }
        }
    }
}
