// [2026-11-06 추가] 블렌더 바닥 재질의 흙 얼룩·물웅덩이·불탄 자국(마스크 섞기)이 FBX로 Unity에 넘어오지 않아, 같은 규칙으로 섞으려고 추가
// Z01 바닥: 블렌더 M_LV_Bakseok_Z01Ruin 노드를 옮긴 URP 셰이더.
// 박석(UV) 위에 숲 흙(UV x SoilTiling)을 마스크 R로 섞고, G=물웅덩이(검고 매끈, 노멀 평평), B=불탄 자국(검게)을 덮는다.
// 마스크는 월드 XZ 좌표로 펼친다(_MaskRect = xMin, zMin, xSize, zSize). 블렌더 X0..X1, Y0..Y1 과 같은 범위.
Shader "EXO/LV/GroundMaskBlend"
{
    Properties
    {
        [MainTexture] _BaseMap ("Bakseok BC", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Tint", Color) = (1, 1, 1, 1)
        [Normal] _BumpMap ("Bakseok Normal", 2D) = "bump" {}
        _SoilMap ("Soil BC", 2D) = "white" {}
        [Normal] _SoilNormal ("Soil Normal", 2D) = "bump" {}
        _SoilTiling ("Soil UV Scale", Float) = 2
        [NoScaleOffset] _MaskMap ("Mask (R mud, G puddle, B burn)", 2D) = "black" {}
        _MaskRect ("Mask World Rect (xMin, zMin, xSize, zSize)", Vector) = (-60, -49.4, 120, 98.8)

        _PuddleColor ("Puddle Color", Color) = (0.15, 0.16, 0.17, 1)
        _PuddleAmount ("Puddle Color Amount", Range(0, 1)) = 0.6
        _PuddleFlatten ("Puddle Normal Flatten", Range(0, 1)) = 0.9
        _BurnColor ("Burn Color", Color) = (0.14, 0.13, 0.12, 1)
        _BurnAmount ("Burn Amount", Range(0, 1)) = 0.85

        _RoughBak ("Roughness Bakseok", Range(0, 1)) = 0.7
        _RoughSoil ("Roughness Soil", Range(0, 1)) = 0.95
        _RoughPuddle ("Roughness Puddle", Range(0, 1)) = 0.05
        _WetBoost ("Wet Smoothness Boost", Range(0, 1)) = 0.0

        // URP Lit 패스(그림자·깊이·메타)를 재사용하기 위한 값
        [HideInInspector] _Cutoff ("Cutoff", Float) = 0.5
        [HideInInspector] _Smoothness ("Smoothness", Float) = 0.3
        [HideInInspector] _BumpScale ("Bump Scale", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            // [2026-11-06 변경] _FORWARD_PLUS 는 URP 17.3에서 폐기 경고가 나서 _CLUSTER_LIGHT_LOOP 만 남김 (Forward+ 추가 라이트용)
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float4 _SoilMap_ST;
                float _SoilTiling;
                float4 _MaskRect;
                half4 _PuddleColor;
                half _PuddleAmount;
                half _PuddleFlatten;
                half4 _BurnColor;
                half _BurnAmount;
                half _RoughBak;
                half _RoughSoil;
                half _RoughPuddle;
                half _WetBoost;
                half _Cutoff;
                half _Smoothness;
                half _BumpScale;
            CBUFFER_END

            TEXTURE2D(_BaseMap);    SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);    SAMPLER(sampler_BumpMap);
            TEXTURE2D(_SoilMap);
            TEXTURE2D(_SoilNormal);
            TEXTURE2D(_MaskMap);    SAMPLER(sampler_MaskMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
                float2 lightmapUV : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3  normalWS   : TEXCOORD2;
                half4  tangentWS  : TEXCOORD3;
                half   fogFactor  : TEXCOORD4;
                float2 lightmapUV : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs vpi = GetVertexPositionInputs(v.positionOS.xyz);
                VertexNormalInputs vni = GetVertexNormalInputs(v.normalOS, v.tangentOS);
                o.positionCS = vpi.positionCS;
                o.positionWS = vpi.positionWS;
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.normalWS = vni.normalWS;
                o.tangentWS = half4(vni.tangentWS, v.tangentOS.w * GetOddNegativeScale());
                o.fogFactor = ComputeFogFactor(vpi.positionCS.z);
                o.lightmapUV = v.lightmapUV * unity_LightmapST.xy + unity_LightmapST.zw;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                // 마스크 (월드 XZ)
                float2 muv = (i.positionWS.xz - _MaskRect.xy) / _MaskRect.zw;
                half3 mk = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, saturate(muv)).rgb;
                half mud = mk.r, pud = mk.g, brn = mk.b;

                float2 suv = i.uv * _SoilTiling;
                half3 bak = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half3 soil = SAMPLE_TEXTURE2D(_SoilMap, sampler_BaseMap, suv).rgb;

                // 색: 블렌더 c1 -> c2 -> c3 와 같은 순서
                half3 c = lerp(bak, soil, mud);
                c = lerp(c, _PuddleColor.rgb, pud * _PuddleAmount);
                c = lerp(c, _BurnColor.rgb, brn * _BurnAmount);
                c *= _BaseColor.rgb;

                // 거칠기: 박석 -> 흙 (mud), 웅덩이 (pud)
                half rough = lerp(lerp(_RoughBak, _RoughSoil, mud), _RoughPuddle, pud);
                half smooth = saturate(1.0h - rough + _WetBoost * (1.0h - pud));

                // 노멀: 박석/흙 섞고 웅덩이에서 평평하게
                half3 nB = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv));
                half3 nS = UnpackNormal(SAMPLE_TEXTURE2D(_SoilNormal, sampler_BumpMap, suv));
                half3 nTS = normalize(lerp(nB, nS, mud));
                nTS.xy *= (1.0h - _PuddleFlatten * pud) * _BumpScale;
                nTS = normalize(nTS);

                half3 nWS0 = normalize(i.normalWS);
                half3 tWS = normalize(i.tangentWS.xyz);
                half3 bWS = i.tangentWS.w * cross(nWS0, tWS);
                half3 nWS = normalize(TransformTangentToWorld(nTS, half3x3(tWS, bWS, nWS0)));

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.positionCS = i.positionCS;
                inputData.normalWS = nWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                inputData.fogCoord = i.fogFactor;
                inputData.vertexLighting = half3(0, 0, 0);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
            #if defined(LIGHTMAP_ON)
                inputData.bakedGI = SampleLightmap(i.lightmapUV, float2(0, 0), nWS);
                inputData.shadowMask = SAMPLE_SHADOWMASK(i.lightmapUV);
            #else
                inputData.bakedGI = SampleSH(nWS);
                inputData.shadowMask = half4(1, 1, 1, 1);
            #endif

                SurfaceData s = (SurfaceData)0;
                s.albedo = c;
                s.metallic = 0;
                s.specular = half3(0, 0, 0);
                s.smoothness = smooth;
                s.normalTS = nTS;
                s.emission = half3(0, 0, 0);
                s.occlusion = 1;
                s.alpha = 1;

                half4 col = UniversalFragmentPBR(inputData, s);
                col.rgb = MixFog(col.rgb, inputData.fogCoord);
                col.a = 1;
                return col;
            }
            ENDHLSL
        }

        // 그림자·깊이·SSAO 노멀·라이트맵 베이크용 메타는 URP Lit 패스를 그대로 쓴다 (메타의 색은 _BaseMap 기준 근사)
        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Lit/DEPTHNORMALS"
        UsePass "Universal Render Pipeline/Lit/META"
    }
    Fallback "Universal Render Pipeline/Lit"
}
