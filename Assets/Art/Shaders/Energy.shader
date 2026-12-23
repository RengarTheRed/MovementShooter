// Scrolling plasma: reactor core, coolant pools, portal discs, shield bubbles and holograms.
Shader "Station/Energy"
{
    Properties
    {
        [HDR] _ColorA("Colour A", Color) = (0.1,1.6,2.4,1)
        [HDR] _ColorB("Colour B", Color) = (2.2,0.4,2.6,1)
        [HDR] _BaseColor("Tint", Color) = (1,1,1,1)
        [HDR] _EmissionColor("Extra glow", Color) = (0,0,0,0)
        _Noise("Noise", 2D) = "gray" {}
        _Scale("Noise scale", Float) = 0.25
        _Flow("Flow (xy, zw second layer)", Vector) = (0.05,0.3,-0.08,0.18)
        [KeywordEnum(Tube, Pool, Portal, Shield, Holo, Bolt)] _Mode("Mode", Float) = 0
        _Fresnel("Fresnel power", Float) = 2
        [Enum(UnityEngine.Rendering.BlendMode)] _Src("Src", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst("Dst", Float) = 0
        [Toggle] _ZW("ZWrite", Float) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
        CBUFFER_START(UnityPerMaterial)
        half4 _ColorA; half4 _ColorB; half4 _BaseColor; half4 _EmissionColor; float4 _Flow; float _Scale; float _Fresnel;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend [_Src] [_Dst] ZWrite [_ZW] Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _MODE_TUBE _MODE_POOL _MODE_PORTAL _MODE_SHIELD _MODE_HOLO _MODE_BOLT
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float3 o : TEXCOORD3; };
            V Vert(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.o = i.p.xyz; return o; }
            half3 N(float2 uv) { return SAMPLE_TEXTURE2D(_Noise, sampler_Noise, uv).rgb; }
            half4 Frag(V i, bool face : SV_IsFrontFace) : SV_Target
            {
                float t = _Time.y; float3 v = normalize(_WorldSpaceCameraPos - i.w); float3 n = normalize(i.n) * (face ? 1 : -1);
                float f = pow(1 - saturate(dot(v, n)), _Fresnel);
                half3 c; half a = 1;
            #if _MODE_BOLT
                // White-hot centre falling off to the shot's colour.
                float core = saturate(dot(v, n));
                c = _EmissionColor.rgb * (0.2 + core * 0.25) + pow(core, 5) * 1.3; a = smoothstep(0, 0.5, core) * smoothstep(0.3, 1.2, distance(_WorldSpaceCameraPos, i.w)); return half4(c * a, a);
            #elif _MODE_TUBE
                float ang = atan2(i.o.z, i.o.x) / 6.2832; float2 uv = float2(ang * 2, i.w.y * _Scale * 0.5);
                half3 n1 = N(uv + _Flow.xy * t), n2 = N(uv * 2.0 + _Flow.zw * t + n1.xy * 0.18);
                float arcs = pow(saturate(n2.b), 3) * 1.6 + pow(saturate(n1.b), 6) * 2.2;
                c = lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(0.35, 0.7, n1.r)) * (0.18 + n2.g * 0.55 + arcs) + _ColorA.rgb * f * 0.8;
                c *= 0.85 + 0.15 * sin(t * 3 + i.w.y * 0.8);
            #elif _MODE_POOL
                float2 uv = i.w.xz * _Scale; half3 n1 = N(uv + _Flow.xy * t), n2 = N(uv * 1.7 + _Flow.zw * t + n1.rg * 0.25);
                float crack = pow(saturate(n2.b), 2.5);
                c = lerp(_ColorB.rgb, _ColorA.rgb, saturate(n1.g * 1.3 - 0.25)) * (0.10 + n2.r * 0.5) + _ColorA.rgb * crack * 1.4;
            #elif _MODE_PORTAL
                float2 q = i.o.xy * 2; float r = length(q); float an = atan2(q.y, q.x) / 6.2832; clip(1 - r);
                float2 uv = float2(an * 2 + r * 0.9 - t * 0.35, log(r + 0.05) * 0.45 + t * 0.5); half3 n1 = N(uv), n2 = N(uv * float2(2, 1.6) + n1.rg * 0.3 - t * 0.12);
                float swirl = pow(saturate(n2.b), 2) + n1.g * 0.45; float rim = smoothstep(0.72, 0.97, r) * smoothstep(1.0, 0.97, r);
                c = lerp(_ColorB.rgb * 0.05, _ColorA.rgb, saturate(r * r * 1.1)) * swirl * 1.3 + _ColorA.rgb * rim * 3 + _ColorB.rgb * pow(saturate(1 - r), 5) * 1.5;
                a = smoothstep(1.0, 0.94, r);
            #elif _MODE_SHIELD
                float2 uv = float2(atan2(i.o.z, i.o.x) * 0.9, i.o.y * 2) * _Scale * 8; half3 n1 = N(uv * 0.35 + _Flow.xy * t), n2 = N(uv * 0.9 + _Flow.zw * t);
                float band = pow(saturate(1 - abs(frac(i.o.y * 1.2 - t * 0.35) - 0.5) * 3), 4);
                c = _ColorA.rgb * (f * 1.6 + pow(saturate(n2.b), 4) * (0.25 + f) + band * 0.35 + n1.g * 0.05);
            #else
                float scan = 0.6 + 0.4 * sin(i.w.y * 160 - t * 6); half3 n1 = N(i.uv * 2); float land = smoothstep(0.52, 0.55, n1.r);
                c = _ColorA.rgb * (f * 1.2 + land * 0.5 + 0.05) * scan * (0.9 + 0.1 * sin(t * 37));
            #endif
                c = c * _BaseColor.rgb + _EmissionColor.rgb * a;
                return half4(c * a, a);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="Meta" } Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
            struct A { float4 p : POSITION; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; };
            float4 Vert(A i) : SV_POSITION { return UnityMetaVertexPosition(i.p.xyz, i.uv1, i.uv2); }
            half4 Frag() : SV_Target { MetaInput m = (MetaInput)0; m.Emission = _ColorA.rgb * 0.7; return UnityMetaFragment(m); }
            ENDHLSL
        }
    }
}
