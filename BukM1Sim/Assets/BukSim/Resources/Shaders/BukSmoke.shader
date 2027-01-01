Shader "BukSim/Smoke"
{
    Properties
    {
        _MainTex ("Клуби", 2D) = "white" {}
        _Tint ("Колір", Color) = (0.8, 0.78, 0.74, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "BukCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Tint;
            CBUFFER_END
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

            struct A { float3 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; };

            V Vert(A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionWS = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = v.color; o.uv = v.uv;
                return o;
            }

            float4 Frag(V i) : SV_Target
            {
                float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float a = t.a * i.color.a * _Tint.a * saturate((distance(i.positionWS, _WorldSpaceCameraPos) - 0.6) * 0.5);
                float3 nv = normalize(float3((t.rg * 2 - 1) * 0.7, 0.45 + t.b));
                float3 n = normalize(mul(transpose((float3x3)UNITY_MATRIX_V), nv));
                float3 v = normalize(_WorldSpaceCameraPos - i.positionWS), al = i.color.rgb * _Tint.rgb;
                float wrap = saturate(dot(n, _BukSunDir.xyz) * 0.55 + 0.45), back = pow(saturate(dot(-v, _BukSunDir.xyz)), 5) * (1 - t.b * 0.6);
                float3 c = al * (_BukSunCol.rgb * (wrap * wrap * 0.85 + back * 0.9) + BukAmbient(n) * 0.95);
                [unroll] for (int k = 0; k < 2; k++)
                {
                    float3 l = _BukFlashPos[k].xyz - i.positionWS; float d2 = dot(l, l);
                    c += al * _BukFlashCol[k].rgb * (saturate(dot(n, l / sqrt(d2 + 1e-4)) * 0.5 + 0.5) / (d2 + 4) * saturate(1 - d2 / (_BukFlashPos[k].w * _BukFlashPos[k].w)));
                }
                return float4(BukHaze(c, i.positionWS), a);
            }
            ENDHLSL
        }
    }
}
