// [2026-11-10 추가] 경회루 연못(Z03)을 얕은 밤 호수로 보이게 하려고 추가 (개발자 요청)
// 투명 수면: 씬 깊이로 얕은 곳/깊은 곳 색을 섞고, 씬 컬러로 바닥을 비친다.
// 달빛 = 메인 라이트(Z01_Moon) 정반사(좁은 하이라이트 + 넓은 은은한 광) + 비스듬히 볼 때 달 쪽 수면이 하얗게 반사되는 광택(Sheen).
// [2026-11-10 변경] 물가 셀 반짝임·테두리 광 삭제 → 시선각·달 방향 기반 광택으로 교체 (개발자: 네모난 물가 반짝임이 인위적)
// 물결은 월드 XZ 사인파 3개로 노멀만 흔든다(텍스처 없음). [2026-11-11] 상호작용 물결은 테셀레이션 SubShader에서 정점도 움직인다.
// shortcut: 수평 평면 전제(노멀 기준 = 월드 위쪽). 기울인 메시에 쓰려면 탄젠트 공간 노멀로 바꿀 것.
Shader "EXO/LV/LakeWater"
{
    Properties
    {
        [Header(Color)]
        _ShallowColor ("Shallow Color (A = opacity)", Color) = (0.08, 0.14, 0.18, 0.35)
        _DeepColor ("Deep Color (A = opacity)", Color) = (0.015, 0.035, 0.06, 0.92)
        _DepthFade ("Depth Fade (m)", Float) = 2.5
        _Refraction ("Refraction", Range(0, 0.1)) = 0.015

        [Header(Waves)]
        _WaveScale ("Wave Scale", Float) = 0.35
        _WaveSpeed ("Wave Speed", Float) = 0.35
        _WaveStrength ("Wave Normal Strength", Range(0, 0.5)) = 0.05

        [Header(Moon and Reflection)]
        _ReflectionStrength ("Env Reflection", Range(0, 1)) = 0.3
        _FresnelPower ("Fresnel Power", Range(1, 10)) = 5
        _MoonSpecPower ("Moon Highlight Sharpness", Float) = 600
        _MoonSpecIntensity ("Moon Highlight Intensity", Float) = 3
        _MoonGlowPower ("Moon Glow Width", Float) = 40
        _MoonGlowIntensity ("Moon Glow Intensity", Float) = 0.4

        [Header(Grazing Sheen)]
        [HDR] _SheenColor ("Sheen Color", Color) = (0.85, 0.9, 1.0, 1)
        _SheenIntensity ("Sheen Intensity", Float) = 0.9
        _SheenPower ("Sheen Width (low = wide)", Float) = 6
    }

    // [2026-11-11 변경] 2단계 수면 메시 꺼짐: 공통 코드를 HLSLINCLUDE로 빼고 SubShader 둘로 나눔 (개발자 결정: HLSL + 테셀레이션)
    //  - LOD 300: 테셀레이션 (카메라 가까운 곳을 잘게 쪼개 정점을 물결 높이만큼 내림, WaterRippleTessellation.hlsl)
    //  - LOD 200: 픽셀만 (설정에서 끄면 WaterRippleSystem이 Shader.maximumLOD로 이쪽을 고른다. 테셀레이션 미지원 기기도 이쪽)
    HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            // [2026-11-10 추가] 상호작용 물결 (WaterRippleSystem 전역 RT) — 같은 패스에 섞는다
            #include "Assets/Art/Shaders/Water/WaterRipple.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                float _DepthFade;
                half _Refraction;
                float _WaveScale;
                float _WaveSpeed;
                half _WaveStrength;
                half _ReflectionStrength;
                half _FresnelPower;
                half _MoonSpecPower;
                half _MoonSpecIntensity;
                half _MoonGlowPower;
                half _MoonGlowIntensity;
                half4 _SheenColor;
                half _SheenIntensity;
                half _SheenPower;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half   fogFactor  : TEXCOORD1;
                float  rippleOffset : TEXCOORD2; // [2026-11-11 추가] 정점을 내린 양(m). 마른 판정이 두 번 빼지 않게
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // 사인파 3개의 기울기 -> 노멀 (진폭은 노멀 기울기에만 쓰므로 높이는 계산 안 함)
            half3 WaveNormal(float2 xz)
            {
                float2 p = xz * _WaveScale;
                float t = _Time.y * _WaveSpeed;
                const float2 d1 = float2(0.957, 0.287);
                const float2 d2 = float2(-0.371, 0.928);
                const float2 d3 = float2(0.659, -0.753);
                float2 g = d1 * cos(dot(d1, p) * 1.0 + t * 1.0)
                         + d2 * cos(dot(d2, p) * 1.7 + t * 1.3) * 1.02
                         + d3 * cos(dot(d3, p) * 2.9 + t * 1.9) * 1.0;
                return normalize(half3(-g.x * _WaveStrength, 1.0, -g.y * _WaveStrength));
            }

            // [2026-11-11 변경] bDisplace = 테셀레이션 SubShader에서만 정점을 물결 높이만큼 움직인다
            Varyings VertCommon(Attributes v, bool bDisplace)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.rippleOffset = bDisplace ? WaterRippleDisplacement(positionWS) : 0.0;
                positionWS.y += o.rippleOffset;
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float3 posWS = i.positionWS;
                half3 V = GetWorldSpaceNormalizeViewDir(posWS);
                half3 n = ApplyWaterRipple(posWS, WaveNormal(posWS.xz));
                float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);
                float surfEye = -TransformWorldToView(posWS).z;

                // 굴절 UV: 앞에 있는 물체(수면보다 가까운 깊이)를 끌어오면 원래 UV로 되돌린다
                float2 ruv = suv + n.xz * _Refraction;
                float rEye = LinearEyeDepth(SampleSceneDepth(ruv), _ZBufferParams);
                if (rEye < surfEye) { ruv = suv; rEye = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams); }
                // 색용 깊이는 수직 깊이(m): 시선 거리 차이를 쓰면 비스듬히 볼 때 얕은 물도 깊게 보인다
                float3 toSurf = posWS - GetCameraPositionWS();
                float waterDepth = max(-toSurf.y * (rEye / surfEye - 1.0), 0.0);

                // 투과: 바닥 색 위에 얕은/깊은 물 색을 깊이만큼 덮는다
                half dT = saturate(waterDepth / max(_DepthFade, 0.01));
                half3 waterCol = lerp(_ShallowColor.rgb, _DeepColor.rgb, dT);
                half opacity = lerp(_ShallowColor.a, _DeepColor.a, dT);
                half3 col = lerp(SampleSceneColor(ruv), waterCol, opacity);

                // 하늘·반사 프로브 반사 (프레넬)
                half NdotV = saturate(dot(n, V));
                half fresnel = 0.02h + 0.98h * pow(1.0h - NdotV, _FresnelPower);
                half3 env = GlossyEnvironmentReflection(reflect(-V, n), posWS, 0.05h, 1.0h, suv);
                col = lerp(col, env, fresnel * _ReflectionStrength);

                // 달빛 정반사: 좁은 하이라이트 + 넓고 은은한 광 (경회루 그림자 안에서는 꺼짐)
                Light moon = GetMainLight(TransformWorldToShadowCoord(posWS));
                half3 moonCol = moon.color * moon.distanceAttenuation * moon.shadowAttenuation;
                half NdotH = saturate(dot(n, normalize(moon.direction + V)));
                half spec = pow(NdotH, _MoonSpecPower) * _MoonSpecIntensity + pow(NdotH, _MoonGlowPower) * _MoonGlowIntensity;
                col += moonCol * spec;

                // [2026-11-10 변경] 비스듬히 볼 때(프레넬) 반사 방향이 달 쪽에 가까운 수면만 하얗게: 물결 노멀을 따라 결이 생긴다
                // 달빛 세기(0.35)를 곱하면 거의 안 보여서 색은 _SheenColor(HDR)로 정하고 그림자만 반영
                half sheenLobe = pow(saturate(dot(reflect(-V, n), moon.direction)), _SheenPower);
                col += _SheenColor.rgb * moon.shadowAttenuation * fresnel * sheenLobe * _SheenIntensity;

                // [2026-11-11 추가] 무거운 충격으로 물이 눌려 바닥이 드러난 곳: 굴절·반사·달빛 없이 젖은 바닥 (WaterRipple.hlsl)
                // [2026-11-11 변경] 정점을 내렸으면 waterDepth가 이미 그만큼 얕다 → 내리기 전 깊이로 판정 (물결 높이를 두 번 빼지 않게)
                half dry = WaterRippleDryAmount(posWS, waterDepth - i.rippleOffset);
                col = lerp(col, SampleSceneColor(suv) * _WaterRippleDry.y, dry);

                col = MixFog(col, i.fogFactor);
                return half4(col, 1.0h);
            }
    ENDHLSL

    // [2026-11-11 추가] 테셀레이션 (WaterRippleSystem.TessellationLod = 300)
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        LOD 300

        Pass
        {
            Name "ForwardWater"
            Tags { "LightMode" = "UniversalForward" }
            // 씬 컬러를 직접 섞어 최종색을 쓰므로 블렌딩 없이 덮는다
            Blend One Zero
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 4.6
            #pragma require tessellation tessHW
            #pragma vertex WaterTessVert
            #pragma hull WaterTessHull
            #pragma domain WaterTessDomain
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            Varyings VertDisplaced(Attributes v) { return VertCommon(v, true); }
            #define WATER_TESS_ATTRIBUTES Attributes
            #define WATER_TESS_VARYINGS Varyings
            #define WATER_TESS_VERT VertDisplaced
            #include "Assets/Art/Shaders/Water/WaterRippleTessellation.hlsl"
            ENDHLSL
        }
    }

    // 픽셀만 (설정 끔·테셀레이션 미지원)
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        LOD 200

        Pass
        {
            Name "ForwardWater"
            Tags { "LightMode" = "UniversalForward" }
            Blend One Zero
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            Varyings vert(Attributes v) { return VertCommon(v, false); }
            ENDHLSL
        }
    }
    Fallback Off
}
