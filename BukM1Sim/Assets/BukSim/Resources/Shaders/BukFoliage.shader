Shader "BukSim/Foliage"
{
    Properties
    {
        _MainTex ("Листя", 2D) = "white" {}
        _Tint ("Відтінок", Color) = (1, 1, 1, 1)
        _Variants ("Варіантів у ряд", Float) = 1
        _Wind ("Вітер, м", Float) = 0.15
        _Cutoff ("Поріг", Range(0, 1)) = 0.42
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Cull Off

        HLSLINCLUDE
        #include "BukCommon.hlsl"

        CBUFFER_START(UnityPerMaterial)
        float4 _Tint;
        float _Variants, _Wind, _Cutoff;
        CBUFFER_END

        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

        float Hash(float3 o) { return frac(sin(dot(o.xz, float2(12.9898, 78.233))) * 43758.5453); }

        void BukVertex(inout float3 p, inout float3 n, float2 uv)
        {
            float3 o = TransformObjectToWorld(float3(0, 0, 0));
            float t = _BukSky.z;
            float sway = sin(t * 1.3 + o.x * 0.05 + o.z * 0.07) + 0.45 * sin(t * 3.1 + o.x * 0.4 + p.x * 2);
            p.xz += float2(0.9, 0.4) * sway * _Wind * uv.y * uv.y;
        }

        void BukSurface(float3 posWS, float3 nrmWS, float3 posOS, float3 nrmOS, float2 uv, inout BukSurf s)
        {
            float3 o = TransformObjectToWorld(float3(0, 0, 0));
            float h = Hash(o);
            float2 q = float2((uv.x * 0.98 + 0.01 + floor(h * _Variants)) / _Variants, uv.y);
            float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, q);
            clip(t.a - _Cutoff);
            s.albedo = t.rgb * _Tint.rgb * lerp(float3(0.62, 0.72, 0.6), float3(1.1, 0.98, 0.74), frac(h * 7.3));
            // листя освітлюється як куля, а не як картонка
            s.normal = normalize(float3(posOS.x * 0.24, 0.5, posOS.z * 0.24) + nrmWS * 0.45);
            s.occlusion = 0.35 + 0.65 * uv.y;
            s.albedo *= 0.62 + 0.45 * uv.y;
            s.translucency = 0.16;
            s.smoothness = 0.12;
        }

        #include "BukPasses.hlsl"
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex BukVert
            #pragma fragment BukFrag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex BukShadowVert
            #pragma fragment BukShadowFrag
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex BukVert
            #pragma fragment BukDepthFrag
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex BukVert
            #pragma fragment BukNormalsFrag
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }
}
