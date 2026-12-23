#ifndef STATION_SURFACE_INCLUDED
#define STATION_SURFACE_INCLUDED
// Shared surface model for all hard-surface art (see StationSurface.shader).
//   uv0.x        palette slot (0-15, constant per face)
//   color.r      baked ambient occlusion      color.g  edge wear
//   color.b      per-panel brightness variation
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceData.hlsl"

TEXTURE2D(_DetailTex);    SAMPLER(sampler_DetailTex);
TEXTURE2D(_DetailNormal); SAMPLER(sampler_DetailNormal);

CBUFFER_START(UnityPerMaterial)
half4 _BaseColor;
half4 _EmissionColor;
half4 _PaintA;
half4 _PaintB;
half4 _Accent;
half4 _Glow;
half4 _LightGlow;
half4 _FloorTint;
half _DetailScale;
half _ObjectSpace;
half _Wear;
half _Grime;
half _NormalStrength;
half _Gloss;
half _Cull;
CBUFFER_END

struct StationPoint
{
    float3 detailPos;   // metres, world or object space
    half3 detailNormal; // geometric normal in the same space
    half4 color;
    half4 base, surface; // from StationPalette
};

// The palette. Call this from the VERTEX shader and pass the result down flat: slots are constant per face.
// It is a switch and not an array on purpose: Unity's WebGL translator turns a constant array into a writable one
// and fills it in again for every pixel, which made the whole game four times slower in the browser.
//   base = albedo.rgb, metallic     surface = smoothness, detail strength, wear strength
void StationPalette(half slot, out half4 base, out half4 packed)
{
    half3 surface;
    int id = clamp((int)round(slot), 0, 15);
    switch (id)
    {
        case 0: base = half4(_PaintA.rgb, 0); surface = half3(0.46, 1, 1); break; // paint A (material)
        case 1: base = half4(_PaintB.rgb, 0); surface = half3(0.42, 1, 1); break; // paint B (material)
        case 2: base = half4(_Accent.rgb, 0); surface = half3(0.50, 1, 1); break; // accent (material)
        case 3: base = half4(0.56, 0.57, 0.59, 0.65); surface = half3(0.62, 1, 0); break; // steel (kept part-metal: baked reflections alone read too dark)
        case 4: base = half4(0.20, 0.21, 0.235, 0.5); surface = half3(0.55, 1, 0.8); break; // gunmetal
        case 5: base = half4(0.025, 0.026, 0.03, 0); surface = half3(0.28, 0.6, 0); break; // rubber
        case 6: base = half4(_FloorTint.rgb, 0.55); surface = half3(0.58, 1.2, 0.7); break; // floor (material)
        case 7: base = half4(0.02, 0.02, 0.02, 0); surface = half3(0.7, 0, 0); break; // glow
        case 8: base = half4(0.6, 0.6, 0.6, 0); surface = half3(0.5, 0, 0); break; // light
        case 9: base = half4(0.05, 0.01, 0.01, 0); surface = half3(0.7, 0, 0); break; // alert
        case 10: base = half4(0.85, 0.50, 0.04, 0); surface = half3(0.45, 1, 1); break; // hazard stripes
        case 11: base = half4(0.01, 0.012, 0.016, 0); surface = half3(0.9, 0.1, 0); break; // screen
        case 12: base = half4(0.78, 0.47, 0.26, 0.7); surface = half3(0.66, 1, 0); break; // copper
        case 13: base = half4(0.65, 0.20, 0.03, 0); surface = half3(0.4, 0.6, 0); break; // cable
        case 14: base = half4(0.72, 0.73, 0.75, 0); surface = half3(0.6, 0.7, 0.2); break; // white plastic
        default: base = half4(0.012, 0.018, 0.025, 0); surface = half3(0.95, 0.15, 0); break; // dark glass
    }
    packed = half4(surface, id);
}

half ScreenPattern(float2 p, out half3 tint)
{
    // Fake readouts: rows of data ticks, a scrolling graph and a slow sweep.
    float2 cell = floor(p * float2(26, 34));
    float rowSeed = frac(sin(cell.y * 12.9898) * 43758.5);
    float on = step(frac(cell.x * 0.137 + rowSeed + floor(_Time.y * (0.5 + rowSeed) * 3) * 0.071), rowSeed * 0.75);
    float2 g = frac(p * float2(26, 34));
    float tick = on * step(0.2, g.y) * step(g.y, 0.75) * step(0.08, g.x);
    float blockId = frac(sin(floor(p.y * 2.0) * 7.1 + floor(p.x * 1.4) * 3.7) * 951.13);
    float wave = 0.5 + 0.28 * sin(p.x * 9 + _Time.y * 2) + 0.12 * sin(p.x * 31 - _Time.y * 3);
    float graph = smoothstep(0.05, 0.0, abs(frac(p.y * 2.0) - wave));
    float grid = max(step(0.965, frac(p.x * 7)), step(0.965, frac(p.y * 7))) * 0.25;
    float v = blockId > 0.55 ? graph * 1.6 + grid : tick;
    v *= 0.75 + 0.25 * sin(p.y * 420);
    v += 0.10 + 0.10 * smoothstep(0.9, 1.0, frac(p.y * 0.7 - _Time.y * 0.18));
    tint = blockId > 0.82 ? half3(1, 0.5, 0.2) : half3(1, 1, 1);
    return v;
}

