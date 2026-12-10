using UnityEngine;

namespace ProjectEXO.Networking.Flow
{
    // CPU copy of BurnField/BurnFront in SH_UI_PaperBurn.shader: keep the two in step, text and embers read the front from here.
    public struct FPaperBurnShape
    {
        public Vector2 Ignition;
        public float Aspect;
        public float NoiseScale;
        public float NoiseAmount;
        public float GlowWidth;
        public float CharWidth;
        public float ScorchWidth;
    }

    public static class PaperBurnField
    {
        public static float Field(in FPaperBurnShape Shape, Vector2 Uv)
        {
            Vector2 Delta = new Vector2((Uv.x - Shape.Ignition.x) * Shape.Aspect, Uv.y - Shape.Ignition.y);
            Vector2 Far = new Vector2(Mathf.Max(Shape.Ignition.x, 1f - Shape.Ignition.x) * Shape.Aspect, Mathf.Max(Shape.Ignition.y, 1f - Shape.Ignition.y));
            float MaxReach = Far.magnitude;
            Vector2 NoiseUv = Uv * Shape.NoiseScale;
            float Noise = ValueNoise(NoiseUv) * 0.65f + ValueNoise(NoiseUv * 2.7f + new Vector2(5.3f, 5.3f)) * 0.35f;
            return Delta.magnitude / MaxReach + (Noise - 0.5f) * Shape.NoiseAmount;
        }

        public static float Front(in FPaperBurnShape Shape, float Progress)
        {
            return Mathf.Lerp(StartFront(Shape), EndFront(Shape), Progress);
        }

        // Progress at which the front reaches this point, for timing text and embers without per-frame searches.
        public static float ProgressAt(in FPaperBurnShape Shape, Vector2 Uv)
        {
            return Mathf.InverseLerp(StartFront(Shape), EndFront(Shape), Field(Shape, Uv));
        }

        private static float StartFront(in FPaperBurnShape Shape)
        {
            return -(Shape.NoiseAmount * 0.5f + Shape.GlowWidth + Shape.CharWidth + Shape.ScorchWidth);
        }

        private static float EndFront(in FPaperBurnShape Shape)
        {
            return 1f + Shape.NoiseAmount * 0.5f + 0.01f;
        }

        private static float Hash(Vector2 P)
        {
            float V = Mathf.Sin(P.x * 127.1f + P.y * 311.7f) * 43758.5453f;
            return V - Mathf.Floor(V);
        }

        private static float ValueNoise(Vector2 P)
        {
            Vector2 I = new Vector2(Mathf.Floor(P.x), Mathf.Floor(P.y));
            Vector2 F = P - I;
            F = new Vector2(F.x * F.x * (3f - 2f * F.x), F.y * F.y * (3f - 2f * F.y));
            float A = Hash(I);
            float B = Hash(I + new Vector2(1f, 0f));
            float C = Hash(I + new Vector2(0f, 1f));
            float D = Hash(I + new Vector2(1f, 1f));
            return Mathf.Lerp(Mathf.Lerp(A, B, F.x), Mathf.Lerp(C, D, F.x), F.y);
        }
    }
}
