// [2026-11-06 추가] Unity 거리 포그가 스카이박스에 적용되지 않아 포그 띠와 하늘 사이에 딱딱한 경계가 생겨서, Z01 하늘(블렌더 렌더 360 EXR)에 씬 포그 색을 섞으려고 추가
// 360 HDRI 하늘 + 지평선 근처를 씬 포그 색으로 섞는 스카이박스.
// Unity 거리 포그는 스카이박스에 적용되지 않아서, 포그 띠와 하늘 사이에 생기는 딱딱한 경계를 없애기 위한 셰이더.
// 시선 방향의 높이(dir.y)로 섞는다: _FogBottom 아래는 포그 색 100%, _FogTop 위는 HDRI 100%.
Shader "EXO/LV/SkyPanoramicFog"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.5, 0.5, 0.5, 0.5)
        [Gamma] _Exposure ("Exposure", Range(0, 8)) = 1.0
        _Rotation ("Rotation", Range(0, 360)) = 0
        [NoScaleOffset] _MainTex ("Spherical HDR (LatLong)", 2D) = "grey" {}
        [Toggle] _UseSceneFog ("Use Scene Fog Color", Float) = 1
        _FogColor ("Fog Color (Use Scene Fog 끔일 때)", Color) = (0.5, 0.5, 0.5, 1)
        _FogBottom ("Fog 100% Below (dir.y)", Range(-1, 1)) = 0.0
        _FogTop ("HDRI 100% Above (dir.y)", Range(-1, 1)) = 0.3
        _FogPower ("Blend Falloff", Range(0.2, 4)) = 1.3
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            half4 _MainTex_HDR;
            half4 _Tint;
            half _Exposure;
            float _Rotation;
            float _UseSceneFog;
            half4 _FogColor;
            float _FogBottom;
            float _FogTop;
            float _FogPower;

            float3 RotateAroundYInDegrees(float3 v, float degrees)
            {
                float a = degrees * UNITY_PI / 180.0;
                float s, c;
                sincos(a, s, c);
                float2x2 m = float2x2(c, -s, s, c);
                return float3(mul(m, v.xz), v.y).xzy;
            }

            float2 ToRadialCoords(float3 coords)
            {
                float3 n = normalize(coords);
                float latitude = acos(n.y);
                float longitude = atan2(n.z, n.x);
                float2 sphereCoords = float2(longitude, latitude) * float2(0.5 / UNITY_PI, 1.0 / UNITY_PI);
                return float2(0.5, 1.0) - sphereCoords;
            }

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 texcoord : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 rotated = RotateAroundYInDegrees(v.vertex.xyz, _Rotation);
                o.pos = UnityObjectToClipPos(rotated);
                o.texcoord = v.vertex.xyz;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 dir = normalize(i.texcoord);
                float2 uv = ToRadialCoords(dir);
                half4 tex = tex2Dlod(_MainTex, float4(uv, 0, 0));   // 밉 없이 샘플: 경도 이음새 방지
                half3 c = DecodeHDR(tex, _MainTex_HDR);
                c = c * _Tint.rgb * unity_ColorSpaceDouble.rgb * _Exposure;

                half3 fogCol = (_UseSceneFog > 0.5) ? unity_FogColor.rgb : _FogColor.rgb;
                float t = saturate((dir.y - _FogBottom) / max(_FogTop - _FogBottom, 1e-4));
                t = pow(t, _FogPower);
                return half4(lerp(fogCol, c, t), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
