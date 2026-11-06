using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-07 추가] DEC-048: 해석적 2본 IK (어깨-팔꿈치-손목). 애니메이션 평가 뒤(LateUpdate)에 본 회전을 덮어쓴다.
    /// 팔꿈치가 굽는 방향은 현재(클립) 팔꿈치 쪽을 유지하고, 손 회전은 클립 값을 그대로 둔다.
    /// 위치 계산(<see cref="SolvePositions"/>)은 Transform 없이 테스트할 수 있게 나눴다.
    /// </summary>
    public static class TwoBoneIK
    {
        private const float Epsilon = 1e-5f;

        /// <summary>
        /// 뿌리 A, 중간 B, 끝 C의 길이를 유지한 채 끝이 Target에 오도록 새 B·C 위치를 구한다.
        /// 닿지 않으면 팔을 (거의) 편 채 Target 쪽으로 향하고, 너무 가까우면 최소 거리로 접는다.
        /// </summary>
        public static void SolvePositions(Vector3 A, Vector3 B, Vector3 C, Vector3 Target, Vector3 PoleHint, out Vector3 NewB, out Vector3 NewC)
        {
            float LengthAB = (B - A).magnitude;
            float LengthBC = (C - B).magnitude;
            Vector3 ToTarget = Target - A;
            float Distance = ToTarget.magnitude;
            Vector3 Direction = Distance > Epsilon ? ToTarget / Distance : (C - A).normalized;
            float MinReach = Mathf.Abs(LengthAB - LengthBC) + Epsilon;
            float MaxReach = LengthAB + LengthBC - Epsilon;
            Distance = Mathf.Clamp(Distance, MinReach, MaxReach);

            Vector3 Bend = Vector3.ProjectOnPlane(PoleHint - A, Direction);
            if (Bend.sqrMagnitude < Epsilon * Epsilon) Bend = Vector3.ProjectOnPlane(B - A, Direction);
            if (Bend.sqrMagnitude < Epsilon * Epsilon) Bend = Vector3.Cross(Direction, Mathf.Abs(Direction.y) < 0.9f ? Vector3.up : Vector3.right);
            Bend.Normalize();

            // 코사인 법칙으로 어깨에서 팔꿈치까지의 각
            float CosA = LengthAB > Epsilon ? (LengthAB * LengthAB + Distance * Distance - LengthBC * LengthBC) / (2f * LengthAB * Distance) : 1f;
            CosA = Mathf.Clamp(CosA, -1f, 1f);
            float SinA = Mathf.Sqrt(1f - CosA * CosA);
            NewB = A + Direction * (LengthAB * CosA) + Bend * (LengthAB * SinA);
            NewC = A + Direction * Distance;
        }

        /// <summary>
        /// Upper(어깨)·Lower(팔꿈치) 회전을 바꿔 End(손목)가 Target에 오게 한다. Weight 0이면 그대로, 1이면 목표까지.
        /// 손(End)의 월드 회전은 클립 값을 유지한다.
        /// </summary>
        public static void Solve(Transform Upper, Transform Lower, Transform End, Vector3 Target, float Weight)
        {
            if (Upper == null || Lower == null || End == null || Weight <= 0f)
            {
                return;
            }

            Quaternion EndRotation = End.rotation;
            Vector3 A = Upper.position;
            Vector3 B = Lower.position;
            Vector3 C = End.position;
            Vector3 Goal = Vector3.Lerp(C, Target, Mathf.Clamp01(Weight));
            SolvePositions(A, B, C, Goal, B, out Vector3 NewB, out Vector3 NewC);

            Upper.rotation = Quaternion.FromToRotation(B - A, NewB - A) * Upper.rotation;
            Vector3 LowerPosition = Lower.position;
            Lower.rotation = Quaternion.FromToRotation(End.position - LowerPosition, NewC - LowerPosition) * Lower.rotation;
            End.rotation = EndRotation;
        }
    }
}
