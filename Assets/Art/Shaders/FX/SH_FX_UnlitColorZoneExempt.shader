// [2026-11-18 추가] 흑백 화면 효과(ScreenColorZone)에서 빠지는 불투명·조명 없는 셰이더 (미니보스 1 전투 전 꽃잎 — 흑백 구역에서도 분홍으로 보인다, 개발자 지시).
// 그리는 픽셀에 스텐실 1번 비트를 남기고, SH_FX_ScreenColorZone이 그 픽셀을 건너뛴다.
// 다른 불투명 물체보다 뒤에 그린다(Queue AlphaTest+49): 먼저 그리면 나중에 앞을 가린 물체의 픽셀에 표시가 남아 그 물체가 컬러로 보인다.
// 한계: 꽃잎 앞을 가리는 반투명(연기·물)은 스텐실을 지우지 않아 그 자리가 컬러로 남는다.
// 파티클 메시의 정점 색을 곱한다. 파티클 GPU 인스턴싱은 지원하지 않는다 → 렌더러의 Enable Mesh GPU Instancing을 끈다 (Unity가 한 메시로 묶어 그린다).
Shader "ProjectEXO/FX/UnlitColorZoneExempt"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "AlphaTest+49" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            half4 color : COLOR;
            half3 normalWS : TEXCOORD0;
            half fogFactor : TEXCOORD1;
        };

        Varyings Vert(Attributes Input)
        {
            Varyings Output;
            Output.positionCS = TransformObjectToHClip(Input.positionOS.xyz);
            Output.color = Input.color * _BaseColor;
            Output.normalWS = TransformObjectToWorldNormal(Input.normalOS);
            Output.fogFactor = ComputeFogFactor(Output.positionCS.z);
            return Output;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On

            Stencil
            {
                Ref 1
                WriteMask 1
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            half4 Frag(Varyings Input) : SV_Target
            {
                half3 Color = MixFog(Input.color.rgb, Input.fogFactor);
                return half4(Color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDepth

            half4 FragDepth(Varyings Input) : SV_Target
            {
                return Input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode" = "DepthNormalsOnly" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDepthNormals

            half4 FragDepthNormals(Varyings Input) : SV_Target
            {
                return half4(normalize(Input.normalWS), 0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
