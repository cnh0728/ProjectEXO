Shader "ProjectEXO/Character/Health Pouch"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo (luma only)", 2D) = "white" {}
        _TintColor("Tint Color", Color) = (1, 1, 1, 1)
        _TintRefLuma("Texture Mean Linear Luma", Range(0.01, 1)) = 0.35
        _SelfLight("Self Light (dark scenes)", Range(0, 1)) = 0.35
        _Smoothness("Smoothness", Range(0, 1)) = 0.15
        [Header(Cord)]
        [Toggle] _IsCord("Is Cord (clip by UV.y)", Float) = 0
        _Fill("Visible Length", Range(0, 1)) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex PouchVert
            #pragma fragment PouchFrag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "SH_CH_HealthPouch.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex PouchVert
            #pragma fragment DepthFrag
            #include "SH_CH_HealthPouch.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex PouchVert
            #pragma fragment DepthNormalsFrag
            #include "SH_CH_HealthPouch.hlsl"
            ENDHLSL
        }
    }
}
