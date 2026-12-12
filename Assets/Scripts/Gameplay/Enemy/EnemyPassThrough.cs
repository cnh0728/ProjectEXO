using System.Collections.Generic;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 돌진하는 적이 플레이어 몸에 막히거나 플레이어를 밀지 않게, 판정 창 동안만 서로의 이동 충돌을 끈다. 모든 피어에서 돈다.
    public sealed class EnemyPassThrough
    {
        private const float ExtraRadius = 3f;
        private static readonly Collider[] Buffer = new Collider[64];

        private readonly CharacterController Owner;
        private readonly List<CharacterController> Ignored = new List<CharacterController>(2);

        public EnemyPassThrough(CharacterController InOwner)
        {
            Owner = InOwner;
        }

        public void Begin(float TravelDistance)
        {
            End();
            if (Owner == null)
            {
                return;
            }

            int Count = Physics.OverlapSphereNonAlloc(Owner.transform.position, TravelDistance + ExtraRadius, Buffer, ~0, QueryTriggerInteraction.Ignore);
            for (int I = 0; I < Count; I++)
            {
                if (Buffer[I] is CharacterController Other && Other != Owner)
                {
                    Physics.IgnoreCollision(Owner, Other, true);
                    Ignored.Add(Other);
                }
            }
        }

        public void End()
        {
            for (int I = 0; I < Ignored.Count; I++)
            {
                if (Owner != null && Ignored[I] != null) Physics.IgnoreCollision(Owner, Ignored[I], false);
            }

            Ignored.Clear();
        }
    }
}
