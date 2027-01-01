Shader "BukSim/Glow"
{
    Properties
    {
        _MainTex ("Форма", 2D) = "white" {}
        [HDR] _Tint ("Колір", Color) = (1, 0.6, 0.25, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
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
                float s = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).r;
                float fade = exp(-distance(i.positionWS, _WorldSpaceCameraPos) * _BukHaze.x * 0.5);
                return float4(_Tint.rgb * i.color.rgb * (s * i.color.a * fade), 1);
            }
            ENDHLSL
        }
    }
}
