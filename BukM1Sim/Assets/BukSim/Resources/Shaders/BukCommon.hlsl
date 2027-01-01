#ifndef BUK_COMMON_INCLUDED
#define BUK_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// Глобальні змінні ставить SkyController.cs
float4 _BukSkyTop, _BukSkyHor, _BukGround;
float4 _BukSunDir, _BukSunCol;
float4 _BukHaze;      // x густина, y спад з висотою
float4 _BukSky;       // x ніч 0..1, y хмарність 0..1, z час
float4 _BukFlashPos[2], _BukFlashCol[2];
float4 _BukLampPos[2], _BukLampCol, _BukScreenPos, _BukScreenCol;

TEXTURE2D(_BukNoise);  SAMPLER(sampler_BukNoise);
TEXTURE2D(_BukClouds); SAMPLER(sampler_BukClouds);

struct BukSurf
{
    float3 albedo;
    float3 normal;
    float3 emission;
    float metallic, smoothness, occlusion, alpha, translucency, indoor;
};

// Градієнт неба з сяйвом навколо сонця: фон, віддзеркалення й серпанок беруть колір звідси.
float3 BukSkyColor(float3 d)
{
    float up = saturate(d.y);
    float3 c = lerp(_BukSkyHor.rgb, _BukSkyTop.rgb, 1 - pow(1 - up, 3.2));
    float m = saturate(dot(d, _BukSunDir.xyz));
    float low = saturate(1 - up * 2.2);
    c += _BukSunCol.rgb * (pow(m, 6) * 0.10 * low + pow(m, 40) * 0.12 + pow(m, 350) * 0.3);
    return c;
}

float3 BukAmbient(float3 n)
{
    float3 sky = lerp(_BukSkyHor.rgb, _BukSkyTop.rgb, 0.45);
    float t = n.y * 0.5 + 0.5;
    return lerp(_BukGround.rgb, sky, t * t * (3 - 2 * t));
}

float3 BukReflect(float3 r, float smoothness)
{
    float3 sky = BukSkyColor(normalize(float3(r.x, max(r.y, 0.02), r.z)));
    float edge = lerp(0.6, 0.04, smoothness);
    return lerp(_BukGround.rgb, sky, smoothstep(-edge, edge, r.y));
}

float3 BukHaze(float3 color, float3 posWS)
{
    float3 v = posWS - _WorldSpaceCameraPos;
    float dist = length(v);
    float3 d = v / max(dist, 1e-3);
    // інтеграл густини, що спадає з висотою
    float k = _BukHaze.y, h0 = max(_WorldSpaceCameraPos.y - 120, 0), dy = v.y * k;
    float mean = exp(-h0 * k) * (abs(dy) < 1e-3 ? 1 : (1 - exp(-dy)) / dy);
    float f = 1 - exp(-dist * _BukHaze.x * mean);
    float3 sky = BukSkyColor(normalize(float3(d.x, max(d.y, 0.015), d.z)));
    return lerp(color, sky, saturate(f));
}

float BukCloudShadow(float3 posWS)
{
    float2 uv = (posWS.xz + _BukSunDir.xz / max(_BukSunDir.y, 0.2) * 1800) / 9000 + _BukSky.z * 0.0011;
    float c = SAMPLE_TEXTURE2D_LOD(_BukClouds, sampler_BukClouds, uv, 1).r;
    float t = lerp(0.78, 0.36, _BukSky.y);
    return lerp(1, 0.42, smoothstep(t, t + 0.16, c) * saturate(_BukSky.y * 1.6));
}

