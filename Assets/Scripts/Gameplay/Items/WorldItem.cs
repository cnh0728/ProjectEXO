using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-10-30 추가] 월드 아이템 (DEC-011). 네트워크를 모른다. 줍기 반경과 자동 흡수 여부만 가진다.
    /// 재화(<see cref="EItemKind.Currency"/>)는 <see cref="AbsorbRadius"/> 안에 들어오면 자동 흡수, 나머지는 <see cref="PickupRadius"/> 안에서 E.
    /// 활성 목록은 정적 레지스트리로 관리해 플레이어가 매 프레임 FindObjects 없이 근처 아이템을 찾는다.
    /// [2026-11-04 변경] 인라인 FItemDefinition을 폐기하고 ItemData(DA_Item_*) 참조 + 수량으로 바꿨다 (DESIGN-GAMEPLAY-INV-001 §6).
    /// </summary>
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

        private Vector3 BasePosition;

        public ItemData Item => ItemAsset;
        public int PickupAmount => Amount < 1 ? 1 : Amount;
        public string DisplayName => ItemAsset != null ? ItemAsset.DisplayName : "(아이템 없음)";
        public bool bAutoAbsorb => ItemAsset != null && ItemAsset.Kind == EItemKind.Currency;
        public float InteractRadius => bAutoAbsorb ? AbsorbRadius : PickupRadius;

        private void Awake()
        {
            BasePosition = transform.position;
            if (ItemAsset == null)
            {
                Debug.LogError($"[WorldItem] '{name}'에 ItemData(DA_Item_*)가 연결돼 있지 않습니다. 줍을 수 없습니다.", this);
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
            // 눈에 띄게 떠서 돈다 (연출 전용)
            transform.position = BasePosition + Vector3.up * (Mathf.Sin(Time.time * 2f) * BobAmplitude);
            transform.Rotate(0f, SpinDegreesPerSecond * Time.deltaTime, 0f, Space.World);
        }

        public bool IsWithinInteractRadius(Vector3 Position)
        {
            Vector3 Delta = transform.position - Position;
            Delta.y = 0f;
            return Delta.sqrMagnitude <= InteractRadius * InteractRadius;
        }

        /// <summary>플레이어 근처의 줍기 가능(비자동) 아이템 중 가장 가까운 것. 없으면 null.</summary>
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
