using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-20 추가] 천처럼 움직이게 하는 Step 옵션 묶음 (한삼 "줄 → 천", 옷 세션 요청 B). <see cref="Off"/>면 기존 계산과 같다.
    /// 값은 <c>FSpringChainConfig</c>(데이터)에서 오고, Widths는 SpringChain이 지난 프레임 본 회전에서 계산한 질점별 천 폭 방향(월드)이다.
    /// </summary>
    public readonly struct FSpringClothParams
    {
        /// <summary>굽힘 제약 세기 (0 = 끔, 1 = 반복마다 포즈 거리로 완전히 맞춤).</summary>
        public readonly float BendStiffness;
        /// <summary>끝 질점 감쇠 배율 (1 = 끔). 질점 I의 감쇠 = Damping × Lerp(1, TipDampingScale, I/끝).</summary>
        public readonly float TipDampingScale;
        /// <summary>감쇠 기준 시간(초, 0 = 끔 → 서브스텝마다 Damping). 0보다 크면 "이 시간 동안 Damping만큼"으로 환산해 프레임 수와 무관하게 만든다.</summary>
        public readonly float DampingReferenceSeconds;
        /// <summary>천 면에 수직인 속도에만 더하는 감쇠 (0 = 끔). Widths가 있어야 동작한다.</summary>
        public readonly float NormalDamping;
        /// <summary>질점별 천 폭 방향(월드, 질점 I = 앞 질점 → I 구간). null이면 면 수직 저항을 끈다.</summary>
        public readonly Vector3[] Widths;
        /// <summary>[2026-11-20 추가] 몸 캡슐 충돌을 시작할 질점 번호 (1 = 기존, 뿌리 다음부터 전부). 3이면 질점 1·2는 충돌하지 않는다.</summary>
        public readonly int CollisionStartIndex;

        public FSpringClothParams(float BendStiffness, float TipDampingScale, float DampingReferenceSeconds, float NormalDamping, Vector3[] Widths,
            int CollisionStartIndex = 1)
        {
            this.BendStiffness = BendStiffness;
            this.TipDampingScale = TipDampingScale;
            this.DampingReferenceSeconds = DampingReferenceSeconds;
            this.NormalDamping = NormalDamping;
            this.Widths = Widths;
            this.CollisionStartIndex = Mathf.Max(1, CollisionStartIndex);
        }

        /// <summary>모든 천 옵션 끔 (기존 동작).</summary>
        public static readonly FSpringClothParams Off = new FSpringClothParams(0f, 1f, 0f, 0f, null);
    }

    /// <summary>
    /// [2026-11-20 추가] 본 체인 흔들림 계산 (SpringChain이 쓴다). 배열만 받아 계산하고 할당하지 않는다 —
    /// EditMode 테스트로 직접 검증한다. 질점 0은 체인 부모(머리·골반·손)에 붙은 뿌리라 움직이지 않는다.
    /// </summary>
    // [2026-11-20 변경] 이름 HairSpringSolver → SpringChainSolver (머리·치마·한삼 공용, 개발자 결정)
    public static class SpringChainSolver
    {
        /// <summary>점이 캡슐(원뿔형, 반지름 시작→끝 선형) 안에 있으면 가장 가까운 표면으로 밀어낸다.</summary>
        public static Vector3 PushOutOfCapsule(Vector3 Point, Vector3 Start, Vector3 End, float RadiusStart, float RadiusEnd)
        {
            Vector3 Axis = End - Start;
            float LengthSq = Axis.sqrMagnitude;
            float T = LengthSq < 1e-12f ? 0f : Mathf.Clamp01(Vector3.Dot(Point - Start, Axis) / LengthSq);
            Vector3 Center = Start + Axis * T;
            float Radius = Mathf.Lerp(RadiusStart, RadiusEnd, T);
            Vector3 Offset = Point - Center;
            float DistSq = Offset.sqrMagnitude;
            if (DistSq >= Radius * Radius) return Point;
            Vector3 Dir = DistSq > 1e-12f ? Offset / Mathf.Sqrt(DistSq) : Vector3.up;
            return Center + Dir * Radius;
        }

        /// <summary>
        /// 한 서브스텝. Pos·Prev는 질점 현재·이전 위치(계산 결과로 갱신), Target은 애니메이션 포즈 위치, Lengths[i]는 질점 i-1 → i 거리.
        /// 캡슐 배열은 앞쪽 CapsuleCount개만 쓴다.
        /// </summary>
        public static void Step(Vector3[] Pos, Vector3[] Prev, Vector3[] Target, float[] Lengths, int Count,
            float Stiffness, float Damping, Vector3 Gravity, float DeltaSeconds, int Iterations,
            Vector3[] CapsuleStart, Vector3[] CapsuleEnd, float[] CapsuleRadiusStart, float[] CapsuleRadiusEnd, int CapsuleCount)
        {
            Step(Pos, Prev, Target, Lengths, Count, Stiffness, Damping, Gravity, DeltaSeconds, Iterations,
                CapsuleStart, CapsuleEnd, CapsuleRadiusStart, CapsuleRadiusEnd, CapsuleCount, false);
        }

        /// <summary>
        /// [2026-11-20 추가] bCollideSegments가 켜지면 반복마다 질점 사이 선분도 캡슐 밖으로 민다 (<see cref="ResolveSegmentCapsules"/>).
        /// 마디 간격이 캡슐보다 긴 천(한삼)이 질점은 밖에 있는데 선분이 다리를 가로지르던 문제용.
        /// </summary>
        public static void Step(Vector3[] Pos, Vector3[] Prev, Vector3[] Target, float[] Lengths, int Count,
            float Stiffness, float Damping, Vector3 Gravity, float DeltaSeconds, int Iterations,
            Vector3[] CapsuleStart, Vector3[] CapsuleEnd, float[] CapsuleRadiusStart, float[] CapsuleRadiusEnd, int CapsuleCount,
            bool bCollideSegments)
        {
            Step(Pos, Prev, Target, Lengths, Count, Stiffness, Damping, Gravity, DeltaSeconds, Iterations,
                CapsuleStart, CapsuleEnd, CapsuleRadiusStart, CapsuleRadiusEnd, CapsuleCount, bCollideSegments, 0f);
        }

        /// <summary>
        /// [2026-11-20 추가] MaxSpeed(m/s, 0 = 끔)가 있으면 관성 이동량(감쇠 후 Pos − Prev)을 서브스텝당 MaxSpeed × DeltaSeconds로 자른다.
        /// Prev는 이번 위치로 갱신한 뒤 자른 이동만 더하므로 다음 서브스텝의 속도도 잘린 값으로 이어진다.
        /// 긴 천(한삼)이 채찍처럼 끝으로 갈수록 속도가 불어나는 것을 막는다 — 손이 끄는 이동(길이 제약)은 자르지 않는다.
        /// </summary>
        public static void Step(Vector3[] Pos, Vector3[] Prev, Vector3[] Target, float[] Lengths, int Count,
            float Stiffness, float Damping, Vector3 Gravity, float DeltaSeconds, int Iterations,
            Vector3[] CapsuleStart, Vector3[] CapsuleEnd, float[] CapsuleRadiusStart, float[] CapsuleRadiusEnd, int CapsuleCount,
            bool bCollideSegments, float MaxSpeed)
        {
            Step(Pos, Prev, Target, Lengths, Count, Stiffness, Damping, Gravity, DeltaSeconds, Iterations,
                CapsuleStart, CapsuleEnd, CapsuleRadiusStart, CapsuleRadiusEnd, CapsuleCount, bCollideSegments, MaxSpeed,
                FSpringClothParams.Off);
        }

        /// <summary>
        /// [2026-11-20 추가] 천 동작 옵션(<see cref="FSpringClothParams"/>)을 함께 받는 한 서브스텝. 모든 옵션이 꺼져 있으면
        /// (<see cref="FSpringClothParams.Off"/>) 위 오버로드와 같은 결과다.
        /// - 감쇠: 질점마다 Damping × Lerp(1, TipDampingScale, I/끝). DampingReferenceSeconds > 0이면 "그 시간 동안 Damping만큼 줄어든다"로 보고
        ///   유지율 = (1 − D)^(dt / 기준 시간) = exp(−k·dt), k = −ln(1 − D) / 기준 시간 — 서브스텝 길이(프레임 수)가 바뀌어도 같은 감쇠.
        /// - 면 수직 저항: Widths(질점별 천 폭 방향, 월드)가 있으면 면 법선 = 마디 방향 × 폭 방향, 속도의 법선 성분만 NormalDamping만큼 더 줄인다.
        /// - 굽힘: 반복마다 질점 I-2와 I 사이 거리를 애니메이션 포즈 거리 쪽으로 BendStiffness만큼 맞춘다(I-2가 뿌리면 I만 민다).
        /// </summary>
        public static void Step(Vector3[] Pos, Vector3[] Prev, Vector3[] Target, float[] Lengths, int Count,
            float Stiffness, float Damping, Vector3 Gravity, float DeltaSeconds, int Iterations,
            Vector3[] CapsuleStart, Vector3[] CapsuleEnd, float[] CapsuleRadiusStart, float[] CapsuleRadiusEnd, int CapsuleCount,
            bool bCollideSegments, float MaxSpeed, in FSpringClothParams Cloth)
        {
            Pos[0] = Target[0]; Prev[0] = Target[0];
            Vector3 GravityStep = Gravity * (DeltaSeconds * DeltaSeconds);
            float Keep = 1f - Damping;
            float MaxStep = MaxSpeed * DeltaSeconds; // [2026-11-20 추가] 속도 상한 (0 이하 = 끔)
            float MaxStepSq = MaxStep * MaxStep;
            // [2026-11-20 추가] 천 옵션. 모두 꺼져 있으면 기존 계산(Keep 하나)을 그대로 쓴다
            bool bTimeDamping = Cloth.DampingReferenceSeconds > 0f;
            bool bTipDamping = !Mathf.Approximately(Cloth.TipDampingScale, 1f);
            bool bNormalDrag = Cloth.NormalDamping > 0f && Cloth.Widths != null;
            float StepRatio = bTimeDamping ? DeltaSeconds / Cloth.DampingReferenceSeconds : 1f;
            if (bTimeDamping && !bTipDamping) Keep = Mathf.Pow(Mathf.Clamp01(1f - Damping), StepRatio);
            float KeepNormal = bNormalDrag ? Mathf.Pow(Mathf.Clamp01(1f - Cloth.NormalDamping), StepRatio) : 1f;
            float InvLast = Count > 1 ? 1f / (Count - 1) : 0f;
            for (int I = 1; I < Count; I++)
            {
                Vector3 Raw = Pos[I] - Prev[I];
                float KeepI = Keep;
                if (bTipDamping)
                {
                    // [2026-11-20 추가] 끝으로 갈수록 저항 증가 (손 쪽 = Damping, 끝 = Damping × TipDampingScale)
                    float DampingI = Mathf.Clamp01(Damping * Mathf.Lerp(1f, Cloth.TipDampingScale, I * InvLast));
                    KeepI = bTimeDamping ? Mathf.Pow(1f - DampingI, StepRatio) : 1f - DampingI;
                }
                Vector3 Velocity;
                if (bNormalDrag)
                {
                    // [2026-11-20 추가] 천 면에 수직인 속도만 더 줄인다 (공기가 넓은 면을 미는 저항). Prev[I-1]은 이번 적분 전 앞 질점 위치
                    Vector3 Normal = Vector3.Cross(Pos[I] - Prev[I - 1], Cloth.Widths[I]);
                    float NormalSq = Normal.sqrMagnitude;
                    if (NormalSq > 1e-12f)
                    {
                        Vector3 Across = Normal * (Vector3.Dot(Raw, Normal) / NormalSq);
                        Velocity = (Raw - Across) * KeepI + Across * (KeepI * KeepNormal);
                    }
                    else Velocity = Raw * KeepI;
                }
                else Velocity = Raw * KeepI;
                // [2026-11-20 추가] 한삼 채찍 증폭(끝 30~60 m/s) 억제 — 관성 이동만 자른다
                if (MaxStep > 0f)
                {
                    float SpeedSq = Velocity.sqrMagnitude;
                    if (SpeedSq > MaxStepSq) Velocity *= MaxStep / Mathf.Sqrt(SpeedSq);
                }
                Prev[I] = Pos[I];
                Pos[I] += Velocity + GravityStep + (Target[I] - Pos[I]) * Stiffness;
            }
            for (int It = 0; It < Iterations; It++)
            {
                // [2026-11-20 변경] 굽힘을 길이 제약 앞으로 옮김 — 가운데 질점을 옮겨 생긴 마디 길이 변화를 바로 뒤 길이 제약이 다시 맞춘다
                if (Cloth.BendStiffness > 0f) ApplyBend(Pos, Target, Count, Cloth.BendStiffness);
                for (int I = 1; I < Count; I++)
                {
                    Vector3 Delta = Pos[I] - Pos[I - 1];
                    float Dist = Delta.magnitude;
                    if (Dist > 1e-6f) Pos[I] = Pos[I - 1] + Delta * (Lengths[I] / Dist);
                    if (I < Cloth.CollisionStartIndex) continue; // [2026-11-20 추가] 뿌리 쪽 충돌 제외 (한삼 C 줄 뿌리가 치마 캡슐 안에서 시작)
                    for (int C = 0; C < CapsuleCount; C++)
                        Pos[I] = PushOutOfCapsule(Pos[I], CapsuleStart[C], CapsuleEnd[C], CapsuleRadiusStart[C], CapsuleRadiusEnd[C]);
                }
                // [2026-11-20 추가] 선분 충돌 (한삼). 길이 제약 뒤에 해서 다음 반복의 길이 제약이 늘어난 만큼을 다시 맞춘다
                // [2026-11-20 변경] Prev도 넘겨 선분 보정이 속도를 만들지 않게 한다 (정지 동작 들썩임 원인)
                if (bCollideSegments)
                    ResolveSegmentCapsules(Pos, Prev, Count, CapsuleStart, CapsuleEnd, CapsuleRadiusStart, CapsuleRadiusEnd, CapsuleCount,
                        Cloth.CollisionStartIndex); // [2026-11-20 변경] 뿌리 쪽 충돌 제외
            }
        }

        /// <summary>
        /// [2026-11-20 추가] 굽힘 제약. [2026-11-20 변경, 3차] 가운데 질점 I-1을 양 끝(I-2, I)의 중점 + 애니메이션 포즈의 휨(Target[I-1] − 포즈 중점)
        /// 쪽으로 Strength(0~1)만큼 당긴다. 양 끝은 움직이지 않는다. 포즈가 일자면(한삼) 꺾인 곳을 펴는 매끈하게 하기와 같다.
        /// 이전 방식(양 끝 I-2·I를 줄 방향으로 서로 밀기)은 앞 질점이 뿌리 쪽으로 밀려 이웃 마디를 누르고 길이 제약과 맞서
        /// 한삼이 말려 올라갔다(뿌리→끝 1.77 → 0.26m, Idle03 끝 13~15 m/s 떨림). 포즈의 휨은 월드 기준 오프셋이라 포즈와 많이 다르게 돌아간
        /// 휜 체인에는 근사다. 할당하지 않는다.
        /// </summary>
        public static void ApplyBend(Vector3[] Pos, Vector3[] Target, int Count, float Strength)
        {
            for (int I = 2; I < Count; I++)
            {
                Vector3 RestBow = Target[I - 1] - (Target[I - 2] + Target[I]) * 0.5f;
                Vector3 Wanted = (Pos[I - 2] + Pos[I]) * 0.5f + RestBow;
                Pos[I - 1] += (Wanted - Pos[I - 1]) * Strength;
            }
        }

        /// <summary>
        /// [2026-11-20 추가] 띠(여러 줄) 천의 폭 방향. 질점 I의 폭 = Next[I] − Before[I](이웃 줄의 같은 마디 위치 차이)를 단위 벡터로.
        /// 띠 끝 줄은 Before 또는 Next에 자기 줄을 넘기면 된다. 부호는 Out[I](지난 값)과 같은 쪽으로 맞춰 프레임마다 뒤집히지 않게 한다.
        /// 차이가 거의 0이면 그 질점은 지난 값을 둔다. 질점 0은 질점 1과 같게. 할당하지 않는다.
        /// </summary>
        public static void StripWidths(Vector3[] Before, Vector3[] Next, Vector3[] Out, int Count)
        {
            for (int I = 1; I < Count; I++)
            {
                Vector3 Across = Next[I] - Before[I];
                float LengthSq = Across.sqrMagnitude;
                if (LengthSq < 1e-10f) continue;
                Across /= Mathf.Sqrt(LengthSq);
                Out[I] = Vector3.Dot(Across, Out[I]) < 0f ? -Across : Across;
            }
            if (Count > 1) Out[0] = Out[1];
        }

        /// <summary>
        /// [2026-11-20 추가] 비틀림 이어 넘기기(parallel transport) 한 칸. 앞 본의 천 폭 방향 Width를 이번 본 방향 Dir에 수직인 면으로 투영해
        /// 이번 본의 폭 방향으로 쓴다. 투영이 거의 0이면(폭과 본이 나란함) Fallback(지난 프레임 값)을 같은 방식으로 투영해 쓴다.
        /// 성공하면 Width를 단위 벡터로 갱신하고 true. Dir도 0이 아니어야 한다.
        /// </summary>
        public static bool TransportWidth(Vector3 Dir, ref Vector3 Width, Vector3 Fallback)
        {
            float DirSq = Dir.sqrMagnitude;
            if (DirSq < 1e-12f) return false;
            Vector3 Axis = Dir / Mathf.Sqrt(DirSq);
            Vector3 Projected = Width - Axis * Vector3.Dot(Width, Axis);
            if (Projected.sqrMagnitude < 1e-6f) Projected = Fallback - Axis * Vector3.Dot(Fallback, Axis);
            if (Projected.sqrMagnitude < 1e-6f) return false;
            Width = Projected.normalized;
            return true;
        }

        /// <summary>
        /// [2026-11-20 추가] 질점 I-1 → I 선분이 캡슐(원뿔형)을 가로지르면, 선분에서 캡슐 축에 가장 가까운 점이 표면에 오도록
        /// 두 끝 질점을 그 점의 위치 비율만큼 나눠 민다. 질점 0(고정된 뿌리)은 움직이지 않고, 뿌리 바로 옆 접촉은
        /// 끝 질점 하나로 밀되 MaxRootLever배까지만 키운다 (뿌리가 캡슐 안에서 시작하면 풀 수 없으므로 튀지 않게 자른다).
        /// 할당하지 않는다.
        /// </summary>
        public static void ResolveSegmentCapsules(Vector3[] Pos, int Count,
            Vector3[] CapsuleStart, Vector3[] CapsuleEnd, float[] CapsuleRadiusStart, float[] CapsuleRadiusEnd, int CapsuleCount)
        {
            ResolveSegmentCapsules(Pos, null, Count, CapsuleStart, CapsuleEnd, CapsuleRadiusStart, CapsuleRadiusEnd, CapsuleCount);
        }

        /// <summary>
        /// [2026-11-20 추가] Prev가 있으면 질점을 민 만큼 Prev에도 똑같이 더한다(질점 0 제외). Verlet 속도 = Pos − Prev라서
        /// 위치 보정이 다음 프레임 속도로 남지 않는다 — 치마에 기댄 한삼을 매 프레임 밀어도 튀지 않게.
        /// </summary>
        public static void ResolveSegmentCapsules(Vector3[] Pos, Vector3[] Prev, int Count,
            Vector3[] CapsuleStart, Vector3[] CapsuleEnd, float[] CapsuleRadiusStart, float[] CapsuleRadiusEnd, int CapsuleCount,
            int StartIndex = 1) // [2026-11-20 추가] 끝 질점 번호가 StartIndex보다 작은 선분은 건너뜀 (뿌리 쪽 충돌 제외)
        {
            const float MaxRootLever = 4f;
            for (int I = Mathf.Max(1, StartIndex); I < Count; I++)
            {
                for (int C = 0; C < CapsuleCount; C++)
                {
                    Vector3 A = Pos[I - 1], B = Pos[I];
                    ClosestPointsSegmentSegment(A, B, CapsuleStart[C], CapsuleEnd[C], out float S, out float T);
                    Vector3 OnSegment = A + (B - A) * S;
                    Vector3 OnAxis = CapsuleStart[C] + (CapsuleEnd[C] - CapsuleStart[C]) * T;
                    float Radius = Mathf.Lerp(CapsuleRadiusStart[C], CapsuleRadiusEnd[C], T);
                    Vector3 Offset = OnSegment - OnAxis;
                    float DistSq = Offset.sqrMagnitude;
                    if (DistSq >= Radius * Radius) continue;
                    float Dist = Mathf.Sqrt(DistSq);
                    float Depth = Radius - Dist;
                    // [2026-11-20 추가] 끝 질점이 이미 캡슐 안이면 건너뛴다 — 질점 충돌이 맡고, 뿌리(손)가 캡슐 안에서 시작하는 경우는
                    // 풀 수 없어서 밀면 매 프레임 힘만 더해져 가만히 선 동작에서도 천이 떠다닌다 (Idle03 미리보기에서 확인).
                    // 겹쳤을 때만 검사해 비용을 아낀다
                    // [2026-11-20 확인] 뿌리만 건너뛰게 좁히면 Idle03 한삼 끝 속도가 0.90 → 1.36 m/s로 올라 2차 조건을 유지한다
                    if (IsInsideCapsule(A, CapsuleStart[C], CapsuleEnd[C], CapsuleRadiusStart[C], CapsuleRadiusEnd[C])
                        || IsInsideCapsule(B, CapsuleStart[C], CapsuleEnd[C], CapsuleRadiusStart[C], CapsuleRadiusEnd[C])) continue;
                    Vector3 Dir;
                    if (Dist > 1e-6f) Dir = Offset / Dist;
                    else
                    {
                        // 선분이 축을 정확히 지나면 축과 선분 둘 다에 수직인 방향 (그것도 없으면 축에 수직인 아무 방향)
                        Vector3 AxisDir = CapsuleEnd[C] - CapsuleStart[C];
                        if (AxisDir.sqrMagnitude < 1e-12f) AxisDir = B - A;
                        Dir = Vector3.Cross(AxisDir, B - A);
                        if (Dir.sqrMagnitude < 1e-12f) Dir = Vector3.Cross(AxisDir, Mathf.Abs(AxisDir.y) < 0.9f * AxisDir.magnitude ? Vector3.up : Vector3.right);
                        if (Dir.sqrMagnitude < 1e-12f) Dir = Vector3.up;
                        Dir.Normalize();
                    }
                    Vector3 Push = Dir * Depth;
                    if (I == 1)
                    {
                        // 뿌리 고정: 접촉점을 Push만큼 옮기려면 끝 질점을 Push / S만큼 옮겨야 한다
                        Vector3 Move = Push * Mathf.Min(1f / Mathf.Max(S, 1e-4f), MaxRootLever);
                        Pos[I] = B + Move;
                        if (Prev != null) Prev[I] += Move; // [2026-11-20 추가] 속도 보존
                    }
                    else
                    {
                        // 접촉점 = (1-S)·A + S·B 가 Push만큼 움직이는 최소 이동 (두 질점 무게 같음)
                        float WA = 1f - S, WB = S;
                        float Norm = 1f / (WA * WA + WB * WB);
                        Vector3 MoveA = Push * (WA * Norm), MoveB = Push * (WB * Norm);
                        Pos[I - 1] = A + MoveA;
                        Pos[I] = B + MoveB;
                        if (Prev != null) { Prev[I - 1] += MoveA; Prev[I] += MoveB; } // [2026-11-20 추가] 속도 보존
                    }
                }
            }
        }

        /// <summary>[2026-11-20 추가] 점이 캡슐(원뿔형) 안에 있는지 (표면 1mm 안쪽까지만 안으로 본다).</summary>
        public static bool IsInsideCapsule(Vector3 Point, Vector3 Start, Vector3 End, float RadiusStart, float RadiusEnd)
        {
            Vector3 Axis = End - Start;
            float LengthSq = Axis.sqrMagnitude;
            float T = LengthSq < 1e-12f ? 0f : Mathf.Clamp01(Vector3.Dot(Point - Start, Axis) / LengthSq);
            float Radius = Mathf.Lerp(RadiusStart, RadiusEnd, T) - 0.001f;
            return Radius > 0f && (Point - (Start + Axis * T)).sqrMagnitude < Radius * Radius;
        }

        /// <summary>[2026-11-20 추가] 두 선분 P0-P1, Q0-Q1의 최근접점 매개변수 (S: 첫 선분, T: 둘째 선분, 둘 다 0~1). 길이 0 선분도 처리한다.</summary>
        public static void ClosestPointsSegmentSegment(Vector3 P0, Vector3 P1, Vector3 Q0, Vector3 Q1, out float S, out float T)
        {
            Vector3 D1 = P1 - P0, D2 = Q1 - Q0, R = P0 - Q0;
            float A = Vector3.Dot(D1, D1), E = Vector3.Dot(D2, D2), F = Vector3.Dot(D2, R);
            if (A <= 1e-12f && E <= 1e-12f) { S = 0f; T = 0f; return; }
            if (A <= 1e-12f) { S = 0f; T = Mathf.Clamp01(F / E); return; }
            float Cc = Vector3.Dot(D1, R);
            if (E <= 1e-12f) { T = 0f; S = Mathf.Clamp01(-Cc / A); return; }
            float Bb = Vector3.Dot(D1, D2);
            float Denom = A * E - Bb * Bb;
            S = Denom > 1e-12f ? Mathf.Clamp01((Bb * F - Cc * E) / Denom) : 0f;
            T = (Bb * S + F) / E;
            if (T < 0f) { T = 0f; S = Mathf.Clamp01(-Cc / A); }
            else if (T > 1f) { T = 1f; S = Mathf.Clamp01((Bb - Cc) / A); }
        }

        /// <summary>
        /// [2026-11-20 추가] 두 질점 사이 거리를 RestLength 쪽으로 Strength(0~1)만큼 맞춘다 (양쪽이 절반씩 움직인다).
        /// 치마처럼 둘레로 늘어선 체인의 이웃 마디 간격 유지에 쓴다.
        /// </summary>
        public static void KeepDistance(ref Vector3 A, ref Vector3 B, float RestLength, float Strength)
        {
            Vector3 Delta = B - A;
            float Dist = Delta.magnitude;
            if (Dist < 1e-6f) return;
            Vector3 Correction = Delta * ((Dist - RestLength) / Dist * 0.5f * Strength);
            A += Correction;
            B -= Correction;
        }

        /// <summary>[2026-11-20 추가] 질점 1..Count-1이 FloorY 아래면 바닥 높이로 올린다 (뿌리는 건드리지 않는다).</summary>
        public static void ClampAboveFloor(Vector3[] Pos, int Count, float FloorY)
        {
            for (int I = 1; I < Count; I++)
                if (Pos[I].y < FloorY) Pos[I].y = FloorY;
        }

        /// <summary>
        /// [2026-11-20 추가] 천 폭까지 고려한 바닥 제한. WidthAxis[I] = 질점 I 부근 천의 폭 방향(월드, 단위 벡터).
        /// 천이 세로로 섰을수록(폭 방향의 y 성분이 클수록) Clearance(반폭)만큼 더 띄워 아래 가장자리가 바닥 위에 오게 한다.
        /// </summary>
        public static void ClampAboveFloor(Vector3[] Pos, int Count, float FloorY, Vector3[] WidthAxis, float Clearance)
        {
            for (int I = 1; I < Count; I++)
            {
                float MinY = FloorY + Clearance * Mathf.Abs(WidthAxis[I].y);
                if (Pos[I].y < MinY) Pos[I].y = MinY;
            }
        }

        /// <summary>
        /// [2026-11-20 추가] 펄럭임(물결) 힘. 질점 I(뿌리 제외)를 마디 방향에 수직인 두 방향으로 Accel × dt²만큼 민다(Verlet이라 다음 속도로 남는다).
        /// 크기 = Accel × (I / 끝 번호) × 물결값 — 끝으로 갈수록 크고, 물결값은 sin(2π(Frequency·Time − Waves·s))로 뿌리에서 끝으로 흘러간다.
        /// 두 번째 수직 방향은 90° 늦은 cos의 절반이라 평면이 아닌 나선형으로 굽이친다(리본처럼). 할당하지 않는다.
        /// </summary>
        public static void ApplyFlutter(Vector3[] Pos, int Count, float Accel, float Frequency, float Waves, float Time, float DeltaSeconds)
        {
            if (Accel <= 0f || Count < 2) return;
            float Scale = Accel * DeltaSeconds * DeltaSeconds;
            float InvLast = 1f / (Count - 1);
            const float TwoPi = Mathf.PI * 2f;
            for (int I = 1; I < Count; I++)
            {
                Vector3 Dir = Pos[I] - Pos[I - 1];
                float DirSq = Dir.sqrMagnitude;
                if (DirSq < 1e-12f) continue;
                Dir /= Mathf.Sqrt(DirSq);
                // 마디가 거의 세로면 월드 오른쪽, 아니면 월드 위를 기준으로 수직 방향을 잡는다
                Vector3 Side = Vector3.Cross(Dir, Mathf.Abs(Dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                Vector3 Side2 = Vector3.Cross(Dir, Side);
                float S = I * InvLast;
                float Phase = TwoPi * (Frequency * Time - Waves * S);
                Pos[I] += (Side * Mathf.Sin(Phase) + Side2 * (0.5f * Mathf.Cos(Phase))) * (Scale * S);
            }
        }

        /// <summary>[2026-11-20 추가] 질점 1..Count-1을 모든 캡슐 밖으로 밀어낸다 (질점 0 = 고정된 뿌리는 건드리지 않는다).</summary>
        public static void ResolveCapsules(Vector3[] Pos, int Count,
            Vector3[] CapsuleStart, Vector3[] CapsuleEnd, float[] CapsuleRadiusStart, float[] CapsuleRadiusEnd, int CapsuleCount,
            int StartIndex = 1) // [2026-11-20 추가] StartIndex보다 앞 질점은 충돌하지 않음 (뿌리 쪽 충돌 제외)
        {
            for (int I = Mathf.Max(1, StartIndex); I < Count; I++)
                for (int C = 0; C < CapsuleCount; C++)
                    Pos[I] = PushOutOfCapsule(Pos[I], CapsuleStart[C], CapsuleEnd[C], CapsuleRadiusStart[C], CapsuleRadiusEnd[C]);
        }
    }
}
