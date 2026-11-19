// [2026-11-19 추가] 전투 이펙트 테스트: 언리얼 RealisticBlood 팩의 M_Smoke를 URP로 옮긴 피 안개 셰이더 (Docs/AI/Design/Gameplay/Combat_VFX_Test.md §6-16).
// 원본 노드 그래프(T3D로 읽음): 투명도 = 파티클 알파 × (연기^Power + 연기 × 노이즈 × DetailOpacity), 색 = 파티클 색, Depth Fade(FD).
// 플립북(8 × 8)은 파티클 Texture Sheet Animation이 UV를 넘겨 준다.
// [2026-11-19 변경] 개발자 지적 "블러드 미스트가 너무 뭉쳐 있다" — 타일링 노이즈 근사를 원본 식(UV × DetailRandomization + 칸마다 난수 오프셋)으로 바꿔
// 안개가 잔결로 흩어지게 하고, 원본에 없는 전체 불투명도 _Opacity를 추가했다(Depth Fade 미재현분 보정).
// Depth Fade는 깊이 텍스처 설정에 의존하므로 넣지 않았다(미재현, 문서 기록). 원본은 Default Lit → 주 광원 + 환경광으로 근사.
Shader "ProjectEXO/FX/BloodSmoke"
{
    Properties
    {
        _MainTex ("Smoke Flipbook (R)", 2D) = "white" {}
        _NoiseTex ("Noise (R)", 2D) = "gray" {}
        _Power ("Power", Float) = 0.6
        _DetailOpacity ("Detail Opacity", Float) = 5
        _DetailRandomization ("Detail Randomization (원본 400)", Float) = 400 // [2026-11-19 변경] _DetailTiling 대체
        _Opacity ("Opacity (Depth Fade 대신)", Range(0, 1)) = 1 // [2026-11-19 추가]
        _LightInfluence ("Light Influence (0 = 조명 무시)", Range(0, 1)) = 1
        _Exposure ("Exposure (언리얼 자동 노출 근사)", Range(0.5, 8)) = 3 // [2026-11-19 추가]
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "BloodSmoke"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex);  SAMPLER(sampler_MainTex);
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half _Power;
                half _DetailOpacity;
                float _DetailRandomization;
                half _Opacity;
                half _LightInfluence;
                half _Exposure;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.color = IN.color;
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 Frag(Varyings IN) : SV_Target
            {
                half Smoke = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv).r;
                // [2026-11-19 변경] 원본 M_Smoke 노이즈 UV: Cell = UV × DR, 오프셋 = (PseudoRandom(ceil(Cell)), PseudoRandom(ceil(Cell) × 4))
                float2 Cell = IN.uv * _DetailRandomization;
                float2 CellId = ceil(Cell);
                float2 Offset = float2(frac(sin(dot(CellId, float2(12.9898, 78.233))) * 43758.5453),
                                       frac(sin(dot(CellId * 4.0, float2(12.9898, 78.233))) * 43758.5453));
                half Noise = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, Cell + Offset).r;
                half Alpha = saturate(IN.color.a * (pow(max(Smoke, 1e-4h), _Power) + Smoke * Noise * _DetailOpacity)) * _Opacity;
                Light MainLight = GetMainLight();
                half3 Lighting = MainLight.color * 0.5h + SampleSH(half3(0, 1, 0)); // [2026-11-19 변경] 피 셰이더와 같은 확산 감쇠 근사
                half3 Col = saturate(IN.color.rgb * _Exposure) * lerp(1.0h, Lighting, _LightInfluence); // [2026-11-19 변경] 자동 노출 근사(피 셰이더와 같은 값)
                return half4(Col, Alpha);
            }
            ENDHLSL
        }
    }
}
