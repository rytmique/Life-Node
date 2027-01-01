Shader "BukSim/Terrain"
{
    Properties
    {
        _Fields ("Поля", 2D) = "white" {}
        _Grass ("Трава", 2D) = "gray" {}
        _Soil ("Ґрунт", 2D) = "gray" {}
        _TileSize ("Плитка полів, м", Float) = 16000
        _City ("Місто: x, z, радіус", Vector) = (1200, -9600, 900, 0)
        _Hole ("Виріз: x0, z0, x1, z1", Vector) = (1, 1, -1, -1)
        _Plant ("ТЕЦ: x, z, радіус", Vector) = (-5200, -5400, 230, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Back

        HLSLINCLUDE
        #include "BukCommon.hlsl"

        CBUFFER_START(UnityPerMaterial)
        float4 _City, _Plant, _Hole;
        float _TileSize;
        CBUFFER_END

        TEXTURE2D(_Fields); SAMPLER(sampler_Fields);
        TEXTURE2D(_Grass); SAMPLER(sampler_Grass);
        TEXTURE2D(_Soil); SAMPLER(sampler_Soil);

        void BukVertex(inout float3 p, inout float3 n, float2 uv) { }

        // та сама розворотка, що в Vegetation.cs
        float2 FieldUV(float2 p) { return float2(p.x * 0.9205 - p.y * 0.3907, p.x * 0.3907 + p.y * 0.9205) / _TileSize + 0.31; }

        void BukSurface(float3 posWS, float3 nrmWS, float3 posOS, float3 nrmOS, float2 uv, inout BukSurf s)
        {
            float2 p = posWS.xz;
            clip(p.x > _Hole.x && p.x < _Hole.z && p.y > _Hole.y && p.y < _Hole.w ? -1 : 1);
            float dist = distance(posWS, _WorldSpaceCameraPos);
            float4 n1 = SAMPLE_TEXTURE2D(_BukNoise, sampler_BukNoise, p / 2300), n2 = SAMPLE_TEXTURE2D(_BukNoise, sampler_BukNoise, p / 61);
            float3 c = SAMPLE_TEXTURE2D(_Fields, sampler_Fields, FieldUV(p)).rgb;
            float luma = dot(c, float3(0.3, 0.6, 0.1));
            c = lerp(luma.xxx, c, 0.78) * float3(0.66, 0.63, 0.58);
            c *= 0.82 + 0.36 * n1.r;

            // біля позиції трава, сам майданчик розбитий гусеницями
            float r = length(p), site = smoothstep(420, 260, r + (n1.g - 0.5) * 160);
            c = lerp(c, lerp(float3(0.056, 0.074, 0.025), float3(0.118, 0.116, 0.046), n2.r), site);
            float bare = smoothstep(17, 9, r + (n2.g - 0.5) * 14);
            float2 tr = float2(p.x * 0.96 + p.y * 0.28, 0);
            bare = max(bare, smoothstep(0.55, 0.3, abs(abs(tr.x + sin(p.y * 0.021) * 9) - 1.34)) * step(p.y, 2) * smoothstep(240, 200, -p.y) * 0.85);

            float town = smoothstep(1, 0.8, length(p - _City.xy) / _City.z + (n1.g - 0.5) * 0.3), works = smoothstep(1, 0.85, length(p - _Plant.xy) / _Plant.z + (n2.g - 0.5) * 0.12);
            c = lerp(c, lerp(float3(0.14, 0.17, 0.085), float3(0.2, 0.19, 0.18), step(0.52, n2.a)), town);
            c = lerp(c, float3(0.2, 0.19, 0.175) * (0.8 + 0.4 * n2.g), works);

            // ближня деталь: травинки або грудки, згасає з відстанню
            float brown = max(saturate((c.r - c.g) * 9 + 0.2), bare);
            float near1 = exp(-dist / 55), near2 = exp(-dist / 420);
            float4 g1 = SAMPLE_TEXTURE2D(_Grass, sampler_Grass, p / 2.6), g2 = SAMPLE_TEXTURE2D(_Grass, sampler_Grass, p / 17.0);
            float4 e1 = SAMPLE_TEXTURE2D(_Soil, sampler_Soil, p / 2.1), e2 = SAMPLE_TEXTURE2D(_Soil, sampler_Soil, p / 13.0);
            float4 d1 = lerp(g1, e1, brown), d2 = lerp(g2, e2, brown);
            c = lerp(c, lerp(float3(0.05, 0.037, 0.025), float3(0.112, 0.085, 0.056), e2.b), bare);
            c *= lerp(1, 0.35 + d1.b * 1.35, near1 * 0.9) * lerp(1, 0.55 + d2.b * 0.95, near2 * 0.8);
            float2 bump = (d1.xy * 2 - 1) * near1 * 0.9 + (d2.xy * 2 - 1) * near2 * 0.5;

            s.albedo = c;
            s.normal = normalize(nrmWS + float3(bump.x, 0, bump.y));
            s.smoothness = 0.06 + bare * 0.12 * n2.g;
            s.occlusion = lerp(1, 0.55 + d1.b * 0.6, near1);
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
