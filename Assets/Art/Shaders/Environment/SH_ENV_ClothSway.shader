// shortcut: URP 17.3 Lit의 패스 파일을 그대로 쓰고 정점 위치·뒷면 노멀·투과광만 바꾼다. URP를 올리면 Attributes·Varyings 필드와 프래그먼트 시그니처를 다시 맞춘다.
Shader "ProjectEXO/Environment/Cloth Sway"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1,1,1,1)
        [Toggle(_ALPHATEST_ON)] _AlphaClip("Alpha Clip", Float) = 0
        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.1
        _Metallic("Metallic", Range(0.0, 1.0)) = 0.0
        [Toggle(_NORMALMAP)] _UseNormalMap("Use Normal Map", Float) = 0
        _BumpScale("Normal Scale", Float) = 1.0
        [Normal] _BumpMap("Normal Map", 2D) = "bump" {}
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Render Face (Off = Both)", Float) = 0

        [Header(Sway (vertex color R weight))]
        _SwayDir("Sway Direction (object space)", Vector) = (0, 0, 1, 0)
        _SwayAmount("Sway Amount (m)", Float) = 0.15
        _SwaySpeed("Sway Speed", Float) = 2.0
        _SwayWaves("Waves Along Cloth", Float) = 0.8
        _SwayFlutter("Flutter", Range(0.0, 1.0)) = 0.3

        [Header(Translucency (back light through thin cloth))]
        _Translucency("Translucency", Range(0.0, 1.0)) = 0.0
        _TranslucencyWrap("Translucency Wrap (side light)", Range(0.0, 1.0)) = 0.0

        [HideInInspector] _SpecColor("Specular", Color) = (0.2, 0.2, 0.2)
        [HideInInspector] _EmissionColor("Emission", Color) = (0,0,0)
        [HideInInspector] _OcclusionStrength("Occlusion", Float) = 1.0
        [HideInInspector] _Surface("__surface", Float) = 0.0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }
        LOD 300

        HLSLINCLUDE
        #include "SH_ENV_ClothSwayInput.hlsl"
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex SwayLitPassVertex
            #pragma fragment SwayLitPassFragment
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fragment _ DEBUG_DISPLAY
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            struct SwayAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 texcoord : TEXCOORD0;
                float2 staticLightmapUV : TEXCOORD1;
                float2 dynamicLightmapUV : TEXCOORD2;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings SwayLitPassVertex(SwayAttributes input)
            {
                Attributes a = (Attributes)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, a);
                a.positionOS = input.positionOS;
                a.positionOS.xyz += ClothSwayOffset(input.positionOS.xyz, input.color.r);
                a.normalOS = input.normalOS;
                a.tangentOS = input.tangentOS;
                a.texcoord = input.texcoord;
                a.staticLightmapUV = input.staticLightmapUV;
                a.dynamicLightmapUV = input.dynamicLightmapUV;
                return LitPassVertex(a);
            }

            // 연출용 보정: 실제 천은 빛이 천과 나란하면 투과가 0인데, 깃발을 어느 방향으로 세워도 색이 보이게 각도 감쇠를 완만하게 한다
            half BackLightFactor(half3 normalWS, half3 lightDir)
            {
                return saturate((dot(-normalWS, lightDir) + _TranslucencyWrap) / (1.0 + _TranslucencyWrap));
            }

            half3 ClothTransmittedLight(float3 positionWS, half3 normalWS, float4 positionCS)
            {
                Light mainLight = GetMainLight();
                // 천 자기 그림자에 가려 투과광이 0이 되지 않게 빛 쪽으로 조금 옮긴 자리에서 그림자를 읽는다
                float4 shadowCoord = TransformWorldToShadowCoord(positionWS + mainLight.direction * 0.05);
                half3 sum = mainLight.color * mainLight.distanceAttenuation * MainLightRealtimeShadow(shadowCoord)
                    * BackLightFactor(normalWS, mainLight.direction);
            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
                half4 shadowMask = half4(1, 1, 1, 1);
                #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint dirIndex = 0; dirIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); dirIndex++)
                {
                    Light dirLight = GetAdditionalLight(dirIndex, positionWS, shadowMask);
                    sum += dirLight.color * dirLight.distanceAttenuation * dirLight.shadowAttenuation * BackLightFactor(normalWS, dirLight.direction);
                }
                #endif
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light light = GetAdditionalLight(lightIndex, positionWS, shadowMask);
                    sum += light.color * light.distanceAttenuation * light.shadowAttenuation * BackLightFactor(normalWS, light.direction);
                LIGHT_LOOP_END
            #endif
                return sum * _Translucency;
            }

            // 얇은 천은 양면이 보이는데 URP Lit은 뒷면 노멀을 안 뒤집어 빛 방향에 따라 앞뒤 밝기가 뒤바뀐다
            void SwayLitPassFragment(Varyings input, FRONT_FACE_TYPE isFront : FRONT_FACE_SEMANTIC
                , out half4 outColor : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                input.normalWS = IS_FRONT_VFACE(isFront, input.normalWS, -input.normalWS);
                g_ClothTransmittedLight = ClothTransmittedLight(input.positionWS, normalize(input.normalWS), input.positionCS);
            #ifdef _WRITE_RENDERING_LAYERS
                LitPassFragment(input, outColor, outRenderingLayers);
            #else
                LitPassFragment(input, outColor);
            #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex SwayShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"

            struct SwayAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 texcoord : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings SwayShadowPassVertex(SwayAttributes input)
            {
                Attributes a = (Attributes)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, a);
                a.positionOS = input.positionOS;
                a.positionOS.xyz += ClothSwayOffset(input.positionOS.xyz, input.color.r);
                a.normalOS = input.normalOS;
                a.texcoord = input.texcoord;
                return ShadowPassVertex(a);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex SwayDepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"

            struct SwayAttributes
            {
                float4 position : POSITION;
                float2 texcoord : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings SwayDepthOnlyVertex(SwayAttributes input)
            {
                Attributes a = (Attributes)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, a);
                a.position = input.position;
                a.position.xyz += ClothSwayOffset(input.position.xyz, input.color.r);
                a.texcoord = input.texcoord;
                return DepthOnlyVertex(a);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex SwayDepthNormalsVertex
            #pragma fragment SwayDepthNormalsFragment
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _ALPHATEST_ON
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"

            struct SwayAttributes
            {
                float4 positionOS : POSITION;
                float4 tangentOS : TANGENT;
                float2 texcoord : TEXCOORD0;
                float3 normal : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings SwayDepthNormalsVertex(SwayAttributes input)
            {
                Attributes a = (Attributes)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, a);
                a.positionOS = input.positionOS;
                a.positionOS.xyz += ClothSwayOffset(input.positionOS.xyz, input.color.r);
                a.tangentOS = input.tangentOS;
                a.texcoord = input.texcoord;
                a.normal = input.normal;
                return DepthNormalsVertex(a);
            }

            void SwayDepthNormalsFragment(Varyings input, FRONT_FACE_TYPE isFront : FRONT_FACE_SEMANTIC
                , out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                input.normalWS = IS_FRONT_VFACE(isFront, input.normalWS, -input.normalWS);
            #ifdef _WRITE_RENDERING_LAYERS
                DepthNormalsFragment(input, outNormalWS, outRenderingLayers);
            #else
                DepthNormalsFragment(input, outNormalWS);
            #endif
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
