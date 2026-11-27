using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed class WorldItem : MonoBehaviour
    {
        public static readonly List<WorldItem> Registry = new List<WorldItem>(16);

        [Tooltip("이 월드 아이템이 가리키는 아이템 정의 (DA_Item_*).")]
        [SerializeField] private ItemData ItemAsset;
        [Tooltip("줍을 때 공유 인벤토리에 더할 수량. 엽전: 금액, 회복약: 개수, 무기: 1.")]
        [SerializeField] private int Amount = 1;
        [Header("반경 [임시]")]
        [SerializeField] private float PickupRadius = 2.0f;
        [SerializeField] private float AbsorbRadius = 1.5f;
        [SerializeField] private float BobAmplitude = 0.08f;
        [SerializeField] private float SpinDegreesPerSecond = 60f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Vector3 BasePosition;

        public ItemData Item => ItemAsset;
        public int PickupAmount => Amount < 1 ? 1 : Amount;
        public string DisplayName => ItemAsset != null ? ItemAsset.DisplayName : "(아이템 없음)";
        public bool bAutoAbsorb => ItemAsset != null && ItemAsset.Kind == EItemKind.Currency;
        public float InteractRadius => bAutoAbsorb ? AbsorbRadius : PickupRadius;

        private float PickupBlockedUntil;

        public void SetAmount(int InAmount)
        {
            Amount = InAmount < 1 ? 1 : InAmount;
        }

        public void RefreshBasePosition()
        {
            BasePosition = transform.position;
        }

        public void BlockPickupUntil(float Until)
        {
            PickupBlockedUntil = Until;
        }

        public bool CanBePickedUp(float Now)
        {
            return Now >= PickupBlockedUntil;
        }

        private void Awake()
        {
            BasePosition = transform.position;
            if (ItemAsset == null)
            {
                Debug.LogError($"[WorldItem] '{name}'에 ItemData(DA_Item_*)가 연결돼 있지 않습니다. 줍을 수 없습니다.", this);
                return;
            }

            if (ItemAsset.bAccessory)
            {
                ApplyTint(ItemAsset.TintColor);
            }
        }

        private void ApplyTint(Color Tint)
        {
            MaterialPropertyBlock Block = new MaterialPropertyBlock();
            Block.SetColor(BaseColorId, Tint);
            foreach (Renderer Target in GetComponentsInChildren<Renderer>())
            {
                Target.SetPropertyBlock(Block);
            }
        }

        private void OnEnable()
        {
            if (!Registry.Contains(this))
            {
                Registry.Add(this);
            }
        }

        private void OnDisable()
        {
            Registry.Remove(this);
        }

        private void Update()
        {
            transform.position = BasePosition + Vector3.up * (Mathf.Sin(Time.time * 2f) * BobAmplitude);
            transform.Rotate(0f, SpinDegreesPerSecond * Time.deltaTime, 0f, Space.World);
        }

        public bool IsWithinInteractRadius(Vector3 Position)
        {
            Vector3 Delta = transform.position - Position;
            Delta.y = 0f;
            return Delta.sqrMagnitude <= InteractRadius * InteractRadius;
        }

        public static WorldItem FindNearestPickup(Vector3 Position)
        {
            WorldItem Best = null;
            float BestSqr = float.MaxValue;
            for (int I = 0; I < Registry.Count; I++)
            {
                WorldItem Candidate = Registry[I];
                if (Candidate == null || Candidate.bAutoAbsorb || !Candidate.IsWithinInteractRadius(Position))
                {
                    continue;
                }

                float Sqr = (Candidate.transform.position - Position).sqrMagnitude;
                if (Sqr < BestSqr)
                {
                    BestSqr = Sqr;
                    Best = Candidate;
                }
            }

            return Best;
        }
    }
}
