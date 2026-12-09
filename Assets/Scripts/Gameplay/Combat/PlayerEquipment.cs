using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public enum EWeaponMountHand : byte
    {
        Right,
        Left,
    }

    [Serializable]
    public sealed class FWeaponSlot
    {
        public string Name = "Sword";
        public GameObject Prefab;
        // 활이 시위를 당기는 오른손에 붙어 당길 때 돌아가던 문제. 아래 오프셋·축은 이 손 기준이다.
        [Tooltip("주 무기를 붙일 손. 아래 LocalPositionOffset·LocalEulerOffset·HandLocalBladeAxis는 이 손 본 기준이다.")]
        public EWeaponMountHand MainHand = EWeaponMountHand.Right;
        public Vector3 LocalPositionOffset;
        public Vector3 LocalEulerOffset;
        public float BladeRadius = 0.2f;
        public Vector3 HandLocalBladeAxis;

        // 왼손 무기(쌍검) 장착 보정 (DEC-026). 왼손 프리팹은 무기 정의(WeaponDefinition.OffHand)가 정한다.
        public Vector3 OffHandLocalPositionOffset;
        public Vector3 OffHandLocalEulerOffset;
        public Vector3 OffHandLocalBladeAxis;
        // 이 슬롯이 어떤 아이템(DA_Item_*)의 무기인지. 공유 인벤토리 보유 여부 = 장착 가능 여부 (DESIGN-GAMEPLAY-INV-001 §5).
        // 아이템 → 무기 방향 참조는 Combat.Data가 Gameplay를 볼 수 없어서 슬롯 쪽이 아이템을 가리킨다.
        public ProjectEXO.Combat.Data.ItemData Item;
    }

    public sealed class PlayerEquipment : MonoBehaviour
    {
        [SerializeField] private Transform HandSocket;
        [SerializeField] private Transform ForeArmReference;
        // 왼손 소켓 (HumanBodyBones.LeftHand / LeftLowerArm). 비어 있으면 왼손 무기를 붙이지 않는다.
        [SerializeField] private Transform OffHandSocket;
        [SerializeField] private Transform OffHandForeArmReference;
        [SerializeField] private WeaponTrace Weapon;
        [SerializeField] private FWeaponSlot[] Slots = Array.Empty<FWeaponSlot>();
        // 무기 본을 붙일 인체 본을 찾는 Animator (비우면 자식에서 찾는다)
        [SerializeField] private Animator BoneSource;

        private GameObject CurrentInstance;
        // 장착 때 인체 본 아래로 옮긴 무기 본 (해제 때 함께 지운다)
        private readonly System.Collections.Generic.List<Transform> DetachedBones = new System.Collections.Generic.List<Transform>(4);
        private GameObject OffHandInstance;
        private Transform MuzzleMarker;

        public int CurrentSlot { get; private set; } = -1;
        public int SlotCount => Slots != null ? Slots.Length : 0;
        public FWeaponSlot Current => CurrentSlot >= 0 && CurrentSlot < SlotCount ? Slots[CurrentSlot] : null;
        public WeaponDefinition CurrentDefinition { get; private set; }
        public EWeaponType CurrentType => CurrentDefinition != null ? CurrentDefinition.Type : EWeaponType.Melee;
        public Transform MuzzleOrigin => MuzzleMarker != null ? MuzzleMarker : (ActiveMainSocket != null ? ActiveMainSocket : HandSocket);
        public Transform ActiveMainSocket { get; private set; }

        public event Action<int> Equipped;

        // 슬롯 ↔ 아이템 매핑 조회 (장착 검증·인벤토리 UI가 쓴다)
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

            // 옮겨 붙인 무기 본도 지운다. 같은 프레임에 새 본이 같은 경로로 붙으므로 먼저 떼어 내 이름 충돌(바인딩 혼선)을 막는다.
            for (int I = 0; I < DetachedBones.Count; I++)
            {
                if (DetachedBones[I] != null)
                {
                    DetachedBones[I].SetParent(null, false);
                    Destroy(DetachedBones[I].gameObject);
                }
            }

            DetachedBones.Clear();

            if (CurrentInstance != null)
            {
                CurrentInstance.transform.SetParent(null, false);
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

            // 슬롯이 정한 손에 주 무기를 붙인다. 왼손 소켓이 없으면 오른손으로 대신하고 알린다.
            bool bMainLeft = Slot.MainHand == EWeaponMountHand.Left;
            if (bMainLeft && OffHandSocket == null)
            {
                Debug.LogError($"[PlayerEquipment] '{Slot.Name}' 슬롯은 왼손 장착인데 OffHandSocket이 비어 있어 오른손에 붙입니다.", this);
                bMainLeft = false;
            }

            Transform MainSocket = bMainLeft ? OffHandSocket : HandSocket;
            Transform MainForeArm = bMainLeft ? OffHandForeArmReference : ForeArmReference;
            ActiveMainSocket = MainSocket;

            Transform BladeBase = null;
            Transform BladeTip = null;
            if (Slot.Prefab != null)
            {
                CurrentInstance = Instantiate(Slot.Prefab, MainSocket);
                CurrentInstance.name = Slot.Prefab.name;
                // 무기 정의(전략·수치)는 프리팹에서 가져온다 (DEC-014)
                CurrentDefinition = CurrentInstance.GetComponent<WeaponDefinition>();
                if (CurrentDefinition == null)
                {
                    Debug.LogError($"[PlayerEquipment] '{Slot.Prefab.name}'에 WeaponDefinition이 없습니다. 공격이 비활성화됩니다.", this);
                }

                // 손 정렬은 왼손과 같은 코드를 쓰도록 Mount로 뺐다
                Mount(CurrentInstance.transform, MainSocket, MainForeArm, Slot.HandLocalBladeAxis, Slot.LocalPositionOffset, Slot.LocalEulerOffset);

                foreach (Transform Child in CurrentInstance.GetComponentsInChildren<Transform>(true))
                {
                    if (Child.name == "BladeBase") BladeBase = Child;
                    else if (Child.name == "BladeTip") BladeTip = Child;
                    else if (Child.name == "Muzzle") MuzzleMarker = Child;
                }

                AttachAnimatedBones(CurrentDefinition);
            }

            // 왼손 무기 (쌍검)
            Transform OffHandBase = null;
            Transform OffHandTip = null;
            GameObject OffHandPrefab = CurrentDefinition != null ? CurrentDefinition.OffHand : null;
            if (OffHandPrefab != null && bMainLeft)
            {
                // 주 무기가 왼손이면 왼손 무기를 붙일 곳이 없다 (지금 그런 무기는 없음)
                Debug.LogError($"[PlayerEquipment] '{Slot.Name}' 슬롯은 왼손 장착이라 왼손 무기 '{OffHandPrefab.name}'를 붙이지 않습니다.", this);
            }
            else if (OffHandPrefab != null && OffHandSocket != null)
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
                Weapon.ConfigureBlade(BladeBase != null ? BladeBase : MainSocket, BladeTip, Slot.BladeRadius);
                Weapon.ConfigureOffHandBlade(OffHandBase, OffHandTip);
            }

            Equipped?.Invoke(Index);
            return true;
        }

        private void AttachAnimatedBones(WeaponDefinition Definition)
        {
            if (Definition == null || !Definition.bHasAnimatedBones)
            {
                return;
            }

            if (BoneSource == null)
            {
                BoneSource = GetComponentInChildren<Animator>();
            }

            foreach (FAnimatedWeaponBone Entry in Definition.AnimatedWeaponBones)
            {
                Transform Parent = BoneSource != null && BoneSource.isHuman ? BoneSource.GetBoneTransform(Entry.Parent) : null;
                if (Entry.Bone == null || Parent == null)
                {
                    Debug.LogError($"[PlayerEquipment] '{Definition.name}' 무기 본({(Entry.Bone != null ? Entry.Bone.name : "null")})을 붙일 인체 본 {Entry.Parent}을 찾지 못했습니다.", this);
                    continue;
                }

                Entry.Bone.SetParent(Parent, false);
                if (Entry.bUseLocalPose)
                {
                    Entry.Bone.localPosition = Entry.LocalPosition;
                    Entry.Bone.localRotation = Quaternion.Euler(Entry.LocalEulerAngles);
                }

                DetachedBones.Add(Entry.Bone);
            }
        }

        private static void Mount(Transform Instance, Transform Socket, Transform ForeArm, Vector3 HandLocalAxis, Vector3 PositionOffset, Vector3 EulerOffset)
        {
            if (HandLocalAxis.sqrMagnitude > 0.0001f)
            {
                // 손 로컬 축이 있으면 회전 전체를 손 본 기준으로 고정한다. 이전에는 월드 기준 FromTo라 칼날 축 둘레 비틀림이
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
