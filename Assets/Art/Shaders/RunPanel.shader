// Wall-run surface: hex grid with chevrons streaming in the direction you should run.
Shader "Station/RunPanel"
{
    Properties
    {
        [HDR] _Glow("Glow", Color) = (0.25,1.1,3.2,1)
        _Back("Backing", Color) = (0.012,0.035,0.09,1)
        _Dir("Direction (+1 / -1 along Z)", Float) = 1
        _Speed("Speed", Float) = 1.6
        _MidY("Chevron height (world Y)", Float) = 2.6
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _Glow; half4 _Back; float _Dir; float _Speed; float _MidY;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 o : TEXCOORD2; };
            V Vert(A i) { UNITY_SETUP_INSTANCE_ID(i); V o; o.w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.o = i.p.xyz; return o; }
            float Hex(float2 p)
            {
                p *= float2(1.0, 1.1547); float2 a = frac(p) - 0.5, b = frac(p + 0.5) - 0.5;
                float2 g = dot(a, a) < dot(b, b) ? a : b; g = abs(g / float2(1.0, 1.1547));
                return 0.5 - max(g.x, dot(g, float2(0.5, 0.866)));
            }
            half4 Frag(V i) : SV_Target
            {
                float z = i.w.z * _Dir, y = i.w.y - _MidY;
                float d = distance(i.w, _WorldSpaceCameraPos);
                float hexLine = 1 - smoothstep(0.02, 0.05 + d * 0.004, Hex(float2(z, y) * 2.2));
                float t = _Time.y * _Speed;
                // Chevron: |y| bends the phase so stripes point along the run.
                float phase = frac((z - abs(y) * 0.75) * 0.45 - t);
                float band = smoothstep(0.62, 0.72, phase) * smoothstep(1.0, 0.94, phase) * smoothstep(0.95, 0.75, abs(y));
                float sweep = pow(saturate(1 - abs(frac(z * 0.06 - t * 0.35) - 0.5) * 2), 6);
                float edge = smoothstep(0.42, 0.5, abs(i.o.y));
                float3 v = normalize(_WorldSpaceCameraPos - i.w);
                float fres = pow(1 - saturate(abs(dot(v, normalize(i.n)))), 3);
                float near = saturate(1 - d / 9);
                half3 c = _Back.rgb * (1 + sweep) + _Glow.rgb * (hexLine * (0.10 + sweep * 0.35 + near * 0.25) + band * 0.95 + edge * 0.5 + fres * 0.12 + 0.03);
                return half4(c, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(A i) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return TransformObjectToHClip(i.p.xyz); }
            half4 Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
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
            half4 Frag() : SV_Target { MetaInput m = (MetaInput)0; m.Albedo = _Back.rgb; m.Emission = _Glow.rgb * 0.3; return UnityMetaFragment(m); }
            ENDHLSL
        }
    }
}
