// [2026-11-11 추가] 물 셰이더 테셀레이션 (2단계 수면 메시 꺼짐, 개발자 결정: HLSL + 테셀레이션).
// 카메라 가까운 곳만 잘게 쪼개 정점을 물결 높이만큼 내린다. 측정(RTX 4060 Ti, 1080p): 픽셀만 대비 수면 그리기 +0.02~0.04ms.
//
// 사용법 (HLSL 물 셰이더, WaterRipple.hlsl 다음):
//   1) SubShader에 LOD 300 (WaterRippleSystem.TessellationLod) — 설정에서 끄면 Shader.maximumLOD로 그 아래 SubShader(픽셀만)가 쓰인다.
//   2) 패스: #pragma target 4.6 / #pragma require tessellation tessHW
//            #pragma vertex WaterTessVert / #pragma hull WaterTessHull / #pragma domain WaterTessDomain
//   3) 정점 함수(물결 높이를 더하는 것)를 정의한 뒤 아래 세 매크로를 정의하고 이 파일을 include 한다.
//        #define WATER_TESS_ATTRIBUTES Attributes   (positionOS : POSITION 필드 필수)
//        #define WATER_TESS_VARYINGS   Varyings
//        #define WATER_TESS_VERT       정점함수
//   입력 메시 변 길이 ≤ 64 × 가까운 간격(기본 0.25m → 16m). 기본 Plane(10m 칸, 대각선 15.3m)은 그대로 된다.
#ifndef EXO_WATER_RIPPLE_TESS_INCLUDED
#define EXO_WATER_RIPPLE_TESS_INCLUDED

float4 _WaterRippleTess; // x = 가까운 곳 간격(m), y = 먼 곳 간격(m), z = 가까운 간격 유지 거리(m), w = 먼 간격까지 바뀌는 거리(m). x ≤ 0이면 쪼개지 않음

struct WaterTessControlPoint
{
    float4 positionOS : INTERNALTESSPOS;
};

struct WaterTessFactors
{
    float edge[3] : SV_TessFactor;
    float inside : SV_InsideTessFactor;
};

// 변 하나를 몇 조각으로 나눌지: 카메라와의 거리로 목표 간격을 정한다
float WaterTessEdgeFactor(float3 aWS, float3 bWS)
{
    if (_WaterRippleTess.x <= 0.0) return 1.0;
    float d = distance((aWS + bWS) * 0.5, GetCameraPositionWS());
    float spacing = lerp(_WaterRippleTess.x, _WaterRippleTess.y, saturate((d - _WaterRippleTess.z) / max(_WaterRippleTess.w, 1e-3)));
    return clamp(distance(aWS, bWS) / max(spacing, 1e-3), 1.0, 64.0);
}

WaterTessControlPoint WaterTessVert(WATER_TESS_ATTRIBUTES v)
{
    WaterTessControlPoint o;
    o.positionOS = v.positionOS;
    return o;
}

WaterTessFactors WaterTessPatchConstant(InputPatch<WaterTessControlPoint, 3> p)
{
    float3 a = TransformObjectToWorld(p[0].positionOS.xyz);
    float3 b = TransformObjectToWorld(p[1].positionOS.xyz);
    float3 c = TransformObjectToWorld(p[2].positionOS.xyz);
    WaterTessFactors f;
    f.edge[0] = WaterTessEdgeFactor(b, c); // edge[i] = 꼭짓점 i의 맞은편 변
    f.edge[1] = WaterTessEdgeFactor(c, a);
    f.edge[2] = WaterTessEdgeFactor(a, b);
    f.inside = (f.edge[0] + f.edge[1] + f.edge[2]) / 3.0;
    return f;
}

[domain("tri")]
[outputcontrolpoints(3)]
[outputtopology("triangle_cw")]
[partitioning("fractional_odd")]
[patchconstantfunc("WaterTessPatchConstant")]
WaterTessControlPoint WaterTessHull(InputPatch<WaterTessControlPoint, 3> p, uint id : SV_OutputControlPointID)
{
    return p[id];
}

[domain("tri")]
WATER_TESS_VARYINGS WaterTessDomain(WaterTessFactors f, OutputPatch<WaterTessControlPoint, 3> p, float3 bary : SV_DomainLocation)
{
    WATER_TESS_ATTRIBUTES v = (WATER_TESS_ATTRIBUTES)0;
    v.positionOS = p[0].positionOS * bary.x + p[1].positionOS * bary.y + p[2].positionOS * bary.z;
    return WATER_TESS_VERT(v);
}
#endif
