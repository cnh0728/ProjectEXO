#ifndef PROJECTEXO_LIT_DISSOLVE_DEPTH_INCLUDED
#define PROJECTEXO_LIT_DISSOLVE_DEPTH_INCLUDED

// URP의 그림자·깊이 패스는 프래그먼트에 월드 좌표가 없어 분해 경계를 계산할 수 없다. 그래서 이 세 패스만 직접 쓴다.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
#include "SH_CH_DissolveCommon.hlsl"

float3 _LightDirection;
float3 _LightPosition;

struct DissolveAttributes
{
    float4 positionOS   : POSITION;
    float3 normalOS     : NORMAL;
    float2 texcoord     : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct DissolveVaryings
{
    float4 positionCS   : SV_POSITION;
    float2 uv           : TEXCOORD0;
    float3 positionWS   : TEXCOORD1;
    half3 normalWS      : TEXCOORD2;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

DissolveVaryings DissolveDepthVertex(DissolveAttributes input)
{
    DissolveVaryings output = (DissolveVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);
    output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
    float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
    output.normalWS = half3(normalWS);

#if defined(EXO_DISSOLVE_SHADOW_PASS)
    #if _CASTING_PUNCTUAL_LIGHT_SHADOW
        float3 lightDirectionWS = normalize(_LightPosition - output.positionWS);
    #else
        float3 lightDirectionWS = _LightDirection;
    #endif
    output.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(output.positionWS, normalWS, lightDirectionWS)));
#else
    output.positionCS = TransformWorldToHClip(output.positionWS);
#endif

    return output;
}

void DissolveDiscard(DissolveVaryings input)
{
#if defined(_ALPHATEST_ON)
    Alpha(SampleAlbedoAlpha(input.uv, TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap)).a, _BaseColor, _Cutoff);
#endif
    ExoDissolveClip(input.positionWS, input.positionCS.xy);
}

half4 DissolveShadowFragment(DissolveVaryings input) : SV_TARGET
{
    UNITY_SETUP_INSTANCE_ID(input);
    DissolveDiscard(input);
    return 0;
}

half DissolveDepthOnlyFragment(DissolveVaryings input) : SV_TARGET
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    DissolveDiscard(input);
    return input.positionCS.z;
}

void DissolveDepthNormalsFragment(
    DissolveVaryings input
    , out half4 outNormalWS : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    DissolveDiscard(input);

    #if defined(_GBUFFER_NORMALS_OCT)
        float3 normalWS = normalize(input.normalWS);
        float2 octNormalWS = PackNormalOctQuadEncode(normalWS);
        float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);
        half3 packedNormalWS = PackFloat2To888(remappedOctNormalWS);
        outNormalWS = half4(packedNormalWS, 0.0);
    #else
        outNormalWS = half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
    #endif

    #ifdef _WRITE_RENDERING_LAYERS
        outRenderingLayers = EncodeMeshRenderingLayer();
    #endif
}

#endif
