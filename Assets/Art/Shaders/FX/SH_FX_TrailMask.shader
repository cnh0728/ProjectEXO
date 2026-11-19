// [2026-11-19 추가] 전투 이펙트 테스트: 검기 트레일 전용 언릿 셰이더 (Docs/AI/Design/Gameplay/Combat_VFX_Test.md §6-6).
// 개발자 요청 "노이즈 없이 깔끔하게 mask R로만" — 마스크 텍스처의 R 채널만 투명도로 쓰고, 색·진하기는 머티리얼 값으로 정한다.
// URP 기본 파티클 셰이더는 R 채널을 따로 마스크로 읽지 못해 만들었다. Shader Graph 불필요(패키지 변경 없음).
Shader "ProjectEXO/FX/TrailMask"
{
    Properties
    {
        _MaskTex ("Mask (R)", 2D) = "white" {}
        [HDR] _Color ("Color", Color) = (0.85, 0.9, 1, 1)
        _Opacity ("Opacity", Range(0, 2)) = 0.6
        _MaskPower ("Mask Power", Range(0.25, 6)) = 1
        // [2026-11-19 추가] 개발자 요청 "가장 바깥이 멀티플 20 정도 더 밝아서 광선처럼" — 칼끝 쪽 띠(UV V 기준)만 색을 배율로 키운다 (HDR → 블룸).
        _RimIntensity ("Rim Multiply", Range(1, 50)) = 20
        // [2026-11-19 변경] 개발자 요청 "가장 밝은 부분이 전체의 1% 정도, 자연스레 풀어지게" — 계단(smoothstep) 대신 지수 감쇠.
        // 밝기 배율 = 1 + (Rim Multiply − 1) × 2^(−(Peak − V) / Width). Width = 밝기가 절반이 되는 거리(V 비율).
        _RimPeak ("Rim Peak (V)", Range(0.5, 1)) = 0.99
        _RimWidth ("Rim Half Width (V)", Range(0.001, 0.2)) = 0.01
        // [2026-11-19 추가] 개발자 요청 "블러 살짝 더" — 칼끝 바깥 가장자리가 닫히는 폭(V 비율). 클수록 바깥이 흐릿하게 풀어진다.
        _EdgeSoftness ("Edge Softness (V)", Range(0.001, 0.2)) = 0.025
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend (10 알파, 1 가산)", Float) = 10
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite Off
        Cull Off

        Pass
        {
            Name "TrailMask"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MaskTex);
            SAMPLER(sampler_MaskTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MaskTex_ST;
                half4 _Color;
                half _Opacity;
                half _MaskPower;
                half _RimIntensity;
                half _RimPeak;
                half _RimWidth;
                half _EdgeSoftness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                // [2026-11-19 변경] xy = 마스크 UV(타일링·뒤집기 적용), zw = 원래 리본 UV(테두리·가장자리 계산용, V=1 = 칼끝).
                // 마스크를 뒤집어 써도(UE 텍스처 등) 테두리는 항상 칼끝 쪽에 남게 하기 위함.
                float4 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = float4(TRANSFORM_TEX(IN.uv, _MaskTex), IN.uv);
                OUT.color = IN.color;
                return OUT;
            }

            half4 Frag(Varyings IN) : SV_Target
            {
                half Mask = pow(saturate(SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, IN.uv.xy).r), _MaskPower);
                half4 Col = _Color * IN.color;
                // [2026-11-19 변경] 칼끝 테두리: Peak에서 최대, 안쪽으로 Width마다 절반씩 줄어든다(지수 감쇠). 마스크(R)가 길이 방향 페이드를 곱해 꼬리에선 같이 사라진다.
                // [2026-11-19 변경] 테두리·가장자리는 원래 리본 V(IN.uv.w)로 계산 — 마스크 뒤집기와 무관하게 칼끝 쪽.
                half RibbonV = IN.uv.w;
                half Rim = exp2(-max(0.0h, _RimPeak - RibbonV) / max(_RimWidth, 1e-4h));
                Col.rgb *= lerp(1.0h, _RimIntensity, Rim);
                half Edge = smoothstep(1.0h, 1.0h - max(_EdgeSoftness, 1e-4h), RibbonV); // [2026-11-19 추가] 바깥 가장자리 부드럽게 닫기
                Col.a = saturate(Mask * Edge * _Opacity * IN.color.a * _Color.a);
                return Col;
            }
            ENDHLSL
        }
    }
}
