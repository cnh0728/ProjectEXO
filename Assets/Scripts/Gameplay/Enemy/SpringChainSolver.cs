using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public readonly struct FSpringClothParams
    {
        public readonly float BendStiffness;
        public readonly float TipDampingScale;
        public readonly float DampingReferenceSeconds;
        public readonly float NormalDamping;
        public readonly Vector3[] Widths;
        public readonly int CollisionStartIndex;
        public readonly float TipStiffnessScale;
        public readonly float StrandStart;
        public readonly float StrandEnd;

        public FSpringClothParams(float BendStiffness, float TipDampingScale, float DampingReferenceSeconds, float NormalDamping, Vector3[] Widths,
            int CollisionStartIndex = 1, float TipStiffnessScale = 1f, float StrandStart = 0f, float StrandEnd = 1f)
        {
            this.BendStiffness = BendStiffness;
            this.TipDampingScale = TipDampingScale;
            this.DampingReferenceSeconds = DampingReferenceSeconds;
            this.NormalDamping = NormalDamping;
            this.Widths = Widths;
            this.CollisionStartIndex = Mathf.Max(1, CollisionStartIndex);
            this.TipStiffnessScale = Mathf.Clamp01(TipStiffnessScale);
            this.StrandStart = Mathf.Clamp01(StrandStart);
            this.StrandEnd = Mathf.Clamp01(StrandEnd);
        }

        public static readonly FSpringClothParams Off = new FSpringClothParams(0f, 1f, 0f, 0f, null);
    }

    public static class SpringChainSolver
    {
        public static void ShiftParticles(Vector3[] Pos, Vector3[] Prev, int Count, Vector3 Delta)
        {
            for (int I = 1; I < Count; I++)
            {
                Pos[I] += Delta;
                Prev[I] += Delta;
            }
        }

        public static float GetStrandStiffness(float RootStiffness, float TipScale, float StrandStart, float StrandEnd, float ChainRatio)
        {
            float StrandRatio = Mathf.Lerp(Mathf.Clamp01(StrandStart), Mathf.Clamp01(StrandEnd), Mathf.Clamp01(ChainRatio));
            return RootStiffness * Mathf.Pow(Mathf.Clamp01(TipScale), StrandRatio);
        }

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

        public static void Step(Vector3[] Pos, Vector3[] Prev, Vector3[] Target, float[] Lengths, int Count,
            float Stiffness, float Damping, Vector3 Gravity, float DeltaSeconds, int Iterations,
            Vector3[] CapsuleStart, Vector3[] CapsuleEnd, float[] CapsuleRadiusStart, float[] CapsuleRadiusEnd, int CapsuleCount)
        {
            Step(Pos, Prev, Target, Lengths, Count, Stiffness, Damping, Gravity, DeltaSeconds, Iterations,
                CapsuleStart, CapsuleEnd, CapsuleRadiusStart, CapsuleRadiusEnd, CapsuleCount, false);
        }

        public static void Step(Vector3[] Pos, Vector3[] Prev, Vector3[] Target, float[] Lengths, int Count,
            float Stiffness, float Damping, Vector3 Gravity, float DeltaSeconds, int Iterations,
            Vector3[] CapsuleStart, Vector3[] CapsuleEnd, float[] CapsuleRadiusStart, float[] CapsuleRadiusEnd, int CapsuleCount,
            bool bCollideSegments)
        {
            Step(Pos, Prev, Target, Lengths, Count, Stiffness, Damping, Gravity, DeltaSeconds, Iterations,
                CapsuleStart, CapsuleEnd, CapsuleRadiusStart, CapsuleRadiusEnd, CapsuleCount, bCollideSegments, 0f);
        }

        public static void Step(Vector3[] Pos, Vector3[] Prev, Vector3[] Target, float[] Lengths, int Count,
            float Stiffness, float Damping, Vector3 Gravity, float DeltaSeconds, int Iterations,
            Vector3[] CapsuleStart, Vector3[] CapsuleEnd, float[] CapsuleRadiusStart, float[] CapsuleRadiusEnd, int CapsuleCount,
            bool bCollideSegments, float MaxSpeed)
        {
            Step(Pos, Prev, Target, Lengths, Count, Stiffness, Damping, Gravity, DeltaSeconds, Iterations,
                CapsuleStart, CapsuleEnd, CapsuleRadiusStart, CapsuleRadiusEnd, CapsuleCount, bCollideSegments, MaxSpeed,
                FSpringClothParams.Off);
        }

        public static void Step(Vector3[] Pos, Vector3[] Prev, Vector3[] Target, float[] Lengths, int Count,
            float Stiffness, float Damping, Vector3 Gravity, float DeltaSeconds, int Iterations,
            Vector3[] CapsuleStart, Vector3[] CapsuleEnd, float[] CapsuleRadiusStart, float[] CapsuleRadiusEnd, int CapsuleCount,
            bool bCollideSegments, float MaxSpeed, in FSpringClothParams Cloth)
        {
            Pos[0] = Target[0]; Prev[0] = Target[0];
            Vector3 GravityStep = Gravity * (DeltaSeconds * DeltaSeconds);
            float Keep = 1f - Damping;
            float MaxStep = MaxSpeed * DeltaSeconds;
            float MaxStepSq = MaxStep * MaxStep;
            bool bTimeDamping = Cloth.DampingReferenceSeconds > 0f;
            bool bTipDamping = !Mathf.Approximately(Cloth.TipDampingScale, 1f);
            bool bNormalDrag = Cloth.NormalDamping > 0f && Cloth.Widths != null;
            float StepRatio = bTimeDamping ? DeltaSeconds / Cloth.DampingReferenceSeconds : 1f;
            if (bTimeDamping && !bTipDamping) Keep = Mathf.Pow(Mathf.Clamp01(1f - Damping), StepRatio);
            float KeepNormal = bNormalDrag ? Mathf.Pow(Mathf.Clamp01(1f - Cloth.NormalDamping), StepRatio) : 1f;
            float InvLast = Count > 1 ? 1f / (Count - 1) : 0f;
            bool bTipStiffness = Cloth.TipStiffnessScale < 1f;
            for (int I = 1; I < Count; I++)
            {
                Vector3 Raw = Pos[I] - Prev[I];
                float KeepI = Keep;
                if (bTipDamping)
                {
                    float DampingI = Mathf.Clamp01(Damping * Mathf.Lerp(1f, Cloth.TipDampingScale, I * InvLast));
                    KeepI = bTimeDamping ? Mathf.Pow(1f - DampingI, StepRatio) : 1f - DampingI;
                }
                Vector3 Velocity;
                if (bNormalDrag)
                {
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
                if (MaxStep > 0f)
                {
                    float SpeedSq = Velocity.sqrMagnitude;
                    if (SpeedSq > MaxStepSq) Velocity *= MaxStep / Mathf.Sqrt(SpeedSq);
                }
                Prev[I] = Pos[I];
                float StiffnessI = bTipStiffness ? GetStrandStiffness(Stiffness, Cloth.TipStiffnessScale, Cloth.StrandStart, Cloth.StrandEnd, I * InvLast) : Stiffness;
                Pos[I] += Velocity + GravityStep + (Target[I] - Pos[I]) * StiffnessI;
            }
            for (int It = 0; It < Iterations; It++)
            {
                if (Cloth.BendStiffness > 0f) ApplyBend(Pos, Target, Count, Cloth.BendStiffness);
                for (int I = 1; I < Count; I++)
                {
                    Vector3 Delta = Pos[I] - Pos[I - 1];
                    float Dist = Delta.magnitude;
                    if (Dist > 1e-6f) Pos[I] = Pos[I - 1] + Delta * (Lengths[I] / Dist);
                    if (I < Cloth.CollisionStartIndex) continue;
                    for (int C = 0; C < CapsuleCount; C++)
                        Pos[I] = PushOutOfCapsule(Pos[I], CapsuleStart[C], CapsuleEnd[C], CapsuleRadiusStart[C], CapsuleRadiusEnd[C]);
                }
                if (bCollideSegments)
                    ResolveSegmentCapsules(Pos, Prev, Count, CapsuleStart, CapsuleEnd, CapsuleRadiusStart, CapsuleRadiusEnd, CapsuleCount,
                        Cloth.CollisionStartIndex);
            }
        }

        public static void ApplyBend(Vector3[] Pos, Vector3[] Target, int Count, float Strength)
        {
            for (int I = 2; I < Count; I++)
            {
                Vector3 RestBow = Target[I - 1] - (Target[I - 2] + Target[I]) * 0.5f;
                Vector3 Wanted = (Pos[I - 2] + Pos[I]) * 0.5f + RestBow;
                Pos[I - 1] += (Wanted - Pos[I - 1]) * Strength;
            }
        }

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

        public static void ResolveSegmentCapsules(Vector3[] Pos, int Count,
            Vector3[] CapsuleStart, Vector3[] CapsuleEnd, float[] CapsuleRadiusStart, float[] CapsuleRadiusEnd, int CapsuleCount)
        {
            ResolveSegmentCapsules(Pos, null, Count, CapsuleStart, CapsuleEnd, CapsuleRadiusStart, CapsuleRadiusEnd, CapsuleCount);
        }

        public static void ResolveSegmentCapsules(Vector3[] Pos, Vector3[] Prev, int Count,
            Vector3[] CapsuleStart, Vector3[] CapsuleEnd, float[] CapsuleRadiusStart, float[] CapsuleRadiusEnd, int CapsuleCount,
            int StartIndex = 1)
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
                    if (IsInsideCapsule(A, CapsuleStart[C], CapsuleEnd[C], CapsuleRadiusStart[C], CapsuleRadiusEnd[C])
                        || IsInsideCapsule(B, CapsuleStart[C], CapsuleEnd[C], CapsuleRadiusStart[C], CapsuleRadiusEnd[C])) continue;
                    Vector3 Dir;
                    if (Dist > 1e-6f) Dir = Offset / Dist;
                    else
                    {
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
                        Vector3 Move = Push * Mathf.Min(1f / Mathf.Max(S, 1e-4f), MaxRootLever);
                        Pos[I] = B + Move;
                        if (Prev != null) Prev[I] += Move;
                    }
                    else
                    {
                        float WA = 1f - S, WB = S;
                        float Norm = 1f / (WA * WA + WB * WB);
                        Vector3 MoveA = Push * (WA * Norm), MoveB = Push * (WB * Norm);
                        Pos[I - 1] = A + MoveA;
                        Pos[I] = B + MoveB;
                        if (Prev != null) { Prev[I - 1] += MoveA; Prev[I] += MoveB; }
                    }
                }
            }
        }

        public static bool IsInsideCapsule(Vector3 Point, Vector3 Start, Vector3 End, float RadiusStart, float RadiusEnd)
        {
            Vector3 Axis = End - Start;
            float LengthSq = Axis.sqrMagnitude;
            float T = LengthSq < 1e-12f ? 0f : Mathf.Clamp01(Vector3.Dot(Point - Start, Axis) / LengthSq);
            float Radius = Mathf.Lerp(RadiusStart, RadiusEnd, T) - 0.001f;
            return Radius > 0f && (Point - (Start + Axis * T)).sqrMagnitude < Radius * Radius;
        }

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

        public static void KeepDistance(ref Vector3 A, ref Vector3 B, float RestLength, float Strength)
        {
            Vector3 Delta = B - A;
            float Dist = Delta.magnitude;
            if (Dist < 1e-6f) return;
            Vector3 Correction = Delta * ((Dist - RestLength) / Dist * 0.5f * Strength);
            A += Correction;
            B -= Correction;
        }

        public static void ClampAboveFloor(Vector3[] Pos, int Count, float FloorY)
        {
            for (int I = 1; I < Count; I++)
                if (Pos[I].y < FloorY) Pos[I].y = FloorY;
        }

        public static void ClampAboveFloor(Vector3[] Pos, int Count, float FloorY, Vector3[] WidthAxis, float Clearance)
        {
            for (int I = 1; I < Count; I++)
            {
                float MinY = FloorY + Clearance * Mathf.Abs(WidthAxis[I].y);
                if (Pos[I].y < MinY) Pos[I].y = MinY;
            }
        }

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
                Vector3 Side = Vector3.Cross(Dir, Mathf.Abs(Dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                Vector3 Side2 = Vector3.Cross(Dir, Side);
                float S = I * InvLast;
                float Phase = TwoPi * (Frequency * Time - Waves * S);
                Pos[I] += (Side * Mathf.Sin(Phase) + Side2 * (0.5f * Mathf.Cos(Phase))) * (Scale * S);
            }
        }

        public static void ResolveCapsules(Vector3[] Pos, int Count,
            Vector3[] CapsuleStart, Vector3[] CapsuleEnd, float[] CapsuleRadiusStart, float[] CapsuleRadiusEnd, int CapsuleCount,
            int StartIndex = 1)
        {
            for (int I = Mathf.Max(1, StartIndex); I < Count; I++)
                for (int C = 0; C < CapsuleCount; C++)
                    Pos[I] = PushOutOfCapsule(Pos[I], CapsuleStart[C], CapsuleEnd[C], CapsuleRadiusStart[C], CapsuleRadiusEnd[C]);
        }
    }
}
