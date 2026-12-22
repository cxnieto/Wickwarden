#ifndef WICK_LIT
#define WICK_LIT
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float4 _WickAmbient, _WickCandle; // candle: position and how alive it is
float _WickSnap, _WickTime;

// corners jump between pixels of an old screen, which is what makes everything tremble a little
float4 Snap(float4 cs)
{
    if (_WickSnap < 1 || cs.w <= 0) return cs;
    float2 grid = float2(_WickSnap * _ScreenParams.x / _ScreenParams.y, _WickSnap) * 0.5;
    cs.xy = round(cs.xy / cs.w * grid) / grid * cs.w;
    return cs;
}

float Bayer(float2 px)
{
    uint2 p = uint2(px) & 3;
    static const float m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    return (m[p.y * 4 + p.x] + 0.5) / 16.0;
}

float Hash(float3 p) { return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453); }
float Noise3(float3 p)
{
    float3 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    float4 a = float4(Hash(i), Hash(i + float3(1, 0, 0)), Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)));
    float4 b = float4(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), Hash(i + float3(0, 1, 1)), Hash(i + 1));
    float4 c = lerp(a, b, f.z);
    c.xy = lerp(c.xz, c.yw, f.x);
    return lerp(c.x, c.y, f.y);
}

// light falls in a few steps with a dithered edge between them
half3 Steps(half3 light, float2 px)
{
    half top = max(light.r, max(light.g, light.b)) + 1e-4;
    half s = pow(max(top, 1e-4), 0.6) * 9;
    half q = floor(s + Bayer(px)) / 9;
    return light * (pow(max(q, 0), 1 / 0.6) / top);
}

half3 Lit(half3 albedo, float3 ws, half3 n, float4 cs, half wrap)
{
    Light sun = GetMainLight(TransformWorldToShadowCoord(ws));
    half3 light = _WickAmbient.rgb * (0.7 + 0.3 * n.y);
    light += sun.color * saturate(dot(n, sun.direction) * (1 - wrap) + wrap) * sun.shadowAttenuation;

    InputData inputData = (InputData)0;
    inputData.positionWS = ws;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(cs);
    uint pixelLightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light l = GetAdditionalLight(lightIndex, ws);
        light += l.color * l.distanceAttenuation * saturate(dot(n, l.direction) * 0.65 + 0.35);
    LIGHT_LOOP_END
    return albedo * Steps(light, cs.xy);
}
#endif
