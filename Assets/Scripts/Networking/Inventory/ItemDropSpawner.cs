using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace ProjectEXO.Networking
{
    /// <summary>
    /// [2026-11-09 추가] 인벤토리 아이템 드롭의 호스트 쪽 위치 계산·스폰 (DESIGN-GAMEPLAY-INV-001 §22).
    /// 위치: 플레이어 앞 ForwardMin~ForwardMax + 랜덤 오프셋 → 플레이어~후보 사이 벽 검사(막히면 벽 앞) → 아래로 지면 레이캐스트 → 이미 놓인 월드 아이템과 겹치면 바깥으로 벌린다.
    /// 지면·벽 검사는 NetworkObject(플레이어·적·월드 아이템)를 무시하고 트리거도 무시한다 — 프로젝트의 모든 오브젝트가 Default 레이어라 레이어로는 구분되지 않는다.
    /// 수치는 전부 <see cref="FItemDropConfig"/>(DA_ItemDropRules). 호스트에서만 부른다. 레이캐스트는 정적 버퍼를 써서 할당이 없다.
    /// </summary>
    public static class ItemDropSpawner
    {
        private const int BufferSize = 12;
        private static readonly RaycastHit[] HitBuffer = new RaycastHit[BufferSize];

        /// <summary>플레이어 기준 드롭 위치를 계산한다. 항상 값을 돌려준다 (지면을 못 찾으면 플레이어 발밑).</summary>
        public static Vector3 ComputeDropPosition(Transform Player, FItemDropConfig Config)
        {
            Vector3 Origin = Player.position;
            Vector3 Forward = Player.forward;
            Forward.y = 0f;
            Forward = Forward.sqrMagnitude > 0.0001f ? Forward.normalized : Vector3.forward;

            float Distance = Random.Range(Config.ForwardMin, Mathf.Max(Config.ForwardMin, Config.ForwardMax));
            Vector2 Jitter = Random.insideUnitCircle * Config.RandomRadius;
            Vector3 Candidate = Origin + Forward * Distance + new Vector3(Jitter.x, 0f, Jitter.y);

            Candidate = PullInFrontOfWall(Origin, Candidate, Config);

            Vector3 Result = Vector3.zero;
            bool bFound = false;
            for (int Try = 0; Try <= Mathf.Max(0, Config.MaxSpreadTries); Try++)
            {
                Vector3 Spot = Try == 0 ? Candidate : SpreadOutward(Origin, Candidate, Try, Config);
                Spot = PullInFrontOfWall(Origin, Spot, Config);
                if (!TryFindGround(Spot, Config, out float GroundY))
                {
                    continue; // 허공: 다음 후보
                }

                Result = new Vector3(Spot.x, GroundY + Config.HeightAboveGround, Spot.z);
                bFound = true;
                if (!OverlapsWorldItem(Result, Config.OverlapRadius))
                {
                    return Result;
                }
            }

            if (bFound)
            {
                return Result; // 모든 후보가 겹쳤다: 마지막 지면 후보를 쓴다 (겹침보다 소실이 나쁘다)
            }

            // 지면을 못 찾았다: 플레이어 발밑 지면, 그것도 없으면 플레이어 위치
            if (TryFindGround(Origin, Config, out float UnderPlayerY))
            {
                return new Vector3(Origin.x, UnderPlayerY + Config.HeightAboveGround, Origin.z);
            }

            return Origin + Vector3.up * Config.HeightAboveGround;
        }

        /// <summary>드롭 프리팹을 스폰한다. 실패하면 null (프리팹·컴포넌트 누락, 네트워크 미시작).</summary>
        public static NetworkObject Spawn(ItemData Item, int Amount, Vector3 Position, FItemDropConfig Config, float Now)
        {
            if (Item == null || Item.DropPrefab == null)
            {
                return null;
            }

            GameObject Instance = Object.Instantiate(Item.DropPrefab, Position, Quaternion.identity);
            if (!Instance.TryGetComponent(out NetworkObject Spawned) || !Instance.TryGetComponent(out WorldItem World))
            {
                Debug.LogError($"[ItemDropSpawner] '{Item.DropPrefab.name}'에 NetworkObject 또는 WorldItem이 없습니다. 드롭을 취소합니다.", Item);
                Object.Destroy(Instance);
                return null;
            }

            if (World.Item != Item)
            {
                Debug.LogError($"[ItemDropSpawner] '{Item.DropPrefab.name}'의 ItemAsset이 '{Item.name}'과 다릅니다. 드롭을 취소합니다.", Item);
                Object.Destroy(Instance);
                return null;
            }

            World.SetAmount(Amount);
            World.BlockPickupUntil(Now + Config.PickupDelaySeconds);
            Spawned.Spawn(true);
            return Spawned;
        }

        private static Vector3 SpreadOutward(Vector3 Origin, Vector3 Candidate, int Try, FItemDropConfig Config)
        {
            Vector3 Away = Candidate - Origin;
            Away.y = 0f;
            Away = Away.sqrMagnitude > 0.0001f ? Away.normalized : Vector3.forward;
            // 시도마다 앞쪽으로 한 칸 더 벌리고 좌우로 번갈아 비킨다
            Vector3 Side = Vector3.Cross(Vector3.up, Away) * ((Try & 1) == 0 ? 1f : -1f);
            return Candidate + Away * (Config.SpreadStep * ((Try + 1) / 2)) + Side * (Config.SpreadStep * ((Try + 1) / 2));
        }

        /// <summary>플레이어 가슴 높이에서 후보까지 막는 것이 있으면 막힌 지점 앞(WallBackoff)으로 당긴다.</summary>
        private static Vector3 PullInFrontOfWall(Vector3 Origin, Vector3 Candidate, FItemDropConfig Config)
        {
            Vector3 Start = Origin + Vector3.up * Config.ObstacleRayHeight;
            Vector3 End = new Vector3(Candidate.x, Start.y, Candidate.z);
            Vector3 Delta = End - Start;
            float Length = Delta.magnitude;
            if (Length < 0.01f)
            {
                return Candidate;
            }

            Vector3 Direction = Delta / Length;
            if (!TryNearestSolidHit(Start, Direction, Length, Config.ObstacleMask, out RaycastHit Hit))
            {
                return Candidate;
            }

            float Safe = Mathf.Max(0f, Hit.distance - Config.WallBackoff);
            Vector3 Pulled = Start + Direction * Safe;
            return new Vector3(Pulled.x, Candidate.y, Pulled.z);
        }

        private static bool TryFindGround(Vector3 Spot, FItemDropConfig Config, out float GroundY)
        {
            Vector3 Start = Spot + Vector3.up * Config.GroundProbeUp;
            if (TryNearestSolidHit(Start, Vector3.down, Config.GroundProbeUp + Config.GroundProbeDown, Config.GroundMask, out RaycastHit Hit))
            {
                GroundY = Hit.point.y;
                return true;
            }

            GroundY = 0f;
            return false;
        }

        /// <summary>트리거와 NetworkObject(플레이어·적·월드 아이템)를 뺀 가장 가까운 충돌.</summary>
        private static bool TryNearestSolidHit(Vector3 Start, Vector3 Direction, float Length, LayerMask Mask, out RaycastHit Best)
        {
            int Count = Physics.RaycastNonAlloc(Start, Direction, HitBuffer, Length, Mask, QueryTriggerInteraction.Ignore);
            float BestDistance = float.MaxValue;
            Best = default;
            bool bFound = false;
            for (int I = 0; I < Count; I++)
            {
                RaycastHit Hit = HitBuffer[I];
                if (Hit.distance >= BestDistance || Hit.collider.GetComponentInParent<NetworkObject>() != null)
                {
                    continue;
                }

                BestDistance = Hit.distance;
                Best = Hit;
                bFound = true;
            }

            return bFound;
        }

        private static bool OverlapsWorldItem(Vector3 Position, float Radius)
        {
            float RadiusSqr = Radius * Radius;
            for (int I = 0; I < WorldItem.Registry.Count; I++)
            {
                WorldItem Other = WorldItem.Registry[I];
                if (Other == null)
                {
                    continue;
                }

                Vector3 Delta = Other.transform.position - Position;
                Delta.y = 0f;
                if (Delta.sqrMagnitude < RadiusSqr)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
