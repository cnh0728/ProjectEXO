#ifndef PROJECTEXO_DISSOLVE_COMMON_INCLUDED
#define PROJECTEXO_DISSOLVE_COMMON_INCLUDED

// 전역 값 (BossDeathDissolve가 매 프레임 보낸다) — 머티리얼 값이 아니라서 SRP 배처 묶음이 깨지지 않는다
float4 _ExoDissolveOrigin;      // xyz: 몸 바닥 중심, w: 1 / 몸 높이
float4 _ExoDissolveParams;      // x: 경계 위치, y: 노이즈 비율, z: 노이즈 크기, w: 경계 폭
float4 _ExoDissolveEdgeColor;   // rgb: 경계 빛, a: 알갱이 정도

// DeathDissolveRules.SmoothNoise와 같은 식이어야 입자가 몸이 잘리는 자리에서 나온다
float ExoDissolveNoise(float3 p)
{
    float a = sin(p.x * 1.7 + sin(p.z * 1.3) * 1.1) * sin(p.y * 2.1 + sin(p.x * 1.9) * 0.9);
    float b = sin(p.z * 2.3 + p.y * 1.1 + sin(p.y * 2.9 + p.x * 0.7));
    return 0.5 + 0.5 * (a * 0.6 + b * 0.4);
}

float ExoDissolveGrain(float2 pixel)
{
    return frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));
}

// 경계 아래쪽을 잘라내고, 경계 띠에서의 빛 세기(0~1)를 돌려준다
half ExoDissolveClip(float3 positionWS, float2 pixel)
{
    float3 rel = positionWS - _ExoDissolveOrigin.xyz;
    float height01 = saturate(rel.y * _ExoDissolveOrigin.w);
    float noise = ExoDissolveNoise(rel * _ExoDissolveParams.z);
    float key = height01 * (1.0 - _ExoDissolveParams.y) + noise * _ExoDissolveParams.y;
    float dist = key - _ExoDissolveParams.x;
    float edge = max(_ExoDissolveParams.w, 1e-4);
    clip(dist - ExoDissolveGrain(pixel) * edge * _ExoDissolveEdgeColor.a);
    half glow = saturate(1.0 - dist / edge);
    return glow * glow;
}

#endif
