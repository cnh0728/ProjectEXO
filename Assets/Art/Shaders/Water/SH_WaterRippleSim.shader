// [2026-11-10 추가] 상호작용 물결 파동 시뮬레이션 1스텝 (WaterRippleSystem이 Graphics.Blit으로 호출).
// 상태 RT: R = 현재 높이(m), G = 이전 높이. 2D 파동 방정식(감쇠 포함):
//   h' = (2h - h_prev + kx(hL + hR - 2h) + kz(hD + hU - 2h)) * damping,  k = (c * dt / dx)^2
// 이번 스텝 충격은 같은 패스에서 더한다. 거리 감쇠(에너지 확산)·중첩/상쇄는 방정식에서 저절로 나온다.
// [2026-11-10 변경] 벽 반사: 장애물 마스크(_ObstacleMask, 섬·기단·연못 벽)와 영역 밖을 벽으로 보고,
// 벽 쪽 이웃 높이를 자기 높이로 대신한다(벽을 가로지르는 기울기 0 = 단단한 벽의 반사, 위상 반전 없음). 장애물 칸은 항상 0.
Shader "Hidden/EXO/WaterRippleSim"
{
    Properties
    {
        _MainTex ("State", 2D) = "black" {}
        _ObstacleMask ("Obstacle Mask", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off

        Pass
        {
            Name "Step"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define MAX_IMPULSES 16

            TEXTURE2D(_MainTex); // sampler_PointClamp 는 URP Core.hlsl 이 이미 선언한다
            TEXTURE2D(_ObstacleMask);
            float4 _MainTex_TexelSize;   // 1/w, 1/h, w, h
            float4 _RippleCoeff;         // kx, kz, damping, 0
            float4 _RippleRectSize;      // xSize, zSize (월드 m), 0, 0
            int _ImpulseCount;
            float4 _Impulses[MAX_IMPULSES]; // uv.x, uv.y, 반경(m, [2026-11-11] 음수 = 눌러 내리기 방식), 높이(m, 음수 = 눌러 내림)

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            bool IsWall(float2 uv)
            {
                if (any(uv < 0.0) || any(uv > 1.0)) return true;
                return SAMPLE_TEXTURE2D_LOD(_ObstacleMask, sampler_PointClamp, uv, 0).r > 0.5;
            }

            // 벽이면 자기 높이(h)를 돌려준다 → 벽을 가로지르는 기울기 0
            float Neighbor(float2 uv, float h)
            {
                return IsWall(uv) ? h : SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_PointClamp, uv, 0).r;
            }

            float2 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float2 t = _MainTex_TexelSize.xy;
                if (IsWall(uv)) return float2(0.0, 0.0);

                float2 c = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_PointClamp, uv, 0).rg;
                float h = c.r;
                float hL = Neighbor(uv - float2(t.x, 0), h);
                float hR = Neighbor(uv + float2(t.x, 0), h);
                float hD = Neighbor(uv - float2(0, t.y), h);
                float hU = Neighbor(uv + float2(0, t.y), h);

                float hn = 2.0 * h - c.g + _RippleCoeff.x * (hL + hR - 2.0 * h) + _RippleCoeff.y * (hD + hU - 2.0 * h);
                hn *= _RippleCoeff.z;

                for (int k = 0; k < _ImpulseCount; k++)
                {
                    float4 imp = _Impulses[k];
                    float2 dw = (uv - imp.xy) * _RippleRectSize.xy;
                    float r = max(abs(imp.z), 1e-3);
                    float d = length(dw);
                    // [2026-11-11 추가] 반경이 음수 = 눌러 내리기(무거운 충격): 현재·이전 높이에 같은 가우시안을 더해 속도 0인 구덩이를 바로 만든다.
                    // 기존 방식(새 높이에만 더함)은 속도를 주는 것이라 구덩이가 0.5~0.9초 뒤에 가장 깊어지고 반경이 크면 높이가 수 m로 커진다.
                    if (imp.z < 0.0)
                    {
                        float g = imp.w * exp(-(d * d) / (2.0 * r * r));
                        hn += g;
                        h += g;
                        continue;
                    }
                    // 단일 가우시안은 분산이 없는 방정식에서 링 1겹만 남는다. 실제 잔물결처럼 여러 겹이 나가도록
                    // 반경 r 간격으로 출렁이는 감쇠 파형(가운데 = 눌린 골)을 넣는다.
                    hn += imp.w * exp(-(d * d) / (4.0 * r * r)) * cos(6.2831853 * d / (2.0 * r));
                }

                return float2(hn, h);
            }
            ENDHLSL
        }
    }
}
