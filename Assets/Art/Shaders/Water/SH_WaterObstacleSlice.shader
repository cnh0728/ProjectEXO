// [2026-11-10 추가] 물결 장애물 마스크 (섬·기단·벽에서 물결 반사). WaterRippleSystem이 시작할 때 한 번 그린다.
// 수면 높이에 놓은 직교 카메라가 위를 올려다보며(가까운 면 = 수면, 수면 아래는 잘림) 수면을 뚫고 선 메시만 그린다.
// [2026-11-10 변경] 앞/뒷면(SV_IsFrontFace)으로 "물체 속"을 가리던 방식을 버렸다: 아트 메시가 양면(같은 면이 반대 감김으로 두 장)이라
// 앞/뒤 구분이 없고, RT에 그릴 때 Y 뒤집힘으로 감김도 뒤집혀 판정이 그리기 순서에 달려 있었다(합성 상자 테스트에서 마스크 0).
// 이제 후보 선별(경계가 수면 위아래에 걸친 메시)은 C#이 하고, 셰이더는 덮인 곳을 모두 1로 칠한다 — 감김·깊이·플랫폼과 무관.
Shader "Hidden/EXO/WaterObstacleSlice"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            Name "Slice"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                return half4(1, 0, 0, 0);
            }
            ENDHLSL
        }
    }
}
