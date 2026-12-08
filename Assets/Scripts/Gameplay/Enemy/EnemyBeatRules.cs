using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public static class EnemyBeatRules
    {
        // 박(0, 1, 2 …)에 가장 깊이 앉고 박 사이에 선다. 좌우 실림은 2박에 한 번 왕복 — 들썩임 클립(build_bounce.py)과 같은 식.
        public static void Offsets(float Beats, out float Dip, out float Sway)
        {
            Dip = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * Beats), 1.5f);
            Sway = Mathf.Sin(Mathf.PI * Beats);
        }

        // 두 뼈 다리: 골반 쪽 관절(Root)과 발목 목표가 주어졌을 때 무릎 위치. 무릎은 지금 굽은 쪽(Hint)으로 계속 굽는다.
        public static Vector3 SolveKnee(Vector3 Root, Vector3 Target, Vector3 Hint, float UpperLength, float LowerLength)
        {
            Vector3 ToTarget = Target - Root;
            float Distance = Mathf.Clamp(ToTarget.magnitude, 1e-4f, UpperLength + LowerLength - 1e-4f);
            Vector3 Direction = ToTarget.sqrMagnitude > 1e-8f ? ToTarget.normalized : Vector3.down;
            float Along = (UpperLength * UpperLength - LowerLength * LowerLength + Distance * Distance) / (2f * Distance);
            float Out = Mathf.Sqrt(Mathf.Max(0f, UpperLength * UpperLength - Along * Along));
            Vector3 Bend = Vector3.ProjectOnPlane(Hint - Root, Direction);
            if (Bend.sqrMagnitude < 1e-8f)
            {
                Bend = Vector3.ProjectOnPlane(Vector3.forward, Direction);
            }

            return Root + Direction * Along + Bend.normalized * Out;
        }
    }
}
