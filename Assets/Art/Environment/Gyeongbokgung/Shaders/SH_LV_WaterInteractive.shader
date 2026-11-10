// [2026-11-10 추가] 경회루 연못 물. 개발이 게임 중에 그리는 발자국(상호작용) 텍스처를 받아 물결을 띄우기 위해 추가
// [2026-11-10 변경] 2차: 참고 화면(맑은 얕은 물) 수준으로 - 굴절, 바닥 물빛 무늬(코스틱), 깊이 흡수 색, 가장자리 거품, 날카로운 햇빛 반짝임
//
// 개발 연결 방법 (C#) - 1차와 같음
//   material.SetTexture("_InteractionTex", renderTexture);            // 연못을 위에서 본 텍스처
//   material.SetVector("_InteractionRect", new Vector4(xMin, zMin, width, depth)); // 텍스처가 덮는 월드 범위 (Unity X, Z)
//   R 채널 = 물결 높이(0~1, 0 = 잔잔함). 퍼지는 물결을 시뮬레이션해서 써도 되고, 발자국 자리만 칠해도 됨
//   G 채널 = 거품·물보라 세기(0~1, 선택)
// 필요 조건: URP 에셋의 Depth Texture, Opaque Texture 켜짐 (PC_RPAsset 둘 다 켜져 있음)
Shader "EXO/LV/WaterInteractive"
{
    Properties
    {
        [Header(Color and Clarity)]
        _ShallowColor ("Shallow Tint", Color) = (0.55, 0.85, 0.80, 1)
        _DeepColor ("Deep Color", Color) = (0.02, 0.16, 0.19, 1)
        _Absorption ("Absorption (per m, RGB)", Vector) = (0.45, 0.12, 0.10, 0)
        _DeepDistance ("Depth for Deep Color (m)", Float) = 2.5

        [Header(Refraction)]
        _RefractionStrength ("Refraction Strength", Range(0, 0.1)) = 0.03

        [Header(Waves)]
        _WaveScale ("Wave Scale", Float) = 0.6
        _WaveSpeed ("Wave Speed", Float) = 0.8
        _WaveStrength ("Wave Normal Strength", Range(0, 1)) = 0.35
        _Smoothness ("Smoothness", Range(0, 1)) = 0.95
        _SpecularStrength ("Sun Glint Strength", Range(0, 10)) = 4
        _FresnelPower ("Fresnel Power", Float) = 5
        _ReflectionStrength ("Reflection Strength", Range(0, 2)) = 0.8

        [Header(Caustics on Bed)]
        _CausticScale ("Caustic Scale", Float) = 0.9
        _CausticSpeed ("Caustic Speed", Float) = 0.5
        _CausticStrength ("Caustic Strength", Range(0, 4)) = 1.2
        _CausticDepthFade ("Caustic Depth Fade (m)", Float) = 3

        [Header(Edge Foam)]
        _FoamDistance ("Edge Foam Width (m)", Float) = 0.35
        _FoamColor ("Foam Color", Color) = (0.9, 0.95, 0.95, 1)

        [Header(Interaction)]
        [NoScaleOffset] _InteractionTex ("Interaction (R height, G foam)", 2D) = "black" {}
        _InteractionRect ("Interaction World Rect (xMin, zMin, width, depth)", Vector) = (-168.5, 28.3, 97.8, 108.2)
        _InteractionStrength ("Interaction Normal Strength", Range(0, 4)) = 1.5
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                float4 _Absorption;
                float _DeepDistance;
                float _RefractionStrength;
                float _WaveScale;
                float _WaveSpeed;
                half _WaveStrength;
                half _Smoothness;
                half _SpecularStrength;
                half _FresnelPower;
                half _ReflectionStrength;
                float _CausticScale;
                float _CausticSpeed;
                half _CausticStrength;
                float _CausticDepthFade;
                float _FoamDistance;
                half4 _FoamColor;
                float4 _InteractionRect;
                half _InteractionStrength;
                float4 _InteractionTex_TexelSize;
            CBUFFER_END

            TEXTURE2D(_InteractionTex); SAMPLER(sampler_InteractionTex);

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half fogFactor : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS; o.positionWS = p.positionWS;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                o.screenPos = ComputeScreenPos(p.positionCS);
                return o;
            }

            // --- 잔물결: 방향·파장이 다른 사인파 8개 + 작은 노이즈 (텍스처 없이) ---
            float2 Hash2(float2 p) { p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3))); return frac(sin(p) * 43758.5453); }
            float2 WaveSlope(float2 xz, float t)
            {
                float2 s = 0; float amp = 0.32; float k = 1.6; float ang = 0.35;
                [unroll] for (int i = 0; i < 8; i++)
                {
                    float2 d = float2(cos(ang), sin(ang));
                    s += d * k * amp * cos(dot(d, xz) * k + t * (0.9 + 0.23 * i));
                    amp *= 0.72; k *= 1.38; ang += 2.31;
                }
                return s;
            }

            // --- 코스틱: 움직이는 셀(보로노이) 두 겹의 경계 밝기 ---
            float Voronoi(float2 p, float t)
            {
                float2 ip = floor(p); float2 fp = frac(p); float d1 = 8, d2 = 8;
                [unroll] for (int y = -1; y <= 1; y++)
                [unroll] for (int x = -1; x <= 1; x++)
                {
                    float2 g = float2(x, y); float2 o = Hash2(ip + g);
                    o = 0.5 + 0.5 * sin(t + 6.2831 * o);
                    float d = length(g + o - fp);
                    if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
                }
                return d2 - d1;    // 셀 경계에서 0
            }
            float Caustics(float2 xz, float t)
            {
                float a = Voronoi(xz * _CausticScale, t);
                float b = Voronoi(xz * _CausticScale * 1.37 + 7.3, t * 1.21);
                float c = saturate(1 - a * 3.2) * saturate(1 - b * 3.2);
                return pow(c, 3);
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float t = _Time.y * _WaveSpeed;

                // 노멀: 잔물결 + 발자국 텍스처
                float2 slope = WaveSlope(i.positionWS.xz * _WaveScale, t) * _WaveStrength;
                float2 iuv = (i.positionWS.xz - _InteractionRect.xy) / _InteractionRect.zw;
                half inside = all(iuv >= 0) * all(iuv <= 1);
                float2 px = (_InteractionTex_TexelSize.x > 0 && _InteractionTex_TexelSize.x < 1) ? _InteractionTex_TexelSize.xy : float2(1.0 / 256.0, 1.0 / 256.0);
                half hC = SAMPLE_TEXTURE2D(_InteractionTex, sampler_InteractionTex, iuv).r;
                half hX = SAMPLE_TEXTURE2D(_InteractionTex, sampler_InteractionTex, iuv + float2(px.x, 0)).r;
                half hZ = SAMPLE_TEXTURE2D(_InteractionTex, sampler_InteractionTex, iuv + float2(0, px.y)).r;
                half iFoam = SAMPLE_TEXTURE2D(_InteractionTex, sampler_InteractionTex, iuv).g * inside;
                slope += float2(hX - hC, hZ - hC) / px * 0.002 * _InteractionStrength * inside;
                half3 nWS = normalize(half3(-slope.x, 1.0, -slope.y));

                // 굴절된 화면 좌표 (물 앞쪽 물체가 끌려오지 않도록 깊이 검사)
                float2 suv = i.screenPos.xy / i.screenPos.w;
                float waterEye = i.screenPos.w;
                float2 ruv = suv + nWS.xz * _RefractionStrength;
                float rawR = SampleSceneDepth(ruv);
                if (LinearEyeDepth(rawR, _ZBufferParams) < waterEye) { ruv = suv; rawR = SampleSceneDepth(suv); }
                float bedEye = LinearEyeDepth(rawR, _ZBufferParams);
                float viewDepth = max(bedEye - waterEye, 0);                     // 시선 방향 물 두께

                // 바닥 월드 위치 -> 수직 깊이, 코스틱
                float3 bedWS = ComputeWorldSpacePosition(ruv, rawR, UNITY_MATRIX_I_VP);
                float vertDepth = max(i.positionWS.y - bedWS.y, 0);
                Light mainL = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half sunAmt = mainL.shadowAttenuation * saturate(mainL.direction.y);
                half caus = Caustics(bedWS.xz + nWS.xz * 0.3, _Time.y * _CausticSpeed) * _CausticStrength
                            * saturate(1 - vertDepth / max(_CausticDepthFade, 1e-3)) * saturate(vertDepth * 4);
                half3 bed = SampleSceneColor(ruv);
                bed += bed * caus * mainL.color * sunAmt * 2 + caus * mainL.color * sunAmt * 0.15;

                // 깊이 흡수 (Beer-Lambert) + 얕은 물 색조
                half3 absorb = exp(-_Absorption.rgb * viewDepth);
                half deep01 = saturate(vertDepth / max(_DeepDistance, 1e-3));
                half3 ambient = SampleSH(half3(0, 1, 0));
                half3 waterBody = _DeepColor.rgb * (ambient + mainL.color * sunAmt * 0.5);
                half3 refr = lerp(bed * _ShallowColor.rgb, waterBody, 1 - absorb);
                refr = lerp(refr, waterBody, deep01 * 0.5);

                // 반사·반짝임
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half fres = pow(1.0 - saturate(dot(nWS, V)), _FresnelPower);
                half3 refl = GlossyEnvironmentReflection(reflect(-V, nWS), 1.0 - _Smoothness, 1.0) * _ReflectionStrength;
                half3 H = normalize(mainL.direction + V);
                half specPow = exp2(12 * _Smoothness + 1);
                half3 spec = mainL.color * mainL.shadowAttenuation * pow(saturate(dot(nWS, H)), specPow) * _SpecularStrength;
                half3 rgb = lerp(refr, refl, saturate(fres)) + spec;

                #if defined(_ADDITIONAL_LIGHTS)
                uint n = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS; inputData.normalizedScreenSpaceUV = suv;
                #endif
                LIGHT_LOOP_BEGIN(n)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS);
                    half3 h = normalize(l.direction + V);
                    rgb += l.color * l.distanceAttenuation * pow(saturate(dot(nWS, h)), specPow * 0.5) * _SpecularStrength * 0.5;
                LIGHT_LOOP_END
                #endif

                // 가장자리 거품 (기둥·섬·테두리) + 발자국 거품
                half edge = 1 - saturate(viewDepth / max(_FoamDistance, 1e-3));
                float2 fn = Hash2(floor(i.positionWS.xz * 6 + _Time.y * 0.5));
                half foam = saturate(edge * edge * (0.6 + 0.4 * fn.x) + iFoam);
                rgb = lerp(rgb, _FoamColor.rgb * (ambient + mainL.color * sunAmt + 0.1), foam);

                rgb = MixFog(rgb, i.fogFactor);
                // 테두리는 살짝 투명하게 (바닥과 이음새가 부드럽게)
                half alpha = saturate(viewDepth / 0.05);
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
