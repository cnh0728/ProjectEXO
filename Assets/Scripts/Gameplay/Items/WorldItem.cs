using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>월드에 놓인 아이템의 정의. 수치는 [임시]. Phase C에서 ScriptableObject(DA_)로 옮긴다.</summary>
    [Serializable]
    public sealed class FItemDefinition
    {
        public string Name = "Item";
        public EItemKind Kind = EItemKind.Currency;
        /// <summary>재화: 수량. 소모품: 개수. 장비: 해금할 무기 슬롯 인덱스.</summary>
        public int Amount = 1;
        /// <summary>소모품이 회복하는 HP [임시].</summary>
        public float HealAmount = 40f;
    }

    /// <summary>
    /// [2026-10-30 추가] 월드 아이템 (DEC-011). 네트워크를 모른다. 줍기 반경과 자동 흡수 여부만 가진다.
    /// 재화(<see cref="EItemKind.Currency"/>)는 <see cref="AbsorbRadius"/> 안에 들어오면 자동 흡수, 나머지는 <see cref="PickupRadius"/> 안에서 E.
    /// 활성 목록은 정적 레지스트리로 관리해 플레이어가 매 프레임 FindObjects 없이 근처 아이템을 찾는다.
    /// </summary>
    public sealed class WorldItem : MonoBehaviour
    {
        public static readonly List<WorldItem> Registry = new List<WorldItem>(16);

        [SerializeField] private FItemDefinition Definition = new FItemDefinition();
        [Header("반경 [임시]")]
        [SerializeField] private float PickupRadius = 2.0f;
        [SerializeField] private float AbsorbRadius = 1.5f;
        [SerializeField] private float BobAmplitude = 0.08f;
        [SerializeField] private float SpinDegreesPerSecond = 60f;

        private Vector3 BasePosition;

        public FItemDefinition Item => Definition;
        public bool bAutoAbsorb => Definition.Kind == EItemKind.Currency;
        public float InteractRadius => bAutoAbsorb ? AbsorbRadius : PickupRadius;

        private void Awake()
        {
            BasePosition = transform.position;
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
