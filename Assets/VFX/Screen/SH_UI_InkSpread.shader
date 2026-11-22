Shader "EXO/UI/InkSpread"
{
    Properties
    {
        [PerRendererData] _MainTex ("Ink Shape (RGBA)", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _InkColor ("Ink Color", Color) = (1,1,1,0.92)
        _Spread ("Spread", Range(0,1)) = 0
        _InkAlpha ("Ink Alpha", Range(0,1)) = 0
        _Reach ("Reach", Range(0,2)) = 1.5
        _EdgeNoise ("Edge Noise", Range(0,1)) = 0.35
        _NoiseScale ("Noise Scale", Float) = 6
        _EdgeSoftness ("Edge Softness", Range(0.001,0.5)) = 0.06
        _FadeWidth ("Fade Width", Range(0.01,1)) = 0.45
        _EdgeAlpha ("Edge Alpha", Range(0,1)) = 0.35

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="False"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct FAppData
            {
                float4 Vertex : POSITION;
                float4 Color : COLOR;
                float2 Uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct FVaryings
            {
                float4 Position : SV_POSITION;
                fixed4 Color : COLOR;
                float2 Uv : TEXCOORD0;
                float4 WorldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _InkColor;
            float _Spread;
            float _InkAlpha;
            float _Reach;
            float _EdgeNoise;
            float _NoiseScale;
            float _EdgeSoftness;
            float _FadeWidth;
            float _EdgeAlpha;
            float4 _ClipRect;

            float Hash(float2 P)
            {
                return frac(sin(dot(P, float2(127.1, 311.7))) * 43758.5453);
            }

            float ValueNoise(float2 P)
            {
                float2 I = floor(P);
                float2 F = frac(P);
                F = F * F * (3.0 - 2.0 * F);
                float A = Hash(I);
                float B = Hash(I + float2(1.0, 0.0));
                float C = Hash(I + float2(0.0, 1.0));
                float D = Hash(I + float2(1.0, 1.0));
                return lerp(lerp(A, B, F.x), lerp(C, D, F.x), F.y);
            }

            FVaryings Vert(FAppData In)
            {
                FVaryings Out;
                UNITY_SETUP_INSTANCE_ID(In);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(Out);
                Out.WorldPosition = In.Vertex;
                Out.Position = UnityObjectToClipPos(In.Vertex);
                Out.Uv = In.Uv;
                Out.Color = In.Color * _Color;
                return Out;
            }

            fixed4 Frag(FVaryings In) : SV_Target
            {
                fixed4 Shape = tex2D(_MainTex, In.Uv);
                float Distance = length(In.Uv * 2.0 - 1.0);

                float2 NoiseUv = In.Uv * _NoiseScale;
                float Noise = ValueNoise(NoiseUv) * 0.65 + ValueNoise(NoiseUv * 2.7 + 5.3) * 0.35;
                float Dn = Distance + (Noise - 0.5) * _EdgeNoise;

                float Start = -(_EdgeNoise * 0.5 + _EdgeSoftness);
                float Front = lerp(Start, _Reach, _Spread);
                float Inside = 1.0 - smoothstep(Front - _EdgeSoftness, Front + _EdgeSoftness, Dn);
                float Depth = saturate((Front - Dn) / _FadeWidth);

                fixed4 Col;
                Col.rgb = Shape.rgb * _InkColor.rgb * In.Color.rgb;
                Col.a = Shape.a * _InkColor.a * In.Color.a * _InkAlpha * Inside * lerp(_EdgeAlpha, 1.0, Depth);

                #ifdef UNITY_UI_CLIP_RECT
                Col.a *= UnityGet2DClipping(In.WorldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(Col.a - 0.001);
                #endif

                return Col;
            }
            ENDCG
        }
    }
}
