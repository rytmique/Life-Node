#ifndef BUK_PASSES_INCLUDED
#define BUK_PASSES_INCLUDED

// Шейдер, що підключає цей файл, має оголосити:
//   void BukVertex(inout float3 posOS, inout float3 nrmOS, float2 uv);
//   void BukSurface(float3 posWS, float3 nrmWS, float3 posOS, float3 nrmOS, float2 uv, inout BukSurf s);

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

struct BukAttributes
{
    float3 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 uv : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct BukVaryings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    float3 normalWS : TEXCOORD1;
    float3 positionOS : TEXCOORD2;
    float3 normalOS : TEXCOORD3;
    float2 uv : TEXCOORD4;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

float3 _LightDirection;

BukVaryings BukVert(BukAttributes v)
{
    BukVaryings o = (BukVaryings)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    float3 p = v.positionOS, n = v.normalOS;
    BukVertex(p, n, v.uv);
    o.positionOS = v.positionOS;
    o.normalOS = v.normalOS;
    o.positionWS = TransformObjectToWorld(p);
    o.normalWS = TransformObjectToWorldNormal(n);
    o.positionCS = TransformWorldToHClip(o.positionWS);
    o.uv = v.uv;
    return o;
}

BukVaryings BukShadowVert(BukAttributes v)
{
    BukVaryings o = BukVert(v);
    o.positionCS = TransformWorldToHClip(ApplyShadowBias(o.positionWS, o.normalWS, _LightDirection));
    o.positionCS = ApplyShadowClamping(o.positionCS);
    return o;
}

BukSurf BukSurfaceOf(BukVaryings i, bool front)
{
    BukSurf s = (BukSurf)0;
    s.albedo = 0.5; s.occlusion = 1; s.alpha = 1;
    s.normal = normalize(i.normalWS) * (front ? 1 : -1);
    BukSurface(i.positionWS, s.normal, i.positionOS, normalize(i.normalOS), i.uv, s);
    return s;
}

float4 BukFrag(BukVaryings i, bool front : SV_IsFrontFace) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    BukSurf s = BukSurfaceOf(i, front);
    float3 c = BukLight(s, i.positionWS, GetNormalizedScreenSpaceUV(i.positionCS), TransformWorldToShadowCoord(i.positionWS));
    if (s.indoor < 0.5) c = BukHaze(c, i.positionWS);
    return float4(c, 1);
}

float4 BukShadowFrag(BukVaryings i, bool front : SV_IsFrontFace) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    BukSurfaceOf(i, front);
    return 0;
}

float4 BukDepthFrag(BukVaryings i, bool front : SV_IsFrontFace) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    BukSurfaceOf(i, front);
    return i.positionCS.z;
}

float4 BukNormalsFrag(BukVaryings i, bool front : SV_IsFrontFace) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    return float4(BukSurfaceOf(i, front).normal, 0);
}

#endif
