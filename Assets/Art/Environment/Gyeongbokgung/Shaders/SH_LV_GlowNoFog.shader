// [2026-11-10 추가] 근정전(Z05) 뒤 붉은 하늘빛 카드가 씬 거리 포그(끝 105m)에 묻혀 사라져서, 포그를 받지 않는 글로우 셰이더를 추가
// [2026-11-10 수정] 근정전 내부(Z06) 붉은 안개 파티클이 전역 청록 포그에 섞여서, 파티클 정점색, 소프트 파티클, 카메라 근접 페이드, 블렌드 선택을 추가
// [2026-11-10 수정] 등불 헤일로용 빌보드 옵션 추가 (Quad를 카메라 쪽으로 세움, 크기는 오브젝트 스케일 XY)
// [2026-11-10 수정] 포그를 안 받아서 다른 존(Z02)에서도 하늘 카드가 세로 띠로 보여서, 먼 거리 페이드와 측면(비스듬히 볼 때) 페이드 추가
// [2026-11-10 수정] 원거리 페이드를 카메라 깊이 대신 실제 거리로 계산 (경회루 쪽에서 비스듬히 보면 근정전 하늘 카드가 남아 보였음)
// 하늘빛 카드, 존 안 국소 안개처럼 전역 포그 색을 받으면 안 되는 연출용. 씬 포그를 적용하지 않는다.
// 블렌드: 가산(One One) 또는 알파(SrcAlpha OneMinusSrcAlpha). 머티리얼의 _SrcBlend/_DstBlend로 고른다.
Shader "EXO/LV/GlowNoFog"
{
    Properties
    {
        _MainTex ("Mask (A)", 2D) = "white" {}
        [HDR] _Color ("Color", Color) = (0.75, 0.1, 0.05, 1)
        _Intensity ("Intensity", Range(0, 8)) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 1
        [Toggle(_SOFT_ON)] _Soft ("Soft Particles", Float) = 0
        _SoftDistance ("Soft Fade Distance", Range(0.01, 10)) = 2
        _NearFade ("Camera Near Fade Distance", Range(0, 20)) = 0
        [Toggle(_BILLBOARD_ON)] _Billboard ("Billboard (Quad)", Float) = 0
        _FarFadeEnd ("Far Fade End (0 = off)", Float) = 0
        _FarFadeRange ("Far Fade Range", Float) = 30
        _EdgeFade ("Edge-on Fade (0 = off)", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off ZTest LEqual
        Blend [_SrcBlend] [_DstBlend]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma shader_feature_local _SOFT_ON
            #pragma shader_feature_local _BILLBOARD_ON
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            half4 _Color;
            half _Intensity;
            float _SoftDistance;
            float _NearFade;
            float _SrcBlend;
            float _FarFadeEnd;
            float _FarFadeRange;
            float _EdgeFade;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; float4 screen : TEXCOORD1; float facing : TEXCOORD2; float3 wpos : TEXCOORD3; };

            v2f vert (appdata v)
            {
                v2f o;
                #if defined(_BILLBOARD_ON)
                    float3 vpos = UnityObjectToViewPos(float3(0, 0, 0));
                    float2 sc = float2(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21));
                    vpos.xy += v.vertex.xy * sc;
                    o.pos = mul(UNITY_MATRIX_P, float4(vpos, 1));
                    o.screen = ComputeScreenPos(o.pos);
                    o.screen.z = -vpos.z;
                #else
                    o.pos = UnityObjectToClipPos(v.vertex);
                    o.screen = ComputeScreenPos(o.pos);
                    o.screen.z = -UnityObjectToViewPos(v.vertex).z; // 눈 공간 깊이
                #endif
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                float3 wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.wpos = wpos;
                o.facing = abs(dot(normalize(UnityObjectToWorldNormal(v.normal)), normalize(_WorldSpaceCameraPos - wpos)));
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                half a = tex2D(_MainTex, i.uv).a * i.color.a;
                float eye = i.screen.z;
                #if defined(_SOFT_ON)
                    float sceneZ = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.screen)));
                    a *= saturate((sceneZ - eye) / _SoftDistance);
                #endif
                if (_NearFade > 0) a *= saturate((eye - 0.3) / _NearFade);
                if (_FarFadeEnd > 0) a *= saturate((_FarFadeEnd - distance(i.wpos, _WorldSpaceCameraPos)) / max(_FarFadeRange, 0.01));
                if (_EdgeFade > 0) a *= saturate((i.facing - _EdgeFade * 0.3) / (_EdgeFade * 0.5));
                half3 rgb = _Color.rgb * i.color.rgb * _Intensity;
                // 가산(_SrcBlend=One)이면 알파를 색에 곱하고, 알파 블렌드면 알파로 내보낸다
                if (_SrcBlend < 1.5) return half4(rgb * a, 0);
                return half4(rgb, a * _Color.a);
            }
            ENDCG
        }
    }
}
