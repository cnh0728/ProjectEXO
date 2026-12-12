#ifndef EXO_HEALTH_POUCH_INCLUDED
#define EXO_HEALTH_POUCH_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D(_BaseMap);
SAMPLER(sampler_BaseMap);

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _TintColor;
    half _TintRefLuma;
    half _SelfLight;
    half _Smoothness;
    float _Fill;
    float _IsCord;
CBUFFER_END

struct FPouchIn
{
    float4 PositionOS : POSITION;
    float3 NormalOS : NORMAL;
    float2 Uv : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct FPouchOut
{
    float4 PositionCS : SV_POSITION;
    float2 Uv : TEXCOORD0;
    float3 PositionWS : TEXCOORD1;
    half3 NormalWS : TEXCOORD2;
    half Fog : TEXCOORD3;
};

FPouchOut PouchVert(FPouchIn In)
{
    FPouchOut Out;
    UNITY_SETUP_INSTANCE_ID(In);
    Out.PositionWS = TransformObjectToWorld(In.PositionOS.xyz);
    Out.PositionCS = TransformWorldToHClip(Out.PositionWS);
    Out.NormalWS = TransformObjectToWorldNormal(In.NormalOS);
    Out.Uv = In.Uv;
    Out.Fog = ComputeFogFactor(Out.PositionCS.z);
    return Out;
}

// 끈 UV: x = 폭, y = 주머니(0)에서 끝(1)까지. 남은 체력보다 끝쪽은 버린다.
void ClipCord(float2 Uv)
{
    clip(_IsCord > 0.5 ? _Fill - Uv.y - 1e-4 : 1.0);
}

half4 PouchFrag(FPouchOut In, bool bFront : SV_IsFrontFace) : SV_Target
{
    ClipCord(In.Uv);

    half3 Sampled = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, In.Uv * _BaseMap_ST.xy + _BaseMap_ST.zw).rgb;
    half3 Albedo = saturate(_TintColor.rgb * (Luminance(Sampled) / _TintRefLuma));
    half3 Normal = normalize(In.NormalWS) * (bFront ? 1.0h : -1.0h);

    InputData Lit = (InputData)0;
    Lit.positionWS = In.PositionWS;
    Lit.positionCS = In.PositionCS;
    Lit.normalWS = Normal;
    Lit.viewDirectionWS = GetWorldSpaceNormalizeViewDir(In.PositionWS);
    Lit.shadowCoord = TransformWorldToShadowCoord(In.PositionWS);
    Lit.bakedGI = SampleSH(Normal);
    Lit.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(In.PositionCS);
    Lit.shadowMask = half4(1, 1, 1, 1);

    SurfaceData Surface = (SurfaceData)0;
    Surface.albedo = Albedo;
    Surface.smoothness = _Smoothness;
    Surface.occlusion = 1.0h;
    Surface.alpha = 1.0h;
    Surface.emission = Albedo * _SelfLight;
    half3 Color = UniversalFragmentPBR(Lit, Surface).rgb;

    return half4(MixFog(Color, In.Fog), 1);
}

half4 DepthFrag(FPouchOut In) : SV_Target
{
    ClipCord(In.Uv);
    return In.PositionCS.z;
}

half4 DepthNormalsFrag(FPouchOut In, bool bFront : SV_IsFrontFace) : SV_Target
{
    ClipCord(In.Uv);
    return half4(normalize(In.NormalWS) * (bFront ? 1.0h : -1.0h), 0);
}

#endif
