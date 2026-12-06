using ProjectEXO.Gameplay;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectEXO.Networking
{
    public struct FScriptedRunOrder : INetworkSerializable
    {
        public bool bTeleport;
        public Vector3 From;
        public Vector3 Target;
        public Quaternion Facing;
        public float Seconds;
        public float ArriveRadius;
        public float TurnDegreesPerSecond;

        public void NetworkSerialize<T>(BufferSerializer<T> Serializer) where T : IReaderWriter
        {
            Serializer.SerializeValue(ref bTeleport);
            if (bTeleport) Serializer.SerializeValue(ref From);
            Serializer.SerializeValue(ref Target);
            Serializer.SerializeValue(ref Facing);
            Serializer.SerializeValue(ref Seconds);
            Serializer.SerializeValue(ref ArriveRadius);
            Serializer.SerializeValue(ref TurnDegreesPerSecond);
        }
    }

    // 컷씬 조작 잠금 중 호스트가 시킨 곳까지 소유자가 스스로 달린다 — 이동 권한은 그대로 소유자에게 있다
    public sealed partial class NetworkPlayer
    {
        private const int MaxRunCorners = 16;
        private const float RunNavSampleRadius = 2f;

        private readonly Vector3[] RunCorners = new Vector3[MaxRunCorners];
        private NavMeshPath RunPath;
        private FScriptedRunOrder RunOrder;
        private int RunCornerCount;
        private int RunCornerIndex;
        private float RunEndsAt;
        private bool bRunActive;
        private bool bRunArrived;

        public bool bServerIsDown => Health.Value <= 0f;
        public bool bScriptedRunning => bRunActive;

        public void ServerRunTo(Vector3 Target, Quaternion Facing, float Seconds, float ArriveRadius, float TurnDegreesPerSecond)
        {
            if (!IsServer || bServerIsDown) return;
            ScriptedRunOwnerRpc(new FScriptedRunOrder
            {
                Target = Target,
                Facing = Facing,
                Seconds = Seconds,
                ArriveRadius = ArriveRadius,
                TurnDegreesPerSecond = TurnDegreesPerSecond,
            });
        }

        // 쓰러진 플레이어는 달리지 않고 도착 지점으로 바로 옮긴다
        public void ServerTeleportAndRun(Vector3 From, Vector3 Target, Quaternion Facing, float Seconds, float ArriveRadius, float TurnDegreesPerSecond)
        {
            if (!IsServer) return;
            if (bServerIsDown)
            {
                ServerTeleportKeepState(Target, Facing);
                return;
            }

            RespawnPosition.Value = Target;
            ScriptedRunOwnerRpc(new FScriptedRunOrder
            {
                bTeleport = true,
                From = From,
                Target = Target,
                Facing = Facing,
                Seconds = Seconds,
                ArriveRadius = ArriveRadius,
                TurnDegreesPerSecond = TurnDegreesPerSecond,
            });
        }

        [Rpc(SendTo.Owner)]
        private void ScriptedRunOwnerRpc(FScriptedRunOrder Order)
        {
            if (Order.bTeleport)
            {
                Vector3 Ahead = Order.Target - Order.From;
                Ahead.y = 0f;
                if (Ahead.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(Ahead.normalized, Vector3.up);
                TeleportLocal(Order.From);
                SnapCameraYaw(Order.Facing);
            }

            if (Combat.LockOn != null) Combat.LockOn.Clear(); // 잠금 대상이 있으면 옆걸음으로 달린다
            RunOrder = Order;
            RunEndsAt = Time.time + Mathf.Max(0f, Order.Seconds);
            bRunActive = true;
            bRunArrived = false;
            BuildRunCorners(transform.position, Order.Target);
        }

        private void BuildRunCorners(Vector3 From, Vector3 Target)
        {
            if (RunPath == null) RunPath = new NavMeshPath();
            RunCornerCount = 0;
            RunCornerIndex = 0;
            if (NavMesh.SamplePosition(From, out NavMeshHit FromHit, RunNavSampleRadius, NavMesh.AllAreas)
                && NavMesh.SamplePosition(Target, out NavMeshHit TargetHit, RunNavSampleRadius, NavMesh.AllAreas)
                && NavMesh.CalculatePath(FromHit.position, TargetHit.position, NavMesh.AllAreas, RunPath)
                && RunPath.status == NavMeshPathStatus.PathComplete)
            {
                RunCornerCount = RunPath.GetCornersNonAlloc(RunCorners);
                RunCornerIndex = RunCornerCount > 1 ? 1 : 0;
                RunCorners[RunCornerCount - 1] = Target;
                return;
            }

            RunCorners[0] = Target; // 길이 없으면 곧장 달린다
            RunCornerCount = 1;
        }

        private void ApplyScriptedRun(ref FCombatInput Input)
        {
            if (!bRunActive)
            {
                return;
            }

            if (!GameplayInputLock.bLocked || Time.time >= RunEndsAt || Combat.bIsDead)
            {
                bRunActive = false;
                return;
            }

            if (!bRunArrived)
            {
                Vector3 Position = transform.position;
                float RadiusSq = RunOrder.ArriveRadius * RunOrder.ArriveRadius;
                while (RunCornerIndex < RunCornerCount && PlanarDistanceSq(RunCorners[RunCornerIndex], Position) <= RadiusSq)
                {
                    RunCornerIndex++;
                }

                if (RunCornerIndex >= RunCornerCount)
                {
                    bRunArrived = true;
                    SnapCameraYaw(RunOrder.Facing);
                }
                else
                {
                    Vector3 Direction = RunCorners[RunCornerIndex] - Position;
                    Direction.y = 0f;
                    Vector3 Local = Quaternion.Euler(0f, -Input.CameraYawDegrees, 0f) * Direction.normalized;
                    Input.Move = new Vector2(Local.x, Local.z);
                    return;
                }
            }

            transform.rotation = Quaternion.RotateTowards(transform.rotation, RunOrder.Facing, RunOrder.TurnDegreesPerSecond * Time.deltaTime);
        }

        private void SnapCameraYaw(Quaternion Facing)
        {
            if (FollowCamera != null) FollowCamera.SnapYaw(Facing.eulerAngles.y);
        }

        private static float PlanarDistanceSq(Vector3 A, Vector3 B)
        {
            float X = A.x - B.x;
            float Z = A.z - B.z;
            return X * X + Z * Z;
        }
    }
}
