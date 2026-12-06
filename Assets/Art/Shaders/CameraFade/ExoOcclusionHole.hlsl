#ifndef EXO_OCCLUSION_HOLE_INCLUDED
#define EXO_OCCLUSION_HOLE_INCLUDED

// xyz = 캐릭터 피벗(월드), w = 구멍 반지름(m, 피벗 깊이 기준). CameraOcclusionFader가 매 프레임 전역으로 넣는다
float4 _ExoOcclusionHole;
float _ExoOcclusionHoleEdge;
float _ExoOcclusionHoleOpacity;
// 머티리얼별 0..1. URP Lit의 UnityPerMaterial 밖이라 이 셰이더는 SRP Batcher에서 빠진다 (구멍 낸 렌더러 몇 개뿐이라 감수)
float _ExoHoleStrength;

static const float ExoBayer4x4[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

// 1 = 불투명 패스가 버리는 픽셀(구멍), 0 = 그대로. 피벗보다 카메라 쪽이고 화면에서 피벗 주변 원 안이면 구멍, 가장자리는 디더
float ExoOcclusionHoleCut(float4 PositionCS)
{
    float Radius = _ExoOcclusionHole.w * _ExoHoleStrength;
    if (Radius <= 0.0)
    {
        return 0.0;
    }

    float2 Uv = GetNormalizedScreenSpaceUV(PositionCS);
    float3 PixelVS = TransformWorldToView(ComputeWorldSpacePosition(Uv, PositionCS.z, UNITY_MATRIX_I_VP));
    float3 PivotVS = TransformWorldToView(_ExoOcclusionHole.xyz);
    float PixelDepth = -PixelVS.z;
    float PivotDepth = -PivotVS.z;
    if (PixelDepth >= PivotDepth)
    {
        return 0.0;
    }

    float2 Offset = PixelVS.xy * (PivotDepth / max(PixelDepth, 1e-3)) - PivotVS.xy;
    float Inside = saturate((Radius - length(Offset)) / max(_ExoOcclusionHoleEdge, 1e-3));
    uint2 Cell = (uint2)PositionCS.xy % 4u;
    float Dither = (ExoBayer4x4[Cell.y * 4u + Cell.x] + 0.5) / 16.0;
    return Inside > Dither ? 1.0 : 0.0;
}

void ExoOcclusionHoleClip(float4 PositionCS)
{
    clip(0.5 - ExoOcclusionHoleCut(PositionCS));
}

#endif
