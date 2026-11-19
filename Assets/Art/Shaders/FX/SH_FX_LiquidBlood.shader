// [2026-11-19 추가] 전투 이펙트 테스트: 언리얼 RealisticBlood 팩의 M_LiquidBase를 URP로 옮긴 피 셰이더 (Docs/AI/Design/Gameplay/Combat_VFX_Test.md §6-16).
// 개발자 요청 "언리얼 레벨 시퀀스의 피 이펙트를 그대로 유니티로" — 원본 재질 노드 그래프(T3D로 읽음)를 같은 순서로 옮겼다.
//   마스크 = Texture.r (UV = 노이즈 왜곡 + 회전), 투명도 = 파티클 알파 × saturate((마스크 − Dissolve) / Softness)
//   색 = lerp(Main, Secondary, 마스크^Power) × lerp(Darkness, 1, 마스크^Power) × 파티클 색 + 반사(노멀 → 반사 텍스처)^SpecularPower × SpecularValue × SpecularTint
// Dissolve는 파티클 Custom Data(Custom1.x → TEXCOORD0.z)로 받는다 (원본: Niagara Dynamic Material Parameter "Dissolve").
// 원본은 Default Lit 반투명이라 장면 조명을 받는다 → 여기서는 주 광원 색 + 환경광(SH)을 곱해 근사한다. Shader Graph·패키지 불필요.
Shader "ProjectEXO/FX/LiquidBlood"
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
        _LightScale ("Main Light Scale", Range(0, 2)) = 0.5 // [2026-11-19 추가] 언리얼 Lit의 확산 감쇠(≈ N·L) 근사
        // [2026-11-19 변경] 게임 볼륨(ACES·노출 +0.35·블룸) 기준으로 원본 영상과 수치 보정: 밝은 픽셀 비율 원본 5.0%·피 평균 R 0.29 ↔ (2, 0.1)에서 7.9%·0.29.
        // 반사가 원본 세기(1)보다 작은 이유: 반사 좌표가 픽셀마다 크게 바뀌어 밉맵이 흐려지고, 조명 근사도 원본과 달라 같은 값이면 하얗게 넓게 번진다(1에서 13.5%).
        _Exposure ("Exposure (언리얼 자동 노출 근사, 최종 색에 곱함)", Range(0.5, 8)) = 2
        _SpecularScale ("Specular Scale (원본 = 1)", Range(0, 1)) = 0.1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "LiquidBlood"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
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
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float4 uv : TEXCOORD0; // xy = UV, z = Custom1.x (Dissolve)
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

            half4 Frag(Varyings IN) : SV_Target
            {
                // 원본: UV0 + 노이즈(패닝, UV1 × D_Tiling).a × DistortIntensity → CustomRotator(회전 0~1, 중심 0.5)
                float2 NoiseUV = IN.uv.xy * _DTiling + _DSpeed.xy * _Time.y;
                float Distort = SAMPLE_TEXTURE2D(_DistortNoise, sampler_DistortNoise, NoiseUV).r * _DistortIntensity;
                float2 UV = IN.uv.xy + Distort - 0.5;
                float S, C;
                sincos(_Rotation * 6.28318530718, S, C);
                UV = float2(C * UV.x - S * UV.y, S * UV.x + C * UV.y) + 0.5;
                UV = UV * _MainTex_ST.xy + _MainTex_ST.zw;

                half Mask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, UV).r;
                half Dissolve = IN.uv.z;
                half Alpha = saturate(IN.color.a * saturate((Mask - Dissolve) / max(_Softness, 1e-4h)));

                half MaskPow = pow(max(Mask, 1e-4h), _Power);
                half3 Base = lerp(_MainColor.rgb, _SecondaryColor.rgb, MaskPow) * lerp(_Darkness, 1.0h, MaskPow) * IN.color.rgb;

                // 원본: 노멀 (rg × Normal Strength, b) × 0.5 + 0.5 → (x, 1 − y)로 반사 텍스처를 읽어 하이라이트를 만든다.
                half3 N = UnpackNormal(SAMPLE_TEXTURE2D(_NormalTex, sampler_NormalTex, UV));
                N.y = -N.y; // [2026-11-19 추가] 노멀맵은 Unity용으로 초록을 뒤집어 가져왔다 → 반사 좌표 계산은 원본(언리얼, DirectX) 방향으로 되돌린다
                float2 ReflUV = saturate(float2(N.x * _NormalStrength * 0.5 + 0.5, 1.0 - (N.y * _NormalStrength * 0.5 + 0.5)));
                half Refl = saturate(SAMPLE_TEXTURE2D(_ReflectionTex, sampler_ReflectionTex, ReflUV).r);
                half3 Spec = pow(Refl, _SpecularPower) * _SpecularValue * _SpecularTint.rgb;

                // 원본은 Default Lit 반투명 → 주 광원 + 환경광으로 근사
                // [2026-11-19 변경] 언리얼은 Base Color를 0~1로 잘라 셰이딩한다 → 같은 처리. 안 하면 반사(×5~10)가 HDR로 하얗게 번졌다(미리보기 렌더).
                Light MainLight = GetMainLight();
                half3 Lighting = MainLight.color * _LightScale + SampleSH(half3(0, 1, 0));
                // [2026-11-19 변경] 개발자 요청 "질감도 고쳐줘" — 언리얼과 같은 순서로: Base Color = saturate(색 + 반사) → 조명 → 자동 노출(_Exposure).
                // 이전에는 노출을 색에만 먼저 곱해 색·반사 비율이 틀어졌고(분홍빛), 그걸 반사를 0.01로 줄여 덮어 젖은 질감이 사라졌다.
                // 원본 조명 방식은 Volumetric PerVertex NonDirectional(노멀이 조명에 안 쓰임)이라 질감은 반사 텍스처 하이라이트에서 나온다.
                // 출력은 HDR — 톤매핑·블룸은 게임 볼륨(ACES)이 맡는다.
                half3 Col = saturate(Base + Spec * _SpecularScale) * lerp(1.0h, Lighting, _LightInfluence) * _Exposure;
                return half4(Col, Alpha);
            }
            ENDHLSL
        }
    }
}
