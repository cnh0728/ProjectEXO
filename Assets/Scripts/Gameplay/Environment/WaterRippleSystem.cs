using ProjectEXO.Combat.Data;
using Unity.Profiling;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-10 추가] 상호작용 물결 시뮬레이션 (표시 전용, 네트워크 동기화 없음 — 각 피어가 자기 화면의 사건으로 계산).
    /// 수면 Renderer 경계(XZ 사각, 윗면 높이)를 덮는 상태 RT를 고정 스텝마다 파동 방정식으로 갱신하고(SH_WaterRippleSim),
    /// 결과를 전역 텍스처로 넘긴다. 물 셰이더는 WaterRipple.hlsl의 ApplyWaterRipple 한 줄로 노멀을 휜다(패스 추가 없음).
    /// 물결을 일으키려면 어디서든 <see cref="AddImpulse"/>(위치, 세기, 반경)를 부른다 — 발 접촉, 보스전 잔해 낙하 등.
    /// shortcut: 씬당 물 영역 1개(<see cref="Active"/>). 여러 물 영역이 생기면 등록 목록으로 바꿀 것.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WaterRippleSystem : MonoBehaviour
    {
        public const int MaxImpulsesPerStep = 16; // SH_WaterRippleSim의 MAX_IMPULSES와 같아야 한다

        [SerializeField] private WaterRippleData Data;
        [Tooltip("물결을 덮을 수면. 경계의 XZ 사각과 윗면 높이를 쓴다 (수평 평면 전제).")]
        [SerializeField] private Renderer SurfaceRenderer;
        [SerializeField] private Shader SimShader;
        // [2026-11-10 추가] 섬·기단·벽에서 반사시키려고 시작 때 수면 높이 단면을 마스크로 그린다
        [SerializeField] private Shader ObstacleSliceShader;

        private static readonly int RippleTexId = Shader.PropertyToID("_WaterRippleTex");
        private static readonly int RippleRectId = Shader.PropertyToID("_WaterRippleRect");
        private static readonly int RippleTexelId = Shader.PropertyToID("_WaterRippleTexel");
        private static readonly int RippleNormalId = Shader.PropertyToID("_WaterRippleNormalStrength");
        private static readonly int RippleDryId = Shader.PropertyToID("_WaterRippleDry"); // [2026-11-11 추가] 마른 바닥 표현
        // [2026-11-11 추가] 2단계 수면 메시 꺼짐 (WaterRippleTessellation.hlsl)
        private static readonly int RippleTessId = Shader.PropertyToID("_WaterRippleTess");
        private static readonly int RippleDisplaceId = Shader.PropertyToID("_WaterRippleDisplace");

        /// <summary>
        /// [2026-11-11 추가] 물 셰이더 규약: 테셀레이션 SubShader는 LOD 이 값 이상, 픽셀만 SubShader는 그 아래.
        /// 설정에서 끄면 수면 셰이더의 maximumLOD를 이 값 − 1로 낮춰 픽셀만 SubShader를 쓰게 한다 (테셀레이션 단계 자체가 빠짐).
        /// </summary>
        public const int TessellationLod = 300;
        private static bool bTessellationEnabled = true;

        /// <summary>[2026-11-11 추가] 수면 메시 꺼짐(테셀레이션) 사용 여부. 기본 켬. 메인 화면 설정(GameFlowController)이 넣는다.</summary>
        public static bool TessellationEnabled
        {
            get => bTessellationEnabled;
            set
            {
                bTessellationEnabled = value;
                if (Active != null) Active.ApplyTessellationSetting();
            }
        }
        private static readonly int CoeffId = Shader.PropertyToID("_RippleCoeff");
        private static readonly int RectSizeId = Shader.PropertyToID("_RippleRectSize");
        private static readonly int ImpulseCountId = Shader.PropertyToID("_ImpulseCount");
        private static readonly int ImpulsesId = Shader.PropertyToID("_Impulses");
        private static readonly int ObstacleMaskId = Shader.PropertyToID("_ObstacleMask");
        private static readonly ProfilerMarker SimulateMarker = new ProfilerMarker("WaterRippleSystem.Simulate");

        private RenderTexture Current;
        private RenderTexture Next;
        private RenderTexture ObstacleMask;
        private Material SimMaterial;
        private readonly Vector4[] Impulses = new Vector4[MaxImpulsesPerStep];
        private int ImpulseCount;
        private float Accumulator;
        private Vector2 RectMin;
        private Vector2 RectSize;
        private float SurfaceY;
        private Vector4 Coefficients;

        /// <summary>현재 활성 물 영역 (없으면 null).</summary>
        public static WaterRippleSystem Active { get; private set; }

        /// <summary>[2026-11-11 추가] 이 영역의 수치 (편집기 시험 버튼이 무거운 충격 값을 읽는다). 데이터가 비었으면 null.</summary>
        public FWaterRippleConfig Settings => Data != null ? Data.Settings : null;

        /// <summary>현재 높이 상태 RT (R = 높이 m). 검증용.</summary>
        public RenderTexture StateTexture => Current;
        /// <summary>장애물 마스크 (R = 1 벽). 검증용.</summary>
        public RenderTexture ObstacleMaskTexture => ObstacleMask;

        /// <summary>
        /// [2026-11-10 추가] 활성화하고 자원·장애물 마스크를 다시 만든다 (물결은 지워짐).
        /// 레벨 지형이 런타임에 바뀌었을 때, 그리고 편집 모드 검증에서 부른다.
        /// </summary>
        public bool Rebuild()
        {
            ReleaseResources();
            Active = this;
            return EnsureResources();
        }

        /// <summary>
        /// 위치(월드)에 물결을 일으킨다. Strength = 첫 충격 높이(m, 양수면 아래로 누름), Radius = 충격 반경(m).
        /// 활성 물 영역이 없거나 영역 밖이면 false. 한 스텝에 <see cref="MaxImpulsesPerStep"/>개를 넘으면 버린다.
        /// </summary>
        public static bool AddImpulse(Vector3 WorldPosition, float Strength, float Radius)
        {
            return Active != null && Active.Enqueue(WorldPosition, Strength, Radius, false);
        }

        /// <summary>
        /// [2026-11-11 추가] 무거운 충격(돌·잔해): 위치 둘레를 Depth(m)만큼 바로 눌러 구덩이를 만든다 (가우시안, 표준편차 = Radius m).
        /// AddImpulse는 물을 튀겨 내려 구덩이가 늦게 깊어지는 반면, 이것은 충격 순간이 가장 깊고 이후 물이 솟았다 퍼진다.
        /// 얕은 물에서 Depth가 물 깊이보다 크면 바닥이 드러난다 (WaterRipple.hlsl WaterRippleDryAmount). 같은 스텝 한도를 공유한다.
        /// </summary>
        public static bool AddDisplacement(Vector3 WorldPosition, float Depth, float Radius)
        {
            return Active != null && Active.Enqueue(WorldPosition, Depth, Radius, true);
        }

        /// <summary>이 위치(XZ)가 물 영역 안이면 수면 높이를 준다.</summary>
        public static bool TryGetSurfaceHeight(Vector3 WorldPosition, out float Height)
        {
            Height = 0f;
            if (Active == null || !Active.Contains(WorldPosition))
            {
                return false;
            }

            Height = Active.SurfaceY;
            return true;
        }

        private void OnEnable()
        {
            if (Active != null && Active != this)
            {
                Debug.LogWarning("[WaterRippleSystem] 물 영역이 이미 하나 있습니다. 이 영역으로 바꿉니다 (씬당 1개 전제).", this);
            }

            Active = this;
            if (!EnsureResources())
            {
                enabled = false;
            }
        }

        private void OnDisable()
        {
            Shutdown();
        }

        /// <summary>[2026-11-10 추가] 자원을 풀고 활성 영역에서 빠진다 (편집 모드 검증에서 OnDisable 대신 부른다).</summary>
        public void Shutdown()
        {
            if (Active == this)
            {
                Active = null;
                Shader.SetGlobalTexture(RippleTexId, Texture2D.blackTexture);
                Shader.SetGlobalVector(RippleTexelId, Vector4.zero);
                Shader.SetGlobalVector(RippleDryId, Vector4.zero); // [2026-11-11 추가]
                Shader.SetGlobalVector(RippleTessId, Vector4.zero);
                Shader.SetGlobalFloat(RippleDisplaceId, 0f);
                SetSurfaceShaderMaxLod(-1); // 셰이더 에셋 상태라 편집 모드까지 남지 않게 되돌린다
            }

            ReleaseResources();
        }

        private void LateUpdate()
        {
            FWaterRippleConfig Cfg = Data.Settings;
            Accumulator += Time.deltaTime;
            int Steps = 0;
            while (Accumulator >= Cfg.StepSeconds && Steps < Cfg.MaxStepsPerFrame)
            {
                Accumulator -= Cfg.StepSeconds;
                Steps++;
            }

            if (Steps == Cfg.MaxStepsPerFrame) Accumulator = 0f; // 긴 프레임은 따라잡지 않는다
            Simulate(Steps);
        }

        /// <summary>스텝을 N번 진행한다. 쌓인 충격은 첫 스텝에 한 번만 들어간다. 편집 모드 검증에서도 부른다.</summary>
        public void Simulate(int Steps)
        {
            if (!EnsureResources())
            {
                return;
            }

            using (SimulateMarker.Auto())
            {
                SimMaterial.SetVector(CoeffId, Coefficients);
                SimMaterial.SetVector(RectSizeId, new Vector4(RectSize.x, RectSize.y, 0f, 0f));
                for (int I = 0; I < Steps; I++)
                {
                    SimMaterial.SetInt(ImpulseCountId, I == 0 ? ImpulseCount : 0);
                    if (I == 0 && ImpulseCount > 0) SimMaterial.SetVectorArray(ImpulsesId, Impulses);
                    Graphics.Blit(Current, Next, SimMaterial, 0);
                    (Current, Next) = (Next, Current);
                }

                if (Steps > 0) ImpulseCount = 0;
            }

            PublishGlobals();
        }

        private bool Enqueue(Vector3 WorldPosition, float Strength, float Radius, bool bDisplacement)
        {
            if (!Contains(WorldPosition) || ImpulseCount >= MaxImpulsesPerStep)
            {
                return false;
            }

            Vector2 Uv = new Vector2((WorldPosition.x - RectMin.x) / RectSize.x, (WorldPosition.z - RectMin.y) / RectSize.y);
            // [2026-11-11 변경] 반경 부호로 방식 전달 (음수 = 눌러 내리기, SH_WaterRippleSim)
            float R = Mathf.Max(Radius, 0.01f);
            Impulses[ImpulseCount++] = new Vector4(Uv.x, Uv.y, bDisplacement ? -R : R, -Strength);
            return true;
        }

        private bool Contains(Vector3 P)
        {
            return P.x >= RectMin.x && P.z >= RectMin.y && P.x <= RectMin.x + RectSize.x && P.z <= RectMin.y + RectSize.y;
        }

        private bool EnsureResources()
        {
            if (Current != null && SimMaterial != null)
            {
                return true;
            }

            if (Data == null || SurfaceRenderer == null || SimShader == null)
            {
                Debug.LogError("[WaterRippleSystem] Data(DA_WaterRipple)·SurfaceRenderer·SimShader 중 비어 있는 참조가 있습니다. 물결이 꺼집니다.", this);
                return false;
            }

            FWaterRippleConfig Cfg = Data.Settings;
            Bounds B = SurfaceRenderer.bounds;
            RectMin = new Vector2(B.min.x, B.min.z);
            RectSize = new Vector2(Mathf.Max(B.size.x, 0.01f), Mathf.Max(B.size.z, 0.01f));
            SurfaceY = B.max.y;

            int Res = Mathf.Clamp(Cfg.Resolution, 16, 4096);
            Vector2 Texel = RectSize / Res;
            if (!Cfg.TryGetStableCoefficients(Texel.x, Texel.y, out float Kx, out float Kz))
            {
                Debug.LogError($"[WaterRippleSystem] 안정 조건 초과 (속도 {Cfg.WaveSpeed} m/s, 스텝 {Cfg.StepSeconds}s, 텍셀 {Texel.x:F3}x{Texel.y:F3}m). 계수를 잘랐습니다. 속도를 낮추거나 해상도를 낮추세요.", this);
            }

            Coefficients = new Vector4(Kx, Kz, Cfg.Damping, 0f);
            SimMaterial = new Material(SimShader) { hideFlags = HideFlags.HideAndDontSave };
            Current = CreateTarget(Res, RenderTextureFormat.RGHalf, 0);
            Next = CreateTarget(Res, RenderTextureFormat.RGHalf, 0);
            BuildObstacleMask(Res, Cfg.ObstacleLayers);
            SimMaterial.SetTexture(ObstacleMaskId, ObstacleMask != null ? ObstacleMask : Texture2D.blackTexture);
            PublishGlobals();
            ApplyTessellationSetting(); // [2026-11-11 추가]
            return true;
        }

        /// <summary>[2026-11-11 추가] 설정값대로 수면 셰이더의 테셀레이션 SubShader(LOD ≥ <see cref="TessellationLod"/>)를 켜고 끈다.</summary>
        private void ApplyTessellationSetting()
        {
            SetSurfaceShaderMaxLod(bTessellationEnabled ? -1 : TessellationLod - 1);
        }

        private void SetSurfaceShaderMaxLod(int Lod)
        {
            Material Mat = SurfaceRenderer != null ? SurfaceRenderer.sharedMaterial : null;
            if (Mat != null && Mat.shader != null) Mat.shader.maximumLOD = Lod;
        }

        /// <summary>
        /// [2026-11-10 추가] 수면 높이에서 위를 올려다보는 직교 카메라로 주변 메시를 그려 장애물 단면 마스크를 만든다 (SH_WaterObstacleSlice).
        /// 후보는 영역과 겹치고 경계가 수면 위아래에 걸친(수면을 뚫고 선) 켜진 MeshRenderer (수면 자신 제외). 그 메시의 수면 위 부분이 덮는 곳 = 벽.
        /// 시작 때 한 번만 그린다 — 움직이는 물체(캐릭터·잔해)는 장애물이 아니다.
        /// shortcut: 수면을 뚫은 메시가 열린 물 위로 튀어나온 부분(처마·가지가 같은 메시)도 벽이 된다. 그런 메시가 생기면 장애물 전용 레이어(Data.ObstacleLayers)로 분리할 것.
        /// </summary>
        private void BuildObstacleMask(int Res, LayerMask Layers)
        {
            // [2026-11-10 변경] 앞/뒷면 판정을 버려 깊이 버퍼가 필요 없다
            ObstacleMask = CreateTarget(Res, RenderTextureFormat.R8, 0);
            if (ObstacleSliceShader == null)
            {
                Debug.LogWarning("[WaterRippleSystem] ObstacleSliceShader가 비어 있어 섬·기단 반사가 꺼집니다 (영역 테두리에서만 반사).", this);
                return;
            }

            Material Slice = new Material(ObstacleSliceShader) { hideFlags = HideFlags.HideAndDontSave };
            Vector3 Center = new Vector3(RectMin.x + RectSize.x * 0.5f, SurfaceY, RectMin.y + RectSize.y * 0.5f);
            // 카메라: 수면 높이에서 위(+Y)를 보고 화면 위 = +Z. 이대로면 화면 오른쪽이 -X(거울상)라 앞/뒷면이 뒤집히므로
            // 투영의 좌우를 바꿔 u = +X, v = +Z 로 맞춘다 (WaterRippleSystemTests가 z 비대칭 상자로 두 축 방향을 확인).
            Matrix4x4 View = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.TRS(Center, Quaternion.LookRotation(Vector3.up, Vector3.forward), Vector3.one).inverse;
            Matrix4x4 Proj = Matrix4x4.Ortho(RectSize.x * 0.5f, -RectSize.x * 0.5f, -RectSize.y * 0.5f, RectSize.y * 0.5f, 0f, 1000f);
            Bounds Area = new Bounds(Center, new Vector3(RectSize.x, 2000f, RectSize.y));

            using (UnityEngine.Rendering.CommandBuffer Cmd = new UnityEngine.Rendering.CommandBuffer { name = "WaterObstacleMask" })
            {
                Cmd.SetRenderTarget(ObstacleMask);
                Cmd.ClearRenderTarget(true, true, Color.clear);
                Cmd.SetViewProjectionMatrices(View, Proj);
                int Drawn = 0;
                foreach (MeshRenderer R in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    if (!R.enabled || !R.gameObject.activeInHierarchy || R == SurfaceRenderer || (Layers.value & (1 << R.gameObject.layer)) == 0) continue;
                    Bounds B = R.bounds;
                    // [2026-11-10 변경] 수면 위에 떠 있는 것(다리·정자 바닥·흙 덮개)은 물이 아래로 흐르므로 제외 — 수면을 뚫은 메시만
                    if (B.max.y <= SurfaceY || B.min.y >= SurfaceY || !B.Intersects(Area)) continue;
                    int SubMeshes = Mathf.Max(1, R.sharedMaterials.Length);
                    for (int S = 0; S < SubMeshes; S++) Cmd.DrawRenderer(R, Slice, S, 0);
                    Drawn++;
                }

                Graphics.ExecuteCommandBuffer(Cmd);
                ObstacleCandidateCount = Drawn;
            }

            DestroyImmediate(Slice);
        }

        /// <summary>마지막 마스크에 그린 장애물 후보 수. 검증용.</summary>
        public int ObstacleCandidateCount { get; private set; }

        private RenderTexture CreateTarget(int Res, RenderTextureFormat Format, int DepthBits)
        {
            RenderTexture Rt = new RenderTexture(Res, Res, DepthBits, Format, RenderTextureReadWrite.Linear)
            {
                name = "WaterRippleState",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            Rt.Create();
            RenderTexture Prev = RenderTexture.active;
            RenderTexture.active = Rt;
            GL.Clear(false, true, Color.clear);
            RenderTexture.active = Prev;
            return Rt;
        }

        private void PublishGlobals()
        {
            int Res = Current.width;
            Shader.SetGlobalTexture(RippleTexId, Current);
            Shader.SetGlobalVector(RippleRectId, new Vector4(RectMin.x, RectMin.y, 1f / RectSize.x, 1f / RectSize.y));
            Shader.SetGlobalVector(RippleTexelId, new Vector4(RectSize.x / Res, RectSize.y / Res, 0f, 0f));
            Shader.SetGlobalFloat(RippleNormalId, Data.Settings.NormalStrength);
            // [2026-11-11 추가] 매 프레임 넣으므로 Play 중 DA 값을 바꾸면 바로 보인다
            Shader.SetGlobalVector(RippleDryId, new Vector4(Data.Settings.DryEdgeWidth, Data.Settings.DryGroundBrightness, 0f, 0f));
            FWaterRippleConfig Cfg = Data.Settings; // [2026-11-11 추가] 테셀레이션 간격·정점 이동
            Shader.SetGlobalVector(RippleTessId, new Vector4(Cfg.TessNearSpacing, Cfg.TessFarSpacing, Cfg.TessNearDistance, Cfg.TessFalloffDistance));
            Shader.SetGlobalFloat(RippleDisplaceId, Cfg.DisplacementScale);
        }

        private void ReleaseResources()
        {
            if (Current != null) { Current.Release(); DestroyImmediate(Current); }
            if (Next != null) { Next.Release(); DestroyImmediate(Next); }
            if (ObstacleMask != null) { ObstacleMask.Release(); DestroyImmediate(ObstacleMask); }
            if (SimMaterial != null) DestroyImmediate(SimMaterial);
            Current = Next = ObstacleMask = null;
            SimMaterial = null;
            ImpulseCount = 0;
            Accumulator = 0f;
        }
    }
}
