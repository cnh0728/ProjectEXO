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

            float4 _ExoColorZoneCenter;
            float4 _ExoColorZoneParams;
            float4 _ExoColorZoneTint;
            float4 _ExoColorZoneWave;
            float4 _ExoColorZoneScreenCenter;
            float4 _ExoColorZoneRingColor;
            float4 _ExoColorZoneRingShape;

            float3 WorldAt(float2 UV)
            {
                float Depth = SampleSceneDepth(UV);
                #if !UNITY_REVERSED_Z
                Depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, Depth);
                #endif
                return ComputeWorldSpacePosition(UV, Depth, UNITY_MATRIX_I_VP);
            }

            float AngleNoise(float Angle, float Bins, float Seed)
            {
                float X = (Angle + 3.14159265) / 6.28318531 * Bins;
                float I = floor(X);
                float F = frac(X);
                float N0 = frac(sin((fmod(I, Bins) + Seed) * 12.9898) * 43758.5453);
                float N1 = frac(sin((fmod(I + 1.0, Bins) + Seed) * 12.9898) * 43758.5453);
                return lerp(N0, N1, F * F * (3.0 - 2.0 * F));
            }

            float RingMask(float3 WorldPosition, float PlanarDistance, float FloorFacing)
            {
                float Offset = PlanarDistance - _ExoColorZoneCenter.w;
                float EdgeWidth = max(_ExoColorZoneWave.x, 0.01);
                float Edge = exp(-(Offset / EdgeWidth) * (Offset / EdgeWidth));

                float TrailLength = _ExoColorZoneWave.w;
                float Trail = TrailLength > 0.0 && Offset < 0.0 ? exp(Offset / TrailLength) : 0.0;
                float2 Away = WorldPosition.xz - _ExoColorZoneCenter.xz;
                float Angle = atan2(Away.y, Away.x);
                float Wisp = AngleNoise(Angle + PlanarDistance * 0.04, 72.0, 3.0) * 0.6 + AngleNoise(Angle, 17.0, 11.0) * 0.4;
                float Streak = lerp(1.0, smoothstep(0.4, 0.85, Wisp), saturate(_ExoColorZoneRingShape.x));
                float Ring = Edge + Trail * 0.35 * Streak;

                float FloorHeight = _ExoColorZoneRingShape.y;
                if (FloorHeight > 0.0)
                {
                    float HeightMask = 1.0 - smoothstep(FloorHeight * 0.7, FloorHeight, abs(WorldPosition.y - _ExoColorZoneCenter.y));
                    Ring *= HeightMask * FloorFacing;
                }

                return Ring;
            }

            half4 Frag(Varyings Input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(Input);
                float2 UV = Input.texcoord;

                float3 WorldPosition = WorldAt(UV);
                float PlanarDistance = distance(WorldPosition.xz, _ExoColorZoneCenter.xz);
                float3 Normal = normalize(cross(ddy(WorldPosition), ddx(WorldPosition)));
                float FloorFacing = smoothstep(0.6, 0.85, abs(Normal.y));

                bool bWave = _ExoColorZoneWave.y + _ExoColorZoneWave.z + dot(_ExoColorZoneRingColor.rgb, float3(1.0, 1.0, 1.0)) > 0.0001;
                float Ring = bWave ? RingMask(WorldPosition, PlanarDistance, FloorFacing) : 0.0;

                float Aspect = _ScreenParams.x / max(_ScreenParams.y, 1.0);
                float2 Away = (UV - _ExoColorZoneScreenCenter.xy) * float2(Aspect, 1.0);
                float AwayLength = length(Away);
                float2 Direction = AwayLength > 0.0001 ? Away / AwayLength : float2(0.0, 0.0);
                float2 ScreenAway = (UV - 0.5) * float2(Aspect, 1.0);
                float ScreenAwayLength = length(ScreenAway);
                float2 PassDirection = ScreenAwayLength > 0.0001 ? ScreenAway / ScreenAwayLength : float2(0.0, 0.0);
                float PassWobble = sin(ScreenAwayLength * 40.0 - _ExoColorZoneRingShape.z * 60.0) * _ExoColorZoneRingShape.z;
                float2 Push = Direction * _ExoColorZoneWave.z * Ring + PassDirection * PassWobble;
                float2 SampleUV = saturate(UV + Push * float2(1.0 / Aspect, 1.0));
                half4 Color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, SampleUV);

                float Outside = smoothstep(_ExoColorZoneCenter.w, _ExoColorZoneCenter.w + max(_ExoColorZoneParams.x, 0.01), PlanarDistance);
                float Gray = Outside * saturate(_ExoColorZoneParams.y);

                float TintAmount = (1.0 - Outside) * saturate(_ExoColorZoneParams.y) * saturate(_ExoColorZoneTint.w);
                Color.rgb *= lerp(half3(1.0, 1.0, 1.0), (half3)_ExoColorZoneTint.rgb, TintAmount);

                half Luminance = dot(Color.rgb, half3(0.2126, 0.7152, 0.0722));
                Color.rgb = lerp(Color.rgb, Luminance.xxx, Gray);
                Color.rgb = Color.rgb * (1.0 + _ExoColorZoneWave.y * Ring) + (half3)_ExoColorZoneRingColor.rgb * Ring;
                return Color;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
