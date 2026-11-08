using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.EditorTools
{
    /// <summary>
    /// [2026-11-04 추가] 인벤토리 UI 스프라이트(PNG) 절차 생성기 (한국풍 소울라이크 인벤토리 리디자인).
    /// AI 이미지 생성 제공자 키가 없어 먹색 목재·한지·황동 테두리·붓터치·창살/꽃 문양·아이콘을 코드로 그려 투명 PNG로 저장한다.
    /// 결과물은 <c>Assets/Art/UI/Sprites</c>, <c>Assets/Art/UI/Icons</c>의 일반 스프라이트이므로 아트팀이 같은 파일명으로 덮어쓰면
    /// 프리팹 연결(9-Slice 포함)을 유지한 채 최종 아트로 교체된다. 에디터 전용이며 런타임·어셈블리 의존에 영향이 없다.
    /// </summary>
    public static class InventoryUiArtGenerator
    {
        private const string SpriteDir = "Assets/Art/UI/Sprites/";
        private const string IconDir = "Assets/Art/UI/Icons/";

        // ---- 팔레트 (시안 기준) ----
        private static readonly Color Brass = Hex("#A88A58");
        private static readonly Color BrassDark = Hex("#5E4E33");
        private static readonly Color Gold = Hex("#D9B36C");
        private static readonly Color GoldLight = Hex("#F0DCA8");
        private static readonly Color RedBrush = Hex("#71352F");

        private static Color Hex(string H)
        {
            ColorUtility.TryParseHtmlString(H, out Color C);
            return C;
        }

        // ================= 저수준 도구 =================

        private sealed class Tex
        {
            public readonly int W, H;
            public readonly Color[] P;

            public Tex(int InW, int InH)
            {
                W = InW; H = InH; P = new Color[W * H];
            }

            /// <summary>연속 좌표 함수(y 위쪽 증가, 알파 0이면 빈 곳)를 ss×ss 슈퍼샘플링해 그린다.</summary>
            public void Render(Func<float, float, Color> F, int Ss)
            {
                for (int Y = 0; Y < H; Y++)
                {
                    for (int X = 0; X < W; X++)
                    {
                        float R = 0, G = 0, B = 0, A = 0;
                        for (int Sy = 0; Sy < Ss; Sy++)
                        {
                            for (int Sx = 0; Sx < Ss; Sx++)
                            {
                                Color C = F(X + (Sx + 0.5f) / Ss, Y + (Sy + 0.5f) / Ss);
                                R += C.r * C.a; G += C.g * C.a; B += C.b * C.a; A += C.a;
                            }
                        }

                        float N = Ss * Ss;
                        P[Y * W + X] = A <= 0.0001f ? new Color(0, 0, 0, 0) : new Color(R / A, G / A, B / A, A / N);
                    }
                }
            }
        }

        private static float Cov(float D)
        {
            return Mathf.Clamp01(0.5f - D);
        }

        private static float Hash(int X, int Y, int Seed)
        {
            unchecked
            {
                uint H = (uint)(X * 374761393 + Y * 668265263 + Seed * 1274126177);
                H = (H ^ (H >> 13)) * 1274126177u;
                return ((H ^ (H >> 16)) & 0xFFFFFF) / (float)0x1000000;
            }
        }

        private static float Noise(float X, float Y, int Seed)
        {
            int Ix = Mathf.FloorToInt(X), Iy = Mathf.FloorToInt(Y);
            float Fx = X - Ix, Fy = Y - Iy;
            Fx = Fx * Fx * (3 - 2 * Fx); Fy = Fy * Fy * (3 - 2 * Fy);
            float A = Hash(Ix, Iy, Seed), B = Hash(Ix + 1, Iy, Seed), C = Hash(Ix, Iy + 1, Seed), D = Hash(Ix + 1, Iy + 1, Seed);
            return Mathf.Lerp(Mathf.Lerp(A, B, Fx), Mathf.Lerp(C, D, Fx), Fy);
        }

        private static float Fbm(float X, float Y, int Seed, int Oct)
        {
            float Sum = 0, Amp = 0.5f, Norm = 0;
            for (int I = 0; I < Oct; I++)
            {
                Sum += Amp * Noise(X, Y, Seed + I * 17);
                Norm += Amp; X *= 2f; Y *= 2f; Amp *= 0.5f;
            }

            return Sum / Norm;
        }

        private static Color Mul(Color C, float K)
        {
            return new Color(C.r * K, C.g * K, C.b * K, C.a);
        }

        private static Color WithA(Color C, float A)
        {
            return new Color(C.r, C.g, C.b, A);
        }

        private static Color Over(Color Dst, Color Src)
        {
            float Oa = Src.a + Dst.a * (1 - Src.a);
            if (Oa <= 0.0001f) return new Color(0, 0, 0, 0);
            return new Color((Src.r * Src.a + Dst.r * Dst.a * (1 - Src.a)) / Oa, (Src.g * Src.a + Dst.g * Dst.a * (1 - Src.a)) / Oa, (Src.b * Src.a + Dst.b * Dst.a * (1 - Src.a)) / Oa, Oa);
        }

        private static float SegDist(float Px, float Py, float Ax, float Ay, float Bx, float By, out float T)
        {
            float Dx = Bx - Ax, Dy = By - Ay;
            float L2 = Dx * Dx + Dy * Dy;
            T = L2 <= 0 ? 0 : Mathf.Clamp01(((Px - Ax) * Dx + (Py - Ay) * Dy) / L2);
            float Cx = Ax + Dx * T, Cy = Ay + Dy * T;
            return Mathf.Sqrt((Px - Cx) * (Px - Cx) + (Py - Cy) * (Py - Cy));
        }

        private static float EdgeDist(float X, float Y, int W, int H)
        {
            return Mathf.Min(Mathf.Min(X, Y), Mathf.Min(W - X, H - Y));
        }

        // ================= 저장·임포트 =================

        private static void Save(Tex T, string Path, Vector4 Border, bool bSprite = true)
        {
            Texture2D Image = new Texture2D(T.W, T.H, TextureFormat.RGBA32, false);
            Image.SetPixels(T.P);
            Image.Apply();
            File.WriteAllBytes(Path, Image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(Image);
            AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceUpdate);

            TextureImporter Importer = (TextureImporter)AssetImporter.GetAtPath(Path);
            Importer.textureType = TextureImporterType.Sprite;
            Importer.spriteImportMode = SpriteImportMode.Single;
            Importer.alphaIsTransparency = true;
            Importer.mipmapEnabled = false;
            Importer.filterMode = FilterMode.Bilinear;
            Importer.textureCompression = TextureImporterCompression.Uncompressed;
            Importer.maxTextureSize = 2048;
            Importer.spriteBorder = Border; // (left, bottom, right, top) 9-Slice
            Importer.SaveAndReimport();
        }

        // ================= 스프라이트 =================

        private static Tex PanelMain()
        {
            Tex T = new Tex(256, 256);
            T.Render((X, Y) =>
            {
                float G = Fbm(X * 0.012f, Y * 0.32f, 3, 4);
                Color C = Color.Lerp(Hex("#1B1815"), Hex("#2A241F"), G);
                C = Mul(C, 0.95f + 0.1f * Hash((int)X, (int)Y, 9));
                float D = EdgeDist(X, Y, 256, 256);
                bool bCorner = (X < 46 || X > 210) && (Y < 46 || Y > 210);
                float Line1 = Cov(Mathf.Abs(D - 7f) - (bCorner ? 1.8f : 1.0f));
                float Line2 = Cov(Mathf.Abs(D - 13f) - 0.6f) * 0.38f;
                float Cx = X < 128 ? X : 256 - X, Cy = Y < 128 ? Y : 256 - Y;
                float Diamond = Cov((Mathf.Abs(Cx - 12f) + Mathf.Abs(Cy - 12f)) - 6f);
                float Inner = Cov(Mathf.Abs(D - 3f) - 0.5f) * 0.25f;
                C = Over(C, WithA(Brass, Line1 * 0.9f));
                C = Over(C, WithA(Brass, Line2));
                C = Over(C, WithA(Gold, Diamond * 0.9f));
                C = Over(C, WithA(Brass, Inner));
                return C;
            }, 1);
            return T;
        }

        private static Tex Slot()
        {
            Tex T = new Tex(128, 128);
            T.Render((X, Y) =>
            {
                float N = Fbm(X * 0.05f, Y * 0.05f, 5, 3);
                Color C = Color.Lerp(Hex("#201D1A"), Hex("#2A2622"), N);
                C = Mul(C, 0.96f + 0.08f * Hash((int)X, (int)Y, 4));
                // 빈 칸 전통 문양: 네 잎 꽃 + 이중 원 (은은하게)
                float Dx = X - 64f, Dy = Y - 64f, R = Mathf.Sqrt(Dx * Dx + Dy * Dy), A = Mathf.Atan2(Dy, Dx);
                float Petal = Mathf.Abs(R - 24f * (0.55f + 0.45f * Mathf.Abs(Mathf.Cos(2f * A))));
                float Motif = Cov(Petal - 0.9f) + Cov(Mathf.Abs(R - 40f) - 0.7f) * 0.7f + Cov(Mathf.Abs(R - 6f) - 0.8f);
                C = Over(C, WithA(Brass, Mathf.Clamp01(Motif) * 0.11f));
                float D = EdgeDist(X, Y, 128, 128);
                C = Over(C, WithA(BrassDark, Cov(D - 2f) * 1f));           // 테두리
                C = Over(C, WithA(Brass, Cov(Mathf.Abs(D - 3.5f) - 0.5f) * 0.28f)); // 안쪽 광택선
                return C;
            }, 1);
            return T;
        }

        private static Tex SlotSelected(bool bGlow)
        {
            Tex T = new Tex(128, 128);
            T.Render((X, Y) =>
            {
                float D = EdgeDist(X, Y, 128, 128);
                float Line = Cov(Mathf.Abs(D - 2f) - (bGlow ? 1.6f : 1.1f));
                float Glow = (bGlow ? 0.32f : 0.12f) * Mathf.Exp(-D / (bGlow ? 7f : 4f)) * (D > 3f ? 1f : 0f);
                float Cx = X < 64 ? X : 128 - X, Cy = Y < 64 ? Y : 128 - Y;
                float Diamond = bGlow ? Cov((Mathf.Abs(Cx - 2f) + Mathf.Abs(Cy - 2f)) - 5f) : 0f;
                Color C = new Color(0, 0, 0, 0);
                C = Over(C, WithA(Gold, Glow));
                C = Over(C, WithA(bGlow ? Gold : GoldLight, Line));
                C = Over(C, WithA(GoldLight, Diamond));
                return C;
            }, 1);
            return T;
        }

        private static Tex Tab(bool bActive)
        {
            Tex T = new Tex(256, 72);
            T.Render((X, Y) =>
            {
                // 모서리를 살짝 깎은 사각형
                float Cx = Mathf.Abs(X - 128f) - (128f - 8f), Cy = Mathf.Abs(Y - 36f) - (36f - 8f);
                float Sd = Mathf.Min(Mathf.Max(Cx, Cy), 0f) + Mathf.Sqrt(Mathf.Max(Cx, 0f) * Mathf.Max(Cx, 0f) + Mathf.Max(Cy, 0f) * Mathf.Max(Cy, 0f)) - 8f;
                float Inside = Cov(Sd);
                if (Inside <= 0f) return new Color(0, 0, 0, 0);
                float N = Fbm(X * 0.03f, Y * 0.5f, 7, 3);
                Color C;
                if (bActive)
                {
                    C = Color.Lerp(Hex("#8E7143"), Hex("#D8B873"), Mathf.Clamp01((Y - 6f) / 60f) * 0.8f + 0.2f * N);
                    C = Over(C, WithA(Hex("#FFF2C8"), 0.18f * Mathf.Exp(-Mathf.Abs(Y - 62f) / 6f)));
                    C = Over(C, WithA(GoldLight, Cov(Mathf.Abs(Sd + 2f) - 1f) * 0.95f));
                }
                else
                {
                    C = Color.Lerp(Hex("#1B1815"), Hex("#25201B"), N);
                    C = Over(C, WithA(Hex("#5A4A33"), Cov(Mathf.Abs(Sd + 1.5f) - 0.9f)));
                    C = Over(C, WithA(Brass, Cov(Mathf.Abs(Sd + 5f) - 0.5f) * 0.18f));
                }

                C.a = Inside;
                return C;
            }, 1);
            return T;
        }

        private static Tex Hanji()
        {
            Tex T = new Tex(256, 256);
            T.Render((X, Y) =>
            {
                float D0 = EdgeDist(X, Y, 256, 256);
                float D = D0 + (Fbm(X * 0.06f, Y * 0.06f, 21, 3) - 0.5f) * 9f;
                float Alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((D - 1f) / 3f));
                if (Alpha <= 0f) return new Color(0, 0, 0, 0);
                float Paper = 0.93f + 0.12f * Fbm(X * 0.03f, Y * 0.03f, 31, 4);
                float Fiber = (Noise(X * 0.55f, Y * 0.05f, 41) - 0.5f) * 0.07f + (Noise(X * 0.05f, Y * 0.6f, 43) - 0.5f) * 0.05f;
                float Speck = Hash((int)X, (int)Y, 51) > 0.992f ? -0.12f : 0f;
                Color C = Mul(Hex("#D8C4A5"), Paper + Fiber + Speck);
                float Edge = Mathf.Clamp01(1f - D / 24f);
                C = Color.Lerp(C, Hex("#7B6040"), Edge * Edge * 0.6f);
                C = Over(C, WithA(Hex("#6B5238"), Cov(Mathf.Abs(D - 11f) - 0.7f) * 0.32f));
                C.a = Alpha;
                return C;
            }, 1);
            return T;
        }

        private static Tex Brush(int W, int H, Color Base, float Amp, int Seed)
        {
            Tex T = new Tex(W, H);
            float Mid = H * 0.5f, Half = H * 0.30f;
            T.Render((X, Y) =>
            {
                float Top = Mid + Half + (Fbm(X * 0.025f, Seed, Seed, 3) - 0.5f) * 2f * Amp;
                float Bot = Mid - Half - (Fbm(X * 0.025f, Seed + 50, Seed + 7, 3) - 0.5f) * 2f * Amp;
                float L = H * 0.12f + Noise(Y * 0.09f, Seed, Seed + 2) * H * 0.55f;
                float R = W - H * 0.12f - Noise(Y * 0.09f, Seed + 9, Seed + 3) * H * 0.55f;
                float A = Mathf.Clamp01(Top - Y + 0.5f) * Mathf.Clamp01(Y - Bot + 0.5f) * Mathf.Clamp01(X - L + 0.5f) * Mathf.Clamp01(R - X + 0.5f);
                if (A <= 0f) return new Color(0, 0, 0, 0);
                // 마른 붓: 끝으로 갈수록 가로 결을 따라 털이 갈라진다
                float Streak = Noise(X * 0.03f, Y * 1.4f, Seed + 11);
                float EndDist = Mathf.Min(X - L, R - X);
                float Dry = Mathf.Clamp01(EndDist / (H * 0.7f));
                if (Streak > 0.5f + 0.5f * Dry) A *= 0.25f;
                float Bright = 0.82f + 0.35f * Streak + 0.1f * (Noise(X * 0.2f, Y * 0.2f, Seed + 31) - 0.5f);
                Color C = Mul(Base, Bright);
                C.a = A;
                return C;
            }, 1);
            return T;
        }

        private static Tex Divider()
        {
            Tex T = new Tex(256, 4);
            T.Render((X, Y) =>
            {
                float Fade = Mathf.Clamp01(Mathf.Min(X, 256f - X) / 64f);
                float Line = Cov(Mathf.Abs(Y - 2f) - 0.7f);
                return new Color(1, 1, 1, Line * Fade);
            }, 1);
            return T;
        }

        /// <summary>
        /// [2026-11-04 추가] 전체 화면 먹색 반투명 오버레이. 알파는 이 PNG에 이미 구워져 있다(중앙 약 0.45, 가장자리 약 0.75, 위·아래 띠 조금 더 진함).
        /// Image 색은 흰색(알파 1)으로 두고 CanvasGroup 알파도 1일 때만 이 값이 최종 투명도가 된다 — 알파를 중복 적용하지 않는다.
        /// 게임 월드는 가운데가 가장 잘 보이고 패널이 없는 가장자리는 시선이 UI로 모이도록 살짝 어둡다.
        /// </summary>
        private static Tex Dimmer()
        {
            Tex T = new Tex(512, 288);
            T.Render((X, Y) =>
            {
                float U = X / 512f * 2f - 1f, V = Y / 288f * 2f - 1f;
                float Edge = Mathf.Clamp01(U * U * 0.55f + V * V * 0.9f);
                float Band = Mathf.Clamp01((Mathf.Abs(V) - 0.62f) / 0.38f);   // 위·아래 끝 (제목·안내 문구 가독성)
                float A = 0.48f + 0.26f * Edge * Edge + 0.10f * Band;
                Color C = Hex("#0D0B09");
                C.a = Mathf.Clamp01(A);
                return C;
            }, 1);
            return T;
        }

        /// <summary>
        /// [2026-11-04 추가] 수묵화 먹 번짐 알파 마스크 (T_UI_InkWash, 2048×1152, 16:9). 게임 화면 위에 합성되는 UI 배경 효과이며 월드를 교체하지 않는다.
        /// 구성: 둥근 사각형 기본형 → 저주파(큰 번짐 덩어리)·중주파·붓결 방향 노이즈로 경계 왜곡 → 중심 알파 ~0.66~0.78(먹 농담 얼룩),
        /// 경계에서 부드럽게 0으로(젖은 번짐 헤일로 포함), 가장자리에는 마른 붓 틈(가로·세로 붓결)과 먹 튀김 점. 색은 먹색~흑갈색.
        /// 이미지 영역은 인벤토리 콘텐츠(1920×1080)의 1.1배로 깔리고, 먹 번짐 경계는 화면 가장자리 여백(약 100px) 안에서 일어난다.
        /// </summary>
        private static Tex InkWash()
        {
            const int W = 2048, H = 1152;
            Tex T = new Tex(W, H);
            T.Render((X, Y) =>
            {
                float U = X / W * 2f - 1f, V = Y / H * 2f - 1f;

                // 도메인 워핑: 좌표 자체를 노이즈로 흔들어 경계가 구름처럼 휘어 번지게 한다 (직선·사각형 경계 제거)
                float Wu = (Fbm(U * 2.0f + 11f, V * 2.0f + 3f, 201, 4) - 0.5f) * 2f;
                float Wv = (Fbm(U * 2.0f + 5f, V * 2.0f + 9f, 203, 4) - 0.5f) * 2f;
                float Su = (Fbm(U * 6.5f + 2f, V * 6.5f + 8f, 205, 4) - 0.5f) * 2f;
                float Sv = (Fbm(U * 6.5f + 7f, V * 6.5f + 1f, 207, 4) - 0.5f) * 2f;
                float Uw = U + 0.17f * Wu + 0.045f * Su;
                float Vw = V + 0.17f * Wv + 0.045f * Sv;

                // 기본형: 거의 사각형에 가까운 둥근 사각형 (UI 영역을 균일하게 덮고 모서리까지 먹이 닿게)
                const float A = 0.92f, B = 0.92f, P = 8f;
                float R = Mathf.Pow(Mathf.Pow(Mathf.Abs(Uw) / A, P) + Mathf.Pow(Mathf.Abs(Vw) / B, P), 1f / P);

                // 번짐 농도 D: 0(마른 종이) ~ 1(진한 먹). 경계 폭 0.13 — 가파르게 번지되 부드럽게
                float D = Mathf.Clamp01((1.04f - R) / 0.13f);
                float Core = Mathf.Lerp(0.78f, 0.90f, Fbm(U * 2.4f + 9f, V * 2.4f + 2f, 131, 4));   // 먹의 농담
                float Alpha = Core * Mathf.SmoothStep(0f, 1f, D);
                Alpha *= 0.86f + 0.26f * Fbm(U * 7f + 4f, V * 7f + 8f, 141, 4);

                // 마른 붓 틈: 번지는 경계대에서만 약하게, 변 방향 붓결로 먹이 갈라진다
                float Wh = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Abs(V) / B - Mathf.Abs(U) / A) / 0.40f + 0.5f));
                float Band = Mathf.Clamp01(1f - Mathf.Abs(D - 0.35f) / 0.35f);
                float Bristle = Mathf.Lerp(Noise(X * 0.30f, Y * 0.04f, 151), Noise(X * 0.04f, Y * 0.30f, 153), Wh);
                Alpha *= Mathf.Lerp(1f, 0.55f + 0.8f * Bristle, Band * 0.62f);

                // 먹 튀김: 경계 바깥에 흩뿌려진 작은 점
                float Spatter = Noise(X * 0.30f, Y * 0.30f, 161);
                if (Spatter > 0.86f && R > 1.03f && R < 1.14f) Alpha = Mathf.Max(Alpha, 0.34f * ((Spatter - 0.86f) / 0.14f));

                // 종이 섬유 같은 미세 변화 + 이미지 가장자리는 부드럽게 0으로 (넓은 화면에서 이미지 경계가 보이지 않게)
                Alpha *= 0.95f + 0.05f * Hash((int)X, (int)Y, 171);
                float Border = Mathf.Min(Mathf.Min(X, W - X), Mathf.Min(Y, H - Y));
                Alpha *= Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Border / 90f));

                Color Ink = Color.Lerp(Hex("#0B0908"), Hex("#221B16"), Fbm(U * 3.5f + 2f, V * 3.5f + 6f, 181, 3));
                Ink.a = Mathf.Clamp01(Alpha);
                return Ink;
            }, 1);
            return T;
        }

        // (이전 불투명 배경 — 더 이상 쓰지 않는다)
        private static Tex Backdrop()
        {
            Tex T = new Tex(1024, 576);
            T.Render((X, Y) =>
            {
                float V = Y / 576f;
                Color C = Color.Lerp(Hex("#0D0C0A"), Hex("#1B1816"), V);
                // 달빛 번짐 + 달 (우상단)
                float Mx = 640f, My = 505f;
                float Dm = Mathf.Sqrt((X - Mx) * (X - Mx) + (Y - My) * (Y - My));
                C = Over(C, WithA(Hex("#CFC6B5"), 0.16f * Mathf.Exp(-Mathf.Max(Dm - 22f, 0f) / 55f)));
                float Moon = Cov(Dm - 22f) * 0.62f * (0.88f + 0.12f * Fbm(X * 0.25f, Y * 0.25f, 91, 3)); // 달 표면의 옅은 얼룩
                C = Over(C, WithA(Hex("#E8DDCB"), Moon));
                // 구름 띠
                float Cl = Mathf.SmoothStep(0.55f, 0.85f, Fbm(X * 0.006f, Y * 0.03f, 61, 4));
                C = Over(C, WithA(Hex("#2A2622"), Cl * 0.35f * Mathf.Clamp01((Y - 250f) / 200f)));
                // 먼 산 능선 두 겹
                float R1 = 170f + 70f * Fbm(X * 0.004f, 3f, 71, 4);
                float R2 = 105f + 50f * Fbm(X * 0.006f, 9f, 73, 4);
                C = Over(C, WithA(Hex("#14110F"), Cov(Y - R1) * 0.9f));
                C = Over(C, WithA(Hex("#0B0A09"), Cov(Y - R2) * 0.95f));
                // 비네팅 + 입자
                float Vx = (X / 1024f - 0.5f) * 2f, Vy = (Y / 576f - 0.5f) * 2f;
                float Vig = Mathf.Clamp01(1f - 0.45f * (Vx * Vx * 0.7f + Vy * Vy));
                C = Mul(C, Vig * (0.97f + 0.06f * Hash((int)X, (int)Y, 81)));
                C.a = 1f;
                return C;
            }, 1);
            return T;
        }

        // ================= 아이콘 =================

        private static Tex Coin()
        {
            Tex T = new Tex(128, 128);
            T.Render((X, Y) =>
            {
                float Dx = X - 64f, Dy = Y - 64f, R = Mathf.Sqrt(Dx * Dx + Dy * Dy);
                float Body = Cov(R - 58f);
                if (Body <= 0f) return new Color(0, 0, 0, 0);
                float Light = Mathf.Clamp01(0.5f + (-Dx + Dy) / 120f);
                Color C = Color.Lerp(Hex("#8A6A34"), Hex("#E8CB86"), Light);
                C = Over(C, WithA(Hex("#5E4524"), Cov(Mathf.Abs(R - 54f) - 2.5f)));   // 테두리 홈
                C = Over(C, WithA(Hex("#F7E4A8"), Cov(Mathf.Abs(R - 49f) - 1.2f) * 0.55f));
                float Hole = Mathf.Max(Mathf.Abs(Dx), Mathf.Abs(Dy)) - 14f;
                C = Over(C, WithA(Hex("#4A3719"), Cov(Mathf.Abs(Hole - 2.5f) - 2f)));
                float A = Body * (1f - Cov(Hole));
                C.a = A;
                return C;
            }, 3);
            return T;
        }

        private static Tex Heart()
        {
            Tex T = new Tex(64, 64);
            T.Render((X, Y) =>
            {
                float Px = (X - 32f) / 24f, Py = (Y - 30f) / 24f;
                float F = Mathf.Pow(Px * Px + Py * Py - 1f, 3f) - Px * Px * Py * Py * Py;
                if (F > 0f) return new Color(0, 0, 0, 0);
                float Light = Mathf.Clamp01(0.5f + (-Px + Py) * 0.4f);
                return Color.Lerp(Hex("#7A2A25"), Hex("#C8483C"), Light);
            }, 3);
            return T;
        }

        private static Tex IconPotion()
        {
            Tex T = new Tex(128, 128);
            T.Render((X, Y) =>
            {
                float D1 = Mathf.Sqrt((X - 64f) * (X - 64f) + (Y - 40f) * (Y - 40f));
                float D2 = Mathf.Sqrt((X - 64f) * (X - 64f) + (Y - 86f) * (Y - 86f));
                // 호리병 = 큰 원 + 작은 원의 합집합 (허리가 잘록하게)
                float Sd = Mathf.Min(D1 - 33f, D2 - 20f);
                Color C = new Color(0, 0, 0, 0);
                // 코르크
                float Cork = Cov(Mathf.Max(Mathf.Abs(X - 64f) - 7f, Mathf.Abs(Y - 114f) - 6f));
                C = Over(C, WithA(Hex("#8B6A44"), Cork));
                if (Sd < 0.5f)
                {
                    float Dx = (X - 60f) / 40f, Dy = (Y - 70f) / 50f;
                    float Light = Mathf.Clamp01(0.55f + (-Dx + Dy) * 0.6f);
                    Color Body = Color.Lerp(Hex("#6E241E"), Hex("#D4503F"), Light);
                    Body = Color.Lerp(Body, Hex("#3A1310"), Mathf.Clamp01((Sd + 3f) / 3f)); // 윤곽 어둡게
                    float Aa = Cov(Sd);
                    C = Over(C, WithA(Body, Aa));
                    // 하이라이트
                    float Hl = Mathf.Exp(-(((X - 46f) * (X - 46f)) / 30f + ((Y - 54f) * (Y - 54f)) / 90f));
                    C = Over(C, WithA(Hex("#FFD9CC"), Hl * 0.5f * Aa));
                    // 꽃 문양
                    float Fx = X - 64f, Fy = Y - 36f, Fr = Mathf.Sqrt(Fx * Fx + Fy * Fy), Fa = Mathf.Atan2(Fy, Fx);
                    float Petal = Mathf.Abs(Fr - 9f * (0.5f + 0.5f * Mathf.Abs(Mathf.Cos(2.5f * Fa)))) - 1.5f;
                    C = Over(C, WithA(Hex("#F3D8C6"), Cov(Petal) * 0.9f * Aa));
                    C = Over(C, WithA(Hex("#E0B46A"), Cov(Fr - 3f) * Aa));
                    // 허리끈
                    float Cord = Cov(Mathf.Abs(Y - 68f) - 2.4f);
                    C = Over(C, WithA(Hex("#C9A468"), Cord * Aa));
                    C = Over(C, WithA(Hex("#C9A468"), Cov(Mathf.Sqrt((X - 64f) * (X - 64f) + (Y - 68f) * (Y - 68f)) - 4.5f) * Aa));
                }

                return C;
            }, 3);
            return T;
        }

        private static Tex IconSword()
        {
            Tex T = new Tex(128, 128);
            T.Render((X, Y) =>
            {
                Color C = new Color(0, 0, 0, 0);
                // 손잡이 + 감김
                float Tg;
                float Dg = SegDist(X, Y, 33f, 33f, 17f, 17f, out Tg);
                Color Grip = Mathf.FloorToInt(Tg * 7f) % 2 == 0 ? Hex("#5A2A25") : Hex("#7A3A32");
                C = Over(C, WithA(Grip, Cov(Dg - 4.4f)));
                C = Over(C, WithA(Hex("#B8975A"), Cov(Mathf.Sqrt((X - 14f) * (X - 14f) + (Y - 14f) * (Y - 14f)) - 6f))); // 둥근 마개
                // 날 (끝으로 갈수록 가늘어짐)
                float Tb;
                float Db = SegDist(X, Y, 42f, 42f, 112f, 112f, out Tb);
                float Rb = Mathf.Lerp(6.5f, 0.8f, Mathf.Pow(Tb, 2.4f));
                float Blade = Cov(Db - Rb);
                Color Steel = Color.Lerp(Hex("#8A939A"), Hex("#E4E8EA"), Mathf.Clamp01(1f - Db / Mathf.Max(Rb, 0.5f) * 0.9f));
                if (Db < 1.1f) Steel = Hex("#F7F9F9");
                C = Over(C, WithA(Steel, Blade));
                // 가드 (황동)
                float Tv;
                float Dv = SegDist(X, Y, 28f, 52f, 52f, 28f, out Tv);
                C = Over(C, WithA(Hex("#7A6038"), Cov(Dv - 4.8f)));
                C = Over(C, WithA(Hex("#CDA865"), Cov(Dv - 3.4f)));
                return C;
            }, 3);
            return T;
        }

        private static Tex IconBow()
        {
            Tex T = new Tex(128, 128);
            T.Render((X, Y) =>
            {
                Color C = new Color(0, 0, 0, 0);
                float Dx = X - 100f, Dy = Y - 64f, R = Mathf.Sqrt(Dx * Dx + Dy * Dy);
                float Ang = Mathf.Atan2(Dy, Dx) * Mathf.Rad2Deg;
                float Off = Mathf.Abs(Mathf.Abs(Ang) - 180f);      // 180° 기준 편차
                if (Off < 52f)
                {
                    float Th = Mathf.Lerp(5.2f, 2.2f, Off / 52f);
                    float Limb = Cov(Mathf.Abs(R - 62f) - Th);
                    Color Wood = Color.Lerp(Hex("#6B4524"), Hex("#B07B45"), Mathf.Clamp01(0.5f + (Y - 64f) / 100f * (X < 60f ? 1 : -1) * 0.4f));
                    C = Over(C, WithA(Wood, Limb));
                }

                // 시위
                float Ts;
                float Ds = SegDist(X, Y, 100f + 62f * Mathf.Cos(128f * Mathf.Deg2Rad), 64f + 62f * Mathf.Sin(128f * Mathf.Deg2Rad), 100f + 62f * Mathf.Cos(-128f * Mathf.Deg2Rad), 64f + 62f * Mathf.Sin(-128f * Mathf.Deg2Rad), out Ts);
                C = Over(C, WithA(Hex("#D8C8A0"), Cov(Ds - 0.9f) * 0.9f));
                // 화살
                float Ta;
                float Da = SegDist(X, Y, 50f, 64f, 112f, 64f, out Ta);
                C = Over(C, WithA(Hex("#C9A468"), Cov(Da - 1.7f)));
                float Head = Cov(Mathf.Abs(Y - 64f) - Mathf.Max(0f, (122f - X)) * 0.42f) * Cov(X - 106f) * Cov(122f - X);
                C = Over(C, WithA(Hex("#D5D9DC"), Head));
                float Fl = Cov(Mathf.Abs(Y - 64f) - Mathf.Lerp(7f, 1.5f, Mathf.Clamp01((X - 50f) / 14f))) * Cov(X - 50f) * Cov(64f - X);
                C = Over(C, WithA(Hex("#8F3A32"), Fl));
                return C;
            }, 3);
            return T;
        }

        private static Tex TabGrid()
        {
            Tex T = new Tex(64, 64);
            T.Render((X, Y) =>
            {
                float A = 0f;
                for (int Ix = 0; Ix < 3; Ix++)
                    for (int Iy = 0; Iy < 3; Iy++)
                        A = Mathf.Max(A, Cov(Mathf.Max(Mathf.Abs(X - (13f + Ix * 19f)) - 7f, Mathf.Abs(Y - (13f + Iy * 19f)) - 7f)));
                return new Color(1, 1, 1, A);
            }, 2);
            return T;
        }

        private static Tex TabFlask()
        {
            Tex T = new Tex(64, 64);
            T.Render((X, Y) =>
            {
                float Body = Cov(Mathf.Sqrt((X - 32f) * (X - 32f) + (Y - 22f) * (Y - 22f)) - 17f);
                float Neck = Cov(Mathf.Max(Mathf.Abs(X - 32f) - 6f, Mathf.Abs(Y - 46f) - 11f));
                float Lip = Cov(Mathf.Max(Mathf.Abs(X - 32f) - 10f, Mathf.Abs(Y - 58f) - 2.5f));
                float Shine = Cov(Mathf.Sqrt((X - 25f) * (X - 25f) + (Y - 24f) * (Y - 24f)) - 4f) * 0.0f;
                return new Color(1, 1, 1, Mathf.Max(Mathf.Max(Body, Neck), Mathf.Max(Lip, Shine)));
            }, 2);
            return T;
        }

        private static Tex TabSwords()
        {
            Tex T = new Tex(64, 64);
            T.Render((X, Y) =>
            {
                float Tt;
                float A1 = Cov(SegDist(X, Y, 10f, 10f, 56f, 56f, out Tt) - 3.2f);
                float A2 = Cov(SegDist(X, Y, 10f, 56f, 56f, 10f, out Tt) - 3.2f);
                float G1 = Cov(SegDist(X, Y, 17f, 29f, 29f, 17f, out Tt) - 2.4f);
                float G2 = Cov(SegDist(X, Y, 17f, 35f, 29f, 47f, out Tt) - 2.4f);
                return new Color(1, 1, 1, Mathf.Max(Mathf.Max(A1, A2), Mathf.Max(G1, G2)));
            }, 2);
            return T;
        }

        // ================= [2026-11-08 추가] 섹션 재구성용 추가 스프라이트 =================

        /// <summary>장비 카드 자물쇠 (동료 점유 표시). 황동 몸통 + 고리, 기존 아이콘 팔레트.</summary>
        private static Tex IconLock()
        {
            Tex T = new Tex(64, 64);
            T.Render((X, Y) =>
            {
                Color C = new Color(0, 0, 0, 0);
                // 고리: 중심 (32, 40) 반지름 13의 위쪽 반원 (Y가 아래로 갈수록 커지는 좌표계가 아니라 Tex는 Y 위가 큼 → 위쪽 = Y 큰 쪽)
                float Dx = X - 32f, Dy = Y - 38f, R = Mathf.Sqrt(Dx * Dx + Dy * Dy);
                float Shackle = Y >= 38f ? Cov(Mathf.Abs(R - 13f) - 3.2f) : Cov(Mathf.Abs(Mathf.Abs(Dx) - 13f) - 3.2f) * Cov(30f - Y);
                C = Over(C, WithA(Hex("#6E5A36"), Shackle));
                C = Over(C, WithA(Hex("#CDA865"), Shackle * Cov(Mathf.Abs(R - 13f) - 1.4f) * (Y >= 38f ? 1f : 0f)));
                // 몸통: 둥근 사각 (10..54) × (8..34)
                float Bx = Mathf.Abs(X - 32f) - 18f, By = Mathf.Abs(Y - 21f) - 9f;
                float Sd = Mathf.Min(Mathf.Max(Bx, By), 0f) + Mathf.Sqrt(Mathf.Max(Bx, 0f) * Mathf.Max(Bx, 0f) + Mathf.Max(By, 0f) * Mathf.Max(By, 0f)) - 4f;
                float Body = Cov(Sd);
                Color Brassy = Color.Lerp(Hex("#7A6038"), Hex("#D8B873"), Mathf.Clamp01(0.35f + (Y - 8f) / 40f));
                C = Over(C, WithA(Brassy, Body));
                C = Over(C, WithA(Hex("#5E4524"), Cov(Mathf.Abs(Sd + 1.5f) - 1f) * Body));
                // 열쇠 구멍
                float Hole = Mathf.Min(Mathf.Sqrt(Dx * Dx + (Y - 24f) * (Y - 24f)) - 3.2f, Mathf.Max(Mathf.Abs(Dx) - 1.6f, Mathf.Abs(Y - 17f) - 5f));
                C = Over(C, WithA(Hex("#2B211A"), Cov(Hole)));
                return C;
            }, 3);
            return T;
        }

        /// <summary>물약 게이지 칸: 흰색 붓 자국(알파만 모양). 채움/빈 칸 색은 InventoryUiTheme가 틴트로 정한다.</summary>
        private static Tex GaugeCell()
        {
            Tex T = new Tex(32, 44);
            T.Render((X, Y) =>
            {
                float Wob = (Fbm(X * 0.18f, Y * 0.12f, 21, 2) - 0.5f) * 2.2f; // 붓 가장자리 떨림
                float Bx = Mathf.Abs(X - 16f) - 11f + Wob * 0.5f, By = Mathf.Abs(Y - 22f) - 17f + Wob;
                float Sd = Mathf.Min(Mathf.Max(Bx, By), 0f) + Mathf.Sqrt(Mathf.Max(Bx, 0f) * Mathf.Max(Bx, 0f) + Mathf.Max(By, 0f) * Mathf.Max(By, 0f)) - 3f;
                float A = Cov(Sd);
                if (A <= 0f) return new Color(0, 0, 0, 0);
                float Grain = 0.86f + 0.14f * Fbm(X * 0.3f, Y * 0.3f, 23, 2); // 먹 농담
                return new Color(Grain, Grain, Grain, A);
            }, 2);
            return T;
        }

        /// <summary>[2026-11-08 추가] 섹션 재구성에 필요한 스프라이트 2개만 생성한다 (기존 19개는 건드리지 않음).</summary>
        [MenuItem("ProjectEXO/UI/Generate Inventory Art (Lock, Gauge)")]
        public static void GenerateExtras()
        {
            Directory.CreateDirectory(SpriteDir);
            Directory.CreateDirectory(IconDir);
            try
            {
                Save(IconLock(), IconDir + "T_Icon_Lock.png", new Vector4(0, 0, 0, 0));
                Save(GaugeCell(), SpriteDir + "T_UI_GaugeCell.png", new Vector4(0, 0, 0, 0));
            }
            finally
            {
                AssetDatabase.Refresh();
            }

            Debug.Log("[InventoryUiArtGenerator] 추가 스프라이트 2개 생성 완료 (T_Icon_Lock, T_UI_GaugeCell)");
        }

        // ================= 실행 =================

        [MenuItem("ProjectEXO/UI/Generate Inventory Art")]
        public static void Generate()
        {
            Directory.CreateDirectory(SpriteDir);
            Directory.CreateDirectory(IconDir);
            try
            {
                Save(PanelMain(), SpriteDir + "T_UI_PanelMain.png", new Vector4(48, 48, 48, 48));
                Save(Slot(), SpriteDir + "T_UI_Slot.png", new Vector4(16, 16, 16, 16));
                Save(SlotSelected(true), SpriteDir + "T_UI_SlotSelected.png", new Vector4(16, 16, 16, 16));
                Save(SlotSelected(false), SpriteDir + "T_UI_SlotHover.png", new Vector4(16, 16, 16, 16));
                Save(Tab(false), SpriteDir + "T_UI_TabIdle.png", new Vector4(20, 20, 20, 20));
                Save(Tab(true), SpriteDir + "T_UI_TabActive.png", new Vector4(20, 20, 20, 20));
                Save(Hanji(), SpriteDir + "T_UI_Hanji.png", new Vector4(40, 40, 40, 40));
                Save(Brush(512, 128, RedBrush, 7f, 3), SpriteDir + "T_UI_BrushButton.png", new Vector4(110, 40, 110, 40));
                Save(Brush(256, 64, Hex("#8A3F36"), 3.5f, 11), SpriteDir + "T_UI_BrushTag.png", new Vector4(50, 20, 50, 20));
                Save(Divider(), SpriteDir + "T_UI_Divider.png", new Vector4(0, 0, 0, 0));
                // [2026-11-04 변경] 불투명 Backdrop(달·산 그림)이 게임 월드를 전부 가려서 반투명 비네팅 Dimmer로 교체
                Save(InkWash(), SpriteDir + "T_UI_InkWash.png", new Vector4(0, 0, 0, 0)); // [2026-11-04 변경] 비네팅 Dimmer → 수묵화 먹 번짐 마스크
                Save(Coin(), IconDir + "T_Icon_Coin.png", new Vector4(0, 0, 0, 0));
                Save(Heart(), IconDir + "T_Icon_Heart.png", new Vector4(0, 0, 0, 0));
                Save(IconPotion(), IconDir + "T_Icon_Potion.png", new Vector4(0, 0, 0, 0));
                Save(IconSword(), IconDir + "T_Icon_Sword.png", new Vector4(0, 0, 0, 0));
                Save(IconBow(), IconDir + "T_Icon_Bow.png", new Vector4(0, 0, 0, 0));
                Save(TabGrid(), IconDir + "T_Icon_TabAll.png", new Vector4(0, 0, 0, 0));
                Save(TabFlask(), IconDir + "T_Icon_TabConsumable.png", new Vector4(0, 0, 0, 0));
                Save(TabSwords(), IconDir + "T_Icon_TabEquipment.png", new Vector4(0, 0, 0, 0));
            }
            finally
            {
                AssetDatabase.Refresh();
            }

            Debug.Log("[InventoryUiArtGenerator] 인벤토리 UI 스프라이트 19개 생성 완료 (Assets/Art/UI)");
        }
    }
}
