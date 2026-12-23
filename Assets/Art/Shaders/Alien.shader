// Creature shader. Detail is projected in the bind pose (stored in uv0.y, uv1, uv2, uv3), so skin texture
// sticks to the body as it moves. Vertex colour: r = occlusion, g = convexity, b = back/belly.
// _Dissolve burns the creature in when it steps out of a portal and away once it is dead.
Shader "Station/Alien"
{
    Properties
    {
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        [HDR] _EmissionColor("Added glow (hit flash, telegraph)", Color) = (0,0,0,0)
        _SkinA("Skin back", Color) = (0.10,0.16,0.12,1)
        _SkinB("Skin belly", Color) = (0.35,0.33,0.20,1)
        _Flesh("Blood tint (thin skin)", Color) = (0.5,0.06,0.05,1)
        _Shell("Shell", Color) = (0.05,0.055,0.07,1)
        _Armor("Armour", Color) = (0.25,0.26,0.30,1)
        _Claw("Claws and horns", Color) = (0.06,0.05,0.045,1)
        [HDR] _Glow("Eyes and organs", Color) = (3,1,0.1,1)
        [HDR] _Rim("Rim light", Color) = (0.05,0.10,0.12,1)
        [NoScaleOffset] _SkinTex("Skin detail (cells, mottling, pores)", 2D) = "gray" {}
        [NoScaleOffset] _SkinNormal("Skin normal", 2D) = "bump" {}
        _Scale("Detail scale", Float) = 2
        _Bump("Bump", Range(0,2)) = 0.8
        _Wet("Wetness", Range(0,1)) = 0.5
        _Dissolve("Dissolve", Range(0,1)) = 0
        [HDR] _DissolveColor("Dissolve edge", Color) = (3,0.6,4,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" "UniversalMaterialType"="Lit" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_SkinTex); SAMPLER(sampler_SkinTex);
        TEXTURE2D(_SkinNormal); SAMPLER(sampler_SkinNormal);
        CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor, _EmissionColor, _SkinA, _SkinB, _Flesh, _Shell, _Armor, _Claw, _Glow, _Rim, _DissolveColor;
        float _Scale; half _Bump, _Wet, _Dissolve;
        CBUFFER_END

        // Returns how far inside the burning edge this point is; clips what is gone.
        half DissolveClip(float3 bind)
        {
            if (_Dissolve <= 0.001) return 0;
            half n = SAMPLE_TEXTURE2D_LOD(_SkinTex, sampler_SkinTex, bind.xy * _Scale * 0.5 + bind.z * 0.31, 1).g * 0.6
                   + SAMPLE_TEXTURE2D_LOD(_SkinTex, sampler_SkinTex, bind.zy * _Scale * 0.5 + bind.x * 0.27, 1).g * 0.4;
            half k = saturate(n) - _Dissolve * 1.15 + 0.05;
            clip(k);
            return 1 - saturate(k * 9);
        }
        struct AD { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
        struct VD { float4 p : SV_POSITION; float3 bind : TEXCOORD0; half3 n : TEXCOORD1; };
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #define REQUIRES_WORLD_SPACE_POS_INTERPOLATOR 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"

            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; float2 uv3 : TEXCOORD3; half4 c : COLOR; };
            struct V
            {
                float4 p : SV_POSITION; float3 w : TEXCOORD0; half3 n : TEXCOORD1; float3 bind : TEXCOORD2; half3 bn : TEXCOORD3;
                half4 c : TEXCOORD4; nointerpolation half slot : TEXCOORD5;
            #if USE_VERTEX_SH_INTERPOLATOR
                half3 vertexSH : VERTEXSH;
            #endif
            };

            V Vert(A i)
            {
                V o = (V)0;
                o.w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n);
                o.bind = float3(i.uv.y, i.uv1); o.bn = half3(i.uv2, i.uv3.x); o.c = i.c; o.slot = i.uv.x;
            #if USE_VERTEX_SH_INTERPOLATOR
                o.vertexSH = SampleProbeSHVertex(o.w, o.n, GetWorldSpaceNormalizeViewDir(o.w));
            #endif
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                half burn = DissolveClip(i.bind);
                int slot = (int)round(i.slot);
                half3 N = normalize(i.n), bn = normalize(i.bn), view = GetWorldSpaceNormalizeViewDir(i.w);
                bool organic = slot < 2 || slot == 5 || slot == 6;

                // Triplanar skin detail in the bind pose.
                float3 q = i.bind * _Scale; half3 b = pow(abs(bn), 4); b /= b.x + b.y + b.z;
                half3 t = SAMPLE_TEXTURE2D(_SkinTex, sampler_SkinTex, q.zy).rgb * b.x + SAMPLE_TEXTURE2D(_SkinTex, sampler_SkinTex, q.xz).rgb * b.y + SAMPLE_TEXTURE2D(_SkinTex, sampler_SkinTex, q.xy).rgb * b.z;
                half2 nx = SAMPLE_TEXTURE2D(_SkinNormal, sampler_SkinNormal, q.zy).xy * 2 - 1, ny = SAMPLE_TEXTURE2D(_SkinNormal, sampler_SkinNormal, q.xz).xy * 2 - 1, nz = SAMPLE_TEXTURE2D(_SkinNormal, sampler_SkinNormal, q.xy).xy * 2 - 1;
                // Slope of the detail in bind space, carried to the posed surface through screen derivatives.
                float3 slope = -(float3(0, nx.y, nx.x) * b.x + float3(ny.x, 0, ny.y) * b.y + float3(nz.x, nz.y, 0) * b.z);
                float3 dpx = ddx(i.w), dpy = ddy(i.w); float hx = dot(slope, ddx(i.bind)), hy = dot(slope, ddy(i.bind));
                float3 r1 = cross(dpy, N), r2 = cross(N, dpx); float det = dot(dpx, r1);
                float3 g = (r1 * hx + r2 * hy) * sign(det) / max(abs(det), 1e-12);
                half bump = _Bump * (organic ? (slot == 1 ? 0.7 : slot == 5 ? 0.25 : 1) : 0.12);
                g *= bump; g *= min(1, 1.4 / max(length(g), 1e-4));
                half3 n = normalize(N - g);

                half ao = i.c.r, convex = i.c.g, cavity = saturate((0.5 - convex) * 2);
                half3 col = _SkinA.rgb; half smoothness = 0.35 + _Wet * 0.4, metallic = 0; half3 e = 0;
                if (slot == 0)
                {
                    col = lerp(_SkinB.rgb, _SkinA.rgb, smoothstep(0.25, 0.75, i.c.b + (t.g - 0.5) * 0.7));
                    col *= 0.65 + t.r * 0.6;
                    col = lerp(col, _Flesh.rgb * 0.5, cavity * 0.6);
                    col = lerp(col, _SkinB.rgb * 1.2, saturate((convex - 0.62) * 2) * 0.35);
                    smoothness = saturate(0.30 + _Wet * 0.45 - t.b * 0.15 + cavity * 0.1);
                }
                else if (slot == 1)
                {
                    col = _Shell.rgb * (0.7 + t.g * 0.7) + _SkinB.rgb * saturate((convex - 0.58) * 2.4) * 0.35;
                    smoothness = 0.55 + _Wet * 0.25 - t.b * 0.18; metallic = 0.15;
                }
                else if (slot == 2) { col = 0.01; e = _Glow.rgb * (0.85 + 0.15 * sin(_Time.y * 3 + i.bind.y * 5)); smoothness = 0.9; }
                else if (slot == 3) { col = half3(0.16, 0.165, 0.18) * (0.8 + t.g * 0.4) + convex * 0.03; metallic = 0.75; smoothness = 0.55 - t.b * 0.2; }
                else if (slot == 4)
                {
                    half wear = saturate((convex - 0.60) * 4 * (0.4 + t.g));
                    col = lerp(_Armor.rgb * (0.9 + t.g * 0.2), half3(0.42, 0.42, 0.44), wear * 0.7); metallic = lerp(0.25, 0.7, wear); smoothness = 0.5 - t.b * 0.2;
                }
                else if (slot == 5) { col = _Claw.rgb * (0.7 + t.g * 0.6) + saturate(convex - 0.5) * 0.06; smoothness = 0.72; }
                else if (slot == 6) { col = _Flesh.rgb * 0.35; smoothness = 0.85; }
                else { col = half3(0.02, 0.02, 0.022); smoothness = 0.45; }

                col *= lerp(0.30, 1, ao);
                half fres = pow(1 - saturate(dot(n, view)), 3);
                e += _Rim.rgb * fres * ao * (organic ? 1 : 0.4);
                if (slot == 0) e += _Flesh.rgb * fres * 0.10 * ao;
                e += _EmissionColor.rgb * (0.012 + fres * 0.30) + burn * _DissolveColor.rgb;

                SurfaceData s = (SurfaceData)0;
                s.albedo = lerp(col, col * _BaseColor.rgb, 0.4); s.metallic = metallic; s.smoothness = smoothness; s.occlusion = ao; s.alpha = 1; s.normalTS = half3(0, 0, 1); s.emission = e;

                InputData d = (InputData)0;
                d.positionWS = i.w; d.positionCS = i.p; d.normalWS = n; d.viewDirectionWS = view;
                d.shadowCoord = TransformWorldToShadowCoord(i.w); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.p); d.preExposureMultiplier = GetPreExposureMultiplier();
                GIParams gi = (GIParams)0;
            #if USE_VERTEX_SH_INTERPOLATOR
                gi.vertexSH = i.vertexSH;
            #endif
                gi.positionWS = i.w; gi.normalWS = n; gi.viewDirWS = view; gi.positionSS = i.p.xy;
                InitializeBakedGI(gi, d.bakedGI, d.shadowMask);
                half4 c = UniversalFragmentPBR(d, s);
                c.rgb = BlendDistanceFog(c.rgb, i.p);
                return half4(c.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection; float3 _LightPosition;
            VD Vert(AD i)
            {
                VD o; float3 w = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.bind = float3(i.uv.y, i.uv1);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - w);
            #else
                float3 l = _LightDirection;
            #endif
                o.p = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, o.n, l))); return o;
            }
            half4 Frag(VD i) : SV_Target { DissolveClip(i.bind); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            VD Vert(AD i) { VD o; o.p = TransformObjectToHClip(i.p.xyz); o.n = 0; o.bind = float3(i.uv.y, i.uv1); return o; }
            half4 Frag(VD i) : SV_Target { DissolveClip(i.bind); return i.p.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            VD Vert(AD i) { VD o; o.p = TransformObjectToHClip(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.bind = float3(i.uv.y, i.uv1); return o; }
            half4 Frag(VD i) : SV_Target { DissolveClip(i.bind); return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
