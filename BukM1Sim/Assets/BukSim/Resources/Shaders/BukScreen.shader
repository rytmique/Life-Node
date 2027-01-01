Shader "BukSim/Screen"
{
    Properties
    {
        _MainTex ("Картинка", 2D) = "black" {}
        _Overlay ("Сітка поверх", 2D) = "black" {}
        _Phosphor ("Люмінофор", Color) = (0.35, 1, 0.48, 1)
        _Camera ("Це телекамера", Range(0, 1)) = 0
        _Power ("Увімкнено", Range(0, 1)) = 0
        _Gain ("Яскравість", Float) = 1.6
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "BukCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Phosphor, _MainTex_TexelSize;
            float _Camera, _Power, _Gain;
            CBUFFER_END
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_Overlay); SAMPLER(sampler_Overlay);

            struct A { float3 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; };

            V Vert(A v)
            {
                V o;
                o.positionWS = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                return o;
            }

            float Rand(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233)) + _BukSky.z * 7.1) * 43758.5453); }

            float4 Frag(V i) : SV_Target
            {
                float2 uv = i.uv, c = uv * 2 - 1;
                float3 col;
                float lineMask = 0.86 + 0.14 * sin(uv.y * 768 * 1.5708);
                if (_Camera > 0.5)
                {
                    // стара телекамера: сіре, зерно, легка тягнучка рядків
                    float2 q = float2(uv.x + (Rand(float2(floor(uv.y * 240), 3)) - 0.5) * 0.0025, 1 - uv.y);
                    float3 s = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, q, 0).rgb;
                    float g = dot(s, float3(0.35, 0.5, 0.15)); float ref = max(dot(_BukSkyHor.rgb, float3(0.35, 0.5, 0.15)), 0.02); // автояскравість від неба
                    g = pow(saturate(g / (ref * 1.7)), 1.5) * 0.85;
                    g += (Rand(floor(uv * 420)) - 0.5) * 0.09;
                    col = max(g, 0) * float3(0.86, 0.96, 1) * 0.8 + SAMPLE_TEXTURE2D(_Overlay, sampler_Overlay, uv).r * float3(1, 0.97, 0.88);
                }
                else
                {
                    float s = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).r, halo = 0;
                    s = s * sqrt(s);
                    [unroll] for (int k = 0; k < 8; k++)
                    {
                        float a = k * 0.7854; float2 o = float2(cos(a), sin(a)) * (k % 2 ? 0.0075 : 0.0035);
                        float q = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv + o, 0).r; halo += q * q;
                    }
                    col = _Phosphor.rgb * (s * 1.25 + halo * 0.055 + 0.012) + saturate(s - 0.7) * 0.9;
                    col *= 0.96 + 0.04 * Rand(floor(uv * 300));
                }
                float vig = 1 - 0.35 * pow(dot(c, c) * 0.5, 2);
                col *= lineMask * vig * _Power * _Gain;

                // скло: відблиск плафонів
                float3 v = normalize(_WorldSpaceCameraPos - i.positionWS), n = normalize(i.normalWS);
                float3 glass = 0.004 * _BukLampCol.rgb;
                [unroll] for (int j = 0; j < 2; j++) glass += BukPoint(_BukLampPos[j], _BukLampCol.rgb, i.positionWS, n, v, 0.004, 0.02, 0.34);
                return float4(col + glass, 1);
            }
            ENDHLSL
        }
    }
}
