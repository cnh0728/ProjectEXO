using UnityEngine;
using UnityEngine.AI;

namespace ProjectEXO.Networking
{
    public sealed partial class NetworkEnemy
    {
        private const int RescueDirections = 8;
        private const float RescueNavSampleRadius = 2f;

        private float TutorialStuckSince;

        private void ServerRescueStuckTutorialMob(float Now)
        {
            // 플레이어가 계속 때려 경직된 것은 막힌 것이 아니다
            if (Brain.IsStunned(Now) || Playback.bIsPlaying)
            {
                TutorialStuckSince = Mathf.Max(TutorialStuckSince, Now - TutorialCue.Interval);
                return;
            }

            if (Now - TutorialStuckSince < TutorialData.MobStuckSeconds)
            {
                return;
            }

            TutorialStuckSince = Now;
            Vector3 ToPlayer = TutorialPlayer.position - transform.position;
            float Angle = Vector3.Angle(transform.forward, new Vector3(ToPlayer.x, 0f, ToPlayer.z));
            bool bFound = TryFindOpenSpot(TutorialPlayer.position, TutorialPlayer.forward, TutorialCue.Distance, out Vector3 Spot);
            Debug.LogWarning($"[NetworkEnemy] {name}: 튜토리얼 금군이 {TutorialData.MobStuckSeconds:F0}초 동안 공격하지 못함 (거리 {ToPlayer.magnitude:F1}m, 높이 차 {ToPlayer.y:F1}m, 각도 {Angle:F0}°, 상태 {Brain.Mob.State}) → {(bFound ? $"플레이어 앞 {Spot}로 옮김" : "옮길 자리 없음")}", this);
            if (!bFound)
            {
                return;
            }

            Vector3 Face = TutorialPlayer.position - Spot;
            Face.y = 0f;
            ServerTeleportBoss(Spot, Face.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(Face, Vector3.up) : transform.rotation);
        }

        // 앞쪽부터 돌아가며 벽·낭떠러지 없이 걸어갈 수 있는 자리를 찾고, 없으면 가장 멀리 트인 쪽을 쓴다
        public static bool TryFindOpenSpot(Vector3 Center, Vector3 Forward, float Distance, out Vector3 Spot)
        {
            Spot = Center;
            if (!NavMesh.SamplePosition(Center, out NavMeshHit From, RescueNavSampleRadius, NavMesh.AllAreas))
            {
                return false;
            }

            Forward.y = 0f;
            if (Forward.sqrMagnitude < 0.0001f) Forward = Vector3.forward;
            float Best = 0f;
            for (int I = 0; I < RescueDirections; I++)
            {
                Vector3 Direction = Quaternion.Euler(0f, 360f / RescueDirections * I, 0f) * Forward.normalized;
                bool bBlocked = NavMesh.Raycast(From.position, From.position + Direction * Distance, out NavMeshHit To, NavMesh.AllAreas);
                float Reach = bBlocked ? To.distance : Distance;
                if (Reach <= Best)
                {
                    continue;
                }

                Best = Reach;
                Spot = To.position;
                if (!bBlocked)
                {
                    return true;
                }
            }

            return Best > 1f;
        }
    }
}
