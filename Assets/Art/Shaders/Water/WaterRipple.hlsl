// [2026-11-10 추가] 상호작용 물결(파동 시뮬레이션 RT) 샘플링. 아무 URP 물 셰이더에 붙인다 (패스·드로우콜 추가 없음).
// 사용법 (HLSL):   #include "Assets/Art/Shaders/Water/WaterRipple.hlsl"
//                  normalWS = ApplyWaterRipple(positionWS, normalWS);
// Shader Graph:     Custom Function 노드(File 모드)에서 이 파일의 ApplyWaterRipple_float 를 호출한다.
// 텍스처·파라미터는 WaterRippleSystem(C#)이 전역으로 넣는다. 시스템이 없으면 높이 0 → 노멀 그대로.
#ifndef EXO_WATER_RIPPLE_INCLUDED
#define EXO_WATER_RIPPLE_INCLUDED

TEXTURE2D(_WaterRippleTex);
SAMPLER(sampler_WaterRippleTex);
float4 _WaterRippleRect;     // xMin, zMin, 1/xSize, 1/zSize (월드)
float4 _WaterRippleTexel;    // 텍셀 월드 크기 x, z, 0, 0
float _WaterRippleNormalStrength;

// 물결 높이(m). 영역 밖이면 0.
float SampleWaterRippleHeight(float3 positionWS)
{
    float2 uv = (positionWS.xz - _WaterRippleRect.xy) * _WaterRippleRect.zw;
    if (any(uv < 0.0) || any(uv > 1.0)) return 0.0;
    return SAMPLE_TEXTURE2D_LOD(_WaterRippleTex, sampler_WaterRippleTex, uv, 0).r;
}

// 높이 기울기(중앙 차분 4탭)로 수평 수면 노멀을 휜다.
half3 ApplyWaterRipple(float3 positionWS, half3 normalWS)
{
    float2 uv = (positionWS.xz - _WaterRippleRect.xy) * _WaterRippleRect.zw;
    if (any(uv < 0.0) || any(uv > 1.0) || _WaterRippleTexel.x <= 0.0) return normalWS;

    float2 du = float2(_WaterRippleTexel.x * _WaterRippleRect.z, 0.0);
    float2 dv = float2(0.0, _WaterRippleTexel.y * _WaterRippleRect.w);
    float hL = SAMPLE_TEXTURE2D_LOD(_WaterRippleTex, sampler_WaterRippleTex, uv - du, 0).r;
    float hR = SAMPLE_TEXTURE2D_LOD(_WaterRippleTex, sampler_WaterRippleTex, uv + du, 0).r;
    float hD = SAMPLE_TEXTURE2D_LOD(_WaterRippleTex, sampler_WaterRippleTex, uv - dv, 0).r;
    float hU = SAMPLE_TEXTURE2D_LOD(_WaterRippleTex, sampler_WaterRippleTex, uv + dv, 0).r;
    float2 grad = float2(hR - hL, hU - hD) / (2.0 * _WaterRippleTexel.xy);
    return normalize(normalWS + half3(-grad.x, 0.0, -grad.y) * _WaterRippleNormalStrength);
}

// [2026-11-11 추가] 무거운 충격으로 얕은 물이 눌려 바닥이 드러나는 정도 (개발자 요청). 1 = 물이 빠진 바닥.
// waterDepth = 이 픽셀의 수직 물 깊이(m, 물 셰이더가 씬 깊이로 계산). 눌린 곳(h < 0)에서만 켜서 평소 물가 얕은 곳은 그대로.
float4 _WaterRippleDry; // x = 마른 가장자리 폭(m), y = 젖은 바닥 밝기(0~1). 시스템이 없으면 0 → 결과 0
half WaterRippleDryAmount(float3 positionWS, float waterDepth)
{
    float h = SampleWaterRippleHeight(positionWS);
    float edge = max(_WaterRippleDry.x, 1e-3);
    return saturate(-h / edge) * (1.0 - saturate((waterDepth + h) / edge));
}

// Shader Graph Custom Function 용 래퍼
void ApplyWaterRipple_float(float3 PositionWS, float3 NormalWS, out float3 OutNormalWS)
{
    OutNormalWS = ApplyWaterRipple(PositionWS, NormalWS);
}

// [2026-11-11 추가] 수면 메시 꺼짐(2단계, 테셀레이션): 정점을 물결 높이만큼 내린다. 촘촘한 메시(테셀레이션)에서만 쓸 것 —
// 거친 메시에 쓰면 정점 사이가 넓어 크게 기울어 보인다. 0 = 끔 (시스템 없음·DA DisplacementScale 0).
float _WaterRippleDisplace;
float WaterRippleDisplacement(float3 positionWS)
{
    return SampleWaterRippleHeight(positionWS) * _WaterRippleDisplace;
}

// [2026-11-11 추가] Shader Graph 용: 마른 정도와 젖은 바닥 밝기
void WaterRippleDryAmount_float(float3 PositionWS, float WaterDepth, out float Dry, out float WetBrightness)
{
    Dry = WaterRippleDryAmount(PositionWS, WaterDepth);
    WetBrightness = _WaterRippleDry.y;
}
#endif
