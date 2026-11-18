// [2026-11-18 추가] DEC-070: "화면은 흑백, 세로 기둥 안만 컬러" 전체 화면 패스 (미니보스 1 전투 전 — 달빛 아래만 색이 보인다).
// URP Full Screen Pass Renderer Feature(PC_Renderer의 ColorZone)가 후처리 직후에 이 셰이더로 화면을 한 번 그린다.
// 후처리 뒤에 두는 이유: 앞에 두면 아트 씬의 색 보정이 흑백 위에 다시 입혀져 청록 단색이 된다 (2026-11-18 편집 모드 렌더로 비교).
// 픽셀의 깊이로 월드 위치를 구해 중심(_ExoColorZoneCenter.xyz)과의 수평 거리가 반지름(w)보다 멀수록 흑백으로 섞는다.
// 값은 Gameplay의 ScreenColorZone이 전역 셰이더 값으로 넣는다. 세기(_ExoColorZoneParams.y)가 0이면 패스 자체가 꺼진다.
// 한계: 반투명(파티클·물·천)은 깊이를 쓰지 않아 뒤에 있는 불투명 물체 기준으로 색이 정해진다.
Shader "ProjectEXO/FX/ScreenColorZone"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend Off

        Pass
        {
            Name "ScreenColorZone"

            // [2026-11-18 추가] 스텐실 1번 비트가 켜진 픽셀(SH_FX_UnlitColorZoneExempt — 꽃잎)은 건너뛴다 → 흑백 구역에서도 원래 색으로 남는다.
            // 렌더러의 ColorZone 패스가 깊이·스텐실을 연결해야 동작한다 (PC_Renderer: Bind Depth-Stencil 켬).
            Stencil
            {
                Ref 1
                ReadMask 1
                Comp NotEqual
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            float4 _ExoColorZoneCenter; // xyz 중심(월드), w 컬러 반지름(m)
            float4 _ExoColorZoneParams; // x 경계 폭(m), y 흑백 세기(0~1)

            half4 Frag(Varyings Input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(Input);
                float2 UV = Input.texcoord;
                half4 Color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, UV);

                float Depth = SampleSceneDepth(UV);
                #if !UNITY_REVERSED_Z
                Depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, Depth);
                #endif
                float3 WorldPosition = ComputeWorldSpacePosition(UV, Depth, UNITY_MATRIX_I_VP);

                float PlanarDistance = distance(WorldPosition.xz, _ExoColorZoneCenter.xz);
                float Gray = smoothstep(_ExoColorZoneCenter.w, _ExoColorZoneCenter.w + max(_ExoColorZoneParams.x, 0.01), PlanarDistance) * saturate(_ExoColorZoneParams.y);

                half Luminance = dot(Color.rgb, half3(0.2126, 0.7152, 0.0722));
                Color.rgb = lerp(Color.rgb, Luminance.xxx, Gray);
                return Color;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