void StationSurfaceData(StationPoint sp, out SurfaceData s, out half3 detailNormalOut)
{
    s = (SurfaceData)0;
    half4 alb = sp.base;
    half3 srf = sp.surface.xyz;
    int slot = (int)round(sp.surface.w);

    // Dominant-axis projection: the art is mostly axis aligned, so one sample is enough.
    float3 p = sp.detailPos * _DetailScale;
    half3 an = abs(sp.detailNormal);
    float2 uv; half3 T, B;
    if (an.y > an.x && an.y > an.z) { uv = p.xz; T = half3(1, 0, 0); B = half3(0, 0, 1); }
    else if (an.x > an.z)           { uv = p.zy; T = half3(0, 0, 1); B = half3(0, 1, 0); }
    else                            { uv = p.xy; T = half3(1, 0, 0); B = half3(0, 1, 0); }
    float3 px = ddx(p), py = ddy(p);
    float2 gx = float2(dot(px, T), dot(px, B)), gy = float2(dot(py, T), dot(py, B));
    half4 d = SAMPLE_TEXTURE2D_GRAD(_DetailTex, sampler_DetailTex, uv * 0.33, gx * 0.33, gy * 0.33);
    half4 d2 = SAMPLE_TEXTURE2D_GRAD(_DetailTex, sampler_DetailTex, uv * 0.071 + 0.37, gx * 0.071, gy * 0.071);
    half3 nm = SAMPLE_TEXTURE2D_GRAD(_DetailNormal, sampler_DetailNormal, uv * 0.5, gx * 0.5, gy * 0.5).xyz * 2 - 1;

    half3 col = alb.rgb;
    if (slot == 10)
    {
        float stripe = frac((sp.detailPos.x + sp.detailPos.y + sp.detailPos.z) * _DetailScale * 2.4);
        col = lerp(half3(0.02, 0.02, 0.022), col, smoothstep(0.49, 0.51, abs(stripe * 2 - 1)));
    }

    half ao = sp.color.r;
    half metallic = alb.a;
    half smooth01 = srf.x;

    // Large + small scale dirt collects in cavities; scratches and worn edges expose bare steel.
    half dirt = saturate(d2.r * 0.75 + d.r * 0.5 - 0.35 + (1 - ao) * 0.9) * _Grime * srf.y;
    half edge = sp.color.g * _Wear * srf.z;
    half chip = smoothstep(0.55, 0.62, edge * 0.55 + d.a * 0.55 * step(0.01, edge));
    half scratch = d.g * d2.a * 0.2 * srf.z * _Wear;
    half bare = saturate(max(chip, scratch * 0.8));

    col *= lerp(0.88, 1.10, sp.color.b) * lerp(1, 0.86 + 0.28 * d.b, srf.y * 0.6);
    col = lerp(col, col * half3(0.30, 0.27, 0.24), dirt * 0.75);
    col = lerp(col, max(col * 1.5, half3(0.34, 0.34, 0.36)), bare);
    metallic = lerp(metallic, 0.4, bare);
    smooth01 = lerp(smooth01, 0.6, bare);
    smooth01 = saturate((smooth01 + (d.b - 0.5) * 0.22 * srf.y - dirt * 0.30) * _Gloss);

    s.albedo = col * _BaseColor.rgb;
    s.metallic = metallic;
    s.smoothness = smooth01;
    s.occlusion = lerp(1, ao, 0.85);
    s.alpha = 1;
    s.normalTS = half3(0, 0, 1);

    half3 e = 0;
    if (slot == 7) e = _Glow.rgb;
    else if (slot == 8) e = _LightGlow.rgb;
    else if (slot == 9) e = half3(3.2, 0.22, 0.10);
    else if (slot == 11)
    {
        half3 t; half v = ScreenPattern(uv / max(_DetailScale, 0.01), t);
        e = _Glow.rgb * v * 0.55 * t;
    }
    s.emission = e + _EmissionColor.rgb;

    detailNormalOut = normalize(sp.detailNormal + (T * nm.x + B * nm.y) * _NormalStrength * srf.y);
}
#endif
