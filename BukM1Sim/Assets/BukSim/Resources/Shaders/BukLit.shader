Shader "BukSim/Lit"
{
    Properties
    {
        _BaseColor ("Колір", Color) = (0.5, 0.5, 0.5, 1)
        _Color2 ("Камуфляж 2", Color) = (0.2, 0.22, 0.15, 1)
        _Color3 ("Камуфляж 3", Color) = (0.4, 0.34, 0.22, 1)
        _MainTex ("Текстура", 2D) = "white" {}
        _Metallic ("Метал", Range(0, 1)) = 0
        _Smoothness ("Гладкість", Range(0, 1)) = 0.3
        _Camo ("Камуфляж", Range(0, 1)) = 0
        _Mud ("Бруд знизу", Range(0, 1)) = 0
        _Wear ("Потертість", Range(0, 1)) = 0.3
        _UseTex ("Брати текстуру", Range(0, 1)) = 0
        _NightGlow ("Вікна вночі", Range(0, 4)) = 0
        _Indoor ("Кабіна", Range(0, 1)) = 0
        _Stripes ("Смуги по висоті, м", Float) = 0
        [HDR] _Emission ("Світіння", Color) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Back

        HLSLINCLUDE
        #include "BukCommon.hlsl"

        CBUFFER_START(UnityPerMaterial)
        float4 _BaseColor, _Color2, _Color3, _Emission, _MainTex_ST;
        float _Metallic, _Smoothness, _Camo, _Mud, _Wear, _UseTex, _NightGlow, _Indoor, _Stripes;
        CBUFFER_END

        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

        void BukVertex(inout float3 p, inout float3 n, float2 uv) { }

        void BukSurface(float3 posWS, float3 nrmWS, float3 posOS, float3 nrmOS, float2 uv, inout BukSurf s)
        {
            float4 big = BukTri(posOS, nrmOS, 0.16), mid = BukTri(posOS, nrmOS, 0.9), fine = BukTri(posOS, nrmOS, 4.3);
            float3 c = _BaseColor.rgb;
            float2 edge = float2(0.5, 0.515);
            c = lerp(c, lerp(c, _Color2.rgb, smoothstep(edge.x + 0.03, edge.y + 0.03, big.r + (mid.g - 0.5) * 0.05)), _Camo);
            c = lerp(c, lerp(c, _Color3.rgb, smoothstep(edge.x + 0.1, edge.y + 0.1, big.a + (mid.g - 0.5) * 0.05)), _Camo);

            float4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv * _MainTex_ST.xy + _MainTex_ST.zw);
            c = lerp(c, tex.rgb * _BaseColor.rgb, _UseTex);
            if (_Stripes > 0) c = lerp(c, float3(0.72, 0.7, 0.66), step(0.5, frac(posOS.y / _Stripes)) * step(40, posOS.y));

            // вицвіла фарба, подряпини, пил на горизонтальних поверхнях
            c *= 1 + (mid.r - 0.5) * 0.35 * _Wear + (fine.b - 0.5) * 0.22 * _Wear;
            float scratch = smoothstep(0.66, 0.74, fine.g * 0.6 + mid.b * 0.4) * _Wear;
            c = lerp(c, c * 1.5 + 0.03, scratch * 0.5);
            float3 dust = float3(0.19, 0.155, 0.11);
            float mud = _Mud * saturate(smoothstep(1.5, 0.15, posOS.y + (mid.r - 0.5) * 1.5) * 0.95 + saturate(nrmWS.y) * 0.22 * mid.g);
            c = lerp(c, dust * (0.6 + 0.5 * fine.g), mud);

            s.albedo = c;
            s.metallic = _Metallic * (1 - mud);
            s.smoothness = saturate(_Smoothness + (mid.g - 0.5) * 0.3 * _Wear) * (1 - mud * 0.8);
            s.occlusion = lerp(1, saturate(0.45 + posOS.y * 0.5), _Mud);
            s.indoor = _Indoor;
            float flick = frac(sin(dot(floor(uv * 1.0), float2(12.99, 78.23))) * 43758.5);
            s.emission = _Emission.rgb + tex.a * _NightGlow * _BukSky.x * step(0.45, flick) * float3(1, 0.72, 0.38);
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
