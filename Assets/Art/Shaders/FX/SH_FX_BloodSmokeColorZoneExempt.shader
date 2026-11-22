Shader "ProjectEXO/FX/BloodSmokeColorZoneExempt"
{
    Properties
    {
        _MainTex ("Smoke Flipbook (R)", 2D) = "white" {}
        _NoiseTex ("Noise (R)", 2D) = "gray" {}
        _Power ("Power", Float) = 0.6
        _DetailOpacity ("Detail Opacity", Float) = 5
        _DetailRandomization ("Detail Randomization", Float) = 400
        _Opacity ("Opacity", Range(0, 1)) = 1
        _LightInfluence ("Light Influence (0 = 조명 무시)", Range(0, 1)) = 1
        _Exposure ("Exposure", Range(0.5, 8)) = 3
        _ExemptAlpha ("흑백 예외로 표시할 최소 투명도", Range(0, 1)) = 0.3
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off

        HLSLINCLUDE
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
            half _ExemptAlpha;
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

        half SmokeAlpha(Varyings IN)
        {
            half Smoke = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv).r;
            float2 Cell = IN.uv * _DetailRandomization;
            float2 CellId = ceil(Cell);
            float2 Offset = float2(frac(sin(dot(CellId, float2(12.9898, 78.233))) * 43758.5453),
                                   frac(sin(dot(CellId * 4.0, float2(12.9898, 78.233))) * 43758.5453));
            half Noise = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, Cell + Offset).r;
            return saturate(IN.color.a * (pow(max(Smoke, 1e-4h), _Power) + Smoke * Noise * _DetailOpacity)) * _Opacity;
        }
        ENDHLSL

        Pass
        {
            Name "BloodSmoke"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings IN) : SV_Target
            {
                half Alpha = SmokeAlpha(IN);
                Light MainLight = GetMainLight();
                half3 Lighting = MainLight.color * 0.5h + SampleSH(half3(0, 1, 0));
                half3 Col = saturate(IN.color.rgb * _Exposure) * lerp(1.0h, Lighting, _LightInfluence);
                return half4(Col, Alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ColorZoneExempt"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ColorMask 0
            ZWrite Off

            Stencil
            {
                Ref 1
                WriteMask 1
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragExempt

            half4 FragExempt(Varyings IN) : SV_Target
            {
                clip(SmokeAlpha(IN) - _ExemptAlpha);
                return 0;
            }
            ENDHLSL
        }
    }
}
