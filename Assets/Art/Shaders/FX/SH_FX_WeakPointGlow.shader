Shader "ProjectEXO/FX/WeakPointGlow"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1.15, 0.62, 0.74, 1)
        [HDR] _RimColor ("Rim Color", Color) = (1.5, 1.05, 1.15, 1)
        _Opacity ("Opacity", Range(0, 2)) = 0.85
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.4
        _CenterAlpha ("Center Alpha", Range(0, 1)) = 0.03
        _Feather ("Region Feather (m)", Range(0.01, 0.5)) = 0.12
        _EdgeBand ("Region Edge Band", Range(0, 1)) = 0.35
        _FlowScale ("Flow Ripple Scale (1/m)", Range(1, 40)) = 14
        _FlowSpeed ("Flow Speed", Range(0, 3)) = 0.45
        _FlowStrength ("Flow Strength", Range(0, 1)) = 0.55
        _WarpScale ("Warp Noise Scale", Range(0.5, 20)) = 6
        _WarpAmount ("Warp Amount", Range(0, 4)) = 1.6
        _PulseSpeed ("Pulse Speed", Range(0, 5)) = 1.1
        _PulseAmount ("Pulse Amount", Range(0, 0.5)) = 0.12
        _Inflate ("Inflate (m)", Range(0, 0.02)) = 0.003
        _WeakSegA ("Segment Start (world)", Vector) = (0, 0, 0, 0)
        _WeakSegB ("Segment End (world)", Vector) = (0, 0, 0, 0)
        _WeakRadius ("Radius (m)", Float) = 0.3
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha One
        ZWrite Off
        ZTest LEqual
        Cull Back

        Pass
        {
            Name "WeakPointGlow"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _RimColor;
                half _Opacity;
                half _RimPower;
                half _CenterAlpha;
                half _Feather;
                half _EdgeBand;
                half _FlowScale;
                half _FlowSpeed;
                half _FlowStrength;
                half _WarpScale;
                half _WarpAmount;
                half _PulseSpeed;
                half _PulseAmount;
                float _Inflate;
                float4 _WeakSegA;
                float4 _WeakSegB;
                float _WeakRadius;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            float Hash3(float3 P)
            {
                P = frac(P * 0.3183099 + 0.1);
                P *= 17.0;
                return frac(P.x * P.y * P.z * (P.x + P.y + P.z));
            }

            float ValueNoise(float3 P)
            {
                float3 I = floor(P);
                float3 F = frac(P);
                F = F * F * (3.0 - 2.0 * F);
                return lerp(
                    lerp(lerp(Hash3(I), Hash3(I + float3(1, 0, 0)), F.x), lerp(Hash3(I + float3(0, 1, 0)), Hash3(I + float3(1, 1, 0)), F.x), F.y),
                    lerp(lerp(Hash3(I + float3(0, 0, 1)), Hash3(I + float3(1, 0, 1)), F.x), lerp(Hash3(I + float3(0, 1, 1)), Hash3(I + float3(1, 1, 1)), F.x), F.y),
                    F.z);
            }

            Varyings Vert(Attributes IN)
            {
                Varyings OUT;
                float3 NormalWS = TransformObjectToWorldNormal(IN.normalOS);
                float3 PositionWS = TransformObjectToWorld(IN.positionOS.xyz) + NormalWS * _Inflate;
                OUT.positionWS = PositionWS;
                OUT.normalWS = NormalWS;
                OUT.positionCS = TransformWorldToHClip(PositionWS);
                return OUT;
            }

            half4 Frag(Varyings IN) : SV_Target
            {
                float3 A = _WeakSegA.xyz;
                float3 Ab = _WeakSegB.xyz - A;
                float T = saturate(dot(IN.positionWS - A, Ab) / max(dot(Ab, Ab), 1e-6));
                float Distance = length(IN.positionWS - (A + Ab * T));
                half Region = 1.0h - smoothstep(_WeakRadius - _Feather, _WeakRadius, Distance);
                clip(Region - 0.001h);

                float3 ViewWS = normalize(GetWorldSpaceViewDir(IN.positionWS));
                half NdotV = saturate(dot(normalize(IN.normalWS), ViewWS));
                half Rim = pow(1.0h - NdotV, _RimPower);

                float Time = _Time.y;
                float Warp = ValueNoise(IN.positionWS * _WarpScale + float3(0, Time * _FlowSpeed, 0)) * _WarpAmount;
                float Phase = Distance * _FlowScale - Time * _FlowSpeed * 6.2831853 + Warp;
                half Wave = 0.5h + 0.5h * sin(Phase);
                half Flow = lerp(1.0h - _FlowStrength, 1.0h, Wave * Wave);

                half EdgeBand = saturate(1.0h - abs(Distance - (_WeakRadius - _Feather * 0.5h)) / max(_Feather * 0.25h, 1e-3h)) * _EdgeBand;
                half Pulse = 1.0h - _PulseAmount * (0.5h + 0.5h * sin(Time * _PulseSpeed * 6.2831853));

                half Body = lerp(_CenterAlpha, 1.0h, Rim) * Flow;
                half Alpha = saturate((Body + EdgeBand * Flow) * Region * _Opacity * Pulse);
                half3 Col = lerp(_Color.rgb, _RimColor.rgb, Rim);
                return half4(Col, Alpha);
            }
            ENDHLSL
        }
    }
}
