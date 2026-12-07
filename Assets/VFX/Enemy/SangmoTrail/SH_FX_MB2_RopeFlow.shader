Shader "ProjectEXO/FX/RopeFlow"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1.5, 1.12, 0.75, 1)
        _Brightness ("Brightness", Range(0, 4)) = 1
        _FlowTex ("Flow (U = 길이 방향 반복)", 2D) = "white" {}
        _FlowSpeed ("Flow Speed (뿌리→끝, 길이/초)", Float) = 2.5
        _NoiseTex ("Noise", 2D) = "white" {}
        _NoiseSpeed ("Noise Speed", Float) = 1.2
        _CoverageBoost ("Coverage Boost (덮는 비율 배수)", Range(0.5, 6)) = 2.5
        _TipPower ("Tip Bias (클수록 끝에 몰림)", Range(0.1, 4)) = 1.5
        _EdgeSoftness ("Edge Softness", Range(0.01, 0.5)) = 0.35
        _Intensity ("Intensity (코드가 0~1로 조절)", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "RopeFlow"
            Tags { "LightMode" = "UniversalForward" }

            // 흰 끈 위에 더하면 흰색으로 포화돼 색이 묻히므로 덮어 칠한다 (색이 HDR이라 블룸은 그대로 걸린다)
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            // 끈 머티리얼과 같은 면에 겹쳐 그려서 깊이가 같으므로 앞으로 당겨 깜빡임을 막는다
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_FlowTex); SAMPLER(sampler_FlowTex);
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _FlowTex_ST;
                float4 _NoiseTex_ST;
                half4 _Color;
                half _Brightness;
                half _FlowSpeed;
                half _NoiseSpeed;
                half _CoverageBoost;
                half _TipPower;
                half _EdgeSoftness;
                half _Intensity;
            CBUFFER_END

            struct Attributes
            {
                float4 PositionOS : POSITION;
                float2 Uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 PositionCS : SV_POSITION;
                float2 Uv : TEXCOORD0;
            };

            Varyings Vert(Attributes Input)
            {
                Varyings Output;
                Output.PositionCS = TransformObjectToHClip(Input.PositionOS.xyz);
                Output.Uv = Input.Uv;
                return Output;
            }

            half4 Frag(Varyings Input) : SV_Target
            {
                // 끈 띠 UV는 x = 폭, y = 뿌리(0)→끝(1). 트레일 텍스처는 u가 길이 방향이라 축을 바꿔 읽는다
                float Along = Input.Uv.y;
                float Across = Input.Uv.x;
                float T = _Time.y;

                half Flow = SAMPLE_TEXTURE2D(_FlowTex, sampler_FlowTex, float2(Along * _FlowTex_ST.x - T * _FlowSpeed, Across * _FlowTex_ST.y)).r;
                half Noise = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, float2(Along * _NoiseTex_ST.x - T * _NoiseSpeed, Across * _NoiseTex_ST.y + T * 0.3)).r;
                half Edge = smoothstep(0.0, _EdgeSoftness, Across) * smoothstep(0.0, _EdgeSoftness, 1.0 - Across);
                half Tip = pow(saturate(Along), _TipPower);

                half Coverage = saturate(Flow * (0.5 + Noise) * _CoverageBoost) * Edge * Tip * _Intensity;
                return half4(_Color.rgb * _Brightness, Coverage);
            }
            ENDHLSL
        }
    }
}
