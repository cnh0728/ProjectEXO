Shader "ProjectEXO/FX/LiquidBloodColorZoneExempt"
{
    Properties
    {
        _MainTex ("Texture (R = 모양)", 2D) = "white" {}
        [Normal] _NormalTex ("Normal", 2D) = "bump" {}
        _ReflectionTex ("Reflection Texture", 2D) = "black" {}
        _DistortNoise ("Distort Noise (R)", 2D) = "gray" {}
        _MainColor ("Main Color", Color) = (0.016, 0.0009, 0, 1)
        _SecondaryColor ("Secondary Color", Color) = (0.031, 0.0015, 0, 1)
        _SpecularTint ("Specular Tint", Color) = (1, 0.672, 0.402, 1)
        _Power ("Power", Float) = 1
        _Darkness ("Darkness", Float) = 0.01
        _NormalStrength ("Normal Strength", Float) = 0.8
        _SpecularPower ("Specular Power", Float) = 6
        _SpecularValue ("Specular Value", Float) = 40
        _Softness ("Softness", Float) = 0.01
        _Rotation ("Rotation (0~1 turn)", Float) = 0
        _DistortIntensity ("Distort Intensity", Float) = 0.02
        _DTiling ("Distort Tiling", Float) = 45
        _DSpeed ("Distort Speed (XY)", Vector) = (0, 0.5, 0, 0)
        _LightInfluence ("Light Influence (0 = 조명 무시)", Range(0, 1)) = 1
        _LightScale ("Main Light Scale", Range(0, 2)) = 0.5
        _Exposure ("Exposure", Range(0.5, 8)) = 2
        _SpecularScale ("Specular Scale", Range(0, 1)) = 0.1
        _ExemptAlpha ("흑백 예외로 표시할 최소 투명도", Range(0, 1)) = 0.3
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_MainTex);       SAMPLER(sampler_MainTex);
        TEXTURE2D(_NormalTex);     SAMPLER(sampler_NormalTex);
        TEXTURE2D(_ReflectionTex); SAMPLER(sampler_ReflectionTex);
        TEXTURE2D(_DistortNoise);  SAMPLER(sampler_DistortNoise);

        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            half4 _MainColor;
            half4 _SecondaryColor;
            half4 _SpecularTint;
            half _Power;
            half _Darkness;
            half _NormalStrength;
            half _SpecularPower;
            half _SpecularValue;
            half _Softness;
            float _Rotation;
            half _DistortIntensity;
            float _DTiling;
            float4 _DSpeed;
            half _LightInfluence;
            half _LightScale;
            half _Exposure;
            half _SpecularScale;
            half _ExemptAlpha;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            half4 color : COLOR;
            float4 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            half4 color : COLOR;
            float3 uv : TEXCOORD0;
        };

        Varyings Vert(Attributes IN)
        {
            Varyings OUT;
            OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
            OUT.color = IN.color;
            OUT.uv = IN.uv.xyz;
            return OUT;
        }

        float2 ShapeUV(Varyings IN)
        {
            float2 NoiseUV = IN.uv.xy * _DTiling + _DSpeed.xy * _Time.y;
            float Distort = SAMPLE_TEXTURE2D(_DistortNoise, sampler_DistortNoise, NoiseUV).r * _DistortIntensity;
            float2 UV = IN.uv.xy + Distort - 0.5;
            float S, C;
            sincos(_Rotation * 6.28318530718, S, C);
            UV = float2(C * UV.x - S * UV.y, S * UV.x + C * UV.y) + 0.5;
            return UV * _MainTex_ST.xy + _MainTex_ST.zw;
        }

        half ShapeAlpha(Varyings IN, half Mask)
        {
            return saturate(IN.color.a * saturate((Mask - IN.uv.z) / max(_Softness, 1e-4h)));
        }
        ENDHLSL

        Pass
        {
            Name "LiquidBlood"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings IN) : SV_Target
            {
                float2 UV = ShapeUV(IN);
                half Mask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UV).r;
                half Alpha = ShapeAlpha(IN, Mask);
                half MaskPow = pow(max(Mask, 1e-4h), _Power);
                half3 Base = lerp(_MainColor.rgb, _SecondaryColor.rgb, MaskPow) * lerp(_Darkness, 1.0h, MaskPow) * IN.color.rgb;
                half3 N = UnpackNormal(SAMPLE_TEXTURE2D(_NormalTex, sampler_NormalTex, UV));
                N.y = -N.y;
                float2 ReflUV = saturate(float2(N.x * _NormalStrength * 0.5 + 0.5, 1.0 - (N.y * _NormalStrength * 0.5 + 0.5)));
                half Refl = saturate(SAMPLE_TEXTURE2D(_ReflectionTex, sampler_ReflectionTex, ReflUV).r);
                half3 Spec = pow(Refl, _SpecularPower) * _SpecularValue * _SpecularTint.rgb;
                Light MainLight = GetMainLight();
                half3 Lighting = MainLight.color * _LightScale + SampleSH(half3(0, 1, 0));
                half3 Col = saturate(Base + Spec * _SpecularScale) * lerp(1.0h, Lighting, _LightInfluence) * _Exposure;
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
                half Mask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, ShapeUV(IN)).r;
                clip(ShapeAlpha(IN, Mask) - _ExemptAlpha);
                return 0;
            }
            ENDHLSL
        }
    }
}
