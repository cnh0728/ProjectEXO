// 물 튀김 파티클: 텍스처 R = 물 두께, G = 굴곡 밝기. 파티클 알파가 줄면 얇은 곳부터 사라져 물이 방울로 갈라지는 것처럼 보인다.
Shader "ProjectEXO/FX/WaterSplash"
{
    Properties
    {
        _MainTex("Thickness (R), Light (G)", 2D) = "white" {}
        _Cut("Thickness Cut", Range(0, 0.9)) = 0.2
        _Softness("Edge Softness", Range(0.01, 1)) = 0.15
        _Erode("Erode With Alpha (0 = plain fade)", Range(0, 1)) = 1
        _Clear("See-through In Dark Folds", Range(0, 1)) = 0.6
        _Opacity("Opacity", Range(0, 1)) = 0.9
        _Contrast("Light Contrast", Range(0, 2)) = 1
        _Ambient("Minimum Light", Range(0, 1)) = 0.15
        _SoftDistance("Soft Particle Distance (m)", Range(0.001, 1)) = 0.12
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "WaterSplash"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half _Cut;
                half _Softness;
                half _Erode;
                half _Clear;
                half _Opacity;
                half _Contrast;
                half _Ambient;
                float _SoftDistance;
            CBUFFER_END

            struct FSplashIn
            {
                float4 PositionOS : POSITION;
                half4 Color : COLOR;
                float2 Uv : TEXCOORD0;
            };

            struct FSplashOut
            {
                float4 PositionCS : SV_POSITION;
                half4 Color : COLOR;
                float2 Uv : TEXCOORD0;
                half4 LightFog : TEXCOORD1;
            };

            FSplashOut Vert(FSplashIn In)
            {
                FSplashOut Out;
                Out.PositionCS = TransformObjectToHClip(In.PositionOS.xyz);
                Out.Color = In.Color;
                Out.Uv = In.Uv;
                // 물보라는 빛을 사방으로 흩뜨리므로 방향 없이 주 광원 절반 + 환경광으로 밝힌다
                Light Main = GetMainLight();
                Out.LightFog.rgb = max(Main.color * 0.5h + SampleSH(half3(0, 1, 0)), _Ambient.xxx);
                Out.LightFog.a = ComputeFogFactor(Out.PositionCS.z);
                return Out;
            }

            half4 Frag(FSplashOut In) : SV_Target
            {
                half2 Water = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, In.Uv).rg;
                half Cut = _Cut + (1.0h - In.Color.a) * (1.0h - _Cut) * _Erode;
                half Alpha = saturate((Water.r - Cut) / _Softness) * _Opacity * lerp(In.Color.a, saturate(In.Color.a * 3.0h), _Erode);
                Alpha *= lerp(1.0h, saturate(Water.g * 1.7h), _Clear);

                float SceneDepth = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(In.PositionCS)), _ZBufferParams);
                Alpha *= saturate((SceneDepth - In.PositionCS.w) / _SoftDistance);

                half3 Color = In.Color.rgb * lerp(1.0h, Water.g * 1.6h, _Contrast) * min(In.LightFog.rgb, 1.2h);
                return half4(MixFog(Color, In.LightFog.a), Alpha);
            }
            ENDHLSL
        }
    }
}
