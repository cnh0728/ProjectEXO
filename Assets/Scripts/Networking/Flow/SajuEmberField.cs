using System;
using ProjectEXO.Networking.Hud;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    // Pooled embers, ash and smoke for the sozi burn. Caps come from DA_SajuRitual; nothing is created after Build.
    internal sealed class SajuEmberField
    {
        private struct FParticle
        {
            public bool bAlive;
            public Vector2 Position;
            public Vector2 Velocity;
            public float Age;
            public float Life;
            public float Size;
            public float Spin;
            public float Phase;
            public Vector2 Target;
            public bool bHasTarget;
        }

        private struct FSeed
        {
            public Vector2 Uv;
            public float Threshold;
        }

        private readonly SajuRitualData Data;
        private readonly RectTransform Root;
        private readonly Image[] EmberImages;
        private readonly Image[] AshImages;
        private readonly Image[] SmokeImages;
        private readonly FParticle[] Embers;
        private readonly FParticle[] Ash;
        private readonly FParticle[] Smoke;
        private readonly FSeed[] Seeds;
        private readonly System.Random Random;
        private int NextSeed;
        private float SmokeTimer;
        private bool bGathering;
        private Vector2 GatherA;
        private Vector2 GatherB;
        private Vector2 GatherExtent;

        public int AliveCount { get; private set; }

        public SajuEmberField(Transform Stage, SajuRitualData RitualData, int RandomSeed)
        {
            Data = RitualData;
            Random = new System.Random(RandomSeed);
            Root = HudWidgets.CreateStretchRect(Stage, "SoziEmbers");
            // A canvas of its own so moving ~90 quads each frame does not rebuild the whole menu canvas.
            Canvas Nested = Root.gameObject.AddComponent<Canvas>();
            Nested.overrideSorting = false;
            SmokeImages = CreatePool("Smoke", Data.MaxSmoke, Data.SmokeSprite, Data.SmokeColor);
            AshImages = CreatePool("Ash", Data.MaxAsh, Data.AshSprite, Data.AshColor);
            EmberImages = CreatePool("Ember", Data.MaxEmbers, Data.EmberSprite, Data.EmberGlow);
            Embers = new FParticle[EmberImages.Length];
            Ash = new FParticle[AshImages.Length];
            Smoke = new FParticle[SmokeImages.Length];
            Seeds = new FSeed[Mathf.Max(0, Data.EmberSeeds)];
        }

        public RectTransform Space => Root;

        public void Begin(SajuSoziPaper Paper)
        {
            Clear();
            FPaperBurnShape Shape = Paper.Shape;
            for (int I = 0; I < Seeds.Length; I++)
            {
                Vector2 Uv = new Vector2((float)Random.NextDouble(), (float)Random.NextDouble());
                Seeds[I] = new FSeed { Uv = Uv, Threshold = PaperBurnField.ProgressAt(Shape, Uv) };
            }

            Array.Sort(Seeds, (A, B) => A.Threshold.CompareTo(B.Threshold));
            NextSeed = 0;
        }

        public void Clear()
        {
            Kill(Embers, EmberImages);
            Kill(Ash, AshImages);
            Kill(Smoke, SmokeImages);
            NextSeed = Seeds.Length;
            bGathering = false;
            SmokeTimer = 0f;
            AliveCount = 0;
        }

        public void SpawnUpTo(SajuSoziPaper Paper, float Progress)
        {
            while (NextSeed < Seeds.Length && Seeds[NextSeed].Threshold <= Progress)
            {
                Vector2 Position = Paper.UvToLocal(Seeds[NextSeed].Uv, Root);
                if (NextSeed % Data.AshEvery == 0) SpawnAsh(Position);
                else SpawnEmber(Position, false);
                NextSeed++;
            }
        }

        public void SpawnSmoke(SajuSoziPaper Paper, float Progress, float DeltaTime)
        {
            SmokeTimer -= DeltaTime;
            if (SmokeTimer > 0f || Progress <= 0f || Progress >= 1f) return;
            SmokeTimer = Data.SmokeInterval;
            int Slot = FreeSlot(Smoke);
            if (Slot < 0) return;
            // Smoke rises from roughly where the front is: a seed that has just been passed.
            int Index = Mathf.Clamp(NextSeed - 1, 0, Mathf.Max(0, Seeds.Length - 1));
            Vector2 Position = Seeds.Length > 0 ? Paper.UvToLocal(Seeds[Index].Uv, Root) : Vector2.zero;
            Smoke[Slot] = new FParticle
            {
                bAlive = true, Position = Position, Velocity = new Vector2(Range(-12f, 12f), Data.SmokeRise), Life = Data.SmokeLife,
                Size = Data.SmokeSize.x, Spin = Range(-20f, 20f), Phase = Range(0f, 6.28f)
            };
        }

        public void Gather(Vector2 StemCenter, Vector2 BranchCenter, Vector2 Extent)
        {
            bGathering = true;
            GatherA = StemCenter;
            GatherB = BranchCenter;
            GatherExtent = Extent;
            for (int I = 0; I < Embers.Length; I++)
            {
                if (!Embers[I].bAlive) continue;
                Embers[I].Target = PickGatherPoint(I);
                Embers[I].bHasTarget = true;
                Embers[I].Life = Mathf.Max(Embers[I].Life, Embers[I].Age + Data.GlyphRevealSeconds);
            }

            // New embers bloom out of the glyphs so the gathering still reads when the burn left few alive.
            for (int I = 0; I < Data.GatherBurst; I++)
            {
                Vector2 Target = PickGatherPoint(I);
                Vector2 From = Target + new Vector2(Range(-1f, 1f), Range(-1f, 1f)) * GatherExtent * 1.6f;
                SpawnEmber(From, true);
            }
        }

        public void Tick(float DeltaTime, float Now)
        {
            int Alive = 0;
            for (int I = 0; I < Embers.Length; I++)
            {
                ref FParticle P = ref Embers[I];
                if (!P.bAlive) continue;
                P.Age += DeltaTime;
                if (P.Age >= P.Life)
                {
                    P.bAlive = false;
                    EmberImages[I].enabled = false;
                    continue;
                }

                if (P.bHasTarget)
                {
                    float Pull = 1f - Mathf.Exp(-Data.GatherStrength * DeltaTime);
                    P.Position = Vector2.Lerp(P.Position, P.Target, Pull);
                }
                else
                {
                    P.Position += P.Velocity * DeltaTime;
                    P.Position.x += Mathf.Sin(P.Phase + P.Age * 6f) * Data.EmberSway * DeltaTime * 3f;
                }

                float Life01 = 1f - P.Age / P.Life;
                float Flicker = 0.75f + 0.25f * Mathf.Sin(P.Phase + Now * 23f);
                Color Tint = Color.Lerp(Data.EmberGlow, Data.EmberCore, Life01 * Flicker);
                Tint.a *= P.bHasTarget ? Mathf.Clamp01(Life01 * 3f) : Life01;
                Place(EmberImages[I], P.Position, P.Size * (0.6f + 0.4f * Life01), 0f, Tint);
                Alive++;
            }

            Alive += TickDrifting(Ash, AshImages, DeltaTime, Data.AshColor, false);
            Alive += TickDrifting(Smoke, SmokeImages, DeltaTime, Data.SmokeColor, true);
            AliveCount = Alive;
        }

        private int TickDrifting(FParticle[] Pool, Image[] Images, float DeltaTime, Color BaseColor, bool bGrows)
        {
            int Alive = 0;
            for (int I = 0; I < Pool.Length; I++)
            {
                ref FParticle P = ref Pool[I];
                if (!P.bAlive) continue;
                P.Age += DeltaTime;
                if (P.Age >= P.Life)
                {
                    P.bAlive = false;
                    Images[I].enabled = false;
                    continue;
                }

                float T = P.Age / P.Life;
                P.Position += P.Velocity * DeltaTime;
                P.Position.x += Mathf.Sin(P.Phase + P.Age * 2.5f) * 20f * DeltaTime;
                Color Tint = BaseColor;
                // Smoke fades in then out; ash only fades out.
                Tint.a *= bGrows ? Mathf.Sin(T * Mathf.PI) : 1f - T * T;
                float Size = bGrows ? Mathf.Lerp(Data.SmokeSize.x, Data.SmokeSize.y, T) : P.Size;
                Place(Images[I], P.Position, Size, P.Spin * P.Age, Tint);
                Alive++;
            }

            return Alive;
        }

        private void SpawnEmber(Vector2 Position, bool bGathered)
        {
            int Slot = FreeSlot(Embers);
            if (Slot < 0) return;
            float Life = Range(Data.EmberLife.x, Data.EmberLife.y);
            Embers[Slot] = new FParticle
            {
                bAlive = true, Position = Position, Velocity = new Vector2(Range(-20f, 20f), Range(Data.EmberRise.x, Data.EmberRise.y)),
                Life = bGathered ? Data.GlyphRevealSeconds + Life : Life, Size = Range(Data.EmberSize.x, Data.EmberSize.y), Phase = Range(0f, 6.28f),
                Target = bGathered || bGathering ? PickGatherPoint(Slot) : Vector2.zero, bHasTarget = bGathered || bGathering
            };
        }

        private void SpawnAsh(Vector2 Position)
        {
            int Slot = FreeSlot(Ash);
            if (Slot < 0) return;
            Ash[Slot] = new FParticle
            {
                bAlive = true, Position = Position, Velocity = new Vector2(Range(-15f, 15f), Range(Data.AshRise.x, Data.AshRise.y)),
                Life = Range(Data.AshLife.x, Data.AshLife.y), Size = Range(Data.AshSize.x, Data.AshSize.y), Spin = Range(-260f, 260f), Phase = Range(0f, 6.28f)
            };
        }

        private Vector2 PickGatherPoint(int Index)
        {
            Vector2 Center = (Index & 1) == 0 ? GatherA : GatherB;
            return Center + new Vector2(Range(-0.5f, 0.5f) * GatherExtent.x, Range(-0.5f, 0.5f) * GatherExtent.y);
        }

        private static void Place(Image Target, Vector2 Position, float Size, float Angle, Color Tint)
        {
            RectTransform Rect = Target.rectTransform;
            Rect.anchoredPosition = Position;
            Rect.sizeDelta = new Vector2(Size, Size);
            Rect.localRotation = Quaternion.Euler(0f, 0f, Angle);
            Target.color = Tint;
            if (!Target.enabled) Target.enabled = true;
        }

        private static int FreeSlot(FParticle[] Pool)
        {
            for (int I = 0; I < Pool.Length; I++)
            {
                if (!Pool[I].bAlive) return I;
            }

            return -1;
        }

        private static void Kill(FParticle[] Pool, Image[] Images)
        {
            for (int I = 0; I < Pool.Length; I++)
            {
                Pool[I].bAlive = false;
                Images[I].enabled = false;
            }
        }

        private Image[] CreatePool(string Name, int Count, Sprite Sprite, Color Tint)
        {
            Image[] Result = new Image[Mathf.Max(0, Count)];
            for (int I = 0; I < Result.Length; I++)
            {
                Image Particle = HudWidgets.AddImage(FlowUiParts.Rect(Root, Name, Vector2.one * 8f, Vector2.zero), Tint);
                Particle.sprite = Sprite;
                Particle.enabled = false;
                Result[I] = Particle;
            }

            return Result;
        }

        private float Range(float Min, float Max)
        {
            return Min + (float)Random.NextDouble() * (Max - Min);
        }
    }
}
