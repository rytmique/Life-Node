Shader "BukSim/Sky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "BukCommon.hlsl"

            struct A { float3 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            V Vert(A v)
            {
                V o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.dir = TransformObjectToWorld(v.positionOS) - TransformObjectToWorld(float3(0, 0, 0));
                return o;
            }

            float Hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }

            float Cover(float2 uv, float lod)
            {
                float a = SAMPLE_TEXTURE2D_LOD(_BukClouds, sampler_BukClouds, uv, lod).r;
                float b = SAMPLE_TEXTURE2D_LOD(_BukClouds, sampler_BukClouds, uv * 2.7 + 0.2, lod).g;
                return a * 0.82 + b * 0.18;
            }

            float4 Frag(V i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float3 c = BukSkyColor(float3(d.x, max(d.y, 0.0), d.z));
                float night = _BukSky.x, m = dot(d, _BukSunDir.xyz);

                // зорі: одна на комірку сітки
                if (night > 0.02 && d.y > 0)
                {
                    float3 q = d * 210, id = floor(q); float h = Hash(id);
                    float star = smoothstep(0.34, 0.0, length(frac(q) - 0.5)) * step(0.984, h);
                    float tw = 0.75 + 0.25 * sin(_BukSky.z * 3 + h * 900);
                    c += star * tw * night * smoothstep(0, 0.3, d.y) * lerp(float3(0.55, 0.7, 1), float3(1, 0.86, 0.66), frac(h * 77)) * (0.15 + 1.6 * pow(frac(h * 131), 6));
                }
                // диск сонця, вночі місяця
                float disc = smoothstep(0.99990, 0.99996, m);
                c += disc * lerp(_BukSunCol.rgb * 14, float3(0.9, 0.92, 0.86), night);

                if (d.y > 0.005)
                {
                    float2 uv = d.xz / (d.y + 0.11) * 0.17 + _BukSky.z * 0.00035;
                    float lod = saturate(0.16 - d.y) * 16, k = Cover(uv, lod), t = lerp(0.72, 0.34, _BukSky.y);
                    float a = smoothstep(t, t + 0.27, k) * smoothstep(0.005, 0.11, d.y) * saturate(_BukSky.y * 3);
                    float2 toSun = normalize(_BukSunDir.xz + 1e-4) * 0.016;
                    float thick = saturate((Cover(uv + toSun, lod) - t) * 2.6);
                    float3 lit = _BukSunCol.rgb * (0.42 * exp(-thick * 2.2) + 0.5 * pow(saturate(m), 10) * (1 - a * 0.7)) + lerp(_BukSkyHor.rgb, _BukSkyTop.rgb, 0.4) * 0.85;
                    c = lerp(c, lerp(lit, _BukSkyHor.rgb, saturate(0.22 - d.y) * 3), a * 0.94);
                }
                c += (Hash(float3(i.positionCS.xy, 1)) - 0.5) / 400;
                return float4(max(c, 0), 1);
            }
            ENDHLSL
        }
    }
}
