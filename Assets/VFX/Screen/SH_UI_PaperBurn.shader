// The burn field (distance from the ignition point + two-octave value noise) is mirrored in PaperBurnField.cs so text and embers follow the same front.
Shader "EXO/UI/PaperBurn"
{
    Properties
    {
        [PerRendererData] _MainTex ("Paper (RGBA)", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Progress ("Progress", Range(0,1)) = 0
        _Ignition ("Ignition (UV)", Vector) = (0.78, 0.02, 0, 0)
        _Aspect ("Aspect (W/H)", Float) = 0.8
        _NoiseScale ("Noise Scale", Float) = 5
        _NoiseAmount ("Noise Amount", Range(0,1)) = 0.35
        _GlowWidth ("Glow Width", Range(0.001,0.1)) = 0.012
        _CharWidth ("Char Width", Range(0.001,0.2)) = 0.03
        _ScorchWidth ("Scorch Width", Range(0.001,0.4)) = 0.12
        _HeatWidth ("Heat Light Width", Range(0.001,0.5)) = 0.16
        _TrailWidth ("Ember Trail Width", Range(0.001,0.3)) = 0.06
        [HDR] _GlowCore ("Glow Core", Color) = (1.0, 0.78, 0.42, 1)
        [HDR] _GlowEdge ("Glow Edge", Color) = (0.78, 0.25, 0.07, 1)
        _CharColor ("Char", Color) = (0.07, 0.04, 0.025, 1)
        _ScorchColor ("Scorch", Color) = (0.22, 0.13, 0.06, 1)
        _HeatColor ("Heat Light", Color) = (0.55, 0.22, 0.06, 1)
        _FlickerSpeed ("Flicker Speed", Float) = 3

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
            #pragma target 3.0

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
            float _Progress;
            float4 _Ignition;
            float _Aspect;
            float _NoiseScale;
            float _NoiseAmount;
            float _GlowWidth;
            float _CharWidth;
            float _ScorchWidth;
            float _HeatWidth;
            float _TrailWidth;
            float4 _GlowCore;
            float4 _GlowEdge;
            fixed4 _CharColor;
            fixed4 _ScorchColor;
            fixed4 _HeatColor;
            float _FlickerSpeed;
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

            float BurnField(float2 Uv)
            {
                float2 Delta = (Uv - _Ignition.xy) * float2(_Aspect, 1.0);
                // Normalised by the farthest corner so progress 1 is the moment the last corner goes.
                float2 Far = max(_Ignition.xy, 1.0 - _Ignition.xy) * float2(_Aspect, 1.0);
                float MaxReach = length(Far);
                float2 NoiseUv = Uv * _NoiseScale;
                float Noise = ValueNoise(NoiseUv) * 0.65 + ValueNoise(NoiseUv * 2.7 + 5.3) * 0.35;
                return length(Delta) / MaxReach + (Noise - 0.5) * _NoiseAmount;
            }

            float BurnFront()
            {
                float Start = -(_NoiseAmount * 0.5 + _GlowWidth + _CharWidth + _ScorchWidth);
                return lerp(Start, 1.0 + _NoiseAmount * 0.5 + 0.01, _Progress);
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
                fixed4 Paper = tex2D(_MainTex, In.Uv) * In.Color;
                // Fine fibres make the rim ragged instead of a clean offset of the coarse noise.
                float Fibre = ValueNoise(In.Uv * 70.0 + 3.1) - 0.5;
                float D = BurnField(In.Uv) - BurnFront() + Fibre * 0.012;
                float Pixel = max(fwidth(D), 0.0005);

                float Flicker = 0.75 + 0.25 * ValueNoise(In.Uv * 9.0 + float2(0.0, _Time.y * _FlickerSpeed));
                float GlowT = saturate(D / _GlowWidth);
                float3 Glow = lerp(_GlowCore.rgb, _GlowEdge.rgb, GlowT) * Flicker;

                float CharT = smoothstep(_GlowWidth, _GlowWidth + _CharWidth, D);
                float ScorchT = smoothstep(_GlowWidth + _CharWidth, _GlowWidth + _CharWidth + _ScorchWidth, D);
                float3 Burnt = lerp(_CharColor.rgb, lerp(_ScorchColor.rgb, Paper.rgb, ScorchT), CharT);
                float3 Col = lerp(Glow, Burnt, smoothstep(0.0, _GlowWidth, D));
                float Heat = exp(-max(D, 0.0) / _HeatWidth) * Flicker * (1.0 - step(_Progress, 0.0001));
                Col += _HeatColor.rgb * Heat * 0.35;

                float Alive = smoothstep(-Pixel, Pixel, D);
                // Sparse sparks linger just behind the front before going out.
                float Spark = step(0.965, Hash(floor(In.Uv * 140.0))) * saturate(1.0 + D / _TrailWidth) * (1.0 - Alive);
                float3 SparkCol = _GlowCore.rgb * Flicker;

                fixed4 Result;
                Result.rgb = lerp(SparkCol, Col, Alive);
                Result.a = Paper.a * max(Alive, Spark * Flicker);

                #ifdef UNITY_UI_CLIP_RECT
                Result.a *= UnityGet2DClipping(In.WorldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(Result.a - 0.001);
                #endif

                return Result;
            }
            ENDCG
        }
    }
}