float3 BukBrdf(float3 n, float3 v, float3 l, float3 diffuse, float3 f0, float rough)
{
    float3 h = normalize(l + v);
    float nl = saturate(dot(n, l)), nh = saturate(dot(n, h)), nv = saturate(dot(n, v)) + 1e-4, lh = saturate(dot(l, h));
    float a = max(rough * rough, 0.004), a2 = a * a;
    float q = nh * nh * (a2 - 1) + 1, D = a2 / (3.14159 * q * q);
    float k = (rough + 1) * (rough + 1) / 8, G = 1 / ((nv * (1 - k) + k) * (nl * (1 - k) + k) * 4 + 1e-4);
    float3 F = f0 + (1 - f0) * pow(1 - lh, 5);
    return (diffuse + min(D * G, 60) * F * 3.14159) * nl;
}

float3 BukPoint(float4 pos, float3 col, float3 posWS, float3 n, float3 v, float3 diffuse, float3 f0, float rough)
{
    float3 l = pos.xyz - posWS; float d2 = dot(l, l);
    float att = 1 / (d2 + 0.02) * saturate(1 - d2 / (pos.w * pos.w));
    return BukBrdf(n, v, l / sqrt(d2 + 1e-5), diffuse, f0, rough) * col * att;
}

float3 BukLight(BukSurf s, float3 posWS, float2 screenUV, float4 shadowCoord)
{
    float3 v = normalize(_WorldSpaceCameraPos - posWS), n = s.normal;
    float3 diffuse = s.albedo * (1 - s.metallic), f0 = lerp(0.04, s.albedo, s.metallic);
    float rough = 1 - s.smoothness * 0.96, ao = s.occlusion;
#if defined(_SCREEN_SPACE_OCCLUSION)
    AmbientOcclusionFactor f = GetScreenSpaceAmbientOcclusion(screenUV);
    ao *= f.indirectAmbientOcclusion;
#endif
    float fres = pow(1 - saturate(dot(n, v)), 5);
    float3 fr = f0 + (max(s.smoothness, f0) - f0) * fres;
    float3 c = s.emission;

    if (s.indoor > 0.5)
    {
        // кабіна: два плафони, світло від екранів, трохи заповнення
        c += diffuse * (_BukLampCol.rgb * 0.16 + _BukScreenCol.rgb * 0.05 + 0.0015) * ao * (0.6 + 0.4 * n.y);
        [unroll] for (int i = 0; i < 2; i++) c += BukPoint(_BukLampPos[i], _BukLampCol.rgb, posWS, n, v, diffuse, f0, rough) * ao;
        c += BukPoint(_BukScreenPos, _BukScreenCol.rgb, posWS, n, v, diffuse, f0, max(rough, 0.35)) * ao;
        c += fr * (_BukLampCol.rgb * 0.05) * ao;
        return c;
    }

    Light sun = GetMainLight(shadowCoord);
    float shadow = sun.shadowAttenuation * BukCloudShadow(posWS);
    c += BukBrdf(n, v, _BukSunDir.xyz, diffuse, f0, rough) * _BukSunCol.rgb * shadow;
    // світло крізь листя
    c += s.albedo * s.translucency * _BukSunCol.rgb * shadow * (0.35 + pow(saturate(dot(-v, _BukSunDir.xyz)), 4));
    c += diffuse * BukAmbient(n) * ao;
    c += BukReflect(reflect(-v, n), s.smoothness) * fr * ao * lerp(0.35, 1, s.smoothness);
    [unroll] for (int j = 0; j < 2; j++) c += BukPoint(_BukFlashPos[j], _BukFlashCol[j].rgb, posWS, n, v, diffuse, f0, max(rough, 0.3));
    return c;
}

// Шум з трьох боків: не треба розгортки, візерунок тече по всій машині.
float4 BukTri(float3 p, float3 n, float scale)
{
    float3 w = pow(abs(n), 4); w /= w.x + w.y + w.z;
    return SAMPLE_TEXTURE2D(_BukNoise, sampler_BukNoise, p.zy * scale) * w.x
         + SAMPLE_TEXTURE2D(_BukNoise, sampler_BukNoise, p.xz * scale + 0.37) * w.y
         + SAMPLE_TEXTURE2D(_BukNoise, sampler_BukNoise, p.xy * scale + 0.71) * w.z;
}

#endif
