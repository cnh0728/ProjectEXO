#ifndef PROJECTEXO_LIT_DISSOLVE_FORWARD_INCLUDED
#define PROJECTEXO_LIT_DISSOLVE_FORWARD_INCLUDED

// 분해 경계는 월드 좌표로 계산하므로 조명 설정과 관계없이 좌표를 프래그먼트로 넘긴다
#ifndef REQUIRES_WORLD_SPACE_POS_INTERPOLATOR
#define REQUIRES_WORLD_SPACE_POS_INTERPOLATOR
#endif

#include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
#include "SH_CH_DissolveCommon.hlsl"

void DissolveLitFragment(
    Varyings input
    , out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    half glow = ExoDissolveClip(input.positionWS, input.positionCS.xy);

    LitPassFragment(
        input
        , outColor
#ifdef _WRITE_RENDERING_LAYERS
        , outRenderingLayers
#endif
    );

    outColor.rgb += _ExoDissolveEdgeColor.rgb * glow;
}

#endif
